using Landing.Audio;
using UnityEngine;

namespace Landing.World
{
    public class SoundTimer
    {
        private readonly Soundstage _audio;
        private int _stepIndex;
        private float _wait;
        private float _cooldown;

        public SoundTimer(Soundstage audio)
        {
            _audio = audio;
        }

        public void Advance(float dt)
        {
            _wait -= dt;
            _cooldown -= dt;
        }

        public void Voice(string sound, Vector3 at, float volume, float pitch)
        {
            if (_wait > 0)
            {
                return;
            }

            _wait = .62f;
            _audio.At(sound, at, volume, pitch, Bus.Voice);
        }

        public void Step(Vector3 position, bool isLow, bool isRunning)
        {
            if (_cooldown > 0)
            {
                return;
            }

            _cooldown = .148f;
            _stepIndex = (_stepIndex + 1) % 4;
            float volume = .24f;
            float pitch = 1.12f;

            if (isLow)
            {
                volume = .087f;
                pitch = 1.19f;
            }
            else if (isRunning)
            {
                volume = .408f;
                pitch = 1.06f;
            }

            _audio.At("Step" + _stepIndex, position, volume, pitch);
        }
    }
}
