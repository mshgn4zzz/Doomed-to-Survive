#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using Landing.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace Landing.PlayTests
{
    public partial class MilaStudyTests
    {
        private const int FloorSize = 768;

        [UnityTest]
        public IEnumerator KeepTheShadowOfEachArmTogetherUnderFrontSideAndCeilingLights()
        {
            yield return OpenMap();
            yield return Press(Key.Z);
            yield return Press(Key.Tab);
            yield return Press(Key.Digit9);
            yield return new WaitForSeconds(1.37f);
            _devices.Aim(true, false);
            yield return null;
            Assert.IsTrue(_sprite.Poses.Craft.IsPouring);
            Camera camera = Camera.main;
            var active = new List<Light>();
            Light lamp = LightTheFloor(active);
            var managed = new Dictionary<Renderer, ShadowCastingMode>();
            Vector3 centre = _floor.Centre;
            try
            {
                camera.transform.position = centre + new Vector3(0, 1.52f, -1.7f);
                camera.transform.LookAt(centre + Vector3.up * 1.17f);
                _sprite.Show(_playback, camera.transform.position);
                lamp.shadowBias = .006f;
                lamp.shadowNormalBias = .018f;
                lamp.range = 7;
                lamp.intensity = 30;
                lamp.transform.position = centre + new Vector3(.82f, 3.26f, -.61f);
                lamp.transform.LookAt(centre + Vector3.up);

                foreach (Renderer part in _sprite.Transform.GetComponentsInChildren<Renderer>())
                {
                    if (part.enabled && part.forceRenderingOff == false)
                    {
                        managed.Add(part, part.shadowCastingMode);
                        part.enabled = false;
                        if (part.shadowCastingMode != ShadowCastingMode.Off)
                        {
                            part.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
                        }
                    }
                }

                Transform hands = _sprite.Transform.Find("Mila • interaction points/Mila • present");
                Assert.IsNotNull(hands);
                Renderer[] right = hands.Find("Right • ink").GetComponentsInChildren<SpriteRenderer>();
                Renderer[] left = hands.Find("Left • ink").GetComponentsInChildren<SpriteRenderer>();
                camera.fieldOfView = 38;
                camera.transform.rotation = Quaternion.LookRotation(Vector3.down, Vector3.forward);
                var region = new FootprintRegion(FloorSize);
                for (int i = 0; i < 5; i++)
                {
                    Vector3 ray = Quaternion.Euler(0, -180 + i * 90, 0) * Vector3.forward;
                    if (i == 4)
                    {
                        ray = Vector3.zero;
                    }

                    lamp.transform.position = centre + Vector3.up * 2.96f + ray * 1.53f;
                    lamp.transform.LookAt(centre + Vector3.up);
                    camera.transform.position = centre - ray * .99f + Vector3.up * 3.847f;
                    Color32[] ground = _frame.ReadScene(camera, FloorSize);
                    CheckArmCast(camera, right, ground, region, i);
                    CheckArmCast(camera, left, ground, region, i);
                    if (i == 0)
                    {
                        foreach (var item in managed)
                        {
                            item.Key.enabled = item.Value != ShadowCastingMode.Off;
                        }

                        CheckSoleContact(camera, ground);
                        foreach (Renderer piece in managed.Keys)
                        {
                            piece.enabled = false;
                        }
                    }
                }
            }
            finally
            {
                foreach (var item in managed)
                {
                    item.Key.shadowCastingMode = item.Value;
                    item.Key.enabled = true;
                }

                RestoreLights(active, lamp);
            }
        }

        private void CheckArmCast(Camera camera, Renderer[] arm, Color32[] ground, FootprintRegion region, int view)
        {
            foreach (Renderer part in arm)
            {
                part.enabled = part.shadowCastingMode == ShadowCastingMode.ShadowsOnly;
            }

            Color32[] shadow = _frame.ReadScene(camera, FloorSize);
            foreach (Renderer part in arm)
            {
                part.enabled = false;
            }

            var mask = new Color32(255, 255, 255, 255);
            for (int i = 0; i < ground.Length; i++)
            {
                bool isShaded = ground[i].g > shadow[i].g + 14;
                shadow[i] = default;
                if (isShaded)
                {
                    shadow[i] = mask;
                }
            }

            int fragments = region.MeasureIslands(shadow);
            string label = arm[0].transform.parent.name + " with light " + view;
            Assert.That(region.AttachedCount, Is.InRange(2550, 12700), label);
            Assert.LessOrEqual(fragments, 16, label);
        }

        private void CheckSoleContact(Camera camera, Color32[] ground)
        {
            Color32[] cast = _frame.ReadScene(camera, FloorSize);
            Vector3 centre = camera.WorldToViewportPoint(_floor.Centre);
            int x = Mathf.RoundToInt(centre.x * FloorSize);
            int y = Mathf.RoundToInt(centre.y * FloorSize);
            int coverage = 0;
            for (int row = y - 31; row < y - 4; row++)
            {
                for (int column = x - 53; column <= x + 53; column++)
                {
                    int i = row * FloorSize + column;
                    if (ground[i].g > cast[i].g + 14)
                    {
                        coverage++;
                    }
                }
            }

            Assert.Greater(coverage, 1260, "Light leaks through the soles");
        }

        [UnityTest]
        public IEnumerator LeaveHerShadowInPlaceWhenTheCameraCirclesAMovingOrArmedFigure()
        {
            yield return OpenMap();
            yield return Press(Key.Z);
            var active = new List<Light>();
            Light lamp = LightTheFloor(active);
            Vector3 centre = _floor.Centre;
            lamp.range = 6;
            lamp.transform.position = centre + new Vector3(.91f, 3.25f, -.34f);
            lamp.transform.LookAt(centre + Vector3.up);
            var camera = new GameObject("Mila • view of the landing").AddComponent<Camera>();
            camera.enabled = false;
            camera.aspect = 1;
            camera.transform.position = centre + new Vector3(-1.3f, 3.55f, -1.02f);
            camera.transform.LookAt(centre);
            camera.fieldOfView = 34;
            SpriteRenderer ink = _sprite.Surface;
            var volume = ink.GetComponentInChildren<MeshRenderer>();
            var properties = new MaterialPropertyBlock();
            var contact = ink.transform.parent.Find("Contact").GetComponent<SpriteRenderer>();
            contact.enabled = false;
            try
            {
                foreach (int action in new[] { 5, 6, 2, 7, 8, 9 })
                {
                    _sprite.Reset();
                    var view = new StudyPlayback();
                    view.Advance(new FieldInput { Selected = action }, 0);
                    view.Advance(default, .605f);
                    CheckStillShadow(camera, view, volume, properties);
                }
            }
            finally
            {
                ink.enabled = true;
                contact.enabled = true;
                Object.Destroy(camera.gameObject);
                RestoreLights(active, lamp);
            }
        }

        private void CheckStillShadow(Camera camera, StudyPlayback view, MeshRenderer volume,
            MaterialPropertyBlock properties)
        {
            Transform model = _floor.Illustration;
            SpriteRenderer ink = _sprite.Surface;
            var filter = volume.GetComponent<MeshFilter>();
            Mesh first = null;
            Vector3 scale = Vector3.one;
            Color32[] reference = null;
            Vector4 collar = Vector4.zero;
            for (int angle = 0; angle < 360; angle += 45)
            {
                Vector3 ray = Quaternion.Euler(0, angle, 0) * model.forward;
                Vector3 eye = model.position + ray * 2.92f + Vector3.up * 1.37f;
                _sight.Eye.position = eye;
                _sight.Eye.LookAt(model.position + Vector3.up * 1.08f);
                _sprite.Show(view, eye);
                ink.enabled = false;
                Assert.IsTrue(volume.enabled);
                volume.GetPropertyBlock(properties);
                if (angle == 0)
                {
                    first = filter.sharedMesh;
                    scale = volume.transform.lossyScale;
                    collar = properties.GetVector("_MilaCollar");
                    reference = _frame.ReadScene(camera);
                    volume.enabled = false;
                    Color32[] floor = _frame.ReadScene(camera);
                    volume.enabled = true;
                    int covered = 0;
                    for (int i = 0; i < reference.Length; i++)
                    {
                        if (floor[i].g - reference[i].g > 12)
                        {
                            covered++;
                        }
                    }

                    Assert.Greater(covered, 480, ink.sprite.name);
                    continue;
                }

                string pose = $"{ink.sprite.name} at {angle} degrees";
                Assert.AreSame(first, filter.sharedMesh, pose);
                Assert.Less(Vector3.Distance(scale, volume.transform.lossyScale), .0001f, pose);
                Assert.AreEqual(collar, properties.GetVector("_MilaCollar"), pose);
                Color32[] change = _frame.ReadScene(camera);
                int changed = 0;
                for (int pixel = 0; pixel < reference.Length; pixel++)
                {
                    if (Mathf.Abs(reference[pixel].g - change[pixel].g) > 24)
                    {
                        changed++;
                    }
                }

                Assert.Less(changed, 24, pose);
            }

            ink.enabled = true;
        }

        private Light LightTheFloor(List<Light> active)
        {
            foreach (Light light in Object.FindObjectsByType<Light>())
            {
                if (light.isActiveAndEnabled)
                {
                    active.Add(light);
                    light.enabled = false;
                }
            }

            var lamp = new GameObject("Overhead spot").AddComponent<Light>();
            lamp.type = LightType.Spot;
            lamp.range = 5;
            lamp.spotAngle = 91;
            lamp.innerSpotAngle = 76;
            lamp.intensity = 24;
            lamp.shadows = LightShadows.Hard;
            lamp.shadowBias = .02f;
            lamp.shadowNormalBias = .05f;
            lamp.transform.position = _floor.Centre + Vector3.up * 2.67f;
            lamp.transform.rotation = Quaternion.LookRotation(Vector3.down, Vector3.forward);
            return lamp;
        }

        private void RestoreLights(List<Light> active, Light lamp)
        {
            foreach (Light light in active)
            {
                light.enabled = true;
            }

            Object.Destroy(lamp.gameObject);
        }
    }
}
#endif
