using System;
using System.Collections;
using System.Collections.Generic;
using Landing.Application;
using Landing.Behaviour;
using Landing.Combat;
using Landing.Presentation;
using Landing.Survival;
using Landing.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using VContainer;
using Object = UnityEngine.Object;

namespace Landing.PlayTests
{
    public partial class MilaSession
    {
        [UnityTest]
        [Timeout(300000)]
        public IEnumerator RecordJumpAndReload()
        {
            Mila.Actor.Warp(new Vector3(-1.04f, .05f, -5.46f));
            Orders.Direct(Order.Hold);
            UseLastRounds();
            Orders.ToggleFire();
            yield return Tap(Key.Z);
            LookAt(new Vector3(-.25f, 1.08f, -4));
            yield return null;
            yield return Record("wave", JumpAndReload());
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator RecordRush()
        {
            Orders.Direct(Order.Hold);
            Mila.Actor.Warp(new Vector3(0, .05f, -4.18f));
            Orders.ToggleFire();
            yield return Tap(Key.Z);
            LookAt(new Vector3(-.21f, 1.08f, -4));
            yield return null;
            yield return Record("rush", Dodge());
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator RecordBracing()
        {
            Mila.Actor.Warp(new Vector3(0, .05f, -10.161f));
            Motor.Warp(new Vector3(2.91f, .05f, -9.121f));
            Orders.Direct(Order.Hold);
            yield return Tap(Key.Z);
            LookAt(Mila.Position + Vector3.up * 1.037f + Vector3.forward * .599f);
            yield return null;
            yield return Record("shove", Shove());
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator RecordSearchForBullets()
        {
            UseLastRounds();
            Empty(Session.Mila.Pack, Item.PistolRounds);
            Motor.Warp(new Vector3(-.25f, .05f, 9.617f));
            Mila.Actor.Warp(new Vector3(-1.39f, .05f, 4.93f));
            Orders.Direct(Order.Hold);
            yield return Tap(Key.Z);
            LookAt(Focus(1.03f));
            yield return null;
            yield return Record("ammo", FindRounds());
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator RecordInCover()
        {
            Mila.Actor.Warp(new Vector3(-2.87f, .05f, .36f));
            Motor.Warp(new Vector3(-.526f, .05f, -1.868f));
            Orders.Direct(Order.Hold);
            yield return Tap(Key.Z);
            LookAt(Focus(.97f));
            yield return null;
            yield return Record("cover", FindCover());
        }

        private void UseLastRounds()
        {
            while (Session.Ammunition > 0)
            {
                Assert.IsTrue(Session.TryCompanionShot());
            }
        }

        private Threat SetUpFight(Breed kind, Vector3 point)
        {
            Threat foe = Enemies.Spawn(kind);
            foe.Actor.Warp(point);
            return foe;
        }

        private IEnumerator JumpAndReload()
        {
            Mark("Прыжок через звуковую волну");
            Threat caller = SetUpFight(Breed.Announcer, new Vector3(.02f, .05f, 1.26f));
            yield return Await(() => Mila.IsJumping, 4, "No jump");
            yield return Hold(.27f);
            Assert.AreEqual("Tuck", Mila.Actor.Ink.Current);
            yield return Hold(.62f);
            Assert.IsFalse(Mila.IsJumping);
            Assert.AreEqual(100, Session.Mila.Body.Health);
            Assert.Less(Session.Player.Body.Health, 100);
            Mark("Разрешаю огонь · Мила перезаряжает пистолет");
            yield return Tap(Key.B);
            yield return Await(() => Session.Activity == Plan.Reload, 4, "Did not reload");
            yield return Await(() => Session.Ammunition > 0, 7, "No new clip");
            yield return Await(() => Session.Ammunition < 8, 6, "No return fire");
            yield return Await(() => caller.Mind.IsDead, 9.5f, "Enemy still alive");
            yield return Hold(.62f);
            yield return PanTo(Focus(1.131f), .59f);
            yield return FollowView(1.15f);
        }

        private IEnumerator Dodge()
        {
            Mark("Уход с линии рывка");
            Orders.Direct(Order.Explore);
            Threat porter = SetUpFight(Breed.Porter, new Vector3(0, .05f, 1.74f));
            yield return Hold(.16f);
            Assert.IsTrue(porter.IsLockedOnMila);
            Assert.IsTrue(porter.Lane.IsInPath(Mila.Position));
            yield return Hold(.66f);
            Assert.IsFalse(porter.Lane.IsInPath(Mila.Position));
            Assert.Less(Session.Mila.Body.Stamina, 93);
            yield return Hold(.66f);
            Assert.AreEqual(100, Session.Mila.Body.Health);
            yield return Tap(Key.B);
            yield return Crossfire(porter, .74f);
        }

        private IEnumerator Shove()
        {
            Mark("Толчок в упор и ответный огонь");
            Threat foe = SetUpFight(Breed.Porter, Mila.Position + Vector3.forward * 1.427f);
            yield return Await(() => foe.Mind.State == Tactic.Stagger, 2, "Did not shove");
            StringAssert.StartsWith("Brace", Mila.Actor.Ink.Current);
            Assert.AreEqual(8, Session.Ammunition);
            Assert.Less(foe.Mind.Health, foe.Mind.Maximum);
            yield return Hold(.65f);
            yield return Crossfire(foe, .376f);
        }

        private IEnumerator FindRounds()
        {
            Mark("Пустой магазин · Мила ищет боезапас");
            Orders.Direct(Order.Explore);
            Threat caller = SetUpFight(Breed.Announcer, new Vector3(-1.09f, .04f, -5.04f));
            yield return WatchFor(() => Session.Activity == Plan.FetchRounds, 4, "No resupply");
            Assert.AreEqual(0, Session.Ammunition);
            yield return WatchFor(() => Session.Mila.Pack.Count(Item.PistolRounds) > 0, 7, "No pickup", .945f);
            yield return WatchFor(() => Session.Ammunition > 0, 6, "Did not reload");
            yield return WatchFor(() => Session.Ammunition < 8, 8, "No firing");
            yield return Crossfire(caller, .94f);
        }

        private IEnumerator FindCover()
        {
            Mark("Отход в укрытие после ранения");
            Orders.Direct(Order.Explore);
            Threat caller = SetUpFight(Breed.Announcer, new Vector3(-2.78f, .05f, 6.42f));
            Assert.IsTrue(Mila.TryDamage(4, 0, 0, 0));
            yield return WatchFor(() => Session.Activity == Plan.SeekCover, 3, "No cover");
            yield return FollowView(1.83f, .965f);
            yield return Crossfire(caller, 1.276f);
        }

        private IEnumerator Crossfire(Threat enemy, float pause, bool isClose = false)
        {
            int start = _tick;
            int lastShot = 0;
            while (enemy.Mind.IsDead == false && _tick - start < Frames(11))
            {
                if (_tick - start < Frames(pause))
                {
                    Guide(Vector3.Lerp(Focus(.986f), enemy.Position + Vector3.up * 1.23f, .33f), 127, 6);
                }
                else
                {
                    bool isShooting = _tick - lastShot > Frames(.32f);
                    Cover(enemy.GetWeakPoint() - Vector3.up * .021f, isShooting, isClose == false);
                    if (isShooting)
                    {
                        lastShot = _tick;
                    }
                }

                yield return null;
            }

            Devices.Aim(false, false);
            Assert.IsTrue(enemy.Mind.IsDead, "Did not stop threat · " + GetLabel());
            yield return Hold(.41f);
            yield return PanTo(Focus(1.074f), .78f);
            yield return FollowView(1.531f, 1.1f);
            Assert.IsFalse(Session.Mila.Body.IsDown);
        }
    }
}
