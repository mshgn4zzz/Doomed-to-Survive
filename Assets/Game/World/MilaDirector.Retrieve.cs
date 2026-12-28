using Landing.Application;
using Landing.Audio;
using Landing.Combat;

namespace Landing.World
{
    public partial class MilaDirector
    {
        private void Retrieve()
        {
            if (_orders.IsReturning)
            {
                ReturnWithParcel();
                return;
            }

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
                request.LiftWeapon();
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
                if (_orders.IsDelivering)
                {
                    _orders.TakeParcel();
                    _action = 0;
                    _update = 0;
                    _feedback.Say("Нашла! Иду к тебе.", 1.53f, VoiceTone.Call);
                    return;
                }

                _feedback.Say("Забрала. Если нужно, поделюсь.");
            }

            _orders.ClearRequest();
            _linger = 3.1f;
            _waitToLoot = 2.37f;
            _isReserved = false;
            _update = 0;
            Choose();
        }

        private void ReturnWithParcel()
        {
            if (_action > 17 || _mila.Actor.IsStuck)
            {
                string reason = "Я тут застряла. То, что ты просил, у меня в сумке.";
                if (_orders.IsWaiting)
                {
                    reason = "Ладно, спрячу пока у себя. Заберёшь, когда освободишься.";
                }

                _feedback.Say(reason, 2.86f, VoiceTone.Call);
                _orders.ClearRequest();
                _update = 0;
                return;
            }

            if (IsNear(_motor.Position, 1.59f) == false || _orders.IsTogether() == false)
            {
                Travel(_motor.Position, 4.063f, 1.109f);
                return;
            }

            _mila.Actor.Stop();
            _mila.Show("Idle", _motor.Position);
            if (_supplies.CanAccept() == false || _orders.TryMeetEyes() == false)
            {
                return;
            }

            TransferResult result = _supplies.Deliver(_orders.Promised, _orders.Collected);
            if (result == TransferResult.Missing)
            {
                _feedback.Say("Прости. Пока шла, пришлось самой использовать.");
            }
            else if (result != TransferResult.Done)
            {
                return;
            }
            else
            {
                _mila.Share(_session.Gift, 0);
            }

            _orders.ClearRequest();
            _action = 0;
            _update = 0;
            _linger = 2.96f;
            _waitToLoot = 2.86f;
            _isReserved = false;
        }
    }
}
