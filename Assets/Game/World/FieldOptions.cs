using System;
using UnityEngine;

namespace Landing.World
{
    [Serializable]
    public class FieldOptions
    {
        private const float BriefingDuration = 8;
        [SerializeField] [Min(0)] private float _obscuredEnemyRange = 8;
        private float _briefing = BriefingDuration;

        public float Sensitivity { get; private set; } = .095f;
        public float Shake { get; private set; } = .86f;
        public float Fov { get; private set; } = 72;
        public float Volume { get; private set; } = .85f;
        public float Piano { get; private set; } = .48f;
        public bool IsShowingHints { get; private set; } = true;
        public bool IsBriefing { get; private set; } = true;
        public bool IsHintChoiceExplicit { get; private set; }

        public bool CanMarkThreat(bool isSeen, float rangeSquared)
        {
            return isSeen || _obscuredEnemyRange > 0 && rangeSquared < _obscuredEnemyRange * _obscuredEnemyRange;
        }

        public void ChangeSensitivity(float step)
        {
            Sensitivity = Mathf.Clamp(Sensitivity + step * .015f, .02f, .32f);
        }

        public void ChangeFov(float step)
        {
            Fov = Mathf.Clamp(Fov + step * 3, 54, 96);
        }

        public void ChangeShake(float step)
        {
            Shake = Mathf.Clamp01(Shake + step * .1f);
        }

        public void ChangeVolume(float step)
        {
            Volume = Mathf.Clamp01(Volume + .1f * step);
        }

        public void ChangePiano(float step)
        {
            Piano = Mathf.Clamp01(Piano + .1f * step);
        }

        public void AdvanceBriefing(float dt, bool isBusy)
        {
            if (IsBriefing == false)
            {
                return;
            }

            _briefing -= dt;

            if (isBusy || _briefing <= 0)
            {
                IsBriefing = false;
                IsShowingHints = false;
            }
        }

        public void ToggleHints()
        {
            IsBriefing = false;
            IsHintChoiceExplicit = true;
            IsShowingHints = IsShowingHints == false;
        }
    }
}
