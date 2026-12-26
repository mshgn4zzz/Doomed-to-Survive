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
            Vector3 partner = _mila.GetChest();
            float playerRange = Vector3.Distance(_motor.Position, enemy.Position);
            float milaRange = Vector3.Distance(_mila.Position, enemy.Position);
            float vision = 23.8f;

            const float SilentRange = 7.84f;
            float partnerVision = 22;
            bool isAudible = _feedback.TryListen(enemy.Position, out NoiseTrace noise);
            bool isQuiet = (isAudible == false || noise.Radius < 4) && enemy.Attention <= 0;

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
            enemy.IsSeen = _floor.HasView(player, gaze);
            bool isAttacking = enemy.Mind.Pending != AttackKind.None;

            if (isAttacking)
            {
                isFocusedOnMila = enemy.IsLockedOnMila;
            }

            Vector3 to = player;
            Vector3 feet = _motor.Position;
            float range = playerRange;

            if (isFocusedOnMila)
            {
                to = partner;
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

            AttackKind hit = enemy.Mind.Advance(dt, isVisible, range);

            if (isAttacking == false && enemy.Mind.Pending != AttackKind.None)
            {
                enemy.IsLockedOnMila = isFocusedOnMila;
                enemy.LockedSpot = to;

                if (isFocusedOnMila == false && enemy.Mind.Pending == AttackKind.Sidearm)
                {
                    Vector3 centre = _motor.Position + Vector3.up * _motor.EyeHeight * .74f;

                    if (_floor.HasView(gaze, centre))
                    {
                        enemy.LockedSpot = centre;
                    }
                }

                _voice.Voice("Rasp", gaze, .77f, 1);
            }

            if (hit != AttackKind.None)
            {
                Attack(hit, enemy, range, to);
            }

            Navigate(enemy, feet, range);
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

                    if (enemy.Mind.Kind == Breed.Weaver)
                    {
                        run = 4.23f;
                    }
                    else if (distance < 6.8f && distance > 2.6f)
                    {
                        run = 5.01f;
                    }

                    enemy.Actor.Move(position, run, 1.23f);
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
                    if (enemy.Mind.Kind == Breed.Weaver && distance < 6)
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

        private void Attack(AttackKind kind, Threat attacker, float range, Vector3 current)
        {
            Vector3 from = attacker.GetEyes();
            Vector3 spot = attacker.LockedSpot;
            Vector3 axis = (spot - from).normalized;

            switch (kind)
            {
                case AttackKind.Cleaver:
                    _audio.At("Swing", from, .81f, .76f);
                    Vector3 to = current - from;
                    bool isFacing = Vector3.Dot(to.normalized, axis) > .25f;

                    if (isFacing && range <= 2.24f && _floor.HasView(from, current))
                    {
                        ApplyImpact(attacker.IsLockedOnMila, 26, 0, 0, 7.7f);
                        _audio.At("Cut", current, .75f);
                    }
                    else
                    {
                        _audio.At("Stone", spot, .56f, .8f);
                        _effects.Emit("Dust", attacker.Position + axis, .65f, .41f, Vector3.up * .32f);
                    }

                    break;

                case AttackKind.Web:
                    _audio.At("Slap", from, .62f, 1.14f);
                    _bolts.Add(new WebBolt(_art, from, spot, _sight.Eye));
                    break;

                case AttackKind.Sidearm:
                    _effects.Fire(from + axis * .47f, false);
                    _audio.At("Sidearm", from, .75f, .83f, Bus.Guns);

                    if (Physics.Raycast(from, axis, out RaycastHit hit, 30, FieldRig.HostileMask,
                        QueryTriggerInteraction.Collide))
                    {
                        if (hit.collider.gameObject.layer == 0)
                        {
                            _effects.HitWall(hit);
                        }
                        else
                        {
                            ApplyImpact(hit.collider, 15, 0, 0, 0);
                        }
                    }

                    break;
            }
        }

        private void ApplyImpact(Collider hit, float damage, float web, float poison, float bleed)
        {
            int layer = hit.gameObject.layer;

            if (layer == FieldRig.PlayerLayer || layer == FieldRig.PartnerLayer)
            {
                ApplyImpact(layer == FieldRig.PartnerLayer, damage, web, poison, bleed);
            }
        }

        private void ApplyImpact(bool isPartner, float damage, float web, float poison, float bleed)
        {
            if (isPartner)
            {
                if (_mila.TryDamage(damage, web, poison, bleed))
                {
                    _effects.HitFlesh(_mila.GetChest(), Vector3.up, false);
                    _voice.Voice("Breath", _mila.Position, .52f, 1.14f);
                }

                return;
            }

            if (_session.Player.Body.Hurt(damage, web, poison, bleed))
            {
                _sight.Shake(1.13f);
                _feedback.ShowDamage();
                _audio.Play("Pain", .51f, Random.Range(.85f, 1.08f), Bus.Voice);
            }
        }
    }
}
