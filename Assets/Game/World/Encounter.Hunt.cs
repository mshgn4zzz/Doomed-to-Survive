using Landing.Audio;
using Landing.Behaviour;
using UnityEngine;

namespace Landing.World
{
    public partial class Encounter
    {
        private void Think(Threat enemy, float dt)
        {
            Vector3 gaze = enemy.GetEyes();
            Vector3 player = _sight.Eye.position;
            enemy.IsSeen = _floor.HasView(player, gaze);

            if (enemy.Mind.State == Tactic.Rush)
            {
                AdvanceRush(enemy, dt);
                return;
            }

            Vector3 partner = _mila.GetChest();
            float playerRange = Vector3.Distance(_motor.Position, enemy.Position);
            float milaRange = Vector3.Distance(_mila.Position, enemy.Position);
            float vision = 23.8f;

            const float SilentRange = 7.84f;
            float partnerVision = 22;
            bool isAudible = _feedback.TryListen(enemy.Position, out NoiseTrace noise);
            bool isQuiet = (isAudible == false || noise.IsLure || noise.Radius < 4) && enemy.Attention <= 0;

            if (_motor.IsDucked && isQuiet)
            {
                vision = SilentRange;
            }

            if (_mila.IsCrouching && _session.IsHoldingFire && isQuiet)
            {
                partnerVision = SilentRange;
            }

            bool isPlayerSeen = _session.Player.Body.IsDown == false && playerRange <= vision &&
                _floor.HasView(gaze, player);
            bool isMilaSeen = _session.Mila.Body.IsDown == false && milaRange <= partnerVision &&
                _floor.HasView(gaze, partner);
            bool isFocusedOnMila = isMilaSeen && (isPlayerSeen == false || milaRange + 2.8f < playerRange);
            bool isVisible = isPlayerSeen || isMilaSeen;
            bool isAttacking = enemy.Mind.Pending != AttackKind.None;

            if (isAttacking)
            {
                isFocusedOnMila = enemy.IsLockedOnMila;
            }

            Vector3 feet = _motor.Position;
            float range = playerRange;

            if (isFocusedOnMila)
            {
                feet = _mila.Position;
                range = milaRange;
            }

            if (isVisible)
            {
                enemy.LastSeen = feet;
            }
            else if (isAudible)
            {
                float distance = Vector3.Distance(noise.Point, enemy.Position);
                enemy.Mind.Hear(distance, noise.Radius);
                enemy.LastSeen = noise.Point;
            }

            bool isClear = true;

            if (isVisible && isAttacking == false && enemy.Mind.CanStartRush(range))
            {
                Vector3 axis = Vector3.ProjectOnPlane(feet - enemy.Position, Vector3.up).normalized;
                isClear = enemy.Actor.GetClearance(axis, 1.54f) >= 1.18f;
            }

            AttackKind hit = enemy.Mind.Advance(dt, isVisible, range, feet.y - enemy.Position.y, isClear);

            if (isAttacking == false && enemy.Mind.Pending != AttackKind.None)
            {
                enemy.IsLockedOnMila = isFocusedOnMila;
                WarnOfAttack(enemy);

                switch (enemy.Mind.Pending)
                {
                    case AttackKind.Ram:
                        enemy.Brace(_art, feet);
                        _audio.At("Shut", gaze, .77f, .75f);
                        break;

                    case AttackKind.Hook:
                        enemy.DrawBack(feet);
                        _voice.Voice("Rasp", gaze, .96f, .75f);
                        _audio.At("cloth2", gaze, .72f, .67f);
                        break;

                    case AttackKind.Pulse:
                        _voice.Voice("Rasp", gaze, .81f, 1.29f);
                        _audio.At("Latch", gaze, .52f, 1.35f);
                        break;
                }
            }

            if (hit == AttackKind.Ram)
            {
                _audio.At("Swing", gaze, .82f, .78f);
                AdvanceRush(enemy, dt);
                return;
            }

            if (hit == AttackKind.Hook)
            {
                StrikeArc(enemy);
            }

            if (hit == AttackKind.Pulse || hit == AttackKind.Echo)
            {
                float pitch = 1.45f;

                if (hit == AttackKind.Echo)
                {
                    pitch = 1.17f;
                }

                _audio.At("Roar", gaze, .77f, pitch, Bus.Voice);
                _waves.Add(new SoundWave(_art, enemy.Position));

                if (enemy.Mind.Pending == AttackKind.Echo)
                {
                    _audio.At("Rasp", gaze, .72f, 1.24f, Bus.Voice);
                    WarnOfAttack(enemy);
                }
            }

            Navigate(enemy, feet, range);
        }

        private void WarnOfAttack(Threat enemy)
        {
            if (_session.Mila.Body.IsDown || _session.Mila.Body.Stun > 0 ||
                _floor.HasView(_mila.GetChest(), enemy.GetWeakPoint()) == false)
            {
                return;
            }

            if (enemy.Mind.Pending == AttackKind.Echo)
            {
                _feedback.Say("Ещё одна! Прыгай!", 2.3f, VoiceTone.Alarm);
                _warningDelay = 5;
                return;
            }

            if (_warningDelay > 0)
            {
                return;
            }

            _warningDelay = 5;

            switch (enemy.Mind.Pending)
            {
                case AttackKind.Hook:
                    _feedback.Say("Берегись руки!", 2.3f, VoiceTone.Alarm);
                    break;

                case AttackKind.Ram:
                    _feedback.Say("В сторону!", 2.3f, VoiceTone.Alarm);
                    break;

                case AttackKind.Pulse:
                    _feedback.Say("Сейчас заорёт! Прыгай или за стену!", 2.3f, VoiceTone.Alarm);
                    break;
            }
        }

        private void Navigate(Threat enemy, Vector3 position, float distance)
        {
            switch (enemy.Mind.State)
            {
                case Tactic.CheckNoise:
                    enemy.Actor.Move(enemy.LastSeen, 2.33f, .73f);
                    break;

                case Tactic.Chase:
                    float run = 3.56f;

                    if (enemy.Mind.Kind == Breed.Announcer)
                    {
                        run = 4.23f;
                    }

                    float stop = 1.23f;

                    if (Mathf.Abs(position.y - enemy.Position.y) >= PulseFront.Height)
                    {
                        stop = .19f;
                    }

                    enemy.Actor.Move(position, run, stop);
                    break;

                case Tactic.Roam:
                    if ((enemy.Position - enemy.Anchor).sqrMagnitude > 1)
                    {
                        enemy.Actor.Move(enemy.Anchor, 1.28f, .46f);
                        return;
                    }

                    enemy.Actor.Stop();
                    break;

                case Tactic.Recover:
                    if (enemy.Mind.Kind == Breed.Announcer && distance < 6)
                    {
                        Vector3 away = enemy.Position + (enemy.Position - position).normalized * 2.17f;
                        enemy.Actor.Move(away, 3.12f, .21f);
                        return;
                    }

                    enemy.Actor.Stop();
                    break;

                default:
                    enemy.Actor.Stop();
                    break;
            }
        }
    }
}
