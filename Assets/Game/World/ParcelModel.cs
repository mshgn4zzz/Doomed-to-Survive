using System;
using System.Collections.Generic;
using Landing.Survival;
using UnityEngine;

namespace Landing.World
{
    public class ParcelModel
    {
        private readonly PropLibrary _props;
        private readonly Transform _holder;
        private readonly bool _isHeld;
        private readonly int _layer;
        private readonly Dictionary<Item, Transform> _supplies = new Dictionary<Item, Transform>();

        public ParcelModel(PropLibrary props, Transform holder, bool isHeld)
        {
            _props = props;
            _holder = holder;
            _isHeld = isHeld;
            _layer = FieldRig.PartnerLayer;

            if (isHeld)
            {
                _layer = FieldRig.ModelLayer;
            }
        }

        public Transform Current { get; private set; }
        public Transform Lid { get; private set; }

        public Transform Show(Item item, Vector3 position, Quaternion spin, float scale = 1)
        {
            if (_supplies.TryGetValue(item, out Transform model) == false)
            {
                model = Create(item);
                _supplies.Add(item, model);
                AddTop(model, item);
            }

            if (Current != model)
            {
                Hide();
                Current = model;
                if (model.childCount > 0 && (item == Item.Stew || item == Item.Water || item == Item.Milk ||
                    item == Item.Medkit))
                {
                    Lid = model.GetChild(0);
                    ResetLid(item);
                }

                model.gameObject.SetActive(true);
            }

            model.SetLocalPositionAndRotation(position, spin);
            model.localScale = Vector3.one * scale;
            return model;
        }

        public void Hide()
        {
            if (Current != null)
            {
                Current.gameObject.SetActive(false);
                Current = null;
                Lid = null;
            }
        }

        private Transform Create(Item item)
        {
            float scale = 1;
            switch (item)
            {
                case Item.Scrap:
                    scale = .393f;
                    break;

                case Item.Cloth:
                    scale = .61f;
                    break;

                case Item.Tape:
                    scale = .476f;
                    break;

                case Item.RawWater:
                    scale = .793f;
                    break;

                case Item.Filter:
                    scale = .643f;
                    break;

                default:
                    return _props.Add(GetName(item), _holder, _layer, _isHeld);
            }

            Mesh mesh = Resources.Load<Mesh>("Structures/" + item);
            var centre = new GameObject(item.ToString()).transform;
            centre.SetParent(_holder, false);
            Transform surface = _props.Add(mesh, centre, _layer, _isHeld);
            surface.localPosition = -mesh.bounds.center * scale;
            surface.localScale = Vector3.one * scale;
            return centre;
        }

        private string GetName(Item item)
        {
            switch (item)
            {
                case Item.Bandage:
                    return "BandageRoll";

                case Item.Medkit:
                    return "MedicineBox";

                case Item.Bedroll:
                    return "SleepingRoll";

                case Item.Dressing:
                    return "DressingRoll";

                case Item.Lamp:
                    return "PocketTorch";

                case Item.Rattle:
                    return "Rattle";

                case Item.Tablets:
                    return "Blister";

                case Item.PistolRounds:
                    return "PistolBox";

                case Item.RifleRounds:
                    return "RifleBox";

                case Item.Shells:
                    return "PumpBox";

                case Item.Broth:
                    return "BrothCup";

                case Item.SweetDrink:
                    return "SweetCup";

                case Item.Milk:
                    return "MilkTin";

                case Item.Water:
                    return "WaterBottle";

                case Item.Stew:
                    return "StewTin";

                default:
                    throw new ArgumentOutOfRangeException(nameof(item));
            }
        }

        private void ResetLid(Item item)
        {
            float offset = .051f;

            if (item == Item.Water)
            {
                offset = .1262f;
            }

            Vector3 hinge = Vector3.up * offset;
            if (item == Item.Medkit)
            {
                hinge = new Vector3(0, .014f, .052f);
            }

            Lid.gameObject.SetActive(true);
            Lid.SetLocalPositionAndRotation(hinge, Quaternion.identity);
        }

        private void AddTop(Transform model, Item item)
        {
            string key;

            switch (item)
            {
                case Item.Medkit:
                    key = "MedicineLid";
                    break;

                case Item.Bedroll:
                    key = "RollStraps";
                    break;

                case Item.Lamp:
                    Transform button = _props.Add("Switch", model, _layer, _isHeld);
                    button.localPosition = new Vector3(0, .041f, .018f);
                    return;

                case Item.Milk:
                    key = "MilkTop";
                    break;

                case Item.Water:
                    key = "BottleCap";
                    break;

                case Item.Stew:
                    key = "PullTop";
                    break;

                default:
                    return;
            }

            _props.Add(key, model, _layer, _isHeld);
        }
    }
}
