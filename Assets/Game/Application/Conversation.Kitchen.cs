using Landing.Survival;

namespace Landing.Application
{
    public partial class Conversation
    {
        private readonly SharedRecipe[] _recipes = new SharedRecipe[3];
        private int _recipeCount;
        private int _cursor;

        public SharedRecipe Meal { get; private set; }

        private void OfferMeal(bool isNext)
        {
            if (isNext && _recipeCount > 1)
            {
                _cursor = (_cursor + 1) % _recipeCount;
            }
            else
            {
                ChooseRecipes();
            }

            if (_recipeCount == 0)
            {
                Say(Mood.Listening, FindShortage());
                Offer(Topic.Search, "Тогда давай поищем здесь.");
                Offer(Topic.Resume, "Разберёмся попозже.");
                return;
            }

            Meal = _recipes[_cursor];
            Item item = Meal.Result;
            if (item == Item.Water)
            {
                PrepareWater();
            }
            else if (item == Item.Broth)
            {
                PrepareBroth();
            }
            else
            {
                PrepareMilk();
            }

            if (_recipeCount > 1)
            {
                Offer(Topic.SuggestAnother, "Что ещё из этого можно сделать?");
            }

            Offer(Topic.Resume, "Давай пока побережём припасы.");
        }

        private void ChooseRecipes()
        {
            _cursor = 0;
            _recipeCount = 0;
            bool isDry = _session.Player.CountDrinks() == 0 || _session.Mila.CountDrinks() == 0;
            if (isDry)
            {
                AddRecipe(Item.Water);
            }

            AddRecipe(Item.Broth);
            AddRecipe(Item.SweetDrink);

            if (isDry == false)
            {
                AddRecipe(Item.Water);
            }
        }

        private void AddRecipe(Item result)
        {
            SharedRecipe plan = _session.PlanMeal(result);
            if (plan != null)
            {
                _recipes[_recipeCount++] = plan;
            }
        }

        private void PrepareWater()
        {
            bool isMyFilter = Meal.GetCost(Item.Filter, true) > 0;
            if (Meal.GetCost(Item.RawWater, true) == 1)
            {
                Say(Mood.Listening, "По бутылке из трубы у каждого. Слушай, а давай обе сразу прогоним?");
                if (isMyFilter)
                {
                    Offer(Topic.Prepare, "Дай фильтр и держи кружки.");
                }
                else
                {
                    Offer(Topic.Prepare, "Держи кружки, я налью.");
                }

                return;
            }

            if (isMyFilter)
            {
                Say(Mood.Listening, "У меня один фильтр остался. Как раз на твои две бутылки хватит.");
                Offer(Topic.Prepare, "Давай сюда. Держи кружки.");
                return;
            }

            Say(Mood.Listening, "Я у крана две бутылки набрала. У тебя же фильтр был?");
            Offer(Topic.Prepare, "Вот он. Подставляй кружки.");
        }

        private void PrepareBroth()
        {
            if (Meal.GetCost(Item.Stew, true) > 0)
            {
                Say(Mood.Amused, "Тушёнка у меня. Воды плеснёшь? Налью каждому по кружке.");
                Offer(Topic.Prepare, "С меня вода. Держи кружки.");
                return;
            }

            Say(Mood.Amused, "Доставай свою тушёнку. У меня вода есть, разведём на двоих.");
            Offer(Topic.Prepare, "Держи кружки. Дай воду, я налью.");
        }

        private void PrepareMilk()
        {
            if (Meal.GetCost(Item.Milk, true) > 0)
            {
                Say(Mood.Amused, "У меня сгущёнка есть. Только не смейся. С водой очень даже ничего.");
                Offer(Topic.Prepare, "Чего смеяться? Держи кружки, я размешаю.");
                return;
            }

            Say(Mood.Grateful, "Сгущёнка! У меня даже вода осталась. Давай как в детстве?");
            Offer(Topic.Prepare, "Я размешаю, только держи покрепче.");
        }

        private string FindShortage()
        {
            Bag player = _session.Player.Pack;
            Bag mila = _session.Mila.Pack;
            bool isFilter = player.Count(Item.Filter) > 0 || mila.Count(Item.Filter) > 0;
            if (player.Count(Item.RawWater) > 0 || mila.Count(Item.RawWater) > 0)
            {
                if (isFilter == false)
                {
                    return "Воду из трубы я так пить боюсь. Найдём ткань и кусок металла, соберём фильтр?";
                }

                return "Нам бы по бутылке из трубы и один фильтр. Глянь, у кого что в рюкзаке.";
            }

            if (mila.Count(Item.Water) > 0)
            {
                return "Вода у меня. Найдёшь тушёнку или сгущёнку, разделим на двоих.";
            }

            if (player.Count(Item.Water) > 0)
            {
                return "Тогда с тебя вода. Я пока поищу, где тут консервы.";
            }

            return "Воды бы сначала. Даже чуть-чуть, чтобы тушёнку на двоих развести.";
        }
    }
}
