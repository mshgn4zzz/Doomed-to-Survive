using Landing.Application;
using Landing.Audio;
using UnityEngine;

namespace Landing.World
{
    public class MilaVoice
    {
        private readonly Expedition _session;
        private readonly FieldFeedback _feedback;
        private readonly MilaPawn _mila;
        private readonly PlayerSight _sight;
        private readonly MilaSpeech _track;
        private readonly MilaResponse _response;
        private int _revision;
        private int _hits;
        private float _distress;

        public MilaVoice(Expedition session, FieldFeedback feedback, MilaPawn mila, PlayerSight sight, Soundstage stage)
        {
            _session = session;
            _feedback = feedback;
            _mila = mila;
            _sight = sight;
            _track = stage.Speech;
            _response = new MilaResponse(session, mila);
        }

        public void Advance(float dt)
        {
            if (_session.Mila.Body.Hits > _hits)
            {
                _track.Say("Ай!", VoiceTone.Pain);
                _response.Hurt();

                if (_session.Mila.Body.IsDown)
                {
                    _distress = .61f;
                }
            }

            _hits = _session.Mila.Body.Hits;

            if (_feedback.Revision != _revision)
            {
                _revision = _feedback.Revision;

                if (_feedback.Speech > 0)
                {
                    _track.Say(_feedback.Line, _feedback.Tone);
                    _response.StartLine();
                }
            }

            if (_distress > 0)
            {
                _distress -= dt;

                if (_distress <= 0 && _session.Mila.Body.IsDown)
                {
                    _track.Say("Эй!", VoiceTone.Call);
                    _response.StartLine();
                }
            }

            Vector3 mouth = _mila.GetChest() + Vector3.up * .19f;
            _track.Advance(dt, mouth, Vector3.Distance(_sight.Eye.position, mouth));
            _response.Advance(_track, dt);
        }
    }
}
