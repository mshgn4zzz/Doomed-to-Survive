using Landing.Behaviour;
using UnityEngine;

namespace Landing.World
{
    public class ThroatLight
    {
        private const float Warmup = .86f;
        private const float Decay = .43f;
        private readonly PaperActor _actor;
        private readonly Light _light;

        public ThroatLight(PaperActor actor)
        {
            _actor = actor;
            _light = new GameObject("Throat").AddComponent<Light>();
            _light.transform.SetParent(actor.Pivot, false);
            _light.type = LightType.Point;
            _light.range = 2.71f;
            _light.color = new Color(1, .235f, .091f);
            _light.shadows = LightShadows.None;
            _light.enabled = false;
        }

        public void Show(Predator mind, float time, float remaining)
        {
            float strength = 0;
            float beat = .8f + .2f * Mathf.Cos(time * 5.13f);

            if (mind.IsCalling())
            {
                float pressure = Mathf.Clamp01(1 - mind.TimeToStrike / Warmup);
                strength = (.23f + .71f * pressure) * beat;

                if (mind.Pending == AttackKind.Echo && mind.TimeToStrike > .79f)
                {
                    strength = Mathf.InverseLerp(.58f, Predator.EchoPreparation, mind.TimeToStrike);
                }
            }
            else if (mind.State == Tactic.Recover && remaining > 0)
            {
                strength = Mathf.Clamp01(remaining / Decay);
            }

            if (strength <= 0)
            {
                Extinguish();
                return;
            }

            _light.enabled = true;
            _light.transform.position = _actor.GetSightPoint() - Vector3.up * .141f;
            _light.intensity = .84f * strength;
            _actor.IlluminateWound(strength);
        }

        public void Extinguish()
        {
            if (_light.enabled)
            {
                _light.enabled = false;
                _actor.IlluminateWound(0);
            }
        }
    }
}
