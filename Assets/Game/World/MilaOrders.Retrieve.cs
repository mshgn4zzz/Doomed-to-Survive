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

            if (_floor.TryApproach(_mila.Position, _motor.Position, point.Position, out Vector3 spot) == false)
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
    }
}
