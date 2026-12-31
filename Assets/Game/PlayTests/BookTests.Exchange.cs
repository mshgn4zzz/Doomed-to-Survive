using System.Collections;
using Landing.Application;
using Landing.Audio;
using Landing.Behaviour;
using Landing.Combat;
using Landing.Presentation;
using Landing.Survival;
using Landing.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using VContainer;

namespace Landing.PlayTests
{
    public partial class BookTests
    {
        [UnityTest]
        public IEnumerator ReturnEverySupplyFromHerDrawingToThePlayersHands()
        {
            yield return MeetCompanion();
            yield return new WaitForSeconds(1.37f);
            Handover gift = Session.Gift;
            foreach (Item item in System.Enum.GetValues(typeof(Item)))
            {
                int count = gift.GetBundle(item);
                int stock = Session.Player.Pack.Count(item);
                Session.Mila.Pack.Add(item, count);
                yield return Tap(Key.Tab);
                Click(BookAction.Owner, 1);
                Click(BookAction.Select, (int)item);
                Click(BookAction.Trade);
                Assert.IsTrue(gift.IsFromMila);
                yield return AwaitTransfer(() => gift.Phase > .012f, .32f, "Did not reach for " + item);
                CheckPosture();

                foreach (float at in new[] { .206f, .268f, .324f })
                {
                    yield return AwaitTransfer(() => gift.Phase >= at, .65f, "Did not return " + item);
                    CheckPosture();
                    Assert.IsFalse(Mila.Actor.IsMoveRequested);
                    Assert.AreEqual(0, Mila.Actor.Ink.Stride.y);
                    string sheet = "Pass" + item;
                    Assert.IsTrue(Mila.Poses.Parcel.IsIllustrated);
                    Assert.AreEqual(sheet, Mila.Actor.Ink.Surface.sprite.texture.name);
                    StringAssert.StartsWith(sheet, Mila.Actor.Ink.Current);
                    Assert.IsNull(Scope.Resolve<PaperHands>().Equipment.Prop);
                }
                yield return AwaitTransfer(() => gift.IsAccepted, .76f, "Did not touch " + item);
                Transform prop = Scope.Resolve<PaperHands>().Equipment.Prop;
                Assert.IsFalse(Mila.Poses.Parcel.IsIllustrated);
                CheckModel(prop, FieldRig.ModelLayer);
                yield return AwaitTransfer(() => gift.IsActive == false, 2, "Did not pass " + item);
                Assert.AreEqual(stock + count, Session.Player.Pack.Count(item));
                Assert.IsFalse(Mila.Poses.Parcel.IsExchanging);
            }
        }

        [UnityTest]
        public IEnumerator BalanceHotDrinksWhenTheBagSwingsBetweenHands()
        {
            yield return MeetCompanion();
            Session.Player.Pack.Add(Item.Broth, 1);
            Session.Player.Pack.Add(Item.SweetDrink, 1);
            yield return Tap(Key.Tab);
            Click(BookAction.Select, (int)Item.Broth);
            Click(BookAction.Pack, 1);
            Click(BookAction.Select, (int)Item.SweetDrink);
            Click(BookAction.Pack, 1);
            Click(BookAction.Trade);
            Handover gift = Session.Gift;
            yield return AwaitTransfer(() => gift.Phase > .36f, 1, "The cups were not packed");
            CheckCups(Scope.Resolve<PaperHands>().Equipment.Prop);
            yield return AwaitTransfer(() => gift.Reaction >= .438f, 2, "No catch");
            CheckIllustration("PassHot3");
            Frame.Capture("give-hot");
            yield return WatchStow();
        }

        [UnityTest]
        public IEnumerator PackVisibleCupsInRowsAndHandOverTheFullCount()
        {
            yield return MeetCompanion();
            Session.Player.Pack.Add(Item.Broth, 4);
            Session.Player.Pack.Add(Item.SweetDrink, 3);
            int broth = Session.Mila.Pack.Count(Item.Broth);
            int drinks = Session.Mila.Pack.Count(Item.SweetDrink);
            yield return Tap(Key.Tab);
            Click(BookAction.Select, (int)Item.Broth);
            for (int i = 0; i < 4; i++)
            {
                Click(BookAction.Pack, 1);
            }

            Click(BookAction.Select, (int)Item.SweetDrink);
            for (int i = 0; i < 3; i++)
            {
                Click(BookAction.Pack, 1);
            }

            Click(BookAction.Trade);
            Handover gift = Session.Gift;
            yield return AwaitTransfer(() => gift.Phase > .36f, 1, "No bag in the player's hands");
            CheckCups(Scope.Resolve<PaperHands>().Equipment.Prop, 6);
            Assert.AreEqual(broth, Session.Mila.Pack.Count(Item.Broth));
            Assert.AreEqual(drinks, Session.Mila.Pack.Count(Item.SweetDrink));
            yield return AwaitTransfer(() => gift.Reaction >= .438f, 2, "Mila missed the bag");
            CheckIllustration("PassFull3");
            Assert.AreEqual(broth + 4, Session.Mila.Pack.Count(Item.Broth));
            Assert.AreEqual(drinks + 3, Session.Mila.Pack.Count(Item.SweetDrink));
            Frame.Capture("give-full-cups");
            yield return WatchStow();
        }

        [UnityTest]
        public IEnumerator MoveAMixedParcelBetweenTwoActualBags()
        {
            yield return MeetCompanion();
            Assert.IsTrue(Session.PartnerArms.TryTakeCarbine());
            Bag bag = Session.Player.Pack;
            Bag pack = Session.Mila.Pack;
            bag.Add(Item.Tape, 3);
            bag.Add(Item.Cloth, 2);
            bag.Add(Item.Scrap, 3);
            int tape = bag.Count(Item.Tape);
            int cloth = bag.Count(Item.Cloth);
            int scrap = bag.Count(Item.Scrap);
            int otherTape = pack.Count(Item.Tape);
            int otherCloth = pack.Count(Item.Cloth);
            int otherScrap = pack.Count(Item.Scrap);
            yield return Tap(Key.Tab);
            Assert.AreEqual(BookPage.Supplies, Book.Current);
            Click(BookAction.Select, (int)Item.Cloth);
            Click(BookAction.Pack, 1);
            Click(BookAction.Select, (int)Item.Tape);
            Click(BookAction.Pack, 1);
            Click(BookAction.Pack, 1);
            Click(BookAction.Pack);
            Click(BookAction.Select, (int)Item.Scrap);
            Click(BookAction.Pack, 1);
            Click(BookAction.Pack, 1);
            Frame.Capture("give-bundle-menu");
            Assert.AreEqual(scrap, bag.Count(Item.Scrap));
            Click(BookAction.Trade);
            Assert.AreEqual(BookPage.Closed, Book.Current);
            Handover gift = Session.Gift;
            Assert.IsTrue(gift.IsActive);
            Assert.IsTrue(gift.IsBundle);
            Assert.AreEqual(3, gift.Kinds);
            Assert.AreEqual(2, gift.GetAmount(Item.Scrap));
            var arms = Scope.Resolve<PaperHands>().Equipment;
            MilaParcel receiving = Mila.Poses.Parcel;
            yield return AwaitTransfer(() => gift.Phase > .36f, 1, "The parcel never entered frame");
            Assert.AreEqual("StringBag", arms.Prop.name);
            Transform load = arms.Prop;
            Assert.IsFalse(receiving.IsIllustrated);
            CheckLining(load);
            Assert.IsTrue(load.Find("BagLoops").gameObject.activeInHierarchy);
            Assert.IsTrue(load.Find("Cloth").gameObject.activeInHierarchy);
            Assert.IsTrue(load.Find("Tape").gameObject.activeInHierarchy);
            Assert.IsTrue(load.Find("Scrap").gameObject.activeInHierarchy);
            Assert.AreEqual(tape, bag.Count(Item.Tape));
            Assert.AreEqual(otherCloth, pack.Count(Item.Cloth));
            Frame.Capture("give-bundle-offer");
            var voice = Scope.Resolve<Soundstage>().Speech;
            yield return AwaitTransfer(() => voice.Tone == VoiceTone.Surprised, 2, "No surprise when taking the bag");
            Assert.AreEqual("MilaOh", voice.LastCue);
            yield return AwaitTransfer(() => gift.Reaction > .23f, 2, "The bag was never caught");
            Assert.IsNull(arms.Prop);
            Assert.IsFalse(load.gameObject.activeInHierarchy);
            CheckIllustration("PassTools2");
            Assert.AreEqual(tape - 1, bag.Count(Item.Tape));
            Assert.AreEqual(cloth - 1, bag.Count(Item.Cloth));
            Assert.AreEqual(scrap - 2, bag.Count(Item.Scrap));
            Assert.AreEqual(otherTape + 1, pack.Count(Item.Tape));
            Assert.AreEqual(otherCloth + 1, pack.Count(Item.Cloth));
            Assert.AreEqual(otherScrap + 2, pack.Count(Item.Scrap));
            Frame.Capture("give-bundle-surprise");
            yield return AwaitTransfer(() => gift.IsActive == false, 3, "The bag stayed in view");
            Assert.IsFalse(receiving.IsExchanging);

            yield return Tap(Key.Tab);
            Click(BookAction.Owner, 1);
            Click(BookAction.Select, (int)Item.Tape);
            Click(BookAction.Pack, 1);
            Click(BookAction.Select, (int)Item.Cloth);
            Click(BookAction.Pack, 1);
            Click(BookAction.Trade);
            Assert.IsTrue(gift.IsFromMila);
            Assert.IsTrue(gift.IsBundle);
            yield return AwaitTransfer(() => gift.Phase > .45f, 1, "The bag never left her hands");
            Assert.IsNull(arms.Prop);
            CheckIllustration("PassTools1");
            yield return AwaitTransfer(() => gift.IsAccepted, 1, "Return never reached player");
            Assert.IsFalse(receiving.IsIllustrated);
            Assert.AreSame(load, arms.Prop);
            CheckLining(arms.Prop);
            Assert.AreEqual(otherTape, pack.Count(Item.Tape));
            Assert.AreEqual(otherCloth, pack.Count(Item.Cloth));
            Assert.AreEqual(otherScrap + 2, pack.Count(Item.Scrap));
            Assert.AreEqual(tape, bag.Count(Item.Tape));
            Assert.AreEqual(cloth, bag.Count(Item.Cloth));
            yield return AwaitTransfer(() => gift.IsActive == false, 2, "Hands stuck");
            Assert.IsNull(arms.Prop);
        }

        [UnityTest]
        public IEnumerator InspectTheRealPistolWithoutFiringItAndHandItBack()
        {
            yield return MeetCompanion();
            Assert.IsTrue(Session.PartnerArms.TryTakeCarbine());
            Weapon pistol = Session.Arms.Kit.Get(WeaponId.Pistol);
            int magazine = pistol.Loaded;
            int reserve = Session.Player.Pack.Count(pistol.Ammo);
            int other = Session.Mila.Pack.Count(pistol.Ammo);
            var voice = Scope.Resolve<Soundstage>().Speech;
            yield return Tap(Key.K);
            Assert.AreEqual(BookPage.Armory, Book.Current);
            Click(BookAction.Inspect, (int)WeaponId.Pistol);
            Click(BookAction.ShareWeapon);
            Handover gift = Session.Gift;
            Assert.AreEqual(BookPage.Closed, Book.Current);
            Assert.IsTrue(gift.IsWeapon);
            Assert.IsFalse(gift.IsAccepted);
            Assert.AreSame(pistol, gift.Weapon);
            Assert.IsTrue(Session.Arms.Kit.IsOwned(WeaponId.Pistol));
            yield return AwaitTransfer(() => gift.Reaction > .4f, 3, "No inspection");
            CheckIllustration("PassPistol2");
            Assert.IsTrue(Session.PartnerArms.IsCarrying(WeaponId.Pistol));
            Assert.IsFalse(Session.Arms.Kit.IsOwned(WeaponId.Pistol));
            Assert.AreNotSame(pistol, Session.Arms.Current);
            Frame.Capture("give-pistol-action");
            yield return AwaitTransfer(() => voice.Tone == VoiceTone.Playful, 1, "Missing playful sound");
            Assert.AreEqual("MilaIh", voice.LastCue);
            yield return AwaitTransfer(() => gift.Reaction >= .709f, 2, "No playful aim");
            CheckIllustration("PassPistol3");
            Frame.Capture("give-pistol-wink");
            yield return AwaitTransfer(() => gift.Reaction >= .937f, 1.1f, "No reholster");
            Assert.IsFalse(Mila.Poses.Parcel.IsIllustrated);
            yield return AwaitTransfer(() => voice.LastCue == "MilaUh", 1, "Missing ending of pretend shot");
            yield return AwaitTransfer(() => gift.IsActive == false, 2, "Inspection never completed");
            Assert.AreEqual(magazine, pistol.Loaded);
            Assert.AreEqual(reserve, Session.Player.Pack.Count(pistol.Ammo));
            Assert.AreEqual(other, Session.Mila.Pack.Count(pistol.Ammo));
            yield return Tap(Key.K);
            Click(BookAction.Inspect, (int)WeaponId.Pistol);
            Frame.Capture("give-pistol-return-menu");
            Click(BookAction.ShareWeapon);
            Assert.IsTrue(gift.IsFromMila);
            yield return AwaitTransfer(() => gift.IsActive == false, 2, "Pistol never came back");
            Assert.IsTrue(Session.Arms.Kit.IsOwned(WeaponId.Pistol));
            Assert.IsFalse(Session.PartnerArms.IsCarrying(WeaponId.Pistol));
            Assert.AreSame(pistol, Session.Arms.Kit.Get(WeaponId.Pistol));
            Assert.AreEqual(magazine, pistol.Loaded);
        }

        [UnityTest]
        public IEnumerator MatchTheIllustratedBasketToThePackedSupplies()
        {
            yield return MeetCompanion();
            yield return PackBasket("PassMedical", Item.Medkit, Item.Bandage, Item.Tablets);
            yield return PackBasket("PassAmmo", Item.PistolRounds, Item.RifleRounds, Item.Shells);
            yield return PackBasket("PassBundle", Item.Stew, Item.Bandage, Item.Filter);
        }

        private IEnumerator PackBasket(string page, params Item[] contents)
        {
            var player = Scope.Resolve<PaperHands>().Equipment;
            foreach (Item part in contents)
            {
                Session.Player.Pack.Add(part, Session.Gift.GetBundle(part));
            }

            yield return Tap(Key.Tab);
            foreach (Item part in contents)
            {
                Click(BookAction.Select, (int)part);
                Click(BookAction.Pack, 1);
            }

            Click(BookAction.Trade);
            Handover gift = Session.Gift;
            yield return AwaitTransfer(() => gift.Phase >= .376f, 1, "No basket");
            Assert.AreEqual("StringBag", player.Prop.name);
            Transform parcel = player.Prop;
            CheckLining(parcel);
            int steps = 0;
            float last = -1;
            string pose = null;
            while (gift.IsActive)
            {
                if (Mila.Poses.Parcel.IsIllustrated)
                {
                    Assert.IsTrue(gift.IsAccepted);
                    Assert.IsFalse(parcel.gameObject.activeInHierarchy);
                    if (pose != Mila.Actor.Ink.Current)
                    {
                        Assert.GreaterOrEqual(Time.time - last, .0999f);
                        last = Time.time;
                        pose = Mila.Actor.Ink.Current;
                        steps++;
                        CheckIllustration(page + steps);
                    }
                }

                yield return null;
            }

            Assert.AreEqual(4, steps, page);
            Assert.IsFalse(Mila.Poses.Parcel.IsExchanging);
            Assert.IsNull(player.Prop);
        }

        private void CheckCups(Transform bag, int expected = 2)
        {
            Assert.AreEqual("StringBag", bag.name);
            CheckLining(bag);
            Assert.IsTrue(bag.Find("BrothCup").gameObject.activeInHierarchy);
            Assert.IsTrue(bag.Find("SweetCup").gameObject.activeInHierarchy);
            int count = 0;
            for (int i = 0; i < bag.childCount; i++)
            {
                Transform cup = bag.GetChild(i);
                if (cup.gameObject.activeSelf == false || cup.name == "BagLoops")
                {
                    continue;
                }

                count++;
                Assert.Less(Vector3.Angle(cup.up, Vector3.up), .5f);
                for (int j = 0; j < i; j++)
                {
                    Transform other = bag.GetChild(j);
                    if (other.gameObject.activeSelf == false || other.name == "BagLoops")
                    {
                        continue;
                    }

                    float separation = Vector3.ProjectOnPlane(cup.position - other.position, Vector3.up).magnitude;
                    float rims = .056f * (cup.lossyScale.x + other.lossyScale.x);
                    Assert.Greater(separation, rims, "Two cups share the same space");
                }
            }

            Assert.AreEqual(expected, count);
        }

        private IEnumerator AwaitTransfer(System.Func<bool> predicate, float seconds, string message)
        {
            float remaining = seconds;
            while (predicate() == false && remaining > 0)
            {
                yield return null;
                CheckPosture();
                remaining -= Time.captureDeltaTime;
            }

            Assert.IsTrue(predicate(), message);
        }

        private IEnumerator MeetCompanion()
        {
            Orders.Direct(Order.Hold);
            Motor.Warp(Mila.Position + Vector3.back * 1.49f);
            yield return null;
            LookAt(Mila.Position + Vector3.up * 1.27f);
            yield return null;
        }
    }
}
