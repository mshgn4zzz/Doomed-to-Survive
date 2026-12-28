using System.Collections.Generic;
using Landing.Application;
using Landing.Audio;
using Landing.Behaviour;
using Landing.Survival;
using UnityEngine;

namespace Landing.World
{
    public partial class Encounter : System.IDisposable
    {
        public const int MaximumEnemies = 12;
        private readonly List<Threat> _threats = new List<Threat>();
        private readonly List<SoundWave> _waves = new List<SoundWave>();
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
        private float _warningDelay;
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
        public IReadOnlyList<SoundWave> Waves => _waves;

        public bool IsSafe()
        {
            return IsQuiet() && _trial.IsActive() == false;
        }

        public bool IsQuiet()
        {
            return Alive == 0 && _waves.Count == 0;
        }

        public Threat Spawn(Breed kind)
        {
            if (Alive >= MaximumEnemies)
            {
                _feedback.Tell("На полигоне уже двенадцать тварей");
                return null;
            }

            Vector3 start = LocateStart(kind, out string place);
            Threat enemy = Create(kind, start);
            enemy.Mind.Hear(0, 38);
            enemy.LastSeen = _motor.Position;
            _audio.At("Roar", enemy.Position + Vector3.up, .91f, Random.Range(.87f, 1.09f), Bus.Voice);
            _feedback.Tell(_names.GetName(kind) + "   /   " + place, 1.5f);

            return enemy;
        }

        public void Advance(float dt)
        {
            _warningDelay -= dt;
            _quiet -= dt;
            _footfall -= dt;
            AdvanceWaves(dt);

            for (int i = _threats.Count - 1; i >= 0; i--)
            {
                Threat enemy = _threats[i];

                if (enemy.Mind.IsDead == false)
                {
                    Think(enemy, dt);
                }

                enemy.Show(dt);

                if (enemy.TryStep() && _footfall <= 0)
                {
                    _footfall = .075f;

                    _audio.At("Step1", enemy.Position, .48f, Random.Range(.71f, .82f));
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
                enemy.EndRush();
                enemy.Actor.Remove();
            }

            DisposeWaves();
            _threats.Clear();
            _quiet = 0;
            _warningDelay = 0;
            Alive = 0;
        }

        public bool TryShoot(Ray ray, float reach, float damage)
        {
            Threat hit = null;
            Vector3 contact = default;

            foreach (Threat enemy in _threats)
            {
                if (enemy.Mind.IsDead || enemy.Actor.Ink.TryIntersect(ray, reach, out Vector3 spot) == false)
                {
                    continue;
                }

                hit = enemy;
                contact = spot;
                reach = Vector3.Distance(ray.origin, spot);
            }

            return hit != null && Damage(hit, damage, contact, ray.direction, 0, true);
        }

        public bool Damage(Threat enemy, float amount, Vector3 point, Vector3 direction, float impulse,
            bool isPlayer)
        {
            bool isWeak = enemy.IsCritical(point);
            bool isGuarded = enemy.Mind.Pending == AttackKind.Ram && isWeak == false && impulse < 4;
            float vitality = enemy.Mind.Health;

            if (enemy.Mind.Damage(amount, isWeak, impulse) == false)
            {
                return false;
            }

            enemy.LastSeen = _mila.Position;
            enemy.Agitate(3.2f);
            enemy.Pose.Recoil(vitality - enemy.Mind.Health, impulse, isWeak, isGuarded, point, _sight.Eye.right);

            if (isPlayer)
            {
                enemy.LastSeen = _motor.Position;
                _feedback.Mark(vitality - enemy.Mind.Health, isWeak, enemy.Mind.IsDead);
            }

            if (impulse > 0 && enemy.Mind.IsDead == false)
            {
                enemy.Actor.Push(direction, impulse);
            }

            if (isGuarded)
            {
                _effects.Emit("Flash", point, .19f, .091f, -direction * .6f);
                _audio.At("Metal", point, .43f);
            }
            else
            {
                _effects.HitFlesh(point, direction, enemy.Mind.IsDead || impulse >= 5);
            }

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

            if (enemy.Mind.Kind == Breed.Porter)
            {
                _stock.Scatter(enemy.Position, Item.Cloth, 2);
            }
            else
            {
                _stock.Scatter(enemy.Position, Item.Tablets, 1);
            }

            if (Alive == 0 && _session.Mila.Body.IsDown == false)
            {
                _feedback.Say("Подожди. Дай хоть воздух перевести…", 3.2f, VoiceTone.Quiet);
            }

            return true;
        }

        public void Dispose()
        {
            foreach (Threat enemy in _threats)
            {
                enemy.EndRush();
            }

            DisposeWaves();
        }

        private Vector3 LocateStart(Breed kind, out string place)
        {
            if (_trial.IsActive() == false)
            {
                EncounterArea area = _rig.FindArea(_motor.Position);

                if (area != null && area.TryChoose(kind, _motor.Position, _mila.Position, _floor,
                    _threats, out Vector3 start))
                {
                    place = area.Title;
                    return start;
                }
            }

            place = "на площадке";
            Vector3 pad = _rig.PorterSpawn;

            if (kind == Breed.Announcer)
            {
                pad = _rig.AnnouncerSpawn;
            }

            float variation = (_spawn++ % 3 - 1) * .64f;

            if (Alive > 0)
            {
                pad += Vector3.right * variation + Vector3.forward * ((Alive % 3) * .55f);
            }

            if (Vector3.Distance(pad, _motor.Position) < 4)
            {
                pad.z = 14.06f;
            }

            return pad;
        }

        private Threat Create(Breed kind, Vector3 position)
        {
            string frame = "Porter";
            float height = 2.175f;
            float radius = .557f;

            if (kind == Breed.Announcer)
            {
                frame = "Announcer";
                height = 1.88f;
                radius = .38f;
            }

            var actor = new Walker(_names.GetName(kind), FieldRig.MonsterLayer, position, height, radius,
                _floor, _art, frame);
            actor.Ink.ObserveFrom(_sight.Eye);
            var enemy = new Threat(actor, new Predator(kind));
            _threats.Add(enemy);
            Alive++;
            return enemy;
        }

        private void DisposeWaves()
        {
            foreach (SoundWave wave in _waves)
            {
                wave.Dispose();
            }

            _waves.Clear();
        }
    }
}
