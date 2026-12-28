using Landing.Behaviour;
using Landing.Survival;

namespace Landing.Application
{
    public partial class Conversation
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
                return "Меня что-то мутит. Таблетки у тебя есть?";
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
                if (_session.Mila.Pack.Count(Item.Bedroll) > 0 || _session.Player.Pack.Count(Item.Bedroll) > 0)
                {
                    return "Я сейчас стоя засну. Сможешь немного посторожить?";
                }

                return "Я уже на ходу засыпаю. Посидишь рядом, пока я на койке?";
            }

            if (_session.Mila.Pack.Count(_session.PartnerArms.Current.Ammo) == 0)
            {
                if (_session.Ammunition == 0)
                {
                    return "Щёлкает впустую. Одолжишь патронов или идём тихо?";
                }

                return "Вроде цела. Патроны почти кончились, только в магазине осталось.";
            }

            return "Да вроде цела. Ты сам как? Если прихватит, не геройствуй, скажи.";
        }

        private string Remember(Breed? nearby)
        {
            if (nearby == Breed.Announcer)
            {
                return "У неё прямо в груди что-то бьётся. В него стреляй, пока она вдыхает.";
            }

            if (nearby == Breed.Porter)
            {
                return "Он на бегу свернуть не может. Отскочи, пусть в стену въедет.";
            }

            switch (_session.History.Latest)
            {
                case SharedMoment.SavedPlayer:
                    return "Я тебя звала, а ты даже не моргал. Давай ты больше так не будешь.";

                case SharedMoment.SavedMila:
                    return "Тогда, на полу, я слышала твои шаги. Думала, что ты уходишь. А ты вернулся.";

                case SharedMoment.TookCare:
                    return "Сейчас уже смешно. Пока бинтовала, сама чуть в обморок не грохнулась.";

                case SharedMoment.OfferedFood:
                    return "Мы с тобой даже поесть нормально не успели. Прямо как дома.";

                case SharedMoment.OfferedWater:
                    return "Флягу сохрани. На ней кто-то нацарапал номер моей квартиры.";

                case SharedMoment.Errand:
                    return "На обратном пути за мной кто-то шёл. Я останавливалась, и через шаг он тоже.";

                case SharedMoment.OfferedRounds:
                    return "Себе я оставила. Просто дай знать, когда будешь перезаряжаться.";

                case SharedMoment.Watch:
                    return "Когда проснулась, сперва твою тень увидела. Так обрадовалась. Даже дышать легче стало.";

                case SharedMoment.Supper:
                    return "У нас дома трое за стол садились. Пока кружки достаю, всё время забываю, где я.";

                case SharedMoment.FilteredWater:
                    return "Я тряпкой капли ловила. А за стеной всё равно капало. Ровно в такт.";

                case SharedMoment.SharedCup:
                    return "В школе такие же кружки были. Я всё думала, зачем на них номера. " +
                        "А сейчас вон, моя — сорок вторая.";

                case SharedMoment.SharedSleep:
                    return "Мне снилось, что я опять на том балконе. Я даже сигарету не успела достать.";

                case SharedMoment.Return:
                    if (_session.History.Returns > 1)
                    {
                        return "Опять этот этаж. Я метку на стене сделала. Вон, прямо за тобой.";
                    }

                    return "Ты до лифта картавил. Совсем чуть-чуть. А сейчас нет. Я проверила.";

                case SharedMoment.Escape:
                    return "Двери открылись, а я всё ещё держала тебя за рукав. Ты заметил?";

                case SharedMoment.SawFight:
                    return "Мне всё кажется, сейчас кто-нибудь из них заговорит. Обычным голосом.";

                default:
                    return "Там же был наш подъезд. Я за этой дверью каждый день мусор выносила.";
            }
        }

        private string Suggest()
        {
            Bag bag = _session.Player.Pack;

            if (_session.Player.Body.Rest < 25)
            {
                return "Ты глянь, как у тебя руки ходят. На койку давай. Я посторожу.";
            }

            if (_session.Player.CountDrinks() == 0 && bag.Count(Item.RawWater) > 0)
            {
                return "Из трубы сразу не пей. Дай ткань и кусок металла, сделаем фильтр.";
            }

            if (_session.IsHoldingFire && bag.Count(Item.Rattle) > 0)
            {
                return "А брось банку подальше, за пролёт. Если они пойдут на звон, проскочим по-тихому.";
            }

            if (bag.Count(Item.Bandage) + bag.Count(Item.Dressing) < 1)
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
