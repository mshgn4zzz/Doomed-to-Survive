using System;
using UnityEngine;

namespace Landing.World
{
    public class PlayerAssist : IDisposable
    {
        private readonly Transform _root;

        public PlayerAssist(FieldRig rig, PropLibrary props)
        {
            Transform eye = rig.Camera.transform;
            _root = new GameObject("Player • assist").transform;
            _root.SetParent(eye, false);
            Care = new PairTreatment(props, _root, eye);
            Rescue = new RescueGrip(props, _root, eye);
            Cooking = new PairCooking(props, _root, eye);
        }

        public PairTreatment Care { get; }
        public RescueGrip Rescue { get; }
        public PairCooking Cooking { get; }

        public void Align(Transform partner)
        {
            _root.SetPositionAndRotation(partner.position, partner.rotation);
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
