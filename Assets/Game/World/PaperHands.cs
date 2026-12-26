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
        private readonly Transform[] _tools;
        private readonly Transform _rightArm;
        private readonly Transform _leftArm;
        private readonly Transform _glove;
        private readonly Transform _support;
        private readonly Transform _openPalm;
        private readonly Transform _flash;
        private readonly SpriteRenderer _flare;
        private readonly Transform _smoke;
        private readonly SpriteRenderer _vapor;
        private readonly RenderTexture _sheet;
        private readonly Transform _pivot;
        private Transform _slide;
        private Transform _magazine;
        private Transform _current;
        private float _recoil;
        private float _fireTime = 3;
        private float _run;
        private float _block;
        private float _clock;
        private float _down;
        private float _reach;
        private float _grab;
        private float _effort;
        private int _slot = -1;

        public PaperHands(Expedition session, PlayerSight sight, PlayerMotor motor, ArtLibrary art, PropLibrary props)
        {
            _session = session;
            _sight = sight;
            _motor = motor;
            _props = props;
            _camera = CreateCamera();
            _sheet = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32);
            _sheet.name = "Hand cel";
            _sheet.antiAliasing = 4;
            _sheet.Create();
            _camera.targetTexture = _sheet;
            _pivot = new GameObject("Grip").transform;
            _pivot.SetParent(_camera.transform, false);
            _leftArm = props.Add("Sleeve", _camera.transform, FieldRig.ModelLayer, true);
            _rightArm = props.Add("Sleeve", _camera.transform, FieldRig.ModelLayer, true);
            _glove = props.Add("Fist", _pivot, FieldRig.ModelLayer, true);
            _support = props.Add("Support", _pivot, FieldRig.ModelLayer, true);
            _openPalm = props.Add("OpenPalm", _camera.transform, FieldRig.ModelLayer, true);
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
            Advance(0);
        }

        public RenderTexture Frame => _sheet;
        public Camera Camera => _camera;

        public void Shoot()
        {
            _fireTime = 0;
            _recoil = 1;
            _flash.localRotation = Quaternion.Euler(0, 0, UnityEngine.Random.Range(0f, 360f));
        }

        public void Advance(float dt, float aid = 0, bool isTaking = false)
        {
            _clock += dt;
            UpdateReach(aid, isTaking, dt);
            WeaponCycle arms = _session.Arms;
            WeaponId slot = arms.Current.Id;

            if ((int)slot != _slot)
            {
                Equip(slot);
            }

            var pose = new HandPose();
            pose.SetRest(slot);
            float aim = Mathf.SmoothStep(0, 1, _sight.Aim);
            ApplyIdle(ref pose, aim, dt);
            pose.SetMotion(arms, _recoil * (1 - .5f * aim));
            _pivot.localPosition = pose.Position;
            _pivot.localRotation = Quaternion.Euler(pose.Euler);
            bool isReaching = _reach > .17f;
            _support.gameObject.SetActive(pose.IsHolding && isReaching == false);
            _openPalm.gameObject.SetActive(isReaching);
            _support.localPosition = pose.Support;

            if (slot == WeaponId.Pistol)
            {
                _support.localRotation = Quaternion.Euler(56, 23, -18);
            }
            else
            {
                _support.localRotation = Quaternion.identity;
            }

            if (_slide != null)
            {
                _slide.localPosition = pose.Action;
            }

            if (_magazine != null)
            {
                _magazine.localPosition = pose.Shift;
                _magazine.gameObject.SetActive(slot != WeaponId.Pump ||
                    arms.Action == WeaponMotion.Reload && arms.GetPhase() > .2f && arms.GetPhase() < .72f);
            }

            _leftArm.gameObject.SetActive(pose.IsHolding || isReaching);

            if (isReaching)
            {
                PlaceSleeve(_leftArm, _openPalm, new Vector3(0, 0, .008f), new Vector3(-.31f, -.41f, -.14f));
            }
            else
            {
                var socket = new Vector3(-.042f, -.059f, -.04f);
                PlaceSleeve(_leftArm, _support, socket, new Vector3(-.29f, -.57f, -.14f));
            }

            PlaceSleeve(_rightArm, _glove, new Vector3(.045f, -.047f, -.083f), new Vector3(.36f, -.52f, -.18f));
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
            _glove.localRotation = Quaternion.identity;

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

                default:
                    _glove.localRotation = Quaternion.Euler(-22, 0, 3);
                    break;
            }
        }

        private void ApplyIdle(ref HandPose pose, float aim, float dt)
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
            pose.Position.y -= _down * .57f + _reach * .42f;
            pose.Euler.x += _reach * 23;
        }

        private void UpdateReach(float aid, bool isTaking, float dt)
        {
            const float PickupDuration = .39f;
            float target = 0;
            float speed = 5.2f;
            _grab -= dt;

            if (isTaking)
            {
                _grab = PickupDuration;
            }

            if (aid > 0)
            {
                target = 1;
                _effort = aid;
            }
            else if (_grab > 0 && _session.Arms.IsAttacking() == false)
            {
                target = Mathf.Sin(_grab / PickupDuration * Mathf.PI);
                _effort = 1 - _grab / PickupDuration;
                speed = 11;
            }

            if (_session.Player.Body.IsDown || _session.Arms.IsAttacking() || _sight.Aim > .1f)
            {
                target = 0;
                speed = 17;
                _grab = 0;
            }

            _reach = Mathf.MoveTowards(_reach, target, dt * speed);

            if (_reach < .01f)
            {
                return;
            }

            float extension = Mathf.SmoothStep(0, 1, _reach);
            float lift = Mathf.SmoothStep(0, 1, (_effort - .64f) * 2.8f);
            float shift = Mathf.Sin(_effort * Mathf.PI * 3);
            var low = new Vector3(-.26f, -.43f, .22f);
            var high = new Vector3(-.158f - lift * .029f, -.119f + lift * .04f + .009f * shift, .387f - .053f * lift);
            _openPalm.localPosition = Vector3.Lerp(low, high, extension);
            _openPalm.localRotation = Quaternion.Euler(10 - lift * 14 - extension * 31, 31 + 6 * shift, 29 - 8 * lift);
        }

        private void PlaceSleeve(Transform arm, Transform hand, Vector3 socket, Vector3 elbow)
        {
            arm.position = hand.TransformPoint(socket);
            Vector3 axis = arm.localPosition - elbow;
            arm.localRotation = Quaternion.LookRotation(axis);
            arm.localScale = new Vector3(1, 1, axis.magnitude / .48f);
        }

        private void UpdateFlash(HandPose pose, float dt)
        {
            _flare.enabled = _fireTime < .069f;
            _vapor.enabled = _fireTime < .41f;

            if (_flare.enabled)
            {
                _flash.localPosition = pose.Muzzle;
                _flash.localScale = Vector3.one * (.26f * pose.Weight * (1 - .49f * _fireTime / .069f));
                _flare.color = new Color(1, .95f, .79f, 1 - _fireTime / .069f);
            }

            if (_vapor.enabled)
            {
                _smoke.localPosition = pose.Muzzle + new Vector3(.021f, .066f + _fireTime * .29f, 0);
                _smoke.localScale = Vector3.one * (.13f + _fireTime * .37f);
                _vapor.color = new Color(.93f, .91f, .86f, .27f * (1 - _fireTime / .41f));
            }

            _props.Expose(1.02f + 2.27f * Mathf.Clamp01(1 - _fireTime / .098f));
            _fireTime += dt;
            _recoil *= Mathf.Exp(-17.5f * dt);
        }

        private Camera CreateCamera()
        {
            var camera = new GameObject("Hands • cel camera").AddComponent<Camera>();
            camera.transform.position = new Vector3(0, -138, 0);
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
