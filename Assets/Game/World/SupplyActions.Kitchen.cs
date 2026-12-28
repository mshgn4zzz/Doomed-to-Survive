using Landing.Application;
using Landing.Audio;
using Landing.Survival;

namespace Landing.World
{
    public partial class SupplyActions
    {
        public TransferResult StartMeal(SharedRecipe plan)
        {
            TransferResult result = _session.StartMeal(plan, _orders.IsTogether(), _enemies.IsSafe());
            if (result == TransferResult.Done)
            {
                _arms.CancelInput();
                _feedback.ClearSpeech();
                Play("cloth1", false, .31f);
            }

            return result;
        }

        public bool AdvanceMeal(float dt)
        {
            SharedMeal meal = _session.Cooking;
            float before = meal.Phase;
            bool isReady = _orders.CanWorkTogether();
            bool isTogether = _orders.IsTogether() && (before < .19f || isReady);
            if (isReady == false)
            {
                dt *= .437f;
            }

            UseStep step = _session.AdvanceMeal(dt, isTogether, _enemies.IsSafe());
            if (step == UseStep.Interrupted)
            {
                _feedback.Tell(Interrupted);
                return false;
            }

            if (before < .171f && meal.Phase >= .171f || before < .526f && meal.Phase >= .526f)
            {
                Play("impactGlass_light_000", true, .182f);
            }

            if (step == UseStep.Applied)
            {
                Play("impactMetal_light_001", true, .246f);
                _feedback.Tell(_names.GetName(meal.Plan.Result) + "   ·   вам +1   /   Миле +1", 2.8f);
                ThankCook(meal.Plan.Result);
            }

            if (meal.IsActive)
            {
                _mila.PrepareMeal(meal, _audio.Speech.GetOpening());
            }

            return meal.IsActive;
        }

        private void ThankCook(Item result)
        {
            if (result == Item.Water)
            {
                _feedback.Say("Вот. Эту можно. Мою я сама понесу.", 2.58f, VoiceTone.Warm);
            }
            else if (result == Item.SweetDrink)
            {
                _feedback.Say("Сладко-то как… Аж зубы сводит.", 2.46f, VoiceTone.Warm);
            }
            else
            {
                _feedback.Say("Тебе погуще досталось. Ешь, я специально.", 2.92f, VoiceTone.Warm);
            }
        }
    }
}
