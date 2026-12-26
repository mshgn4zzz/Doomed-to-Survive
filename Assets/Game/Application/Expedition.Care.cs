using Landing.Survival;

namespace Landing.Application
{
    public partial class Expedition
    {
        public TransferResult Assemble(int index, bool isMila, bool isTogether)
        {
            Survivor source = Player;

            if (isMila)
            {
                if (isTogether == false)
                {
                    return TransferResult.TooFar;
                }

                source = Mila;
            }

            if (Player.Body.IsDown || source.Body.IsDown)
            {
                return TransferResult.Down;
            }

            if (index >= 0 && index < Workshop.Recipes.Count && Workshop.Recipes[index].TryMake(source.Pack))
            {
                return TransferResult.Done;
            }

            return TransferResult.Missing;
        }
    }
}
