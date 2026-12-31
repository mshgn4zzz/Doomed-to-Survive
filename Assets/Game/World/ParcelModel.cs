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
        private readonly Dictionary<Item, Transform> _supplies = new Dictionary<Item, Transform>();

        public ParcelModel(PropLibrary props, Transform holder)
        {
            _props = props;
            _holder = holder;
        }

        public Transform Current { get; private set; }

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
                    return _props.Add(GetName(item), _holder, FieldRig.ModelLayer, true);
            }

            Mesh mesh = Resources.Load<Mesh>("Structures/" + item);
            var centre = new GameObject(item.ToString()).transform;
            centre.SetParent(_holder, false);
            Transform surface = _props.Add(mesh, centre, FieldRig.ModelLayer, true);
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
                    Transform button = _props.Add("Switch", model, FieldRig.ModelLayer, true);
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

            Transform lid = _props.Add(key, model, FieldRig.ModelLayer, true);
            switch (item)
            {
                case Item.Water:
                    lid.localPosition = Vector3.up * .1262f;
                    break;

                case Item.Medkit:
                    lid.localPosition = new Vector3(0, .014f, .052f);
                    break;

                case Item.Milk:
                case Item.Stew:
                    lid.localPosition = Vector3.up * .051f;
                    break;
            }
        }
    }
}
