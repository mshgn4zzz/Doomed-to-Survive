using Landing.Application;
using Landing.Survival;
using UnityEngine;

namespace Landing.World
{
    public partial class MilaPawn
    {
        private readonly string[] _camp = { "KneelRoll", "Unroll", "Camp" };
        private readonly float[] _restHeights = { .69f, .66f, .47f };

        public void Lift(bool isLiftingPlayer, float phase, float mouth)
        {
            _restFacing = Vector3.zero;
            IsCrouching = true;
            Actor.SetHeight(1.197f);
            Arms.Lift(isLiftingPlayer, phase, mouth);
        }

        public void ReachFor(SupplyPoint point, float phase)
        {
            _restFacing = Vector3.zero;
            if (point.IsShowing)
            {
                IsCrouching = point.Position.y - Position.y < .82f;
            }

            float height = 1.736f;
            if (IsCrouching)
            {
                height = 1.144f;
            }

            Actor.SetHeight(height);
            Arms.TakeSupply(point, phase, IsCrouching);
        }

        public void PrepareMeal(SharedMeal meal, float mouth)
        {
            _restFacing = Vector3.zero;
            IsCrouching = false;
            Actor.SetHeight(1.75f);
            Arms.PrepareMeal(meal, mouth, GetApproach());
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

            if (use.Item != Item.Bedroll)
            {
                if (Arms.Parcel.IsEating == false && Arms.Care.IsSelfCare == false || _restFacing == Vector3.zero)
                {
                    Vector3 direction = _rig.Camera.transform.position - Position;
                    _restFacing = Vector3.ProjectOnPlane(direction, Vector3.up).normalized;
                }

                IsCrouching = false;
                Actor.SetHeight(1.75f);
                if (use.Item == Item.Tablets || use.Item == Item.Medkit || use.Item == Item.Bandage ||
                    use.Item == Item.Dressing)
                {
                    Arms.TreatSelf(use, _restFacing, mouth);
                }
                else
                {
                    Arms.TakeMeal(use, _restFacing);
                }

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

            float height = _restHeights[step];
            IsCrouching = true;
            Actor.SetHeight(1.75f * height);
            Actor.Ink.Show(_camp[step], false, height);
        }

        private float GetApproach()
        {
            if (Actor.IsMoving)
            {
                return _gait.Phase;
            }

            return -1;
        }
    }
}
