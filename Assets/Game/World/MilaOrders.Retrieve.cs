using Landing.Combat;
using UnityEngine;

namespace Landing.World
{
    public partial class MilaOrders
    {
        public SupplyPoint Request { get; private set; }
        public Vector3 Approach { get; private set; }

        public bool CanRequest(SupplyPoint point)
        {
            if (point == null || point.IsShowing == false || _session.Mila.Body.IsDown)
            {
                return false;
            }

            return point.Station == Station.Supplies || point.Station == Station.Weapon &&
                point.Weapon == WeaponId.Carbine && _session.PartnerArms.IsCarbineAvailable == false;
        }

        public void ClearRequest()
        {
            Request = null;
        }

        public void AssignSupply(SupplyPoint point)
        {
            if (CanRequest(point) == false)
            {
                return;
            }

            if (TryFindApproach(point, out Vector3 spot) == false)
            {
                _feedback.Say("Я туда не доберусь. Давай обойдём?");
                return;
            }

            Request = point;
            Approach = spot;
            _session.History.Resume();
            Revision++;

            if (point.Station == Station.Weapon)
            {
                _feedback.Say("Карабин? Попробую. Прикрой меня.");
            }
            else
            {
                _feedback.Say("Вижу. Сейчас заберу.");
            }

            _audio.Play("cloth1", .38f);
        }

        private bool TryFindApproach(SupplyPoint point, out Vector3 spot)
        {
            spot = default;
            Vector3 item = point.Position;
            Vector3 direction = Vector3.ProjectOnPlane(_motor.Position - item, Vector3.up).normalized;

            for (int i = 0; i < 8; i++)
            {
                Vector3 next = item + Quaternion.Euler(0, i * 45, 0) * direction * .96f;
                next.y = .12f;

                if (point.Drop != null)
                {
                    next.y = item.y;
                }

                if (_floor.TryFind(next, out Vector3 at, .74f) == false ||
                    _floor.HasView(at + Vector3.up * 1.38f, item) == false ||
                    _floor.CanReach(_mila.Position, at) == false)
                {
                    continue;
                }

                spot = at;
                return true;
            }

            return false;
        }
    }
}
