using Landing.Application;
using Landing.Survival;
using UnityEngine;

namespace Landing.World
{
    public partial class MilaPawn
    {
        private readonly string[] _dose = { "CheckPills", "Dispense", "Dose" };
        private readonly string[] _gauze = { "Wrap1", "Wrap2", "Wrap3" };
        private readonly string[] _medicine = { "AidKit1", "AidKit2", "AidKit3" };
        private readonly string[] _camp = { "KneelRoll", "Unroll", "Camp" };
        private readonly float[] _restHeights = { .69f, .66f, .47f };

        public void Lift(bool isLiftingPlayer, float phase, float mouth)
        {
            _restFacing = Vector3.zero;
            IsCrouching = true;
            Actor.SetHeight(1.197f);
            Arms.Lift(isLiftingPlayer, phase, mouth);
        }

        public void Share(Handover gift, float mouth)
        {
            _restFacing = Vector3.zero;
            IsCrouching = false;
            Actor.SetHeight(1.75f);
            Arms.Share(gift, mouth, GetApproach());
        }

        public void ShowUse(ItemUse use, bool isPatient = false, float mouth = 0)
        {
            if (use.IsHelping)
            {
                _restFacing = Vector3.zero;
                IsCrouching = false;
                Actor.SetHeight(1.75f);
                Arms.Treat(use, isPatient, GetApproach(), mouth);
                return;
            }

            if (use.Item == Item.Water || use.Item == Item.Broth || use.Item == Item.SweetDrink ||
                use.Item == Item.Milk || use.Item == Item.Stew)
            {
                if (Arms.Parcel.IsEating == false || _restFacing == Vector3.zero)
                {
                    Vector3 direction = _rig.Camera.transform.position - Position;
                    _restFacing = Vector3.ProjectOnPlane(direction, Vector3.up).normalized;
                }

                IsCrouching = false;
                Actor.SetHeight(1.75f);
                Arms.TakeMeal(use, _restFacing);
                return;
            }

            float phase = use.Phase;
            int step = 0;

            if (phase >= .52f)
            {
                step = 2;
            }
            else if (phase >= .265f)
            {
                step = 1;
            }

            string[] poses = SelectPoses(use);
            float height = 1;

            if (poses == _camp)
            {
                height = _restHeights[step];
            }
            else if (phase >= .81f && poses != _gauze && poses != _dose)
            {
                step = 1;
            }

            string frame = poses[step];
            IsCrouching = height < .8f;
            Actor.SetHeight(1.75f * height);
            Actor.Ink.Show(frame, false, height);
        }

        private float GetApproach()
        {
            if (Actor.IsMoving)
            {
                return _gait.Phase;
            }

            return -1;
        }

        private string[] SelectPoses(ItemUse use)
        {
            switch (use.Item)
            {
                case Item.Tablets:
                    return _dose;

                case Item.Medkit:
                    return _medicine;

                case Item.Dressing:
                case Item.Bandage:
                    return _gauze;

                case Item.Bedroll:
                    return _camp;

                default:
                    throw new System.ArgumentOutOfRangeException(nameof(use));
            }
        }
    }
}
