using System;
using Landing.Application;
using Landing.Combat;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Landing.World
{
    public class PaperHands : IDisposable
    {
        private readonly Expedition _session;
        private readonly PlayerMotor _motor;
        private readonly PlayerSight _sight;
        private readonly PropLibrary _props;
        private readonly Camera _camera;
        private readonly HandProjection _projection;
        private readonly Transform[] _tools;
        private readonly WeaponGrip _hands;
        private readonly Transform _flash;
        private readonly SpriteRenderer _flare;
        private readonly Transform _smoke;
        private readonly SpriteRenderer _vapor;
        private readonly RenderTexture _sheet;
        private readonly Transform _pivot;
        private Transform _slide;
        private Transform _magazine;
        private Transform _current;
        private Vector3 _barrel;
        private Vector3 _smokeOrigin;
        private float _recoil;
        private float _fireTime = 3;
        private float _run;
        private float _block;
        private float _clock;
        private float _down;
        private int _slot = -1;

        public PaperHands(Expedition session, PlayerSight sight, PlayerMotor motor, ArtLibrary art, PropLibrary props,
            FieldRig rig, MilaPawn mila)
        {
            _session = session;
            _sight = sight;
            _motor = motor;
            _props = props;
            _camera = CreateCamera();
            _projection = new HandProjection(rig.Camera, _camera);
            Rack = new PlayerRack(props, _projection);
            Equipment = new HeldSupplies(props, _projection, mila.Poses.Parcel);
            _sheet = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32);
            _sheet.name = "Hand cel";
            _sheet.antiAliasing = 4;
            _sheet.Create();
            _camera.targetTexture = _sheet;
            _pivot = new GameObject("Grip").transform;
            _pivot.SetParent(_camera.transform, false);
            _hands = new WeaponGrip(props, _camera.transform, _pivot);
            _tools = new Transform[session.Arms.Kit.Size];

            for (int i = 0; i < _tools.Length; i++)
            {
                _tools[i] = props.Build((WeaponId)i, _pivot, FieldRig.ModelLayer, true);
                _tools[i].gameObject.SetActive(false);
            }

            _flare = AddLight(art.Get("Flash"));
            _flash = _flare.transform;
            _vapor = AddLight(art.Get("Smoke"));
            _smoke = _vapor.transform;
            _smoke.SetParent(_camera.transform, false);
            Advance(0);
        }

        public RenderTexture Frame => _sheet;
        public Camera Camera => _camera;
        public HeldSupplies Equipment { get; }
        public PlayerRack Rack { get; }

        public Vector3 GetBarrel()
        {
            Vector3 point = _projection.GetWorldPoint(_pivot.TransformPoint(_barrel));

            if (Physics.Linecast(_sight.Eye.position, point, out RaycastHit wall, FieldRig.BuildingMask,
                QueryTriggerInteraction.Ignore))
            {
                return wall.point + wall.normal * .067f;
            }

            return point;
        }

        public Vector3 GetEjectionPoint()
        {
            switch (_session.Arms.Current.Id)
            {
                case WeaponId.Pistol:
                    return _projection.GetWorldPoint(_pivot.TransformPoint(.018f, .118f, .045f));

                case WeaponId.Pump:
                    return _projection.GetWorldPoint(_pivot.TransformPoint(.04f, .095f, .092f));

                default:
                    return _projection.GetWorldPoint(_pivot.TransformPoint(.037f, .11f, .114f));
            }
        }

        public void Shoot()
        {
            _smokeOrigin = _pivot.TransformPoint(_barrel);
            _fireTime = 0;
            _recoil = 1;
            _flash.localRotation = Quaternion.Euler(0, 0, UnityEngine.Random.Range(0f, 360f));
        }

        public void Advance(float dt, FieldInteraction use = null)
        {
            _clock += dt;
            Equipment.Advance(_session, use, dt, _sight, _motor.Energy * Mathf.Sin(_motor.Phase));
            WeaponCycle arms = _session.Arms;
            WeaponId slot = arms.Current.Id;

            if ((int)slot != _slot)
            {
                Equip(slot);
            }

            var pose = new HandPose();
            pose.SetRest(slot);
            float aim = Mathf.SmoothStep(0, 1, _sight.Aim);
            pose = ApplyIdle(pose, aim, dt);
            WeaponPickup pickup = use?.Pickup;
            if (pickup == null || pickup.IsHeld == false)
            {
                pose.SetMotion(arms, _recoil * (1 - .5f * aim));
            }
            else if (slot == WeaponId.Pistol && arms.Current.Loaded == 0)
            {
                pose.Action.z = -.049f;
            }

            if (arms.CanDefend() && arms.Action != WeaponMotion.Reload)
            {
                pose.Left = GripShape.Free;
            }

            pose = Rack.Place(pickup, arms, pose);
            _pivot.localScale = Vector3.one * Rack.Scale;
            _barrel = pose.Muzzle;
            _pivot.localPosition = pose.Position;
            _pivot.localRotation = Quaternion.Euler(pose.Euler);

            if (_slide != null)
            {
                _slide.localPosition = pose.Action;
            }

            if (_magazine != null)
            {
                _magazine.localPosition = pose.Shift;
                _magazine.localRotation = pose.FeedSpin;
                _magazine.gameObject.SetActive(pose.IsMagazineVisible);
            }

            bool isArmed = Equipment.Lowering < .92f && Rack.IsReaching == false && arms.Kit.IsOwned(slot) &&
                (_session.Player.Body.IsDown == false || arms.CanDefend());
            _pivot.gameObject.SetActive(isArmed);
            _hands.Place(pose, arms.Current.IsMelee, isArmed);
            UpdateFlash(pose, dt);
        }

        public void Dispose()
        {
            if (_camera != null)
            {
                _camera.targetTexture = null;
                UnityEngine.Object.Destroy(_camera.gameObject);
            }

            _sheet.Release();
            UnityEngine.Object.Destroy(_sheet);
        }

        private void Equip(WeaponId slot)
        {
            if (_current != null)
            {
                _current.gameObject.SetActive(false);
            }

            _slot = (int)slot;
            _current = _tools[_slot];
            _current.gameObject.SetActive(true);
            _magazine = null;
            _slide = null;
            _recoil = 0;
            _fireTime = 3;

            switch (slot)
            {
                case WeaponId.Pistol:
                    _magazine = _current.Find("Pistol.Mag");
                    _slide = _current.Find("Pistol.Slide");
                    break;

                case WeaponId.Carbine:
                    _magazine = _current.Find("Carbine.Mag");
                    _slide = _current.Find("Carbine.Bolt");
                    break;

                case WeaponId.Pump:
                    _slide = _current.Find("Pump.Guard");
                    _magazine = _current.Find("Pump.Shell");
                    break;
            }
        }

        private HandPose ApplyIdle(HandPose pose, float aim, float dt)
        {
            float pace = _motor.Phase;
            float strength = _motor.Energy;
            float sprint = 0;
            float sink = 0;

            if (_motor.IsRunning)
            {
                sprint = 1;
            }

            if (_session.Player.Body.IsDown)
            {
                sink = 1;
            }

            _run = Mathf.Lerp(_run, sprint, 1 - Mathf.Exp(-11 * dt));
            _block = Mathf.Lerp(_block, _sight.Retreat, 1 - Mathf.Exp(-17 * dt));
            _down = Mathf.MoveTowards(_down, sink, dt * 3);
            float roll = Mathf.Sin(pace) * strength;
            float dip = Mathf.Cos(pace * 2) * strength;
            Vector2 sway = _sight.Sway;
            float breath = Mathf.Sin(_clock * 2.73f);
            pose.Position.x += -.000063f * sway.x + .016f * roll;
            pose.Position.y += dip * .01f + .0034f * breath + .000041f * sway.y - _motor.Impact * .045f;
            pose.Euler += new Vector3(sway.y * .009f, -sway.x * .008f, -sway.x * .014f - roll * 2.3f);
            pose.Euler += new Vector3(13 + dip * 2, -38, 21 + roll * 3) * _run;
            pose.Position += new Vector3(.037f, -.035f, .028f) * _run;
            pose.Euler += new Vector3(27, -14, 12) * _block;
            pose.Position += new Vector3(.019f, .016f, -.051f) * _block;
            pose.Position = Vector3.Lerp(pose.Position, pose.Sight, aim);
            pose.Euler = Vector3.Lerp(pose.Euler, Vector3.zero, aim);
            float brace = _down * (1 - aim);
            pose.Position += new Vector3(.026f, -.012f, -.028f) * brace;
            pose.Euler += new Vector3(1.7f, -2.3f, -7.5f) * brace;
            pose.Position.y -= Equipment.Lowering * .44f;
            pose.Euler.x += Equipment.Lowering * 32;
            return pose;
        }

        private void UpdateFlash(HandPose pose, float dt)
        {
            const float FlashSeconds = .052f;
            _flare.enabled = _fireTime < FlashSeconds;
            _vapor.enabled = _fireTime >= .017f && _fireTime < .374f;

            if (_flare.enabled)
            {
                _flash.localPosition = pose.Muzzle;
                float progress = _fireTime / FlashSeconds;
                float scale = .24f * pose.Weight * (1 - .63f * progress);
                _flash.localScale = Vector3.one * scale;
                _flare.color = new Color(1, .95f, .79f, 1 - progress);
            }

            if (_vapor.enabled)
            {
                Vector3 start = _camera.transform.InverseTransformPoint(_smokeOrigin);
                _vapor.enabled = start.z > .187f;
                _smoke.localPosition = start + new Vector3(.013f, .029f + _fireTime * .34f, _fireTime * .52f);
                _smoke.localRotation = Quaternion.Euler(0, 0, _fireTime * 63);
                _smoke.localScale = Vector3.one * (.117f + _fireTime * .47f);
                _vapor.color = new Color(.93f, .91f, .86f, .29f * (1 - _fireTime / .374f));
            }

            _props.Expose(.995f + .66f * Mathf.Clamp01(1 - _fireTime / .094f));
            _fireTime += dt;
            _recoil *= Mathf.Exp(-17.5f * dt);
        }

        private Camera CreateCamera()
        {
            var camera = new GameObject("Hands • cel camera").AddComponent<Camera>();
            camera.transform.SetParent(_sight.Eye, false);
            camera.nearClipPlane = .033f;
            camera.farClipPlane = 3;
            camera.fieldOfView = 55;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.clear;
            camera.allowHDR = false;
            camera.allowMSAA = true;
            camera.depth = -5;
            camera.cullingMask = 1 << FieldRig.ModelLayer;
            UniversalAdditionalCameraData data = camera.GetUniversalAdditionalCameraData();
            data.renderShadows = false;
            data.renderPostProcessing = false;
            data.requiresDepthTexture = false;
            data.requiresColorTexture = false;
            return camera;
        }

        private SpriteRenderer AddLight(Sprite frame)
        {
            var light = new GameObject(frame.name);
            light.layer = FieldRig.ModelLayer;
            light.transform.SetParent(_pivot, false);
            var paint = light.AddComponent<SpriteRenderer>();
            paint.sprite = frame;
            paint.enabled = false;
            return paint;
        }
    }
}
