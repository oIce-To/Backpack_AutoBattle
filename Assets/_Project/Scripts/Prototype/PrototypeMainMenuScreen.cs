using System;
using System.Collections.Generic;
using BackpackAutoBattle.Items;
using BackpackAutoBattle.Progression;
using UnityEngine;
using UnityEngine.UI;

namespace BackpackAutoBattle.Prototype
{
    public sealed class PrototypeMainMenuScreen
    {
        public RectTransform Root { get; }
        private readonly Image _portrait;
        private readonly PrototypeAnimatedPortrait _motion;
        private readonly Text _profileName, _name, _health, _attack, _error, _level, _emptyInventory;
        private readonly PrototypeItemTooltip _tooltip;
        private readonly PrototypeMenuPopup _inventory, _mail, _quit;
        private readonly PrototypeItemCompendium _compendium;
        private readonly ScrollRect _inventoryScroll;
        private PlayerProgress _profile;
        private IReadOnlyList<UniqueGearData> _gear;
        private IReadOnlyList<ItemData> _shopItems;
        private IReadOnlyList<FusionRecipeData> _recipes;
        private CharacterStatsSnapshot _stats;

        public PrototypeMainMenuScreen(Transform canvas, PrototypeItemTooltip tooltip, Action quit)
        {
            _tooltip = tooltip;
            var background = SelectionUi.Image(canvas, "Main Menu Screen", PrototypeGuildStyle.Hex(0x151b1d));
            Root = background.rectTransform;
            BackpackPrototypeController.Stretch(Root);
            background.raycastTarget = true;
            var panel = SelectionUi.Image(Root, "Main Menu Panel", new Color(.07f, .075f, .085f));
            SelectionUi.Place(panel.rectTransform, Vector2.zero, new Vector2(1100, 610));
            PrototypeGuildHall.Add(panel.rectTransform);

            var profile = MakeCard(panel.transform, "Main Profile Card", new Vector2(-347, 187), new Vector2(244, 68));
            _profileName = SelectionUi.Label(profile, "Main Profile Name", "플레이어", 25, Vector2.zero, new Vector2(204, 40));
            _profileName.color = PrototypeGuildStyle.Ink;
            _profileName.resizeTextForBestFit = true;
            _profileName.resizeTextMinSize = 14;
            _profileName.resizeTextMaxSize = 25;

            var stats = MakeCard(panel.transform, "Main Character Card", new Vector2(-347, 45), new Vector2(244, 166));
            _name = SelectionUi.Label(stats, "Main Character Name", "", 27, new Vector2(-48, 43), new Vector2(112, 36));
            _name.alignment = TextAnchor.MiddleLeft;
            _level = SelectionUi.Label(stats, "Main Character Level", "", 23, new Vector2(60, 43), new Vector2(84, 36));
            _level.alignment = TextAnchor.MiddleRight;
            _level.resizeTextForBestFit = true;
            _level.resizeTextMinSize = 20;
            _level.resizeTextMaxSize = 23;
            _name.color = _level.color = PrototypeGuildStyle.Ink;
            _health = SelectionUi.Label(stats, "Main Character Health", "", 22, Vector2.zero, new Vector2(204, 35));
            _health.alignment = TextAnchor.MiddleLeft;
            _attack = SelectionUi.Label(stats, "Main Character Attack", "", 22, new Vector2(0, -43), new Vector2(204, 35));
            _attack.alignment = TextAnchor.MiddleLeft;
            _health.color = _attack.color = PrototypeGuildStyle.Ink;

            _portrait = SelectionUi.Image(panel.transform, "Main Character Illustration", Color.white);
            SelectionUi.Place(_portrait.rectTransform, new Vector2(12, -37), new Vector2(371, 460));
            _portrait.preserveAspect = true;
            _portrait.useSpriteMesh = false;
            _motion = _portrait.gameObject.AddComponent<PrototypeAnimatedPortrait>();

            var storage = SelectionUi.Image(panel.transform, "Guild Storage Board", Color.white);
            SelectionUi.Place(storage.rectTransform, new Vector2(415, 65), new Vector2(194, 402));
            PrototypeGuildStyle.Apply(storage);
            AddShortcut(panel.transform, "Main Inventory Button", "가방", new Vector2(415, 172),
                Resources.Load<Sprite>("UI/HomeBackpackIcon"), ShowInventory);
            AddShortcut(panel.transform, "Main Mail Button", "우편함", new Vector2(415, 53),
                Resources.Load<Sprite>("UI/HomeMailboxIcon"), () => _mail.Show());
            AddShortcut(panel.transform, "Main Compendium Button", "도감", new Vector2(415, -66),
                Resources.Load<Sprite>("UI/HomeCompendiumIcon"), ShowCompendium);
            SelectionUi.GuildButton(panel.transform, "Main Quit Button", "게임 종료", new Vector2(415, -247),
                new Vector2(152, 42), () =>
                {
                    if (IsPopupOpen) return;
                    _tooltip.HideAll();
                    _quit.Show();
                });
            _error = SelectionUi.Label(panel.transform, "Main Menu Error", "", 14, new Vector2(-344, -252), new Vector2(300, 62));
            _error.color = new Color(1f, .45f, .4f);

            _inventory = new PrototypeMenuPopup(canvas, "Main Inventory Popup", "가방", new Vector2(674, 506), ClosePopup, PrototypeMenuPopup.CloseStyle.Pixel);
            PrototypeGuildStyle.Apply(_inventory.Panel.GetComponent<Image>());
            _inventory.Title.color = PrototypeGuildStyle.Cream;
            var viewport = SelectionUi.Image(_inventory.Panel, "Main Blueprint Viewport", new Color(.065f, .08f, .11f));
            SelectionUi.Place(viewport.rectTransform, new Vector2(0, -22), new Vector2(608, 390));
            viewport.raycastTarget = true;
            PrototypeGuildStyle.Apply(viewport, PrototypeGuildStyle.Surface.Iron);
            viewport.gameObject.AddComponent<RectMask2D>();
            var content = new GameObject("Main Blueprint Items", typeof(RectTransform));
            content.transform.SetParent(viewport.transform, false);
            var contentRect = (RectTransform)content.transform;
            contentRect.anchorMin = new Vector2(0, 1);
            contentRect.anchorMax = Vector2.one;
            contentRect.pivot = new Vector2(.5f, 1);
            _inventoryScroll = viewport.gameObject.AddComponent<ScrollRect>();
            _inventoryScroll.viewport = viewport.rectTransform;
            _inventoryScroll.content = contentRect;
            _inventoryScroll.horizontal = false;
            _inventoryScroll.movementType = ScrollRect.MovementType.Clamped;
            _emptyInventory = SelectionUi.Label(viewport.transform, "Main Blueprint Empty", "보유한 설계도가 없습니다.", 19, Vector2.zero, new Vector2(525, 55));

            _mail = new PrototypeMenuPopup(canvas, "Main Mail Popup", "우편함", new Vector2(490, 274), ClosePopup, PrototypeMenuPopup.CloseStyle.Pixel);
            PrototypeGuildStyle.Apply(_mail.Panel.GetComponent<Image>());
            _mail.Title.color = PrototypeGuildStyle.Cream;
            SelectionUi.Label(_mail.Panel, "Main Mail Empty", "수령할 편지가 없습니다.", 20, new Vector2(0, -15), new Vector2(418, 55));
            _compendium = new PrototypeItemCompendium(canvas, ClosePopup);

            _quit = new PrototypeMenuPopup(canvas, "Main Quit Popup", "정말로 종료하시겠습니까?",
                new Vector2(456, 202), ClosePopup, PrototypeMenuPopup.CloseStyle.None);
            PrototypeGuildStyle.Apply(_quit.Panel.GetComponent<Image>(), PrototypeGuildStyle.Surface.Iron);
            _quit.Title.color = PrototypeGuildStyle.Cream;
            SelectionUi.GuildButton(_quit.Panel, "Main Quit Yes", "예", new Vector2(-91, -37), new Vector2(148, 46),
                () => { if (_quit.IsOpen) quit(); });
            var cancel = SelectionUi.GuildButton(_quit.Panel, "Main Quit No", "아니오", new Vector2(91, -37),
                new Vector2(148, 46), ClosePopup);
            PrototypeGuildStyle.Apply(cancel, selected: true);
            Hide();
        }

        internal bool IsPopupOpen => _inventory.IsOpen || _mail.IsOpen || _compendium.IsOpen || _quit.IsOpen;

        public void Show(CharacterData character, PlayerProgress profile, CharacterStatsSnapshot stats, IReadOnlyList<UniqueGearData> gear,
            IReadOnlyList<ItemData> shopItems = null, IReadOnlyList<FusionRecipeData> recipes = null)
        {
            _profile = profile;
            _gear = gear;
            _stats = stats;
            _shopItems = shopItems ?? Array.Empty<ItemData>();
            _recipes = recipes ?? Array.Empty<FusionRecipeData>();
            _profileName.text = string.IsNullOrEmpty(profile.UserName) ? "플레이어" : profile.UserName;
            _level.text = $"Lv. {profile.GetCharacterLevel(character?.CharacterId)}";
            _motion.Bind(character);
            _name.text = character != null ? character.DisplayName : "캐릭터";
            _health.text = $"체력  {stats.MaximumHealth:0.##}";
            _attack.text = $"공격력  {stats.Attack:0.##}";
            _error.text = "";
            Root.gameObject.SetActive(true);
            Root.SetAsLastSibling();
        }

        private void ShowCompendium()
        {
            if (_profile == null || IsPopupOpen) return;
            _tooltip.HideAll();
            _compendium.Show(_profile, _stats, _shopItems, _recipes);
        }

        private void ShowInventory()
        {
            if (_profile == null || IsPopupOpen) return;
            RectTransform content = _inventoryScroll.content;
            foreach (Transform previous in content)
            {
                previous.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(previous.gameObject);
            }
            const int columns = 5;
            const float stride = 115f;
            int count = 0;
            foreach (UniqueGearData definition in _gear)
            {
                long quantity = _profile.GetBlueprints(definition.GearId);
                if (quantity <= 0) continue;
                var tile = SelectionUi.Image(content, "Blueprint " + definition.GearId, SelectionUi.Idle);
                tile.raycastTarget = true;
                BackpackPrototypeController.SetRect(tile.rectTransform, new Vector2(.5f, 1),
                    new Vector2((count % columns - 2) * stride, -62 - count / columns * stride), Vector2.one * 103);
                PrototypeGearBadge.RenderBorder(tile.transform, ItemRarity.Common);
                if (definition.Icon != null)
                {
                    var illustration = SelectionUi.Image(tile.transform, "Blueprint Item Illustration", Color.white);
                    illustration.sprite = definition.Icon;
                    illustration.preserveAspect = true;
                    SelectionUi.Place(illustration.rectTransform, new Vector2(2, 4), Vector2.one * 79);
                }
                var paper = new GameObject("Blueprint Paper Icon", typeof(RectTransform), typeof(PrototypeEconomyIcon));
                paper.transform.SetParent(tile.transform, false);
                var glyph = paper.GetComponent<PrototypeEconomyIcon>();
                glyph.SetKind(EconomyIconKind.Blueprint);
                glyph.raycastTarget = false;
                SelectionUi.Place(glyph.rectTransform, definition.Icon == null ? Vector2.zero : new Vector2(-30, 29),
                    Vector2.one * (definition.Icon == null ? 61 : 28));
                var label = SelectionUi.Label(tile.transform, "Blueprint Quantity", CompactNumber.Format(quantity), 19,
                    new Vector2(1, -36), new Vector2(84, 24));
                label.alignment = TextAnchor.MiddleRight;
                var outline = label.gameObject.AddComponent<Outline>();
                outline.effectColor = new Color(.035f, .04f, .07f);
                outline.effectDistance = new Vector2(1.3f, -1.3f);
                tile.gameObject.AddComponent<PrototypeBlueprintHover>().Bind(_tooltip, definition.Item.DisplayName + " 설계도", quantity);
                count++;
            }
            _emptyInventory.gameObject.SetActive(count == 0);
            content.sizeDelta = new Vector2(0f, Mathf.Max(390, Mathf.CeilToInt(count / (float)columns) * stride + 8));
            _inventory.Show();
            _inventoryScroll.StopMovement();
            _inventoryScroll.verticalNormalizedPosition = 1;
        }

        internal void ClosePopup()
        {
            if (!IsPopupOpen) return;
            _tooltip.HideAll();
            _inventory.Hide();
            _mail.Hide();
            _compendium.Hide();
            _quit.Hide();
        }

        public void ShowError(string error) => _error.text = (error ?? "").Split('\n')[0];

        public void Hide()
        {
            ClosePopup();
            Root.gameObject.SetActive(false);
        }

        private static RectTransform MakeCard(Transform parent, string name, Vector2 position, Vector2 size)
        {
            var face = SelectionUi.Image(parent, name, Color.white);
            PrototypeGuildStyle.Apply(face, PrototypeGuildStyle.Surface.Paper);
            SelectionUi.Place(face.rectTransform, position, size);
            return face.rectTransform;
        }

        private static void AddShortcut(Transform parent, string name, string caption, Vector2 center, Sprite sprite, Action open)
        {
            var icon = SelectionUi.Image(parent, name, Color.white);
            icon.sprite = sprite;
            icon.preserveAspect = true;
            icon.raycastTarget = true;
            SelectionUi.Place(icon.rectTransform, center + new Vector2(0, 10), new Vector2(84, 78));
            var button = icon.gameObject.AddComponent<PrototypeAudioButton>();
            button.targetGraphic = icon;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(() => open());
            SelectionUi.Label(parent, name + " Label", caption, 19, center + new Vector2(0, -45), new Vector2(112, 27));
        }
    }
}
