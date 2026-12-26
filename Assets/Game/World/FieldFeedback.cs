using UnityEngine;

namespace Landing.World
{
    public class FieldFeedback
    {
        private const float Decay = 80;
        private readonly NoiseTrace[] _traces = new NoiseTrace[12];

        public string Message { get; private set; }
        public string Line { get; private set; }
        public float Notice { get; private set; }
        public float Speech { get; private set; }
        public float Hit { get; private set; }
        public float Shock { get; private set; }
        public float Resting { get; private set; }
        public bool IsKill { get; private set; }
        public bool IsWeak { get; private set; }
        public int Damage { get; private set; }
        public int Targets { get; private set; }
        public int Record { get; private set; }
        public int ShotCount { get; private set; }
        public int Strikes { get; private set; }
        public int Connections { get; private set; }

        public void Say(string line, float seconds = 3.2f)
        {
            Speech = seconds;
            Line = line;
        }

        public void Tell(string line, float seconds = 2)
        {
            Notice = seconds;
            Message = line;
        }

        public void Hear(Vector3 point, float radius)
        {
            int weakest = 0;

            for (int i = 0; i < _traces.Length; i++)
            {
                if (_traces[i].Radius <= 0)
                {
                    weakest = i;
                    break;
                }

                if (_traces[i].Radius < _traces[weakest].Radius)
                {
                    weakest = i;
                }
            }

            if (radius > _traces[weakest].Radius)
            {
                _traces[weakest] = new NoiseTrace(point, radius);
            }
        }

        public bool TryListen(Vector3 position, out NoiseTrace heard)
        {
            heard = default;
            float strongest = 0;

            foreach (NoiseTrace trace in _traces)
            {
                if (trace.Radius <= strongest)
                {
                    continue;
                }

                float energy = trace.Radius - Vector3.Distance(position, trace.Point);

                if (energy > strongest)
                {
                    strongest = energy;
                    heard = trace;
                }
            }

            return strongest > 0;
        }

        public void Mark(float amount, bool isWeak, bool isKill, bool isTarget = false)
        {
            if (Hit > .177f)
            {
                Damage += Mathf.RoundToInt(amount);
                isWeak |= IsWeak;
                isKill |= IsKill;
            }
            else
            {
                Connections++;
                Damage = Mathf.RoundToInt(amount);
            }

            Hit = .18f;
            IsWeak = isWeak;
            IsKill = isKill;

            if (isTarget)
            {
                Targets++;
                Record = Mathf.Max(Record, Damage);
            }
        }

        public void CountShot()
        {
            ShotCount++;
        }

        public void CountStrike()
        {
            Strikes++;
        }

        public void ShowDamage()
        {
            Shock = .52f;
        }

        public void ShowRest()
        {
            Resting = 1.5f;
        }

        public void Advance(float dt)
        {
            Hit = Mathf.Max(0, Hit - dt);
            Shock = Mathf.Max(0, Shock - dt);
            Notice = Mathf.Max(0, Notice - dt);
            Resting = Mathf.Max(0, Resting - dt);
            Speech = Mathf.Max(0, Speech - dt);
            for (int i = 0; i < _traces.Length; i++)
            {
                if (_traces[i].Radius > 0)
                {
                    _traces[i].Radius -= dt * Decay;
                }
            }
        }
    }
}
