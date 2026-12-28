using Landing.Audio;
using Landing.Combat;
using Landing.Survival;
using UnityEngine;

namespace Landing.World
{
    public partial class MilaOrders
    {
        public SupplyPoint Request { get; private set; }
        public Vector3 Approach { get; private set; }
        public Item Promised { get; private set; }
        public int Collected { get; private set; }
        public bool IsDelivering { get; private set; }
        public bool IsWaiting { get; private set; }
        public bool IsReturning => IsDelivering && Collected > 0;
        public bool IsAssigned => Request != null || IsReturning;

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
            IsWaiting = false;
            IsDelivering = false;
            Collected = 0;
        }

        public bool TryMeetEyes()
        {
            Vector3 face = _mila.GetChest() - _sight.Eye.position;
            if (Vector3.Dot(_sight.Eye.forward, face.normalized) > .738f)
            {
                return true;
            }

            if (IsWaiting == false)
            {
                IsWaiting = true;
                _feedback.Say("Эй, я тут. Заберёшь?", 2.26f, VoiceTone.Call);
            }

            return false;
        }

        public void TakeParcel()
        {
            if (IsDelivering && Request != null && Request.IsShowing == false && Request.Item == Promised)
            {
                Collected = Request.Amount;
                Request = null;
            }
        }

        public bool Bring(Item item)
        {
            if (CanAnswer() == false)
            {
                return false;
            }

            Vector3 from = _mila.Position;
            SupplyPoint chosen = null;
            Vector3 approach = Vector3.zero;
            float best = 19;
            foreach (SupplyPoint stock in _stock.Points)
            {
                if (stock.IsShowing == false || stock.Station != Station.Supplies || stock.Item != item)
                {
                    continue;
                }

                Vector3 target = stock.Position;
                if (Mathf.Abs(target.y - from.y) > 2.12f || (target - from).sqrMagnitude > 14 * 14 ||
                    _floor.HasView(_mila.GetChest(), target) == false ||
                    _floor.TryApproach(from, from, target, out Vector3 pickup) == false ||
                    _floor.TryMeasure(from, pickup, out float distance) == false || distance >= best)
                {
                    continue;
                }

                chosen = stock;
                approach = pickup;
                best = distance;
            }

            if (chosen == null)
            {
                _feedback.Say("Отсюда ничего такого не вижу. Давай поищем вместе.");
                return false;
            }

            ClearRequest();
            Request = chosen;
            Approach = approach;
            IsDelivering = true;
            Promised = item;
            _session.History.Resume();
            Revision++;
            _feedback.Say("Вон там, кажется, есть. Я быстро. Смотри за дверью.");
            _audio.Play("cloth1", .38f);
            return true;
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

            ClearRequest();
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
