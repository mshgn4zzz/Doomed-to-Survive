using Landing.Survival;

namespace Landing.Application
{
    public partial class Expedition
    {
        public TransferResult Treat(bool isForMila, bool isTogether)
        {
            if (isTogether == false)
            {
                return TransferResult.TooFar;
            }

            if (Player.Body.IsDown || Mila.Body.IsDown)
            {
                return TransferResult.Down;
            }

            Survivor doctor = Mila;
            Vitals target = Player.Body;

            if (isForMila)
            {
                doctor = Player;
                target = Mila.Body;
            }

            if (target.CanUse(Item.Bandage) == false && target.CanUse(Item.Medkit) == false)
            {
                return TransferResult.NotNeeded;
            }

            if (doctor.TryHeal(target))
            {
                return TransferResult.Done;
            }

            return TransferResult.Missing;
        }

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
