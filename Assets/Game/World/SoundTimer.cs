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

        public void Step(Vector3 position)
        {
            if (_cooldown > 0)
            {
                return;
            }

            _cooldown = .19f;
            _stepIndex = (_stepIndex + 1) % 4;
            _audio.At("Step" + _stepIndex, position, .29f, 1.12f);
        }
    }
}
