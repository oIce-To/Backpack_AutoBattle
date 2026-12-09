using UnityEngine;
using UnityEngine.UI;

namespace BackpackAutoBattle.Prototype
{
    // The original Image owns the layout, facing and hit shake. Frames use
    // the original portrait center as their imported pivot, including wide attacks.
    public sealed class PrototypeAnimatedPortrait : MonoBehaviour
    {
        private const double IdleDuration = 2.1;
        private const double AttackDuration = .3;
        private Image _original, _frame;
        private PortraitData _art;
        private bool _combatClock;
        private double _idleStart, _attackStart = double.NegativeInfinity;

        internal void Bind(PortraitData art, bool combatClock = false, Sprite fallback = null)
        {
            var portrait = art != null ? art.Portrait : fallback;
            if (_original != null && _art == art && _original.sprite == portrait && !_combatClock && !combatClock) return;
            _original ??= GetComponent<Image>();
            _art = art;
            _combatClock = combatClock;
            _original.sprite = portrait;
            ResetPose();
        }

        private void OnEnable() => ResetPose();

        internal void ResetPose()
        {
            _attackStart = double.NegativeInfinity;
            _idleStart = _combatClock ? 0 : Time.unscaledTimeAsDouble;
            if (_original != null) Show(_original.sprite);
        }

        internal void Attack(double now) => _attackStart = now;

        private void Update()
        {
            if (!_combatClock) Tick(Time.unscaledTimeAsDouble);
        }

        internal void Tick(double now)
        {
            if (_art == null) return;
            double sinceAttack = now - _attackStart;
            bool attacking = sinceAttack < AttackDuration - 1e-7;
            double idleStart = System.Math.Max(_idleStart, _attackStart + AttackDuration);
            Show(_art.PortraitAt(attacking, attacking ? sinceAttack : (now - idleStart) % IdleDuration));
        }

        private void Show(Sprite sprite)
        {
            bool neutral = sprite == _original.sprite || sprite == null;
            _original.enabled = neutral && _original.sprite != null;
            if (neutral)
            {
                if (_frame != null) _frame.enabled = false;
                return;
            }
            if (_frame == null)
            {
                var child = new GameObject("Motion Frame", typeof(RectTransform), typeof(Image));
                child.transform.SetParent(transform, false);
                _frame = child.GetComponent<Image>();
                _frame.raycastTarget = false;
            }
            if (_frame.sprite != sprite || !_frame.enabled)
            {
                _frame.sprite = sprite;
                _frame.enabled = true;
                LayoutFrame();
            }
        }

        private void OnRectTransformDimensionsChange()
        {
            if (_frame != null && _frame.enabled) LayoutFrame();
        }

        private void LayoutFrame()
        {
            var source = _original.sprite;
            var sprite = _frame.sprite;
            Rect area = _original.rectTransform.rect;
            float scale = Mathf.Min(area.width / source.rect.width, area.height / source.rect.height);
            RectTransform rect = _frame.rectTransform;
            rect.pivot = sprite.pivot / sprite.rect.size;
            rect.sizeDelta = sprite.rect.size * (scale * source.pixelsPerUnit / sprite.pixelsPerUnit);
            rect.anchoredPosition = Vector2.zero;
        }
    }
}
