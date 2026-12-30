namespace Landing.Application
{
    public partial class Expedition
    {
        public const float BleedOutSeconds = 16;

        public bool TryReturnToLift(bool isSurrendering)
        {
            if (Player.Body.IsDown == false)
            {
                return false;
            }

            if (isSurrendering == false && Mila.Body.IsDown == false && Player.Body.DownSeconds < BleedOutSeconds)
            {
                return false;
            }

            PlayerUse.Cancel();
            Gift.Cancel();
            Cooking.Cancel();
            if (MilaUse.IsHelping)
            {
                MilaUse.Cancel();
            }

            Player.Body.Respawn();
            Arms.UpdatePosture();
            Arms.Cancel();
            History.Remember(SharedMoment.Return);
            return true;
        }
    }
}
