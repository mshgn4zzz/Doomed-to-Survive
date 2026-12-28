using System.Collections;
using Landing.Application;
using Landing.Presentation;
using Landing.Survival;
using Landing.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UI;
using VContainer;

namespace Landing.PlayTests
{
    public class ReadoutTests : LiveRun
    {
        [UnityTest]
        public IEnumerator FitEveryItemNameOnOneLineWithoutOverlappingTheCounter()
        {
            var names = Scope.Resolve<FieldNames>();
            var gear = Scope.Resolve<FieldView>().Gear;
            Transform root = GameObject.Find("No. 9 • field instruments/Live").transform;
            var caption = root.Find("Gear").GetComponentsInChildren<Text>()[0];
            yield return null;
            foreach (Item item in System.Enum.GetValues(typeof(Item)))
            {
                string key = names.GetName(item).ToUpperInvariant();
                gear.Show(key, "ОТ МИЛЫ", "01", "шт.", "ПЕРЕДАЧА", false);
                Canvas.ForceUpdateCanvases();
                Assert.AreEqual(key, caption.text);
                Assert.AreEqual(1, caption.cachedTextGenerator.lineCount, key);
                Assert.LessOrEqual(caption.preferredWidth, 162, key);
                Assert.GreaterOrEqual(caption.fontSize, 12);
            }
        }

        [UnityTest]
        public IEnumerator RefreshAmmunitionAndBothHealthLabelsOnTheFrameTheyChange()
        {
            PrepareArena();
            Transform root = GameObject.Find("No. 9 • field instruments/Live").transform;
            var partner = root.Find("Partner").GetComponentInChildren<Text>();
            var health = root.Find("Physical state").GetComponentInChildren<Text>();
            var gear = root.Find("Gear").GetComponentsInChildren<Text>();
            string full = Session.Arms.Current.Loaded.ToString("00");
            Assert.AreEqual(full, gear[2].text);
            Devices.Aim(true, false);
            yield return null;
            Devices.Aim(false, false);
            Assert.AreNotEqual(full, gear[2].text);
            Assert.AreEqual(Session.Arms.Current.Loaded.ToString("00"), gear[2].text);
            Session.Player.Body.Hurt(24, 0, 0, 0);
            yield return null;
            Assert.AreEqual("76", health.text);
            Mila.TryDamage(45, 0, 0, 0);
            yield return null;
            StringAssert.StartsWith("МИЛА  55  ", partner.text);
            Session.Player.Body.Restore();
            yield return null;
            Assert.AreEqual("100", health.text);
            Session.Mila.Body.Restore();
            yield return null;
            StringAssert.StartsWith("МИЛА  100  ", partner.text);
            Mila.TryDamage(200, 0, 0, 0);
            yield return null;
            Assert.IsTrue(Session.Mila.Body.IsDown);
            StringAssert.StartsWith("МИЛА  0  ", partner.text);
            Frame.Capture("hud-same-frame");
        }

        [UnityTest]
        public IEnumerator PlaceHealthAtTheTopAndOnlyShowExertionWhileRecovering()
        {
            Transform root = GameObject.Find("No. 9 • field instruments/Live").transform;
            RectTransform health = root.Find("Physical state").GetComponent<RectTransform>();
            RectTransform partner = root.Find("Partner").GetComponent<RectTransform>();
            RectTransform effort = root.Find("Exertion").GetComponent<RectTransform>();
            Assert.AreEqual(Vector2.up, health.anchorMin);
            Assert.AreEqual(Vector2.zero, partner.anchorMin);
            Assert.AreEqual(Vector2.one * .5f, effort.anchorMin);
            Assert.Less(effort.anchoredPosition.y, -30);
            Assert.IsFalse(effort.gameObject.activeSelf);
            Frame.Capture("hud-entry");
            Devices.Keys(Key.W, Key.LeftShift);
            yield return new WaitForSeconds(.63f);
            Devices.Keys();
            Assert.IsTrue(effort.gameObject.activeInHierarchy);
            Image bar = effort.Find("Teal").GetComponent<Image>();
            Assert.AreEqual(Session.Player.Body.Stamina / 100, bar.fillAmount, .006f);
            Frame.Capture("hud-sprint");
            yield return Tap(Key.V);
            yield return new WaitForSeconds(.061f);
            Assert.IsTrue(effort.gameObject.activeInHierarchy);
            Frame.Capture("hud-effort");
            yield return WaitUntilReady();
            yield return AwaitCondition(() => Session.Player.Body.Stamina >= 100, 4, "No recovery");
            yield return null;
            Assert.IsFalse(effort.gameObject.activeSelf);
            Assert.IsFalse(root.Find("Controls").gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator ExplainOnlyOnceThenLetThePlayerPinTheFullLegend()
        {
            var options = Scope.Resolve<FieldOptions>();
            Transform controls = GameObject.Find("No. 9 • field instruments/Live/Controls").transform;
            Assert.IsTrue(options.IsBriefing);
            Assert.AreEqual(4, controls.GetComponentsInChildren<Image>().Length);
            yield return new WaitForSeconds(8.43f);
            Assert.IsFalse(options.IsBriefing);
            Assert.IsFalse(options.IsShowingHints);
            Assert.IsFalse(controls.gameObject.activeInHierarchy);
            yield return Tap(Key.F8);
            yield return new WaitForSeconds(.3f);
            Assert.IsFalse(controls.gameObject.activeInHierarchy);
            Frame.Capture("hud-clear");
            yield return Tap(Key.Z);
            yield return new WaitForSeconds(.29f);
            Assert.IsTrue(options.IsShowingHints);
            Assert.AreEqual(8, controls.GetComponentsInChildren<Image>().Length);
            Frame.Capture("hud-expanded");
            yield return Tap(Key.Z);
            yield return new WaitForSeconds(.29f);
            Assert.IsFalse(controls.gameObject.activeInHierarchy);
        }
    }
}
