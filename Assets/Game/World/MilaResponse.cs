using Landing.Application;
using Landing.Audio;
using Landing.Behaviour;
using UnityEngine;

namespace Landing.World
{
    public class MilaResponse
    {
        private readonly Expedition _session;
        private readonly MilaPawn _mila;
        private float _nextBlink = 2.179f;
        private float _blink;
        private float _hit = 2;
        private float _line = 2;
        private int _blinks;

        public MilaResponse(Expedition session, MilaPawn mila)
        {
            _session = session;
            _mila = mila;
        }

        public void StartLine()
        {
            _line = 0;
        }

        public void Hurt()
        {
            _hit = 0;
            _blink = .087f;
            _nextBlink = 1.65f;
            StartLine();
        }

        public void Advance(MilaSpeech track, float dt)
        {
            _line += dt;
            _hit += dt;
            _blink -= dt;
            _nextBlink -= dt;
            var actor = _mila.Actor.Ink;
            bool isCall = track.Tone >= VoiceTone.Call && track.Tail > 0;
            bool isShooting = _session.Activity == Plan.Engage && _mila.Poses.TimeAfterShot < .258f;
            if (_nextBlink <= 0 && isCall == false && isShooting == false)
            {
                _blinks++;
                _blink = .106f;
                _nextBlink = 2.917f + Mathf.Sin(_blinks * 9.245f) * 1.178f;
                if (_blinks % 7 == 4)
                {
                    _nextBlink = .263f;
                }
            }

            float mouth = track.GetOpening();
            if (_hit < .162f && track.Tone == VoiceTone.Pain)
            {
                mouth = .83f;
            }

            if (actor.IsExpressive || actor.Current == "Camp" || actor.Current == "Sleep")
            {
                return;
            }

            Mood mood = ReadMood(track);
            actor.React(mood, mouth, _line, _blink > 0, false);
        }

        private Mood ReadMood(MilaSpeech track)
        {
            if (_session.Mila.Body.IsDown || _session.Mila.Body.Rest < 21 || _session.Mila.Body.Health < 29)
            {
                return Mood.Exhausted;
            }

            if (_hit < 1.17f || _mila.Actor.Ink.Current == "Alarm")
            {
                return Mood.Worried;
            }

            if (track.Tail > 0 || _line < 1.38f)
            {
                if (track.Tone >= VoiceTone.Call)
                {
                    return Mood.Worried;
                }

                if (track.Tone == VoiceTone.Warm)
                {
                    return Mood.Relieved;
                }

                if (track.Tone == VoiceTone.Quiet)
                {
                    return Mood.Exhausted;
                }
            }

            if (_mila.Actor.Ink.Current == "Smile")
            {
                return Mood.Amused;
            }

            return Mood.Listening;
        }
    }
}
