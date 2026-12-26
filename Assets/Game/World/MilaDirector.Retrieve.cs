using Landing.Combat;
using UnityEngine;

namespace Landing.World
{
    public partial class MilaDirector
    {
        private void Retrieve()
        {
            SupplyPoint request = _orders.Request;

            if (_orders.CanRequest(request) == false)
            {
                _orders.ClearRequest();
                _feedback.Say("Пусто. Уже кто-то забрал.");
                _update = 0;
                return;
            }

            if (_mila.Actor.IsStuck || _action > 13)
            {
                _feedback.Say("Не могу дотянуться. Попробуй со своей стороны.");
                _orders.ClearRequest();
                _update = 0;
                return;
            }

            if (IsNear(_orders.Approach, .37f) == false ||
                _floor.HasView(_mila.Position + Vector3.up * 1.38f, request.Position) == false)
            {
                Travel(_orders.Approach, 4.12f, .17f);
                _isReserved = false;
                return;
            }

            _mila.Actor.Stop();

            if (_isReserved == false)
            {
                _isReserved = true;
                _action = 0;
            }

            if (request.Position.y - _mila.Position.y < .82f)
            {
                _mila.Show("Scavenge", request.Position);
            }
            else
            {
                _mila.Show("Push", request.Position);
            }

            if (_action < .68f)
            {
                return;
            }

            if (request.Station == Station.Weapon && request.Weapon == WeaponId.Carbine &&
                _session.PartnerArms.TryTakeCarbine())
            {
                _audio.At("Action", _mila.Position, .48f);
                _feedback.Say("У меня карабин. Буду прикрывать тебя издалека.");
                _feedback.Tell("У Милы теперь два ствола   ·   C", 2.71f);
                _mila.Show("Ready", _motor.Position);
            }
            else if (request.TryTake(_session.Mila))
            {
                _audio.At("cloth2", _mila.Position, .54f);
                _feedback.Tell("Мила взяла   ·   " + _names.GetName(request.Item) + "   ×" + request.Amount, 2.46f);
                _feedback.Say("Забрала. Если нужно, поделюсь.");
            }

            _orders.ClearRequest();
            _linger = 3.1f;
            _waitToLoot = 2.37f;
            _isReserved = false;
            _update = 0;
        }
    }
}
