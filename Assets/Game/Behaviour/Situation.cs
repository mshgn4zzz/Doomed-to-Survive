namespace Landing.Behaviour
{
    public struct Situation
    {
        public Order Order;
        public bool IsDown;
        public bool IsPartnerDown;
        public bool IsPartnerHurt;
        public bool IsPartnerLow;
        public bool IsAidAvailable;
        public bool IsAmmoAvailable;
        public bool IsProvisionAvailable;
        public bool IsSelfCareNeeded;
        public bool IsReuniting;
        public bool IsPointAssigned;
        public bool IsSupplyAssigned;
        public bool IsLootNear;
        public bool IsThreatVisible;
        public bool IsHoldingFire;
        public bool IsPartnerCrouched;
        public bool IsUnderFire;
        public bool IsCoverAvailable;
        public bool IsOutOfRounds;
        public bool IsReloading;
        public bool IsMagazineLow;
        public bool IsReserveAvailable;
        public bool IsCacheSafe;
        public bool IsTired;
        public bool IsBedNear;
        public float EnemyDistance;
        public float PartnerDistance;
    }
}
