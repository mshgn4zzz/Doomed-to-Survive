using Landing.Audio;
using UnityEngine;

namespace Landing.World
{
    public class ImpactPool
    {
        private readonly InkEffect[] _echoes = new InkEffect[52];
        private readonly InkEffect[] _marks = new InkEffect[96];
        private readonly Spill[] _brass = new Spill[24];
        private readonly ArtLibrary _art;
        private readonly Transform _camera;
        private readonly Soundstage _audio;
        private float _lastPing;
        private int _echo;
        private int _mark;
        private int _case;

        public ImpactPool(ArtLibrary art, FieldRig rig, PropLibrary props, Soundstage audio)
        {
            _art = art;
            _camera = rig.Camera.transform;
            _audio = audio;
            var root = new GameObject("Spent brass • dust • wounds").transform;
            PlayerLight = new MuzzleLight(root, "Player • flash");
            PartnerLight = new MuzzleLight(root, "Mila • flash");

            for (int i = 0; i < _echoes.Length; i++)
            {
                _echoes[i] = new InkEffect(root, _camera);
            }

            for (int i = 0; i < _marks.Length; i++)
            {
                _marks[i] = new InkEffect(root, _camera);
            }

            for (int i = 0; i < _brass.Length; i++)
            {
                _brass[i] = new Spill(props, root, audio, i);
            }
        }

        public MuzzleLight PlayerLight { get; }
        public MuzzleLight PartnerLight { get; }

        public void Advance(float dt)
        {
            foreach (InkEffect effect in _echoes)
            {
                effect.Advance(dt);
            }

            foreach (InkEffect effect in _marks)
            {
                effect.Advance(dt);
            }

            foreach (Spill casing in _brass)
            {
                casing.Advance(dt);
            }

            _lastPing -= dt;
            PlayerLight.Advance(dt);
            PartnerLight.Advance(dt);
        }

        public void Fire(MilaFirearm weapon)
        {
            Vector3 point = weapon.Flash.position;
            PartnerLight.Show(point, weapon);
            _echoes[_echo].Show(_art.Get("Flash"), point, .34f, .071f, Vector3.zero, default, weapon.Flash);
            _echo = (_echo + 1) % _echoes.Length;
            Emit("Smoke", point, .18f, .42f, Vector3.up * .74f);
            _brass[_case].Scatter(weapon.Frame, weapon.GetPort(), false);
            _case = (_case + 1) % _brass.Length;
        }

        public void Eject(Vector3 port, bool isShell)
        {
            _brass[_case].Scatter(_camera, port, isShell);
            _case = (_case + 1) % _brass.Length;
        }

        public void HitWall(RaycastHit hit, bool isTarget = false)
        {
            Vector3 point = hit.point;
            Vector3 normal = hit.normal;
            Emit("Dust", point + normal * .097f, .296f, .31f, normal * .63f + Vector3.up * .18f);
            _marks[_mark].Show(_art.Get("Chip"), point + normal * .007f, .118f, 17, Vector3.zero, normal,
                hit.transform);
            _mark = (_mark + 1) % _marks.Length;

            if (_lastPing > 0)
            {
                return;
            }

            _lastPing = .069f;

            if (isTarget)
            {
                _audio.At("Metal", point, .72f, Random.Range(1.12f, 1.23f));
                return;
            }

            _audio.At("Stone", point, .38f, Random.Range(.91f, 1.12f));
        }

        public void HitFlesh(Vector3 point, Vector3 direction, bool isHeavy)
        {
            float size = .48f;

            if (isHeavy)
            {
                size = .91f;
            }

            Emit("Blood", point, size, .24f, direction * .97f);
            Vector3 spill = point + direction * .46f + Random.insideUnitSphere * .37f;

            if (Physics.Raycast(spill, Vector3.down, out RaycastHit contact, 4, FieldRig.BuildingMask))
            {
                _marks[_mark].Show(_art.Get("Blood"), contact.point + contact.normal * .009f, size * 1.1f, 26,
                    Vector3.zero, contact.normal, contact.transform);
                _mark = (_mark + 1) % _marks.Length;
            }
        }

        public void Emit(string frame, Vector3 position, float size, float duration, Vector3 velocity)
        {
            _echoes[_echo].Show(_art.Get(frame), position, size, duration, velocity);
            _echo = (_echo + 1) % _echoes.Length;
        }
    }
}
