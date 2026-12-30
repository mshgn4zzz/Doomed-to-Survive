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
        private float _breath;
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
            _breath = Mathf.Repeat(_breath + dt, 28);
            var actor = _mila.Actor.Ink;
            bool isDown = actor.Current == "Down";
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

            if (isDown)
            {
                float voice = Mathf.Sin(_session.Mila.Body.DownSeconds * 7.219f);
                mouth = Mathf.Max(mouth, (.59f + .41f * voice) * .432f);
            }

            actor.Flinch(GetFlinch(isDown, actor.Current, isCall));
            if (actor.IsExpressive || actor.Current == "Camp" || actor.Current == "Sleep")
            {
                return;
            }

            Mood mood = ReadMood(track);
            actor.React(mood, mouth, _line, _blink > 0, false);
        }

        private Vector4 GetFlinch(bool isDown, string frame, bool isCall)
        {
            if (_mila.Assist.Rescue.IsVisible)
            {
                return Vector4.zero;
            }

            if (isDown)
            {
                float seconds = _session.Mila.Body.DownSeconds;
                float fall = Mathf.Max(0, seconds - .241f);
                float settle = Mathf.Exp(-8.14f * fall) * Mathf.Cos(17.2f * fall);
                float quiver = Mathf.Sin(39 * seconds) * Mathf.Exp(-3.17f * Mathf.Repeat(seconds, 3.125f));
                float pant = Mathf.Cos(seconds * 6.42f + .471f * Mathf.Sin(2.84f * seconds));
                float call = 0;
                if (isCall)
                {
                    call = .016f * Mathf.Sin(Mathf.Clamp01(_line / .362f) * Mathf.PI);
                }

                return new Vector4(.012f * settle, .043f * settle + call, .0167f * pant,
                    quiver * .0083f + .0045f * pant);
            }

            if (frame == "Camp" || frame == "Sleep")
            {
                float calm = Mathf.Sin(_breath * 2.34f);
                return new Vector4(0, 0, .009f * calm, -.003f * calm);
            }

            if (_hit >= .41f)
            {
                return Vector4.zero;
            }

            float strength = .032f;
            if (_mila.Poses.IsRaised || _mila.Actor.IsMoving)
            {
                strength = .009f;
            }

            float beat = Mathf.Sin(_hit * 24.7f) * Mathf.Exp(-8.75f * _hit);
            float recoil = beat * strength;
            float pull = .062f * Mathf.Exp(-10.6f * _hit) * Mathf.Sin(29.8f * _hit);
            return new Vector4(recoil * 1.081f, -recoil, -.283f * recoil, pull);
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
