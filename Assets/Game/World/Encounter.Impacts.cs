using Landing.Audio;
using Landing.Behaviour;
using Landing.Survival;
using UnityEngine;

namespace Landing.World
{
    public partial class Encounter
    {
        private void StrikeArc(Threat enemy)
        {
            enemy.Swing();
            _audio.At("Swing", enemy.GetEyes(), .89f, .71f);
            TryHitWithHook(enemy, _motor.Position, false);
            TryHitWithHook(enemy, _mila.Position, true);
        }

        private bool TryHitWithHook(Threat enemy, Vector3 feet, bool isPartner)
        {
            Vector3 offset = feet - enemy.Position;
            Vector3 axis = Vector3.ProjectOnPlane(offset, Vector3.up).normalized;
            float alignment = Vector3.Dot(axis, enemy.HookAxis);

            if (enemy.Mind.CanReachWithHook(offset.magnitude, alignment, offset.y) == false ||
                _floor.HasView(enemy.Position + Vector3.up * 1.24f, feet + Vector3.up * 1.13f) == false ||
                TryHit(isPartner, Predator.HookDamage, .29f, 3.5f) == false)
            {
                return false;
            }

            _audio.At("Thud", feet + Vector3.up, .91f, .78f);

            if (isPartner)
            {
                _mila.Actor.Push(axis, 6.4f);
                return true;
            }

            _motor.Push(axis);
            return true;
        }

        private void AdvanceRush(Threat enemy, float dt)
        {
            RushLane lane = enemy.Lane;
            lane.Advance(dt);

            if (lane.TryPass(false, _motor.Position) && TryHit(false, 29, 0, 4))
            {
                _motor.Push(lane.Direction);
                _audio.At("Thud", _motor.Position, .87f, .73f);
            }

            if (lane.TryPass(true, _mila.Position) && TryHit(true, 29, 0, 4))
            {
                _mila.Actor.Push(lane.Direction, 8.6f);
                _audio.At("Thud", _mila.Position, .87f, .73f);
            }

            if (lane.IsComplete == false)
            {
                return;
            }

            if (lane.IsBlocked)
            {
                Vector3 point = enemy.Position + Vector3.up * .87f;
                _audio.At("impactWood_heavy_002", point, .74f, .71f);
                _effects.Emit("Dust", point, 1.28f, .59f, Vector3.up * .76f);
            }

            enemy.Mind.FinishRush(lane.IsBlocked);
            enemy.EndRush();
        }

        private void AdvanceWaves(float dt)
        {
            for (int i = _waves.Count - 1; i >= 0; i--)
            {
                SoundWave wave = _waves[i];
                wave.Advance(dt);

                if (wave.TryPass(false, _motor.Position))
                {
                    ApplyPulse(false, _session.Player.Body);
                }

                if (wave.TryPass(true, _mila.GetFeet()))
                {
                    ApplyPulse(true, _session.Mila.Body);
                }

                if (wave.IsExpired)
                {
                    wave.Dispose();
                    _waves.RemoveAt(i);
                }
            }
        }

        private void ApplyPulse(bool isPartner, Vitals body)
        {
            if (TryHit(isPartner, PulseFront.Damage, .78f, 0))
            {
                body.DrainStamina(PulseFront.StaminaCost);
            }
        }

        private bool TryHit(bool isPartner, float damage, float stun, float bleed)
        {
            if (isPartner)
            {
                if (_mila.TryDamage(damage, stun, 0, bleed) == false)
                {
                    return false;
                }

                if (bleed > 0)
                {
                    _effects.HitFlesh(_mila.GetChest(), Vector3.up, false);
                }

                _voice.Voice("Breath", _mila.Position, .52f, 1.14f);
                return true;
            }

            if (_session.Player.Body.Hurt(damage, stun, 0, bleed) == false)
            {
                return false;
            }

            _sight.Shake(1.13f);
            _feedback.ShowDamage();
            _audio.Play("Pain", .51f, Random.Range(.85f, 1.08f), Bus.Voice);
            return true;
        }
    }
}
