using System;
using Landing.Audio;
using UnityEngine;

namespace Landing.World
{
    public class RattleRack : IDisposable
    {
        private const int Capacity = 7;
        private readonly RattleFlight[] _flights = new RattleFlight[Capacity];
        private readonly Transform _root;
        private int _next;

        public RattleRack(PropLibrary library, FieldFeedback feedback, Soundstage audio)
        {
            _root = new GameObject("Loose tins").transform;

            for (int i = 0; i < _flights.Length; i++)
            {
                Transform can = library.Add("Rattle", _root, 0);
                _flights[i] = new RattleFlight(can, feedback, audio);
            }
        }

        public RattleFlight Latest { get; private set; }
        public int Throws { get; private set; }

        public void Toss(Transform eye)
        {
            Latest = _flights[_next];
            Latest.Throw(eye);
            _next = (_next + 1) % _flights.Length;
            Throws++;
        }

        public void Advance(float dt)
        {
            foreach (RattleFlight flight in _flights)
            {
                flight.Advance(dt);
            }
        }

        public void Reset()
        {
            foreach (RattleFlight flight in _flights)
            {
                flight.Stop();
            }

            _next = 0;
            Latest = null;
            Throws = 0;
        }

        public void Dispose()
        {
            if (_root != null)
            {
                UnityEngine.Object.Destroy(_root.gameObject);
            }
        }
    }
}
