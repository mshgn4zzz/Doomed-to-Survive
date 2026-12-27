using Landing.Application;
using Landing.Behaviour;
using Landing.Survival;
using UnityEngine;

namespace Landing.World
{
    public partial class MilaDirector
    {
        private bool TryPerformCare(float dt)
        {
            ItemUse use = _session.MilaUse;
            ItemUse player = _session.PlayerUse;

            if (player.IsActive && player.IsHelping && _session.Mila.Body.IsDown == false)
            {
                _mila.Actor.Stop();
                _mila.ShowUse(player, true);
                _update = 0;
                return true;
            }

            if (use.IsActive == false)
            {
                return false;
            }

            if (_session.Player.Body.IsDown || _session.Mila.Body.IsDown ||
                use.IsAutomatic && _session.Activity != Plan.Recover && _session.Activity != Plan.GiveAid &&
                use.IsApplied == false)
            {
                _supplies.Interrupt(use);
                return false;
            }

            _mila.Actor.Stop();
            _supplies.Advance(true, dt);
            _action = 0;
            _aid = 0;

            if (use.IsActive)
            {
                _mila.ShowUse(use);
                return true;
            }

            _update = 0;
            return false;
        }

        private void Recover()
        {
            _mila.Actor.Stop();

            if (_session.Mila.TryChooseCare(out Item item))
            {
                if (_supplies.Start(item, true, UseIntent.Recover) == TransferResult.Done)
                {
                    _mila.ShowUse(_session.MilaUse);
                }
            }

            _action = 0;
            _update = 0;
        }

        private void Rest()
        {
            if (IsNear(_stock.RestPoint, 1.08f) == false)
            {
                Travel(_stock.RestPoint, 2.87f, .52f);
                _action = 0;
                return;
            }

            _mila.Actor.Stop();
            _mila.Show("Sleep", _motor.Position);

            if (_action >= 5.5f)
            {
                _session.Mila.Body.Sleep();
                _feedback.Say("Мы ведь правда выберемся отсюда?");
                _update = 0;
            }
        }

        private void Rescue(float dt)
        {
            if (IsNear(_motor.Position, 1.64f) == false || _orders.IsTogether() == false)
            {
                _aid = 0;
                Travel(_motor.Position, 6.05f, .83f);
                return;
            }

            _mila.Actor.Stop();
            _mila.Show("Care", _motor.Position);
            _aid += dt;

            if (_aid >= 2.5f && _session.TryRescue(_session.Player))
            {
                _feedback.Say("Вот так. Дыши… Не пугай меня больше.");
                _audio.Play("cloth1", .78f);
                _update = 0;
                _aid = 0;
            }
        }

        private void Help()
        {
            if (IsNear(_motor.Position, 1.74f) == false || _orders.IsTogether() == false)
            {
                Travel(_motor.Position, 4.86f, 1.09f);
                _action = 0;
                return;
            }

            _mila.Actor.Stop();
            if (_session.Activity == Plan.GiveAid)
            {
                if (_session.TryChooseTreatment(out Item remedy) &&
                    _supplies.Start(remedy, true, UseIntent.Tend) == TransferResult.Done)
                {
                    _mila.ShowUse(_session.MilaUse);
                }

                _action = 0;
                _update = 0;
                return;
            }

            _mila.Show("Give", _motor.Position);

            if (_action < 1.09f)
            {
                return;
            }

            _action = 0;
            _update = 0;

            switch (_session.Activity)
            {
                case Plan.ShareProvisions:
                    if (_session.TryShareProvision(out Item food))
                    {
                        string line = "Давай поедим, пока тихо. Я тебе оставила.";

                        if (food == Item.Water || food == Item.SweetDrink)
                        {
                            line = "Ты совсем белый. Вот, попей. У меня ещё есть.";
                        }

                        if (food == Item.Broth)
                        {
                            line = "Держи свою кружку. Я нам на двоих разлила.";
                        }

                        _feedback.Say(line);
                        _feedback.Tell("Мила передала   ·   " + _names.GetName(food) + "   +1     /   Tab", 3);
                        _audio.At("cloth2", _mila.Position, .63f);
                    }

                    break;

                case Plan.Resupply:
                    if (_session.TryShareAmmo())
                    {
                        _feedback.Say("Держи. Я себе немного оставила.");
                        _audio.At("MagazineIn", _mila.Position, .61f);
                    }

                    break;
            }
        }

        private void Follow()
        {
            float distance = Vector3.Distance(_motor.Position, _mila.Position);
            bool isClose = distance < 2.23f && _orders.IsTogether();

            if (isClose)
            {
                _mila.Actor.Stop();
                _mila.Show("Smile", _motor.Position, _motor.IsDucked);
                return;
            }

            float speed = Mathf.Clamp(2.64f + (distance - 2) * 1.08f, 2.54f, 7.3f);

            if (_motor.IsRunning || distance > 5)
            {
                speed = 7.28f;
            }

            if (_motor.IsDucked)
            {
                speed = 2.53f;
            }

            Travel(_motor.Position, speed, 1.63f);
        }

        private void KeepPost()
        {
            if (IsNear(_orders.Post, .72f) == false)
            {
                Travel(_orders.Post, 4.6f, .31f);
                return;
            }

            _orders.Arrive();
            _mila.Actor.Stop();
            _mila.Show("Ready", _motor.Position);
        }

        private void Explore()
        {
            if (_linger > 0)
            {
                _mila.Actor.Stop();
                _mila.Show("Idle", _motor.Position);
                return;
            }

            EncounterArea area = _rig.FindArea(_mila.Position);
            bool isOutside = area != null && area.Contains(_waypoint) == false;

            if (isOutside || IsNear(_waypoint, .7f) || _mila.Actor.IsStuck || _action > 9.51f)
            {
                _waypoint = NextStop(area);
                _linger = 1.69f;
                _action = 0;
                _mila.Actor.Stop();
                _mila.Show("Smile", _motor.Position);
                return;
            }

            Travel(_waypoint, 1.96f, .41f);
        }

        private Vector3 NextStop(EncounterArea area)
        {
            if (area != null)
            {
                for (int i = 0; i < area.Points.Count; i++)
                {
                    Transform stop = area.Points[_index++ % area.Points.Count];

                    if (stop != null && area.Contains(stop.position) && IsNear(stop.position, 1.57f) == false &&
                        Mathf.Abs(_mila.Position.y - stop.position.y) <= 1.61f &&
                        _floor.TryMeasure(_mila.Position, stop.position, out float length) && length <= 11.6f)
                    {
                        return stop.position;
                    }
                }

                return _mila.Position;
            }

            return _wander[_index++ % _wander.Length];
        }

        private void Collect()
        {
            if (_target == null || _target.IsShowing == false)
            {
                _update = 0;
                return;
            }

            if (_mila.Actor.IsStuck || _action > 11.4f)
            {
                _target = null;
                _update = 0;
                _waitToLoot = 5.12f;
                return;
            }

            Vector3 at = _target.Position;
            if (IsNear(_pickup, .347f) == false ||
                _floor.HasView(_mila.Position + Vector3.up * 1.38f, at) == false)
            {
                float speed = 2.27f;

                if (_session.Activity == Plan.FetchRounds)
                {
                    speed = 5.94f;
                }

                Travel(_pickup, speed, .135f);
                _isReserved = false;
                return;
            }

            _mila.Actor.Stop();
            if (at.y - _mila.Position.y > .82f)
            {
                _mila.Show("Push", at);
            }
            else
            {
                _mila.Show("Scavenge", at);
            }

            if (_isReserved == false)
            {
                _action = 0;
                _isReserved = true;
            }

            if (_action >= .71f && _target.TryTake(_session.Mila))
            {
                string item = _names.GetName(_target.Item).ToLowerInvariant();
                _feedback.Tell("Мила взяла   ·   " + item + "   ×" + _target.Amount, 2.46f);
                _audio.At("cloth2", at, .46f, .97f);
                _target = null;
                _sweep = 1.71f;
                _waitToLoot = 4.23f;
                _linger = 1.96f;
                _update = 0;
            }
        }

        private bool IsCacheSafe(Vector3 point, Threat danger)
        {
            const float Radius = 4;
            Vector3 from = _mila.Position;
            Vector3 direction = point - from;
            float fraction = Vector3.Dot(danger.Position - from, direction) / Mathf.Max(.01f, direction.sqrMagnitude);
            Vector3 nearest = from + direction * Mathf.Clamp01(fraction);

            return (nearest - danger.Position).sqrMagnitude >= Radius * Radius;
        }

        private SupplyPoint FindSupply(Threat danger = null)
        {
            SupplyPoint goal = null;
            Vector3 here = _mila.Position;
            float best = 12.7f;

            if (danger != null)
            {
                best = 9.75f;
            }

            foreach (SupplyPoint stock in _stock.Points)
            {
                if (stock.IsShared == false || stock.IsShowing == false)
                {
                    continue;
                }

                float cost = 1;

                if (danger == null)
                {
                    cost = _session.GetSupplyWeight(stock.Item);
                }
                else if (_session.PartnerArms.GetReserveSize(stock.Item) == 0 ||
                    IsCacheSafe(stock.Position, danger) == false)
                {
                    continue;
                }
                else if (_session.PartnerArms.Current.Ammo == stock.Item)
                {
                    cost = .84f;
                }

                float direct = Vector3.Distance(stock.Position, here);

                if ((direct - 1.6f) * cost >= best ||
                    _floor.TryApproach(here, here, stock.Position, out Vector3 pickup) == false ||
                    _floor.TryMeasure(here, pickup, out float length) == false)
                {
                    continue;
                }

                float rank = (length + .96f) * cost;

                if (rank < best)
                {
                    goal = stock;
                    _pickup = pickup;
                    best = rank;
                }
            }

            return goal;
        }
    }
}
