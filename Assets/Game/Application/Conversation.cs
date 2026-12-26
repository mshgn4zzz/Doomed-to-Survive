using Landing.Behaviour;
using Landing.Survival;

namespace Landing.Application
{
    public class Conversation
    {
        private readonly Expedition _session;

        public Conversation(Expedition session)
        {
            _session = session;
        }

        public string Answer(int question, Breed? nearby, bool isTogether)
        {
            if (_session.Mila.Body.IsDown)
            {
                return "…";
            }

            if (isTogether == false)
            {
                return "Эй! Я тебя почти не слышу. Давай поближе.";
            }

            switch (question)
            {
                case 0:
                    return DescribeNeeds(_session.Mila.Body);

                case 1:
                    return Remember(nearby);

                default:
                    return Suggest();
            }
        }

        private string DescribeNeeds(Vitals state)
        {
            if (state.Poison > 0)
            {
                return "После этой паутины руки трясутся. Таблетки у тебя есть?";
            }

            if (state.Health < 63 || state.Bleeding > 0)
            {
                return "Можно, я на тебя обопрусь? У меня опять повязка промокла.";
            }

            if (state.Water <= 35)
            {
                return "Во рту как наждачкой прошлись. Хоть глоток бы.";
            }

            if (state.Food <= 35)
            {
                return "Жрать хочется ужасно. Ты банку сгущёнки не видел?";
            }

            if (state.Rest <= 33)
            {
                return "Я уже на ходу засыпаю. Посидишь рядом, пока я на койке?";
            }

            if (_session.Mila.Pack.Count(Item.PistolRounds) == 0)
            {
                return "Я в порядке. Только всё, что у меня в стволе, — это последние.";
            }

            return "Да вроде цела. Ты сам как? Если прихватит, не геройствуй, скажи.";
        }

        private string Remember(Breed? nearby)
        {
            if (nearby == Breed.Weaver)
            {
                return "Слышишь щелчок? Он уже прицелился. Шаг в сторону и за стенку!";
            }

            if (nearby == Breed.Butcher)
            {
                return "У неё рука застревает после удара. Дай ей промазать, я прикрою.";
            }

            if (_session.Rescues > 0)
            {
                return "Как мы тогда друг друга вытащили… Ты ведь тоже думал, что всё?";
            }

            if (_session.Kills > 0)
            {
                return "Мне всё кажется, сейчас кто-нибудь из них заговорит. Обычным голосом.";
            }

            return "Там же был наш подъезд. Я за этой дверью каждый день мусор выносила.";
        }

        private string Suggest()
        {
            Bag bag = _session.Player.Pack;

            if (_session.Player.Body.Rest < 25)
            {
                return "Ты глянь, как у тебя руки ходят. На койку давай. Я посторожу.";
            }

            if (bag.Count(Item.Water) == 0 && bag.Count(Item.RawWater) > 0)
            {
                return "Из трубы сразу не пей. Дай ткань и кусок металла, сделаем фильтр.";
            }

            if (bag.Count(Item.Bandage) < 1)
            {
                return "Бинтов бы с запасом. На один хватит двух лоскутов.";
            }

            if (_session.IsHoldingFire)
            {
                return "Пока ты попросил не стрелять, я приберегу патроны. Скажешь, если что.";
            }

            return "Давай я осмотрюсь, а ты у лифта проверь. И далеко не уходи, ладно?";
        }
    }
}
