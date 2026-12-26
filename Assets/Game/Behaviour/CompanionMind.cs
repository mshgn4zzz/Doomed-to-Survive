namespace Landing.Behaviour
{
    public class CompanionMind
    {
        public Plan Choose(Situation scene)
        {
            if (scene.IsDown)
            {
                return Plan.Down;
            }

            if (scene.IsPartnerDown)
            {
                return Plan.Revive;
            }

            if (scene.IsThreatVisible)
            {
                if (scene.IsOutOfRounds && scene.IsReserveAvailable)
                {
                    return Plan.Reload;
                }

                if (scene.Order != Order.Hold && scene.EnemyDistance < 3.5f)
                {
                    return Plan.Withdraw;
                }

                if (scene.IsUnderFire && scene.IsCoverAvailable && scene.Order != Order.Hold)
                {
                    return Plan.SeekCover;
                }

                return Plan.Engage;
            }

            if (scene.IsSelfCareNeeded)
            {
                return Plan.Recover;
            }

            if (scene.IsPartnerHurt && scene.IsAidAvailable)
            {
                return Plan.GiveAid;
            }

            if (scene.IsPointAssigned)
            {
                return Plan.MoveTo;
            }

            if (scene.Order == Order.Hold)
            {
                return Plan.Guard;
            }

            if (scene.IsPartnerLow && scene.IsAmmoAvailable)
            {
                return Plan.Resupply;
            }

            if (scene.Order == Order.Follow && scene.PartnerDistance > 2.4f)
            {
                return Plan.Follow;
            }

            if (scene.Order == Order.Explore && scene.IsTired && scene.IsBedNear)
            {
                return Plan.Rest;
            }

            if (scene.IsLootNear && scene.Order == Order.Explore)
            {
                return Plan.Collect;
            }

            if (scene.Order == Order.Follow)
            {
                return Plan.Follow;
            }

            return Plan.Explore;
        }
    }
}
