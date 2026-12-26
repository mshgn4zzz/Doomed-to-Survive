using UnityEngine;
using UnityEngine.AI;

namespace Landing.World
{
    public class ShiftingPanel
    {
        private const int ActorMask = 1 << FieldRig.PlayerLayer | 1 << FieldRig.PartnerLayer |
            1 << FieldRig.MonsterLayer | 1 << FieldRig.LootLayer;
        private readonly Transform _root;
        private readonly Transform _graphic;
        private readonly Light _lamp;
        private readonly BoxCollider _block;
        private readonly NavMeshObstacle _obstacle;
        private readonly Vector3 _size;
        private float _travel;
        private float _target;
        private float _delay;

        public ShiftingPanel(PanelGeometry geometry, int number)
        {
            _root = new GameObject("Самострой " + number).transform;
            _root.gameObject.SetActive(false);
            _size = new Vector3(PanelGeometry.Width, PanelGeometry.Height, PanelGeometry.Depth);
            _block = _root.gameObject.AddComponent<BoxCollider>();
            _block.size = _size;
            _block.center = Vector3.up * (_size.y * .5f);
            _obstacle = _root.gameObject.AddComponent<NavMeshObstacle>();
            _obstacle.shape = NavMeshObstacleShape.Box;
            _obstacle.size = _size;
            _obstacle.center = _block.center;
            _obstacle.carving = true;
            _obstacle.carveOnlyStationary = false;
            _obstacle.carvingTimeToStationary = 0;
            _graphic = new GameObject("№ 9", typeof(MeshFilter), typeof(MeshRenderer)).transform;
            _graphic.SetParent(_root, false);
            _graphic.GetComponent<MeshFilter>().sharedMesh = geometry.Mesh;
            _graphic.GetComponent<MeshRenderer>().sharedMaterials = new[] { geometry.Door, geometry.Meters };
            _lamp = new GameObject("Лампа").AddComponent<Light>();
            _lamp.transform.SetParent(_graphic, false);
            _lamp.transform.localPosition = new Vector3(-.15f, 2.92f, -.62f);
            _lamp.color = new Color(1, .61f, .23f);
            _lamp.range = 5.7f;
            _lamp.type = LightType.Point;
            _lamp.shadows = LightShadows.None;
        }

        public bool IsPresent => _root.gameObject.activeSelf;
        public Vector3 Position => _root.position;

        public bool TryRaise(Vector3 at, float yaw)
        {
            Quaternion rotation = Quaternion.Euler(0, yaw, 0);
            Vector3 centre = at + _block.center;
            Vector3 extents = _size * .5f + new Vector3(.21f, 0, .28f);

            if (Physics.CheckBox(centre, extents, rotation, ActorMask, QueryTriggerInteraction.Collide))
            {
                return false;
            }

            _root.SetPositionAndRotation(at, rotation);
            _travel = 0;
            _target = 1;
            _delay = 0;
            _graphic.localPosition = Vector3.down * _size.y;
            _lamp.intensity = 0;
            _root.gameObject.SetActive(true);
            UpdateCollision(true);
            return true;
        }

        public void Lower()
        {
            _target = 0;
        }

        public void Hide()
        {
            _root.gameObject.SetActive(false);
        }

        public void Advance(float dt)
        {
            if (IsPresent == false)
            {
                return;
            }

            _delay += dt;
            _travel = Mathf.MoveTowards(_travel, _target, 1.26f * dt);
            float rise = Mathf.SmoothStep(0, 1, _travel);
            _graphic.localPosition = Vector3.down * ((1 - rise) * _size.y);
            float spark = 1 + .052f * Mathf.Sin(_delay * 39 + _root.position.x);
            _lamp.intensity = 5.6f * rise * spark;

            if (_target <= 0 && _travel <= .17f)
            {
                UpdateCollision(false);

                if (_travel <= 0)
                {
                    Hide();
                }
            }
        }

        private void UpdateCollision(bool isSolid)
        {
            _block.enabled = isSolid;
            _obstacle.enabled = isSolid;
        }
    }
}
