using Landing.Survival;
using UnityEngine;

namespace Landing.World
{
    public class ServingSpoon
    {
        private readonly PropLibrary _props;
        private readonly Transform _stage;
        private Transform _spoon;
        private Transform _stew;
        private Transform _soup;

        public ServingSpoon(PropLibrary props, Transform stage)
        {
            _props = props;
            _stage = stage;
        }

        public void Show(Item meal, ParcelAct act)
        {
            if (act.IsScooping == false)
            {
                Hide();
                return;
            }

            if (_spoon == null)
            {
                _spoon = Create("DiningSpoon", _stage);
                _stew = Create("StewBite", _spoon);
                _soup = Create("SoupBite", _spoon);
            }

            _spoon.gameObject.SetActive(true);
            _stew.gameObject.SetActive(act.IsLoaded && meal == Item.Stew);
            _soup.gameObject.SetActive(act.IsLoaded && meal == Item.Broth);
            _spoon.SetLocalPositionAndRotation(act.Spoon.position, act.Spoon.rotation);
        }

        public void Hide()
        {
            if (_spoon != null && _spoon.gameObject.activeSelf)
            {
                _spoon.gameObject.SetActive(false);
            }
        }

        private Transform Create(string key, Transform root)
        {
            Transform part = _props.Add(key, root, FieldRig.PartnerLayer);
            part.GetComponent<MeshRenderer>().sharedMaterial = _props.Passing;
            return part;
        }
    }
}
