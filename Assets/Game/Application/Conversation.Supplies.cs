using Landing.Survival;

namespace Landing.Application
{
    public partial class Conversation
    {
        public Item Rounds { get; private set; }
        public Item Remedy { get; private set; }

        private void AskForSupplies()
        {
            Say(Mood.Listening, "Могу сама сбегать. Тебе что-нибудь принести?");
            IsPlanning = true;
            Offer(Topic.Scout, "Осмотрись тут. Бери всё, что пригодится.");
            Offer(Topic.ChooseSupply, "Загляни на кухню и в аптечку.");
            Rounds = _session.Arms.Current.Ammo;
            if (_session.Arms.Current.IsMelee)
            {
                Rounds = Item.PistolRounds;
            }

            switch (Rounds)
            {
                case Item.RifleRounds:
                    Offer(Topic.BringAmmo, "Поищи патроны к карабину. Я прикрою.");
                    break;

                case Item.Shells:
                    Offer(Topic.BringAmmo, "Принеси дробь, если увидишь.");
                    break;

                default:
                    Offer(Topic.BringAmmo, "Мне бы патронов к пистолету.");
                    break;
            }
        }

        private void NameSupply()
        {
            Remedy = Item.Bandage;
            Say(Mood.Listening, "Только давай по одному. Так я быстрее вернусь.");
            Offer(Topic.BringWater, "Поищи питьевую воду.");
            Offer(Topic.BringFood, "Принеси банку тушёнки.");
            if (_session.Player.Body.Poison > 0)
            {
                Remedy = Item.Tablets;
                Offer(Topic.BringMedicine, "Меня мутит. Поищи таблетки.");
            }
            else
            {
                Offer(Topic.BringMedicine, "Прихвати бинт на обратном пути.");
            }
        }
    }
}
