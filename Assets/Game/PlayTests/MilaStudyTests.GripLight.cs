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
                Assert.AreEqual(Vector4.zero, properties.GetVector("_MilaPulse"), pose);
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
