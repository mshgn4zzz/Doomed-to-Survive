using Landing.Behaviour;
using Landing.Survival;
using UnityEngine;

namespace Landing.World
{
    public partial class MilaDirector
    {
        private void Recover()
        {
            _mila.Actor.Stop();
            Survivor mila = _session.Mila;

            if (mila.TryChooseCare(out Item item) == false)
            {
                _action = 0;
                _update = 0;
                return;
            }

            string pose = "Care";

            if (item == Item.Water)
            {
                pose = "Drink";
            }

            _mila.Show(pose, _motor.Position);

            if (_action < .95f)
            {
                return;
            }

            if (mila.Body.TryUse(mila.Pack, item))
            {
                _audio.At("cloth1", _mila.Position, .49f);
                _feedback.Say("Так. Уже полегче.", 2.1f);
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
            string pose = "Give";

            if (_session.Activity == Plan.GiveAid)
            {
                pose = "Care";
            }

            _mila.Show(pose, _motor.Position);

            if (_action < 1.09f)
            {
                return;
            }

            _action = 0;
            _update = 0;

            switch (_session.Activity)
            {
                case Plan.GiveAid:
                    if (_session.TryTendPartner(out Item remedy))
                    {
                        string text = "Руку сюда. Потерпи, я потуже затяну.";

                        if (remedy == Item.Tablets)
                        {
                            text = "Вот, запей. И не лезь больше под эту дрянь.";
                        }

                        _feedback.Say(text);
                        _audio.At("cloth1", _mila.Position, .64f);
                    }

                    break;

                case Plan.ShareProvisions:
                    if (_session.TryShareProvision(out Item food))
                    {
                        string line = "Давай поедим, пока тихо. Я тебе оставила.";

                        if (food == Item.Water)
                        {
                            line = "Ты совсем белый. Вот, попей. У меня ещё есть.";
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

            if (_motor.IsDucked && distance < 4)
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

            if (IsNear(_waypoint, .7f) || _mila.Actor.IsStuck || _action > 9.51f)
            {
                _waypoint = _wander[_index++ % _wander.Length];
                _linger = 1.69f;
                _action = 0;
                _mila.Actor.Stop();
                _mila.Show("Smile", _motor.Position);
                return;
            }

            Travel(_waypoint, 1.96f, .41f);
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
            Vector3 floor = at;
            floor.y = .07f;

            if ((_mila.Position - floor).sqrMagnitude > 1.54f ||
                _floor.HasView(_mila.GetChest() + Vector3.up * .32f, at) == false)
            {
                float speed = 2.27f;

                if (_session.Activity == Plan.FetchRounds)
                {
                    speed = 5.94f;
                }

                Travel(floor, speed, .71f);
                _isReserved = false;
                return;
            }

            _mila.Actor.Stop();
            _mila.Show("Scavenge", at);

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

        private SupplyPoint FindSafeRounds(Threat danger)
        {
            SupplyPoint choice = null;
            float best = 9.75f;

            foreach (SupplyPoint stock in _stock.Points)
            {
                if (stock.IsShared == false || stock.IsShowing == false || stock.Item != Item.PistolRounds)
                {
                    continue;
                }

                float distance = Vector3.Distance(_mila.Position, stock.Position);

                if (distance < best && IsCacheSafe(stock.Position, danger) &&
                    _floor.TryFind(stock.Position, out Vector3 pickup) && _floor.CanReach(_mila.Position, pickup))
                {
                    best = distance;
                    choice = stock;
                }
            }

            return choice;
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

        private SupplyPoint FindSupply()
        {
            SupplyPoint goal = null;
            float best = 12.7f;

            foreach (SupplyPoint stock in _stock.Points)
            {
                if (stock.IsShared == false || stock.IsShowing == false)
                {
                    continue;
                }

                float rank = Vector3.Distance(stock.Position, _mila.Position);

                rank *= _session.GetSupplyWeight(stock.Item);

                if (rank < best && _floor.TryFind(stock.Position, out Vector3 pickup) &&
                    _floor.CanReach(_mila.Position, pickup))
                {
                    goal = stock;
                    best = rank;
                }
            }

            return goal;
        }
    }
}
