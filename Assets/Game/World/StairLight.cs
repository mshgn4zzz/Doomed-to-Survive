using System;
using UnityEngine;

namespace Landing.World
{
    [Serializable]
    public class StairLight
    {
        [SerializeField] private Transform _mount;
        [SerializeField] private Transform _lever;
        [SerializeField] private Transform _fixture;
        [SerializeField] private bool _isReceiver;

        public Transform Mount => _mount;
        public Transform Fixture => _fixture;
        public Transform Lever => _lever;
        public bool IsReceiver => _isReceiver;
        public bool IsLit => _fixture.gameObject.activeSelf;

        public void Restore()
        {
            if (_mount == null || _lever == null || _fixture == null)
            {
                throw new MissingReferenceException("Check the breaker, handle and landing light bindings.");
            }

            SetPower(true);
        }

        public void SetPower(bool isOn)
        {
            const float Travel = 39;
            float angle = -Travel;

            if (isOn)
            {
                angle = Travel;
            }

            if (_isReceiver)
            {
                _lever.localRotation = Quaternion.Euler(0, 0, angle);
            }
            else
            {
                _lever.localRotation = Quaternion.Euler(angle, 0, 0);
            }

            _fixture.gameObject.SetActive(isOn);
        }
    }
}
