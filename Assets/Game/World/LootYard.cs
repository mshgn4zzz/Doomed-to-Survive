using System.Collections.Generic;
using Landing.Audio;
using Landing.Combat;
using Landing.Survival;
using UnityEngine;

namespace Landing.World
{
    public class LootYard
    {
        private readonly List<SupplyPoint> _points = new List<SupplyPoint>();
        private readonly Dictionary<Collider, SupplyPoint> _index = new Dictionary<Collider, SupplyPoint>();
        private readonly StructureLibrary _structures;
        private readonly Soundstage _audio;
        private readonly PlayerSight _sight;
        private readonly Transform _root;
        private readonly PropLibrary _props;

        public LootYard(StructureLibrary structures, PlayerSight sight, PropLibrary props,
            FieldRig rig, Soundstage audio)
        {
            _structures = structures;
            _audio = audio;
            _sight = sight;
            _props = props;
            _root = new GameObject("Renewable stock").transform;
            PlaceStock();

            foreach (StairLight breaker in rig.Breakers)
            {
                AddBreaker(breaker);
            }
        }

        public IReadOnlyList<SupplyPoint> Points => _points;
        public Vector3 RestPoint { get; } = new Vector3(2.71f, .05f, -12.64f);

        public void Advance(float dt)
        {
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

                point.Advance(dt);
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
                AddItem(new Vector3(4.01f, .985f, z), items[i], 3, 9.5f, false, 90);
                AddItem(new Vector3(4.4f, 1.524f, z), items[i + 6], 2, 12, false, 90);
            }

            AddItem(new Vector3(-14.53f, .971f, -3.4f), Item.PistolRounds, 24, 4, false);
            AddItem(new Vector3(-11.46f, .971f, -3.4f), Item.RifleRounds, 60, 4, false);
            AddItem(new Vector3(-8.54f, .971f, -3.4f), Item.Shells, 12, 4, false);
            AddItem(new Vector3(-3.33f, 1.184f, 1.72f), Item.Bandage, 2, 23, true);
            AddItem(new Vector3(3.2f, .003f, 1.79f), Item.Water, 2, 19, true);
            AddItem(new Vector3(-2.2f, .003f, 6.96f), Item.PistolRounds, 16, 16, true);
            AddItem(new Vector3(-6.98f, .003f, -.61f), Item.Stew, 1, 21, true);
            AddItem(new Vector3(7.86f, .003f, -4.18f), Item.Scrap, 3, 20, true);
            AddItem(new Vector3(-5.4f, .003f, -.34f), Item.RifleRounds, 24, 19, true);
            AddItem(new Vector3(5.36f, .003f, 4.29f), Item.Shells, 5, 17, true);
            AddItem(new Vector3(-4.05f, .003f, -4.28f), Item.Bandage, 2, 21, true);
            AddItem(new Vector3(3.44f, .003f, 8.6f), Item.PistolRounds, 14, 17, true);
            AddItem(new Vector3(-9.01f, .846f, -11.85f), Item.Medkit, 1, 25, true);
            AddItem(new Vector3(8.83f, .846f, -11.9f), Item.Milk, 1, 22, true);
            AddItem(new Vector3(4.36f, .003f, 15.15f), Item.Tape, 1, 21, true);
            AddItem(new Vector3(-8.183f, 3.859f, -23.989f), Item.Water, 1, 38, true, -13);
            AddItem(new Vector3(-3.334f, 3.089f, -24.193f), Item.Bandage, 1, 46, true, 26);
            AddItem(new Vector3(-8.012f, 3.932f, -15.816f), Item.Tablets, 1, 45, true, -57);
            AddItem(new Vector3(-.801f, 1.558f, -24.004f), Item.PistolRounds, 8, 41, true, -7);
            AddFixture(new Vector3(2.669f, .693f, -13.49f), Station.Rest, "Bedroll", 180, 0);
            AddFixture(new Vector3(-2.91f, 1.09f, -13.72f), Station.Clinic, "Medkit", 180, 0);
            AddFixture(new Vector3(1.924f, 1.185f, -4.46f), Station.Porter, "Porter", 0, 0);
            AddFixture(new Vector3(2.4f, 1.185f, -4.46f), Station.Pair, "Pair", 0, 0);
            AddFixture(new Vector3(2.883f, 1.185f, -4.46f), Station.Announcer, "Announcer", 0, 0);
        }

        private void AddBreaker(StairLight breaker)
        {
            breaker.Restore();
            Transform mount = breaker.Mount;
            BoxCollider collider = CreateHitbox(mount.position - mount.forward * .124f);
            collider.size = new Vector3(.37f, .43f, .258f);
            collider.transform.rotation = mount.rotation;

            if (breaker.IsReceiver)
            {
                _audio.AttachLoop(breaker.Fixture, "Snow", .113f, 4.93f);
                collider.size = new Vector3(.91f, .673f, .18f);
                collider.center = new Vector3(-.318f, -.151f, .041f);
            }

            var point = new SupplyPoint(mount, collider, _structures.Plain, _structures.Accent, 0)
            {
                Station = Station.Breaker,
                Breaker = breaker
            };

            Register(point);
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

        private void AddItem(Vector3 at, Item item, int count, float delay, bool isShared, float angle = 0)
        {
            SupplyPoint point = AddFixture(at, Station.Supplies, item.ToString(), angle, delay);
            point.Item = item;
            point.Amount = count;
            point.IsShared = isShared;
        }

        private SupplyPoint AddFixture(Vector3 at, Station kind, string key, float angle, float delay)
        {
            float anchor = .195f;
            float size = 1;

            switch (kind)
            {
                case Station.Rest:
                    size = 1.41f;
                    anchor = .243f;
                    break;

                case Station.Clinic:
                    size = 1.88f;
                    break;

                case Station.Porter:
                case Station.Pair:
                case Station.Announcer:
                    anchor = .224f;
                    break;
            }

            BoxCollider collider = CreateHitbox(at + Vector3.up * anchor);
            collider.size = new Vector3(.45f, .47f, .457f);

            if (kind == Station.Rest || kind == Station.Clinic)
            {
                collider.size = new Vector3(.86f, .655f, .694f);
            }

            Transform model = _structures.Install(key, collider.transform, FieldRig.LootLayer);
            model.localPosition = Vector3.down * anchor;
            model.localScale = Vector3.one * size;
            model.localRotation = Quaternion.Euler(0, angle, 0);
            var point = new SupplyPoint(model, collider, _structures.Plain, _structures.Accent, delay)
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
