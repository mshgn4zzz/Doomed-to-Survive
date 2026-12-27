using Landing.Application;
using Landing.Audio;
using Landing.Behaviour;
using Landing.Survival;
using UnityEngine;

namespace Landing.World
{
    public class PartnerDialogue
    {
        private readonly Expedition _session;
        private readonly Conversation _lines;
        private readonly MilaPawn _mila;
        private readonly MilaOrders _orders;
        private readonly PlayerSight _sight;
        private readonly FieldFeedback _feedback;
        private readonly Encounter _enemies;
        private readonly SupplyActions _supplies;
        private readonly FieldNames _names;
        private readonly Soundstage _audio;
        private int _playerHits;
        private int _milaHits;
        private float _elapsed;
        private float _utterance;

        public PartnerDialogue(Expedition session, Conversation lines, MilaPawn mila, MilaOrders orders,
            PlayerSight sight, FieldFeedback feedback, Encounter enemies, SupplyActions supplies, FieldNames names,
            Soundstage audio)
        {
            _session = session;
            _lines = lines;
            _mila = mila;
            _orders = orders;
            _sight = sight;
            _feedback = feedback;
            _enemies = enemies;
            _supplies = supplies;
            _names = names;
            _audio = audio;
        }

        public bool TryBegin()
        {
            if (_enemies.IsSafe() == false)
            {
                if (_feedback.Speech < .4f)
                {
                    _feedback.Say("Не сейчас! Тут рядом кто-то есть.", 2.4f, VoiceTone.Alarm);
                }

                return false;
            }

            if (IsAvailable() == false)
            {
                return false;
            }

            _lines.Begin();
            _elapsed = 0;
            _playerHits = _session.Player.Body.Hits;
            _milaHits = _session.Mila.Body.Hits;
            _mila.Actor.Stop();
            _feedback.ClearSpeech();
            _audio.Speech.Interrupt();
            Speak();
            return true;
        }

        public bool CanContinue()
        {
            return _lines.IsActive && _playerHits == _session.Player.Body.Hits &&
                _milaHits == _session.Mila.Body.Hits && IsAvailable() && _enemies.IsSafe();
        }

        public void Advance(float dt, bool isAnswering)
        {
            _elapsed += dt;
            _utterance += dt;
            _mila.Converse(_lines.Expression, _elapsed, _utterance, _audio.Speech.GetOpening(), isAnswering);
            _sight.WatchSpeaker(_mila.Position, _elapsed);
        }

        public void Leave()
        {
            _lines.End();

            if (_enemies.IsSafe() && _orders.IsTogether() && _session.Player.Body.Hits == _playerHits &&
                _session.Mila.Body.Hits == _milaHits)
            {
                _sight.ResumeLook();
            }

            if (_audio.Speech.Tone < VoiceTone.Call)
            {
                _audio.Speech.Interrupt();
            }
        }

        public void Answer(int index)
        {
            Topic topic = _lines.Choose(index);

            if (_lines.IsActive)
            {
                Speak();
                return;
            }

            _audio.Speech.Interrupt();

            switch (topic)
            {
                case Topic.Stay:
                    _orders.Direct(Order.Hold);
                    break;

                case Topic.Approach:
                    _orders.Direct(Order.Follow);
                    break;

                case Topic.Search:
                    _orders.Direct(Order.Explore);
                    break;

                case Topic.Fire:
                    _orders.ToggleFire();
                    break;

                case Topic.TendMila:
                    Respond(_supplies.Aid(false, true), "Только потихоньку, ладно?");
                    break;

                case Topic.TendPlayer:
                    Respond(_supplies.Aid(true, true), "Давай руку. Вот так, не дёргайся.");
                    break;

                case Topic.OfferWater:
                    Offer(_lines.Provision, "Ух. Спасибо, а то уже язык к нёбу прилип.");
                    break;

                case Topic.OfferMeal:
                    if (_lines.Provision == Item.Broth)
                    {
                        Offer(Item.Broth, "Как дома пахнет… Ты себе тоже налил?");
                        break;
                    }

                    Offer(_lines.Provision, "Ты в следующий раз сам поешь, ладно?");
                    break;

                case Topic.ShareAmmo:
                    if (_session.TryShareAmmo())
                    {
                        _feedback.Say("Лови. Себе на один магазин оставила.", 2.8f, VoiceTone.Warm);
                        _audio.Play("Action", .35f, 1.08f, Bus.Guns);
                    }

                    break;
            }
        }

        private bool IsAvailable()
        {
            return _session.Player.Body.IsDown == false && _session.Mila.Body.IsDown == false &&
                _session.Player.Body.Stun <= 0 && _session.Mila.Body.Stun <= 0 &&
                _session.PlayerUse.IsActive == false && _session.MilaUse.IsActive == false &&
                _mila.IsJumping == false && _orders.IsTogether();
        }

        private void Speak()
        {
            _utterance = 0;
            VoiceTone tone = VoiceTone.Plain;

            switch (_lines.Expression)
            {
                case Mood.Grateful:
                case Mood.Relieved:
                case Mood.Amused:
                    tone = VoiceTone.Warm;
                    break;

                case Mood.Exhausted:
                case Mood.Worried:
                    tone = VoiceTone.Quiet;
                    break;
            }

            _audio.Speech.Say(_lines.Line, tone);
        }

        private void Offer(Item item, string response)
        {
            TransferResult result = _session.Exchange(item, false, _orders.IsTogether());

            if (result == TransferResult.Done)
            {
                result = _supplies.Start(item, true, UseIntent.Share);

                if (result != TransferResult.Done)
                {
                    _session.Exchange(item, true, true);
                }
            }

            Respond(result, response);
        }

        private void Respond(TransferResult result, string line)
        {
            if (result == TransferResult.Done)
            {
                _feedback.Say(line, 2.87f, VoiceTone.Warm);
                return;
            }

            _feedback.Tell(_names.Explain(result));
        }
    }
}
