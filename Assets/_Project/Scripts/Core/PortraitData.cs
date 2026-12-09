using System;
using UnityEngine;

namespace BackpackAutoBattle
{
    public abstract class PortraitData : ScriptableObject
    {
        [Serializable]
        public struct PortraitFrame
        {
            public float Start;
            public Sprite Sprite;
        }

        [SerializeField] private PortraitFrame[] _idleFrames = Array.Empty<PortraitFrame>();
        [SerializeField] private PortraitFrame[] _attackFrames = Array.Empty<PortraitFrame>();
        public abstract Sprite Portrait { get; }

        public Sprite PortraitAt(bool attacking, double seconds)
        {
            var frames = attacking ? _attackFrames : _idleFrames;
            for (int i = frames.Length - 1; i >= 0; i--)
                if (seconds + 1e-7 >= frames[i].Start) return frames[i].Sprite ?? Portrait;
            return Portrait;
        }
    }
}
