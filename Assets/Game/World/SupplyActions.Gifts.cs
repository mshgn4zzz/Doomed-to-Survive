using Landing.Application;
using Landing.Audio;
using Landing.Combat;
using Landing.Survival;

namespace Landing.World
{
    public partial class SupplyActions
    {
        private readonly ParcelRemarks _remarks = new ParcelRemarks();
        private int _lastRemark = -1;

        public TransferResult PassItem(Item item, bool isFromMila)
        {
            TransferResult result = _session.Exchange(item, isFromMila, _orders.IsTogether(), _enemies.IsSafe());
            return StartExchange(result);
        }

        public TransferResult PassItems(Handful items, bool isFromMila)
        {
            TransferResult result = _session.PassItems(items, isFromMila, _orders.IsTogether(), _enemies.IsSafe());
            return StartExchange(result);
        }

        public TransferResult PassWeapon(WeaponId weapon, bool isFromMila)
        {
            TransferResult result = _session.PassWeapon(weapon, isFromMila, _orders.IsTogether(), _enemies.IsSafe());
            return StartExchange(result);
        }

        private TransferResult StartExchange(TransferResult result)
        {
            if (result == TransferResult.Done)
            {
                _reply = null;
                if (_lastRemark == _feedback.Revision && _feedback.Tone < VoiceTone.Call)
                {
                    _feedback.ClearSpeech();
                    if (_audio.Speech.Tone < VoiceTone.Call)
                    {
                        _audio.Speech.Interrupt();
                    }
                }

                _arms.CancelInput();
                Play("beltHandle1", _session.Gift.IsFromMila, .41f);
            }

            return result;
        }

        private void SayRemark(string line, float seconds, VoiceTone tone)
        {
            int before = _feedback.Revision;
            _feedback.Say(line, seconds, tone);
            if (_feedback.Revision != before)
            {
                _lastRemark = _feedback.Revision;
            }
        }

        private void CloseHands(Handover gift)
        {
            string note = "Мила забрала";
            if (gift.IsFromMila)
            {
                note = "Мила передала";
            }

            string name;
            string sound = "cloth2";
            if (gift.IsWeapon)
            {
                name = _names.GetName(gift.Weapon.Id);
                sound = "beltHandle1";
            }
            else if (gift.IsBundle && gift.Kinds > 1)
            {
                name = "вещи из стопки";
            }
            else
            {
                name = _names.GetName(gift.Item) + "   ×" + gift.Amount;
                if (gift.IsAmmunition)
                {
                    sound = "MagazineIn";
                }
            }

            Play(sound, true, .5f);
            _feedback.Tell(note + "   ·   " + name, 1.93f);
            if (gift.IsFromMila)
            {
                SayRemark(_remarks.GetReturn(gift), 1.49f, VoiceTone.Plain);
            }
        }

        private void CommentOnGift(Handover gift, float before)
        {
            float now = gift.Reaction;
            if (before < .086f && now >= .086f)
            {
                string line = _remarks.GetFirstLook(gift, _session.Mila.Body);
                SayRemark(line, 1.977f, _remarks.GetTone(gift));
            }

            if (gift.IsWeapon)
            {
                CommentOnWeapon(gift.Weapon, before, now);
                return;
            }

            if (gift.IsBundle)
            {
                if (before < .462f && now >= .462f)
                {
                    Play("cloth1", true, .426f);
                }

                return;
            }

            if (gift.Item == Item.Lamp && before < .703f && now >= .703f)
            {
                Play("Switch", true, .263f);
            }

            if (gift.Item == Item.Medkit && before < .593f && now >= .593f)
            {
                _audio.At("Latch", _mila.Position, .319f, .84f);
            }

            if (gift.Item == Item.Rattle || gift.Item == Item.Shells)
            {
                float clink = .432f;
                if (gift.Item == Item.Rattle)
                {
                    clink = .38f;
                }

                if (before < clink && now >= clink)
                {
                    _audio.At("impactMetal_light_001", _mila.Position, .32f, 1.216f);
                }
            }

            float beat = _remarks.GetBeat(gift.Item);
            if (before < beat && now >= beat)
            {
                string cue = _remarks.GetSound(gift.Item);
                if (cue == "MilaBreath")
                {
                    _audio.At(cue, _mila.Position, .293f, 1, Bus.Voice);
                    return;
                }

                Play(cue, true, .372f);
            }
        }

        private void CommentOnWeapon(Weapon weapon, float before, float now)
        {
            if (weapon.IsMelee)
            {
                if (before < .423f && now >= .423f)
                {
                    Play(_remarks.GetSound(weapon.Id), true, .312f);
                }

                if (weapon.Id == WeaponId.Pipe && before < .614f && now >= .614f)
                {
                    _audio.At(_remarks.GetSound(weapon.Id), _mila.Position, .351f, 1.151f);
                }

                return;
            }

            if (before < .419f && now >= .419f)
            {
                Play(_remarks.GetSound(weapon.Id), true, .453f);
            }

            if (before < .693f && now >= .693f)
            {
                SayRemark("Пиу!", 1.08f, VoiceTone.Playful);
            }
        }
    }
}
