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
                model = _props.Add(GetName(item), _holder, _layer, _isHeld);
                _supplies.Add(item, model);
                AddTop(model, item);
            }

            if (Current != model)
            {
                Hide();
                Current = model;
                if (model.childCount > 0)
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

        public float GetBottom(Item item)
        {
            switch (item)
            {
                case Item.Water:
                    return -.106f;

                case Item.Broth:
                case Item.SweetDrink:
                    return -.052f;

                case Item.Milk:
                case Item.Stew:
                    return -.057f;

                default:
                    return -.028f;
            }
        }

        private string GetName(Item item)
        {
            switch (item)
            {
                case Item.Bandage:
                    return "BandageRoll";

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

            Lid.SetLocalPositionAndRotation(Vector3.up * offset, Quaternion.identity);
        }

        private void AddTop(Transform model, Item item)
        {
            string key;

            switch (item)
            {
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
