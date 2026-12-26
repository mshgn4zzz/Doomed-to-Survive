using System;
using System.Collections.Generic;
using Landing.Audio;
using Landing.Combat;
using Landing.Survival;
using UnityEngine;
using UnityEngine.Sprites;

namespace Landing.World
{
    public class LootYard : IDisposable
    {
        private readonly List<SupplyPoint> _points = new List<SupplyPoint>();
        private readonly Dictionary<Collider, SupplyPoint> _index = new Dictionary<Collider, SupplyPoint>();
        private readonly Material _plain;
        private readonly Material _accent;
        private readonly Soundstage _audio;
        private readonly ArtLibrary _art;
        private readonly PlayerSight _sight;
        private readonly Transform _root;
        private readonly PropLibrary _props;
        private readonly MaterialPropertyBlock _data = new MaterialPropertyBlock();
        private float _time;

        public LootYard(ArtLibrary art, PlayerSight sight, PropLibrary props, FieldRig rig, Soundstage audio)
        {
            _art = art;
            _audio = audio;
            _sight = sight;
            _props = props;
            _root = new GameObject("Renewable stock").transform;
            Shader shader = Resources.Load<Shader>("Paper/Find");

            if (shader == null)
            {
                throw new InvalidOperationException("Missing loot material.");
            }

            _plain = new Material(shader);
            _accent = new Material(shader);
            _accent.SetColor("_Ink", rig.Outline);
            _accent.SetFloat("_Weight", .033f);
            PlaceStock();
        }

        public IReadOnlyList<SupplyPoint> Points => _points;
        public Vector3 RestPoint { get; } = new Vector3(2.71f, .05f, -12.64f);

        public void Advance(float dt)
        {
            _time += dt;

            for (int i = _points.Count - 1; i >= 0; i--)
            {
                SupplyPoint point = _points[i];

                if (point.IsExpired)
                {
                    _index.Remove(point.Target);
                    UnityEngine.Object.Destroy(point.Target.gameObject);
                    _points.RemoveAt(i);
                    continue;
                }

                point.Advance(dt, _time, _sight.Eye.position);
            }
        }

        public SupplyPoint Find(Collider collider)
        {
            if (collider != null && _index.TryGetValue(collider, out SupplyPoint point))
            {
                return point;
            }

            return null;
        }

        public void Scatter(Vector3 position, Item item, int amount)
        {
            if (amount <= 0)
            {
                return;
            }

            if (Physics.Raycast(position + Vector3.up * .32f, Vector3.down, out RaycastHit hit, 3,
                FieldRig.BuildingMask))
            {
                position = hit.point;
            }

            position.y += .22f;
            AddItem(position, item, amount, 0, false);
        }

        public void DropMagazine(Weapon weapon, int amount, Vector3 feet)
        {
            if (amount <= 0 || weapon.IsMelee || weapon.Id == WeaponId.Pump)
            {
                return;
            }

            Vector3 aim = Quaternion.Euler(0, _sight.Yaw, 0) * Vector3.forward;
            Vector3 from = feet + Vector3.up * .32f;
            float distance = .78f;

            if (Physics.SphereCast(from, .18f, aim, out RaycastHit wall, distance, FieldRig.BuildingMask))
            {
                distance = Mathf.Max(.066f, wall.distance - .037f);
            }

            Vector3 at = feet + aim * distance;
            Vector3 release = _sight.Eye.position + aim * Mathf.Min(.31f, distance) - Vector3.up * .34f;

            if (Physics.Raycast(at + Vector3.up * .29f, Vector3.down, out RaycastHit floor, 20, FieldRig.BuildingMask))
            {
                at = floor.point;
            }

            float scale = 1.18f;

            if (weapon.Id == WeaponId.Pistol)
            {
                scale = 1.53f;
            }

            BoxCollider collider = CreateHitbox(at);
            collider.size = new Vector3(.268f, .34f, .348f);
            Transform body = _props.Add(weapon.Id + ".Mag", collider.transform, FieldRig.LootLayer);
            Bounds bounds = body.GetComponent<MeshFilter>().sharedMesh.bounds;
            body.localScale = Vector3.one * scale;
            body.localPosition = -bounds.center * scale;
            at.y += bounds.extents.x * scale + .003f;
            var point = new SupplyPoint(body, collider, _props.World, _props.Selected, 0)
            {
                Station = Station.Supplies,
                Item = weapon.Ammo,
                Amount = amount,
                Drop = new LooseMagazine(collider.transform, _audio, release, at, _sight.Yaw)
            };
            Register(point);
        }

        public void RefillAll()
        {
            foreach (SupplyPoint point in _points)
            {
                point.Refill();
            }
        }

        public void Dispose()
        {
            UnityEngine.Object.Destroy(_plain);
            UnityEngine.Object.Destroy(_accent);
        }

        private void PlaceStock()
        {
            Item[] items =
            {
                Item.Stew, Item.Water, Item.Cloth, Item.Scrap, Item.Tape, Item.Bandage,
                Item.Milk, Item.RawWater, Item.Filter, Item.Tablets, Item.Medkit, Item.Bedroll
            };

            for (int i = 0; i < 6; i++)
            {
                float z = -6.62f - i * 1.047f;
                AddWeapon(new Vector3(-4.076f, 1.307f, z - .083f), (WeaponId)i);
                AddItem(new Vector3(4.01f, 1.203f, z), items[i], 3, 9.5f, false);
                AddItem(new Vector3(4.4f, 1.767f, z), items[i + 6], 2, 12, false);
            }

            AddItem(new Vector3(-14.53f, 1.19f, -3.4f), Item.PistolRounds, 24, 4, false);
            AddItem(new Vector3(-11.46f, 1.19f, -3.4f), Item.RifleRounds, 60, 4, false);
            AddItem(new Vector3(-8.54f, 1.19f, -3.4f), Item.Shells, 12, 4, false);
            AddItem(new Vector3(-3.33f, 1.443f, 1.72f), Item.Bandage, 2, 23, true);
            AddItem(new Vector3(3.2f, .246f, 1.79f), Item.Water, 2, 19, true);
            AddItem(new Vector3(-2.2f, .224f, 6.96f), Item.PistolRounds, 16, 16, true);
            AddItem(new Vector3(-6.98f, .214f, -.61f), Item.Stew, 1, 21, true);
            AddItem(new Vector3(7.86f, .23f, -4.18f), Item.Scrap, 3, 20, true);
            AddItem(new Vector3(-5.4f, .226f, -.34f), Item.RifleRounds, 24, 19, true);
            AddItem(new Vector3(5.36f, .226f, 4.29f), Item.Shells, 5, 17, true);
            AddItem(new Vector3(-4.05f, .238f, -4.28f), Item.Bandage, 2, 21, true);
            AddItem(new Vector3(3.44f, .26f, 8.6f), Item.PistolRounds, 14, 17, true);
            AddItem(new Vector3(-9.01f, 1.118f, -11.85f), Item.Medkit, 1, 25, true);
            AddItem(new Vector3(8.83f, 1.13f, -11.9f), Item.Milk, 1, 22, true);
            AddItem(new Vector3(4.36f, .216f, 15.15f), Item.Tape, 1, 21, true);
            AddIcon(new Vector3(2.61f, 1.053f, -13.49f), Station.Rest, "Rest", .415f);
            AddIcon(new Vector3(-2.91f, 1.354f, -13.79f), Station.Clinic, "Item3", .415f);
            AddIcon(new Vector3(1.924f, 1.445f, -4.46f), Station.Butcher, "Zina", .421f);
            AddIcon(new Vector3(2.4f, 1.445f, -4.46f), Station.Pair, "Warning", .403f);
            AddIcon(new Vector3(2.883f, 1.445f, -4.46f), Station.Weaver, "Weaver", .421f);
        }

        private void AddWeapon(Vector3 position, WeaponId slot)
        {
            BoxCollider collider = CreateHitbox(position);
            collider.size = new Vector3(.38f, .63f, .93f);
            Transform prop = _props.Build(slot, collider.transform, FieldRig.LootLayer, false);
            float scale = 1.28f;

            switch (slot)
            {
                case WeaponId.Pistol:
                    scale = 1.93f;
                    break;

                case WeaponId.Carbine:
                case WeaponId.Pump:
                    scale = 1;
                    break;

                case WeaponId.Pipe:
                    scale = .94f;
                    break;
            }

            prop.localScale = Vector3.one * scale;
            var point = new SupplyPoint(prop, collider, _props.World, _props.Selected, 0)
            {
                Station = Station.Weapon,
                Weapon = slot
            };

            Register(point);
        }

        private void AddItem(Vector3 at, Item item, int count, float delay, bool isShared)
        {
            SupplyPoint point = AddIcon(at, Station.Supplies, "Item" + (int)item, .313f, delay);
            point.Item = item;
            point.Amount = count;
            point.IsShared = isShared;
        }

        private SupplyPoint AddIcon(Vector3 at, Station kind, string key, float height, float delay = 0)
        {
            BoxCollider collider = CreateHitbox(at);
            collider.size = new Vector3(.443f, .455f, .423f);
            var root = new GameObject(key).transform;
            root.SetParent(collider.transform, false);
            var paint = new GameObject("Ink").AddComponent<SpriteRenderer>();
            paint.transform.SetParent(root, false);
            paint.sharedMaterial = _plain;
            paint.sprite = _art.Get(key);
            paint.transform.localScale = Vector3.one * height;
            Vector3 center = paint.sprite.bounds.center;
            paint.transform.localPosition = -center * height;
            _data.SetVector("_Region", DataUtility.GetOuterUV(paint.sprite));
            paint.SetPropertyBlock(_data);
            var point = new SupplyPoint(root, collider, _plain, _accent, delay)
            {
                Station = kind
            };

            Register(point);
            return point;
        }

        private BoxCollider CreateHitbox(Vector3 position)
        {
            var root = new GameObject("Store");
            root.layer = FieldRig.LootLayer;
            root.transform.SetParent(_root, false);
            root.transform.position = position;
            var collider = root.AddComponent<BoxCollider>();
            collider.isTrigger = true;
            return collider;
        }

        private void Register(SupplyPoint point)
        {
            _points.Add(point);
            _index.Add(point.Target, point);
        }
    }
}
