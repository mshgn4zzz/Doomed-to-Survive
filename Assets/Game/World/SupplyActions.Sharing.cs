using Landing.Application;
using Landing.Audio;
using Landing.Combat;
using Landing.Survival;

namespace Landing.World
{
    public partial class SupplyActions
    {
        private string _reply;

        public bool CanAccept()
        {
            return _sight.Aim <= .1f && _session.Arms.Action == WeaponMotion.Ready &&
                _session.PlayerUse.IsActive == false && _enemies.IsSafe();
        }

        public TransferResult Offer(Item item, string response)
        {
            TransferResult result = _session.OfferMeal(item, _orders.IsTogether(), _enemies.IsSafe());

            if (result == TransferResult.Done)
            {
                _reply = response;
                _arms.CancelInput();
                Play("cloth1", false, .32f);
            }

            return result;
        }

        public TransferResult Request(bool isAmmunition)
        {
            if (_sight.Aim > .1f)
            {
                return TransferResult.Busy;
            }

            TransferResult result = _session.RequestSupplies(isAmmunition, _orders.IsTogether(), _enemies.IsSafe());

            if (result == TransferResult.Done)
            {
                _arms.CancelInput();
                Play("cloth1", true, .32f);
            }

            return result;
        }

        public TransferResult Deliver(Item item, int amount)
        {
            if (CanAccept() == false)
            {
                return TransferResult.Busy;
            }

            TransferResult result = _session.Deliver(item, amount, _orders.IsTogether(), _enemies.IsSafe());
            if (result == TransferResult.Done)
            {
                _arms.CancelInput();
                Play("cloth1", true, .32f);
            }

            return result;
        }

        public bool AdvanceHandover(float dt)
        {
            Handover gift = _session.Gift;
            bool isReady = _orders.CanWorkTogether();
            bool isTogether = _orders.IsTogether() && (gift.Phase < .43f || isReady);

            if (gift.IsInventory && gift.Phase < .224f && _mila.Actor.IsMoving)
            {
                dt *= .316f;
            }
            else if (isReady == false)
            {
                dt *= .382f;
            }

            float before = gift.Reaction;
            UseStep step = _session.AdvanceHandover(dt, isTogether, _enemies.IsSafe());

            if (step == UseStep.Applied)
            {
                if (gift.IsInventory)
                {
                    CloseHands(gift);
                }
                else if (gift.IsFromMila)
                {
                    Receive(gift);
                }
                else
                {
                    Play("cloth2", true, .56f);
                    if (string.IsNullOrEmpty(_reply))
                    {
                        _reply = "Спасибо. А тебе хватит?";
                    }

                    _feedback.Say(_reply, 2.87f, VoiceTone.Warm);
                    _reply = null;
                }
            }

            if (step == UseStep.Interrupted && gift.IsInventory && gift.IsAccepted == false)
            {
                _feedback.Tell("Не успели передать. Вещи остались на месте");
            }

            if (gift.IsActive)
            {
                if (gift.IsInventory && gift.IsAccepted && gift.IsFromMila == false)
                {
                    CommentOnGift(gift, before);
                }

                _mila.Share(gift, _audio.Speech.GetOpening());
            }

            if (gift.IsActive == false && gift.IsForCamp && _session.MilaUse.IsActive)
            {
                AskToWake();
            }

            return gift.IsActive;
        }

        private void Receive(Handover gift)
        {
            string line = "Давай поедим, пока тихо. Я тебе оставила.";
            string sound = "cloth2";

            if (gift.IsAmmunition)
            {
                line = "Держи. Я себе на один магазин оставила.";
                sound = "MagazineIn";
            }
            else if (gift.Item == Item.Water || gift.Item == Item.SweetDrink)
            {
                line = "Ты совсем белый. Вот, попей. У меня ещё есть.";
            }
            else if (gift.Item == Item.Broth)
            {
                line = "Держи свою кружку. Я нам на двоих разлила.";
            }

            if (gift.IsDelivery)
            {
                line = "Вот, как просил. Пошли отсюда уже.";
                if (gift.Item == Item.Bandage || gift.Item == Item.Tablets)
                {
                    line = "Держи. Только не убирай далеко, ладно?";
                }
            }

            _feedback.Say(line, 2.81f, VoiceTone.Warm);
            _feedback.Tell("Мила передала   ·   " + _names.GetName(gift.Item) + "   +" + gift.Amount, 2.47f);
            _audio.At(sound, _mila.Position, .61f);
        }
    }
}
