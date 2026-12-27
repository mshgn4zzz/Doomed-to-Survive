using System;
using Landing.Behaviour;
using Landing.Survival;

namespace Landing.Application
{
    public partial class Conversation
    {
        private readonly Reply[] _answers = new Reply[3];
        private SharedMoment _memory;
        private int _meetings;
        private bool _isOffended;

        public bool IsActive { get; private set; }
        public int Count { get; private set; }
        public string Line { get; private set; }
        public Mood Expression { get; private set; }

        public void Begin()
        {
            if (IsActive || _session.Mila.Body.IsDown || _session.Player.Body.IsDown)
            {
                return;
            }

            IsActive = true;
            _meetings++;
            _memory = _session.History.Latest;

            if (_isOffended)
            {
                Say(Mood.Offended, "Опять скажешь, что я себя накручиваю?");
                Offer(Topic.Apologize, "Прости. Я тогда сам перепугался.");
                Offer(Topic.Needs, "Лучше скажи, как ты себя чувствуешь.");
                Offer(Topic.Leave, "Позже поговорим.");
                return;
            }

            Greet();
            ShowTopics();
        }

        public Reply GetReply(int index)
        {
            if (index < 0 || index >= Count)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            return _answers[index];
        }

        public void End()
        {
            IsActive = false;
            Count = 0;
            Line = "";
            Expression = Mood.Listening;
        }

        public Topic Choose(int index)
        {
            Topic topic = GetReply(index).Topic;

            switch (topic)
            {
                case Topic.Needs:
                    CheckIn();
                    break;

                case Topic.Memory:
                    Recall();
                    break;

                case Topic.Plan:
                    PlanRoute();
                    break;

                case Topic.Reassure:
                    AcceptHelp();
                    break;

                case Topic.Dismiss:
                    _isOffended = true;
                    Say(Mood.Offended, "Ага. У тебя, значит, нервы, а я просто ною? Очень по-человечески.");
                    Offer(Topic.Apologize, "Прости. Я сорвался.");
                    Offer(Topic.Leave, "Давай пока просто пойдём.");
                    break;

                case Topic.Apologize:
                    _isOffended = false;
                    Say(Mood.Relieved, "Я тоже боюсь. Так и скажи в следующий раз. Ладно?");
                    Offer(Topic.Resume, "Ладно. Договорились.");
                    Offer(Topic.Approach, "Пошли вместе. Держись рядом.");
                    break;

                case Topic.Resume:
                    Say(Mood.Listening, "Слушаю.");
                    ShowTopics();
                    break;

                default:
                    End();
                    break;
            }

            return topic;
        }

        public void Forget()
        {
            End();
            _isOffended = false;
            _meetings = 0;
        }

        private void Say(Mood mood, string line)
        {
            Count = 0;
            Expression = mood;
            Line = line;
        }

        private void Offer(Topic topic, string text)
        {
            _answers[Count++] = new Reply(topic, text);
        }

        private void Greet()
        {
            Vitals body = _session.Mila.Body;

            if (body.Health < 63 || body.Bleeding > 0 || body.Poison > 0)
            {
                Say(Mood.Exhausted, "Погоди. Дай за стену подержаться.");
                return;
            }

            if (_memory == SharedMoment.SavedMila)
            {
                Say(Mood.Grateful, "Рука дрожит. Смотри. А я думала, уже прошло.");
                return;
            }

            if (_memory == SharedMoment.SavedPlayer)
            {
                Say(Mood.Worried, "Только не говори, что опять темнеет в глазах.");
                return;
            }

            if (_memory == SharedMoment.Return)
            {
                Say(Mood.Worried, "Повернись ко мне. Ты… точно в порядке?");
                return;
            }

            if (_memory == SharedMoment.SawFight)
            {
                Say(Mood.Exhausted, "Вот теперь тихо. Даже уши заложило.");
                return;
            }

            if (_meetings == 1)
            {
                Say(Mood.Worried, "Ты тоже слышал, как там ключ в замке повернулся?");
                return;
            }

            if (_meetings % 2 == 0)
            {
                Say(Mood.Amused, "А я как раз хотела тебя окликнуть.");
                return;
            }

            Say(Mood.Listening, "Я здесь. Что такое?");
        }

        private void ShowTopics()
        {
            Offer(Topic.Needs, "Как ты? Ничего не болит?");
            string question = "Ты помнишь, как мы сюда попали?";

            switch (_memory)
            {
                case SharedMoment.SavedMila:
                    question = "Ты меня слышала, пока лежала там?";
                    break;

                case SharedMoment.SavedPlayer:
                    question = "Долго я был без сознания?";
                    break;

                case SharedMoment.Return:
                    question = "Что ты заметила? Скажи честно.";
                    break;

                case SharedMoment.SharedSleep:
                    question = "Ты во сне что-то говорила.";
                    break;

                case SharedMoment.SawFight:
                    question = "Ты видела, что с ними стало?";
                    break;

                case SharedMoment.Escape:
                    question = "Как мы вообще успели в лифт?";
                    break;

                case SharedMoment.Arrival:
                    break;

                default:
                    question = "Спасибо, что выручила.";
                    break;
            }

            Offer(Topic.Memory, question);
            Offer(Topic.Plan, "Давай решим, как идти дальше.");
        }

        private void CheckIn()
        {
            Vitals mila = _session.Mila.Body;
            Vitals player = _session.Player.Body;
            Bag pack = _session.Player.Pack;
            Mood mood = Mood.Amused;

            if (mila.Health < 63 || mila.Bleeding > 0 || mila.Poison > 0 || mila.Rest < 33)
            {
                mood = Mood.Exhausted;
            }
            else if (mila.Food <= 35 || mila.Water <= 35)
            {
                mood = Mood.Worried;
            }

            Say(mood, DescribeNeeds(mila));
            bool isMealAvailable = mila.Food <= 70 && pack.Count(Item.Stew) > 0;

            if ((mila.Health < 95 || mila.Bleeding > 0 || mila.Poison > 0) && CanTreat(mila, pack))
            {
                Offer(Topic.TendMila, "Покажи. Дай я помогу.");
            }
            else if (mila.Water <= 66 && pack.Count(Item.Water) > 0 &&
                (isMealAvailable == false || mila.Water <= mila.Food))
            {
                Offer(Topic.OfferWater, "Вот, попей. У меня есть вода.");
            }
            else if (isMealAvailable)
            {
                Offer(Topic.OfferMeal, "Держи тушёнку. Я потом поем.");
            }

            if (CanTreat(player, _session.Mila.Pack))
            {
                Offer(Topic.TendPlayer, "Мне бы твою помощь. Перевяжешь?");
            }
            else if (_session.CanShareAmmo())
            {
                Offer(Topic.ShareAmmo, "У тебя патроны лишние есть?");
            }

            Offer(Topic.Resume, "Я ещё кое-что хотел спросить.");

            if (Count < _answers.Length)
            {
                Offer(Topic.Leave, "Ладно. Береги себя.");
            }
        }

        private bool CanTreat(Vitals person, Bag pack)
        {
            return person.CanUse(Item.Bandage) && pack.Count(Item.Bandage) > 0 ||
                person.CanUse(Item.Medkit) && pack.Count(Item.Medkit) > 0 ||
                person.Poison > 0 && person.Bleeding <= 0 && pack.Count(Item.Tablets) > 0;
        }

        private void Recall()
        {
            Mood mood = Mood.Worried;

            if (_memory == SharedMoment.SharedSleep || _memory == SharedMoment.OfferedFood ||
                _memory == SharedMoment.Escape)
            {
                mood = Mood.Amused;
            }
            else if (_memory == SharedMoment.SavedMila || _memory == SharedMoment.TookCare)
            {
                mood = Mood.Grateful;
            }

            Say(mood, Remember(null));
            string support = "Мне тоже страшно. Побудем здесь немного?";

            if (_memory == SharedMoment.SavedMila)
            {
                support = "Я за бинтом бегал. Куда я без тебя?";
            }
            else if (_memory == SharedMoment.SavedPlayer)
            {
                support = "Твой голос я слышал. Спасибо.";
            }
            else if (_memory == SharedMoment.Return)
            {
                support = "У меня тоже ощущение, что я что-то забыл.";
            }
            else if (mood == Mood.Amused)
            {
                support = "На секунду я даже поверил, что мы дома.";
            }

            Offer(Topic.Reassure, support);
            Offer(Topic.Dismiss, "Опять ты себя накручиваешь. Хватит.");
            Offer(Topic.Resume, "Давай о другом.");
        }

        private void AcceptHelp()
        {
            switch (_memory)
            {
                case SharedMoment.SavedMila:
                    Say(Mood.Relieved, "Скажи в следующий раз, что вернёшься. Я тебя слышу, даже когда молчу.");
                    break;

                case SharedMoment.SavedPlayer:
                    Say(Mood.Grateful, "Я тебя звала и звала. Боялась, что забуду, как у тебя голос звучит.");
                    break;

                case SharedMoment.Return:
                    Say(Mood.Worried, "Вот опять. Ты на балконе по-другому говорил. И голос… чуть ниже был.");
                    break;

                case SharedMoment.SawFight:
                    Say(Mood.Exhausted, "Давай. Только подальше от этой двери. Там всё ещё кто-то дышит.");
                    break;

                default:
                    Say(Mood.Relieved, "Давай до трёх посидим. Я считаю. Раз… один с половиной…");
                    break;
            }

            Offer(Topic.Approach, "Идём рядом. Не пропадай из виду.");
            Offer(Topic.Resume, "Погоди, я ещё кое-что хотел спросить.");
            Offer(Topic.Leave, "Я пока проверю выход.");
        }

        private void PlanRoute()
        {
            Say(Mood.Listening, Suggest());

            if (_session.Order == Order.Follow)
            {
                Offer(Topic.Stay, "Останься тут. Я вернусь за тобой.");
            }
            else
            {
                Offer(Topic.Approach, "Не разделяемся. Пойдём за мной.");
            }

            Offer(Topic.Search, "Тогда осмотрись. Загляни в ящики.");

            if (_session.IsHoldingFire)
            {
                Offer(Topic.Fire, "Если полезут, стреляй.");
            }
            else
            {
                Offer(Topic.Fire, "Идём тихо. Пока не стреляй.");
            }
        }
    }
}
