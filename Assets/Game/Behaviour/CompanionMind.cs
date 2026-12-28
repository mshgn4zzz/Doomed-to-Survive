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

            if (scene.IsReloading && scene.IsHoldingFire == false)
            {
                return Plan.Reload;
            }

            if (scene.IsOutOfRounds && scene.IsReserveAvailable && scene.IsThreatVisible)
            {
                return Plan.Reload;
            }

            if (scene.IsThreatVisible)
            {
                if (scene.Order == Order.Follow && scene.IsHoldingFire && scene.IsPartnerCrouched &&
                    scene.IsUnderFire == false && scene.EnemyDistance > 4)
                {
                    return Plan.Follow;
                }

                if (scene.Order != Order.Hold && scene.EnemyDistance < 3.5f)
                {
                    return Plan.Withdraw;
                }

                if (scene.IsUnderFire && scene.IsCoverAvailable && scene.Order != Order.Hold)
                {
                    return Plan.SeekCover;
                }

                if (scene.IsOutOfRounds && scene.IsCacheSafe && scene.Order != Order.Hold)
                {
                    return Plan.FetchRounds;
                }

                return Plan.Engage;
            }

            if (scene.IsReuniting)
            {
                return Plan.Regroup;
            }

            if (scene.IsSelfCareNeeded)
            {
                return Plan.Recover;
            }

            if (scene.IsPartnerHurt && scene.IsAidAvailable)
            {
                return Plan.GiveAid;
            }

            if (scene.IsOutOfRounds && scene.IsReserveAvailable)
            {
                return Plan.Reload;
            }

            if (scene.IsSupplyAssigned)
            {
                return Plan.Retrieve;
            }

            if (scene.IsPointAssigned)
            {
                return Plan.MoveTo;
            }

            if (scene.Order == Order.Hold)
            {
                if (scene.IsMagazineLow && scene.IsReserveAvailable && scene.IsHoldingFire == false)
                {
                    return Plan.Reload;
                }

                return Plan.Guard;
            }

            if (scene.IsProvisionAvailable)
            {
                return Plan.ShareProvisions;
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
