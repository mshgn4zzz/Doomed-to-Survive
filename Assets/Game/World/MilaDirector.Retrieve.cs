using Landing.Combat;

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

            if (TryGrasp(request, _orders.Approach, 4.12f) == false)
            {
                return;
            }

            if (request.Station == Station.Weapon && request.Weapon == WeaponId.Carbine &&
                _session.PartnerArms.TryTakeCarbine())
            {
                request.LiftCarbine();
                FinishGrasp(request);
                _audio.At("Action", _mila.Position, .48f);
                _feedback.Say("У меня карабин. Буду прикрывать тебя издалека.");
                _feedback.Tell("У Милы теперь два ствола   ·   C", 2.71f);
            }
            else if (request.TryTake(_session.Mila))
            {
                FinishGrasp(request);
                _audio.At("cloth2", _mila.Position, .54f);
                _feedback.Tell("Мила взяла   ·   " + _names.GetName(request.Item) + "   ×" + request.Amount, 2.46f);
                _feedback.Say("Забрала. Если нужно, поделюсь.");
            }

            _orders.ClearRequest();
            _linger = 3.1f;
            _waitToLoot = 2.37f;
            _isReserved = false;
            _update = 0;
            Choose();
        }
    }
}
