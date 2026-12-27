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
        private readonly Light _shot;
        private readonly Soundstage _audio;
        private float _glow;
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
            _shot = new GameObject("Flash").AddComponent<Light>();
            _shot.transform.SetParent(root, false);
            _shot.color = new Color(1, .57f, .19f);
            _shot.range = 5;
            _shot.enabled = false;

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
            _glow = Mathf.Max(0, _glow - dt * 15);
            _shot.enabled = _glow > 0;
            _shot.intensity = _glow * 12.5f;
        }

        public void Fire(Vector3 point, bool isPlayer)
        {
            _shot.transform.position = point;
            _shot.enabled = true;
            _shot.intensity = 13;
            _glow = 1;

            if (isPlayer == false)
            {
                Emit("Flash", point, .43f, .074f, Vector3.zero);
                Emit("Smoke", point, .21f, .42f, Vector3.up * .94f);
            }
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
