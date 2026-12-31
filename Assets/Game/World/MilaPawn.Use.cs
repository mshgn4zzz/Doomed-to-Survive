using Landing.Application;
using Landing.Survival;
using UnityEngine;

namespace Landing.World
{
    public partial class MilaPawn
    {
        private Vector3 _campAxis;
        private float _room;
        private bool _isUnrolling;

        public void Lift(bool isLiftingPlayer, float phase, float mouth)
        {
            _restFacing = Vector3.zero;
            IsCrouching = true;
            Actor.SetHeight(1.197f);
            Poses.Lift(Assist, isLiftingPlayer, phase, mouth);
        }

        public void SettleAt(Vector3 target)
        {
            IsCrouching = true;
            _restFacing = Vector3.zero;
            Actor.SetHeight(1.534f);
            PaperActor ink = Actor.Ink;
            ink.SetFootOffset(Vector3.zero);
            Vector3 look = Vector3.ProjectOnPlane(target - Position, Vector3.up);
            Vector3 facing = Quaternion.Euler(0, -37, 0) * look.normalized;
            var step = new Vector4(0, 1, 0, 0);
            ink.ShowDirection(ink.Views.Landing[0], facing, _rig.Camera.transform.position, .951f, stride: step);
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
            Poses.TakeSupply(point, phase, IsCrouching);
        }

        public void PrepareMeal(SharedMeal meal, float mouth)
        {
            _restFacing = Vector3.zero;
            IsCrouching = false;
            Actor.SetHeight(1.75f);
            Poses.PrepareMeal(Assist, meal, mouth, GetApproach());
        }

        public void Share(Handover gift, float mouth)
        {
            _restFacing = Vector3.zero;
            IsCrouching = false;
            Actor.SetHeight(1.75f);
            if (gift.IsInventory && gift.Phase < .224f && Actor.IsMoving)
            {
                _gait.Approach(Actor.Velocity, _rig.Camera.transform.position);
                return;
            }

            Poses.Share(gift, mouth, GetApproach());
        }

        public void FaceRoute(Vector3 heading)
        {
            Actor.Stop();
            _restFacing = Vector3.ProjectOnPlane(heading, Vector3.up).normalized;
            Show("Idle", Position + _restFacing);
        }

        public void Improvise(FieldCraft craft, float opening)
        {
            if (Poses.Craft.IsVisible == false || _restFacing == Vector3.zero)
            {
                Vector3 look = _rig.Camera.transform.position - Position;
                _restFacing = Vector3.ProjectOnPlane(look, Vector3.up).normalized;
            }

            IsCrouching = false;
            Actor.SetHeight(1.75f);
            Poses.Improvise(craft, _restFacing, opening);
        }

        public void ShowUse(ItemUse use, bool isPatient = false, float mouth = 0)
        {
            if (use.IsHelping)
            {
                _restFacing = Vector3.zero;
                IsCrouching = false;
                Actor.SetHeight(1.75f);
                Poses.Treat(Assist, use, isPatient, GetApproach(), mouth);
                return;
            }

            if (use.Item != Item.Bedroll)
            {
                if (Poses.Motion != MilaMotion.Meal && Poses.Motion != MilaMotion.Treat || _restFacing == Vector3.zero)
                {
                    Vector3 direction = _rig.Camera.transform.position - Position;
                    _restFacing = Vector3.ProjectOnPlane(direction, Vector3.up).normalized;
                }

                IsCrouching = false;
                Actor.SetHeight(1.75f);
                if (use.Item == Item.Tablets || use.Item == Item.Medkit || use.Item == Item.Bandage ||
                    use.Item == Item.Dressing)
                {
                    Poses.TreatSelf(use, _restFacing, mouth);
                }
                else
                {
                    Poses.TakeMeal(use, _restFacing);
                }

                return;
            }

            RestOnBag(use);
        }

        private void RestOnBag(ItemUse use)
        {
            float phase = use.Phase;
            if (_isUnrolling == false)
            {
                _isUnrolling = true;
                FaceClearGround();
            }

            IsCrouching = true;
            if (use.IsSleeping)
            {
                Vector3 side = _rig.Camera.transform.right;
                bool isFacingLeft = Vector3.Dot(side, _campAxis) < 0;
                Actor.SetHeight(.731f);
                Vector3 centre = _campAxis * (.184f + .12f * _room);
                Actor.Ink.SetFootOffset(centre);
                Actor.Body.center = centre + Vector3.up * .3655f;
                Poses.Sleep(_campAxis, isFacingLeft);
                return;
            }

            float action = phase / .463f;
            if (phase >= .824f)
            {
                action = 1 - (phase - .824f) / .176f;
            }

            Actor.SetHeight(1.181f - .121f * action);
            Actor.Ink.SetFootOffset(-_campAxis * (.186f * Mathf.SmoothStep(0, 1, action * 2.71f)));
            Poses.MakeBed(_campAxis, action);
        }

        private void FaceClearGround()
        {
            _campAxis = Vector3.ProjectOnPlane(_rig.Camera.transform.right, Vector3.up).normalized;
            Vector3 from = Position + Vector3.up * .176f;
            float best = 0;
            Vector3 around = _campAxis;
            for (int i = 0; i < 8; i++)
            {
                float angle = 45 * (i / 2) + 180 * (i % 2);
                Vector3 path = Quaternion.AngleAxis(angle, Vector3.up) * around;
                float distance = 1.86f;
                if (Physics.SphereCast(from + Vector3.up * .121f, .252f, path, out RaycastHit hit, distance,
                    FieldRig.BuildingMask, QueryTriggerInteraction.Ignore))
                {
                    distance = hit.distance;
                }

                if (distance > best)
                {
                    best = distance;
                    _campAxis = path;
                }

                if (best >= 1.831f)
                {
                    break;
                }
            }

            _room = Mathf.Clamp(best - .504f, .241f, 1.256f);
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
