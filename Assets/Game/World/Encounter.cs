using System.Collections.Generic;
using Landing.Application;
using Landing.Audio;
using Landing.Behaviour;
using Landing.Survival;
using UnityEngine;

namespace Landing.World
{
    public partial class Encounter
    {
        private const int MaximumEnemies = 12;
        private readonly List<Threat> _threats = new List<Threat>();
        private readonly List<WebBolt> _bolts = new List<WebBolt>();
        private readonly WalkSurface _floor;
        private readonly PlayerSight _sight;
        private readonly PlayerMotor _motor;
        private readonly MilaPawn _mila;
        private readonly Soundstage _audio;
        private readonly SoundTimer _voice;
        private readonly FieldRig _rig;
        private readonly Expedition _session;
        private readonly ArtLibrary _art;
        private readonly ImpactPool _effects;
        private readonly FieldFeedback _feedback;
        private readonly LootYard _stock;
        private readonly FieldNames _names;
        private readonly RebuildTrial _trial;
        private float _taunt;
        private float _quiet;
        private float _footfall;
        private int _spawn;

        public Encounter(WalkSurface floor, PlayerSight sight, PlayerMotor motor, MilaPawn mila, Soundstage audio,
            SoundTimer voice, FieldRig rig, Expedition session, ArtLibrary art, ImpactPool effects,
            FieldFeedback feedback, LootYard stock, FieldNames names, RebuildTrial trial)
        {
            _floor = floor;
            _sight = sight;
            _motor = motor;
            _mila = mila;
            _audio = audio;
            _voice = voice;
            _rig = rig;
            _session = session;
            _art = art;
            _effects = effects;
            _feedback = feedback;
            _stock = stock;
            _names = names;
            _trial = trial;
        }

        public IReadOnlyList<Threat> Threats => _threats;
        public int Alive { get; private set; }

        public bool IsSafe()
        {
            return IsQuiet() && _trial.IsActive() == false;
        }

        public bool IsQuiet()
        {
            return Alive == 0 && _bolts.Count == 0;
        }

        public Threat Spawn(Breed kind)
        {
            Vector3 pad = _rig.ButcherSpawn;

            if (kind == Breed.Weaver)
            {
                pad = _rig.WeaverSpawn;
            }

            Vector3 start = pad;
            float variation = (_spawn++ % 3 - 1) * .64f;

            if (Alive > 0)
            {
                start += Vector3.right * variation + Vector3.forward * ((Alive % 3) * .55f);
            }

            if (Vector3.Distance(start, _motor.Position) < 4)
            {
                start.z = 14.06f;
            }

            if (Alive >= MaximumEnemies)
            {
                _feedback.Tell("На полигоне уже двенадцать тварей");
                return null;
            }

            Threat enemy = Create(kind, start);
            enemy.Mind.Hear(0, 38);
            enemy.LastSeen = _motor.Position;
            _audio.At("Roar", enemy.Position + Vector3.up, .91f, Random.Range(.87f, 1.09f), Bus.Voice);
            _feedback.Tell(_names.GetName(kind) + "   /   выход на площадку", 1.8f);

            if (_session.Mila.Body.IsDown == false && _taunt <= 0)
            {
                _taunt = 5;

                if (kind == Breed.Butcher)
                {
                    _feedback.Say("Тесак! Смотри на руку, когда замахнётся.");
                }
                else
                {
                    _feedback.Say("Чёрт, он по нам целится. За стену!");
                }
            }

            return enemy;
        }

        public void Advance(float dt)
        {
            _taunt -= dt;
            _quiet -= dt;
            _footfall -= dt;
            AdvanceBolts(dt);

            for (int i = _threats.Count - 1; i >= 0; i--)
            {
                Threat enemy = _threats[i];

                if (enemy.Mind.IsDead == false)
                {
                    Think(enemy, dt);
                }

                enemy.Show(dt, _sight.Eye);

                if (enemy.TryStep() && _footfall <= 0)
                {
                    _footfall = .075f;

                    if (enemy.Mind.Kind == Breed.Weaver)
                    {
                        _audio.At("Wood", enemy.Position, .38f, Random.Range(1.25f, 1.43f));
                    }
                    else
                    {
                        _audio.At("Step1", enemy.Position, .48f, Random.Range(.71f, .82f));
                    }
                }

                if (enemy.CorpseTime >= 3.55f)
                {
                    enemy.Actor.Remove();
                    _threats.RemoveAt(i);
                }
            }
        }

        public void Clear()
        {
            foreach (Threat enemy in _threats)
            {
                enemy.Actor.Remove();
            }

            foreach (WebBolt bolt in _bolts)
            {
                bolt.Remove();
            }

            _threats.Clear();
            _bolts.Clear();
            _quiet = 0;
            _taunt = 0;
            Alive = 0;
        }

        public Threat Find(Collider hit)
        {
            foreach (Threat enemy in _threats)
            {
                if (enemy.Actor.Body == hit && enemy.Mind.IsDead == false)
                {
                    return enemy;
                }
            }

            return null;
        }

        public bool Damage(Threat enemy, float amount, Vector3 point, Vector3 direction, float impulse,
            bool isPlayer)
        {
            bool isWeak = enemy.IsCritical(point);
            float vitality = enemy.Mind.Health;

            if (enemy.Mind.Damage(amount, isWeak, impulse) == false)
            {
                return false;
            }

            enemy.LastSeen = _mila.Position;
            enemy.Agitate(3.2f);

            if (isPlayer)
            {
                enemy.LastSeen = _motor.Position;
                _feedback.Mark(vitality - enemy.Mind.Health, isWeak, enemy.Mind.IsDead);
            }

            if (impulse > 0 && enemy.Mind.IsDead == false)
            {
                enemy.Actor.Push(direction, impulse);
            }

            _effects.HitFlesh(point, direction, enemy.Mind.IsDead || impulse >= 5);

            if (enemy.Mind.IsDead == false)
            {
                if (_quiet <= 0)
                {
                    _audio.At("Thud", point, .46f, Random.Range(.83f, 1.13f));
                    _quiet = .08f;
                }

                return true;
            }

            _session.RegisterKill();
            Alive--;
            enemy.Actor.Stop();
            enemy.Actor.Body.enabled = false;
            _audio.At("Death", point, .72f, Random.Range(.82f, 1.12f), Bus.Voice);

            if (enemy.Mind.Kind == Breed.Butcher)
            {
                _stock.Scatter(enemy.Position, Item.Cloth, 2);
            }
            else
            {
                _stock.Scatter(enemy.Position, Item.Tablets, 1);
            }

            if (Alive == 0 && _session.Mila.Body.IsDown == false)
            {
                _feedback.Say("Подожди. Дай хоть воздух перевести…");
            }

            return true;
        }

        private Threat Create(Breed kind, Vector3 position)
        {
            string frame = "Zina";
            float height = 2.175f;
            float radius = .5f;

            if (kind == Breed.Weaver)
            {
                frame = "Weaver";
                height = 1.73f;
                radius = .563f;
            }

            var actor = new Walker(_names.GetName(kind), FieldRig.MonsterLayer, position, height, radius,
                _floor, _art, frame);
            var enemy = new Threat(actor, new Predator(kind));
            _threats.Add(enemy);
            Alive++;
            return enemy;
        }

        private void AdvanceBolts(float dt)
        {
            for (int i = _bolts.Count - 1; i >= 0; i--)
            {
                WebBolt bolt = _bolts[i];

                if (bolt.TryLand(dt, out RaycastHit hit))
                {
                    _effects.Emit("Web", hit.point, 1.03f, .73f, Vector3.up * .02f);
                    _audio.At("Slap", hit.point, .66f, .83f);
                    ApplyImpact(hit.collider, 9.5f, 3.95f, 6.42f, 0);
                }

                if (bolt.IsExpired)
                {
                    bolt.Remove();
                    _bolts.RemoveAt(i);
                }
            }
        }
    }
}
