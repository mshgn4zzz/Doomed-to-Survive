#if UNITY_EDITOR
using System.Collections;
using Landing.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using VContainer;

namespace Landing.PlayTests
{
    public partial class MilaStudyTests
    {
        [UnityTest]
        public IEnumerator KeepTheWaistAndBothFeetAttachedWhenSlowingDownOrStandingUp()
        {
            yield return OpenMap();
            var art = _scope.Resolve<ArtLibrary>();
            Transform model = new GameObject("Mila • last step").transform;
            model.position = _floor.Illustration.position;
            var subject = new PaperActor(art, model, 1.77f, "Idle", true);
            subject.ObserveFrom(_sight.Eye);
            Camera camera = CreateSilhouetteCamera(subject.Surface.transform);
            try
            {
                using var parts = new MilaLayers(subject, art);
                yield return CheckSettlingSteps(camera, model, subject, parts);
                parts.SetEnabled(true);
                yield return CheckSettlingSteps(camera, model, subject, parts);
            }
            finally
            {
                Object.Destroy(model.gameObject);
                Object.Destroy(camera.gameObject);
            }
        }

        private IEnumerator CheckSettlingSteps(Camera camera, Transform model, PaperActor subject, MilaLayers parts)
        {
            var region = new FootprintRegion(BootSize);
            var gait = new MilaGait(subject);
            var block = new MaterialPropertyBlock();
            for (int kind = 1; kind <= 3; kind++)
            {
                bool isLow = kind == 3;
                bool isRun = kind == 2;
                float run = 0;
                float cycle = MilaGait.WalkCycle;
                if (isLow)
                {
                    cycle = MilaGait.LowCycle;
                }
                else if (isRun)
                {
                    cycle = 3.17f;
                    run = 1;
                }

                for (int sample = 0; sample < 16; sample++)
                {
                    float step = Mathf.Repeat(sample * 1.061f, 4);
                    float drive = Mathf.SmoothStep(0, 1, (sample % 8) / 8f);
                    var pace = new MilaPace(cycle, drive, run);
                    Vector3 eye = model.position + Vector3.back * 2.67f + Vector3.up * (1.1f + sample % 2 * .55f);
                    camera.transform.position = eye;
                    camera.transform.LookAt(model.position + Vector3.up * .86f);
                    _sight.Eye.position = eye;
                    for (int angle = 0; angle < 360; angle += 30)
                    {
                        model.rotation = Quaternion.Euler(0, 180f - angle, 0);
                        gait.Draw(model.forward, eye, step, isRun, isLow, true, pace, parts.IsEnabled);
                        parts.Draw(new InkFrame(subject, step, true), eye);
                        subject.Surface.GetPropertyBlock(block);
                        int islands = region.MeasureIslands(_frame.ReadScene(camera, BootSize));
                        int left = CountSole(camera, region, model, block.GetVector("_LeftAnkle"));
                        int right = CountSole(camera, region, model, block.GetVector("_RightAnkle"));
                        int gaps = CountGaps(camera, region, model, block.GetVector("_GaitRoot"));
                        string pose = $"{subject.Current} at {angle}°, phase {step}, drive {drive}";
                        Assert.Greater(Mathf.Min(left, right), 12, pose);
                        Assert.Less(islands, 36, pose);
                        Assert.LessOrEqual(gaps, 1, "Gap at the waist " + pose);
                    }

                    yield return null;
                }
            }
        }
    }
}
#endif
