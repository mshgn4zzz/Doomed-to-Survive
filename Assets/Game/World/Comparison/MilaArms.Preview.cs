using Landing.Application;
using UnityEngine;

namespace Landing.World
{
    public partial class MilaArms
    {
        public void RehearseSpeech(Vector3 target, float seconds)
        {
            const float Beat = 2.5f;
            Mood mood = (Mood)Mathf.FloorToInt(seconds / Beat);
            float voice = Mathf.Repeat(seconds, Beat);
            bool isListening = mood == Mood.Listening;
            bool isPlanning = mood == Mood.Relieved;
            Converse(target, mood, seconds, voice, isListening, isPlanning);
            float open = Mathf.Repeat(voice * 6.42f, 1);
            float gap = Mathf.Sin(open * Mathf.PI) * Mathf.Abs(Mathf.Cos(voice * 6));
            if (isListening || voice < .236f || voice >= 1.687f)
            {
                gap = 0;
            }

            _ink.React(mood, gap, voice, voice > 1.72f && voice < 1.86f, isListening);
        }

        public void Preview(StudyPlayback playback, Vector3 target)
        {
            const float Start = .612f;
            float time = playback.Seconds;
            bool isCarbine = playback.Motion == StudyMotion.Carbine;
            float duration = 1.62f;
            float after = time - Start;

            if (isCarbine)
            {
                duration = 2.13f;
                if (after > .238f)
                {
                    after -= .238f;
                }
                else if (after > .119f)
                {
                    after -= .119f;
                }
            }

            IsRelief = playback.Relief;
            _isEquipped = playback.Motion == StudyMotion.Switch;
            if (_isEquipped)
            {
                _fired = 1;
                _isEmpty = false;
                _breath = time * Mathf.PI;
                float action = Mathf.Clamp01((time - .605f) / .594f);
                if (time > 2.49f)
                {
                    action = 1 - Mathf.Clamp01((time - 2.49f) / .594f);
                }

                Transition(target, false, action);
                return;
            }

            if (playback.Motion == StudyMotion.Escort)
            {
                _fired = 1;
                _isEmpty = false;
                _breath = time * Mathf.PI;
                Aim(target, false, true, .39f, playback.Phase);
                return;
            }

            _breath = time * Mathf.PI;
            _isEmpty = time > Start;
            _fired = after;

            if (after < 0 || _fired > 1)
            {
                _fired = 1;
            }

            float phase = (time - 1.488f) / duration;
            if (phase < 0 || phase >= 1)
            {
                if (phase >= 1)
                {
                    _isEmpty = false;
                }

                Aim(target, false, isCarbine, time / .389f);
                return;
            }

            Reload(target, false, isCarbine, phase);
        }
    }
}
