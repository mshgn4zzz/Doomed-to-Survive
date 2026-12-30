using System;
using Landing.Combat;
using Landing.Survival;

namespace Landing.Application
{
    public partial class Expedition
    {
        public TransferResult Exchange(Item item, bool isFromMila, bool isTogether, bool isSafe = true)
        {
            Bag sender = Player.Pack;
            if (isFromMila)
            {
                sender = Mila.Pack;
            }

            var contents = new Handful();
            contents.Pack(item, Math.Min(Gift.GetBundle(item), sender.Count(item)));
            return PassItems(contents, isFromMila, isTogether, isSafe);
        }

        public TransferResult PassItems(Handful items, bool isFromMila, bool isTogether, bool isSafe)
        {
            TransferResult result = CheckHandover(isTogether, isSafe);
            if (result != TransferResult.Done)
            {
                return result;
            }

            Survivor from = Player;
            Survivor to = Mila;
            if (isFromMila)
            {
                from = Mila;
                to = Player;
            }

            if (items == null || items.CanSend(from.Pack, to.Pack) == false)
            {
                return TransferResult.Missing;
            }

            for (int i = 0; i < items.Count; i++)
            {
                if (IsReservedForUse(items.GetItem(i), isFromMila))
                {
                    return TransferResult.Busy;
                }
            }

            Item first = items.GetItem(0);
            bool isBundle = items.Count > 1 || items.GetAmount(first) > Gift.GetBundle(first);
            Gift.BeginPack(from, to, items, isFromMila, isBundle);
            return TransferResult.Done;
        }

        public TransferResult PassWeapon(WeaponId id, bool isFromMila, bool isTogether, bool isSafe)
        {
            TransferResult result = CheckHandover(isTogether, isSafe);
            if (result != TransferResult.Done)
            {
                return result;
            }

            if (PartnerArms.CanExchange(Arms, id, isFromMila) == false)
            {
                if (isFromMila == false && Arms.Kit.IsOwned(id) && Arms.Kit.GetNextOwned(id, 1) == id)
                {
                    return TransferResult.LastWeapon;
                }

                return TransferResult.Missing;
            }

            if (isFromMila)
            {
                Gift.BeginWeapon(Mila, Player, Arms, PartnerArms, id, true);
            }
            else
            {
                Gift.BeginWeapon(Player, Mila, Arms, PartnerArms, id, false);
            }

            return TransferResult.Done;
        }
    }
}
