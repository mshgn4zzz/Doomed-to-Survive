using Landing.Application;
using Landing.Audio;
using Landing.Combat;
using UnityEngine;

namespace Landing.World
{
    public partial class PlayerArms
    {
        private readonly Expedition _session;
        private readonly WeaponCycle _cycle;
        private readonly PlayerMotor _motor;
        private readonly PlayerSight _sight;
        private readonly PaperHands _pose;
        private readonly Soundstage _audio;
        private readonly ImpactPool _effects;
        private readonly ShootingGallery _gallery;
        private readonly Encounter _encounter;
        private readonly LootYard _stock;
        private readonly FieldFeedback _feedback;
        private float _buffer;
        private float _empty;
        private float _recover;
        private WeaponMotion _request;
        private float _balance;
        private int _queuedSlot;
        private bool _isReloadPending;
        private bool _isWaitingForRelease;
        private bool _isDown;

        public PlayerArms(Expedition session, PlayerMotor motor, PlayerSight sight, PaperHands pose, Soundstage audio,
            ImpactPool effects, ShootingGallery gallery, Encounter encounter, LootYard stock, FieldFeedback feedback)
        {
            _session = session;
            _cycle = session.Arms;
            _motor = motor;
            _sight = sight;
            _pose = pose;
            _audio = audio;
            _effects = effects;
            _gallery = gallery;
            _encounter = encounter;
            _stock = stock;
            _feedback = feedback;
        }

        public float Bloom => _balance;

        public void Advance(FieldInput input, float dt)
        {
            if (_isDown != _session.Player.Body.IsDown)
            {
                _isDown = _session.Player.Body.IsDown;
                _balance = 0;
                WaitForRelease();
            }

            if (_isWaitingForRelease)
            {
                _isWaitingForRelease = input.IsHeld || input.IsHeavy;
                input.IsHeld = false;
                input.IsPressed = false;
                input.IsHeavy = false;
            }

            _empty -= dt;
            _recover -= dt;
            _buffer -= dt;
            _balance = Mathf.MoveTowards(_balance, 0, dt * 13.2f);
            ResolveEvents(_cycle.Advance(dt));

            if (_isDown)
            {
                if (_cycle.CanDefend() == false)
                {
                    CancelInput();
                    return;
                }

                input.Selected = 0;
                input.Wheel = 0;
                input.IsBash = false;
                input.IsHeavy = false;
            }

            if (input.Selected != 0)
            {
                Equip((WeaponId)(input.Selected - 1));
            }
            else if (input.Wheel != 0)
            {
                WeaponId from = _cycle.Current.Id;

                if (_queuedSlot > 0)
                {
                    from = (WeaponId)(_queuedSlot - 1);
                }

                Equip(_cycle.Kit.GetNextOwned(from, input.Wheel));
            }
            else if (_queuedSlot > 0 && _cycle.IsAttacking() == false)
            {
                Equip((WeaponId)(_queuedSlot - 1));
            }

            if (_queuedSlot > 0)
            {
                return;
            }

            Weapon gun = _cycle.Current;

            if (gun.IsAutomatic && input.IsHeld == false && _request == WeaponMotion.Fire)
            {
                _buffer = 0;
            }

            if (input.IsReload && gun.IsMelee == false && _cycle.Action != WeaponMotion.Reload)
            {
                _isReloadPending = gun.GetLoadAmount(_session.Player.Pack) > 0;
            }

            if (input.IsBash || input.IsPressed && gun.Loaded > 0)
            {
                _isReloadPending = false;
            }

            if (_isReloadPending && _cycle.Action == WeaponMotion.Ready)
            {
                _isReloadPending = false;

                if (_cycle.TryReload(Random.value))
                {
                    _audio.Play("cloth2", .23f, 1.07f, Bus.Guns);
                    _buffer = 0;
                }
            }

            if (input.IsBash)
            {
                Buffer(WeaponMotion.Shove);
            }
            else if (gun.IsMelee && input.IsHeavy)
            {
                Buffer(WeaponMotion.Heavy);
            }
            else if (gun.IsMelee && input.IsPressed)
            {
                Buffer(WeaponMotion.Quick);
            }
            else if (gun.IsMelee == false && (input.IsPressed || gun.IsAutomatic && input.IsHeld))
            {
                Buffer(WeaponMotion.Fire);
            }

            if (_buffer > 0)
            {
                TryStart(_request);
            }
        }

        public void Equip(WeaponId slot)
        {
            if (_session.Player.Body.IsDown || _cycle.Kit.IsOwned(slot) == false)
            {
                return;
            }

            CancelInput();

            if (slot != _cycle.Current.Id && _cycle.IsAttacking())
            {
                _queuedSlot = (int)slot + 1;
                return;
            }

            if (_cycle.TryEquip(slot))
            {
                _audio.Play("beltHandle1", .49f, Random.Range(.94f, 1.12f), Bus.Guns);
            }
        }

        public void WaitForRelease()
        {
            CancelInput();
            _isWaitingForRelease = true;
        }

        public void CancelInput()
        {
            _buffer = 0;
            _queuedSlot = 0;
            _isReloadPending = false;
        }

        private void Buffer(WeaponMotion action)
        {
            _request = action;
            _buffer = .144f;

            if (_cycle.Current.IsAutomatic)
            {
                _buffer = .048f;
            }
        }

        private bool TryStart(WeaponMotion move)
        {
            if (move == WeaponMotion.Fire)
            {
                if (_cycle.TryFire())
                {
                    _buffer = 0;
                    Fire();
                    return true;
                }

                if (_cycle.Current.Loaded <= 0 && _cycle.Action == WeaponMotion.Ready && _empty <= 0)
                {
                    _empty = .39f;
                    _audio.Play("Empty", .52f, 1, Bus.Guns);
                    _feedback.Tell("Пусто.   R   Перезарядить", 1.14f);
                    _buffer = 0;
                }

                return false;
            }

            if (_cycle.TryStrike(move))
            {
                _buffer = 0;
                _feedback.CountStrike();
                return true;
            }

            if (_session.Player.Body.IsExhausted && _recover <= 0)
            {
                _feedback.Tell("Выдохлись. Дайте рукам отдохнуть", .93f);
                _recover = 1.1f;
            }

            return false;
        }

        private void Swing()
        {
            float pitch = 1.07f;
            float volume = .48f;

            switch (_cycle.Current.Id)
            {
                case WeaponId.Knife:
                    pitch = 1.32f;
                    volume = .39f;
                    break;

                case WeaponId.Hatchet:
                    pitch = .87f;
                    break;

                case WeaponId.Pipe:
                    pitch = .99f;
                    break;
            }

            if (_cycle.Action == WeaponMotion.Heavy)
            {
                pitch *= .85f;
                volume += .13f;
            }
            else if (_cycle.Action == WeaponMotion.Shove)
            {
                pitch = 1.17f;
                volume = .34f;
            }

            _audio.Play("Swing", volume, pitch * Random.Range(.984f, 1.018f), Bus.Guns);
        }

        private void ResolveEvents(CycleEvent signal)
        {
            if (signal == CycleEvent.None)
            {
                return;
            }

            if ((signal & CycleEvent.Swing) != 0)
            {
                Swing();
            }

            if ((signal & CycleEvent.Strike) != 0)
            {
                Strike();
            }

            if ((signal & CycleEvent.Pumped) != 0)
            {
                _effects.Eject(_pose.GetEjectionPoint(), true);
                _audio.Play("Pump", .78f, .98f, Bus.Guns);
            }

            if ((signal & CycleEvent.Withdraw) != 0)
            {
                _audio.Play("MagazineOut", .53f, .98f, Bus.Guns);
            }

            if ((signal & CycleEvent.Insert) != 0)
            {
                if (_cycle.Current.Id == WeaponId.Pump)
                {
                    _audio.Play("Shell", .61f, Random.Range(.994f, 1.078f), Bus.Guns);
                }
                else
                {
                    _audio.Play("MagazineIn", .62f, 1.05f, Bus.Guns);
                }
            }

            if ((signal & CycleEvent.Chamber) != 0)
            {
                _audio.Play("Ready", .49f, 1, Bus.Guns);
            }

            if ((signal & CycleEvent.Dropped) != 0)
            {
                _stock.DropMagazine(_cycle.Current, _cycle.Dropped, _motor.Position);
                _feedback.Tell("Не удержал магазин. Подберите его под ногами", 3);
            }
        }
    }
}
