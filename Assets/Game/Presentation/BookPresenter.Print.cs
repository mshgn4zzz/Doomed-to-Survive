using Landing.Application;
using Landing.Combat;
using Landing.Survival;
using UnityEngine;

namespace Landing.Presentation
{
    public partial class BookPresenter
    {
        private void Refresh()
        {
            switch (Current)
            {
                case BookPage.Supplies:
                    ShowSupplies();
                    break;

                case BookPage.Partner:
                    ShowPartner();
                    break;

                case BookPage.Armory:
                    ShowWeapons();
                    break;

                case BookPage.Exercises:
                    string tally = $"Выстрелы   {_feedback.ShotCount}     Удары   {_feedback.Strikes}";
                    tally += $"     Убито   {_session.Kills}\n";
                    tally += $"Тир   {_feedback.Targets} попаданий     Рекорд   {_feedback.Record} урона";

                    if (_trial.Escapes > 0)
                    {
                        tally += $"\nПобеги    {_trial.Escapes}       Лучшее время    {_trial.Record:0.0} с";
                    }

                    _book.Exercises.Show(tally);
                    break;

                case BookPage.Pause:
                    string hints = "Показать подсказки у края";

                    if (_options.IsShowingHints)
                    {
                        hints = "Скрыть подсказки у края";
                    }

                    _book.Pause.Show(_options.Sensitivity.ToString("0.000"), _options.Fov + "°",
                        GetPercent(_options.Shake), GetPercent(_options.Volume), GetPercent(_options.Piano), hints);
                    break;
            }
        }

        private void ShowSupplies()
        {
            PackView view = _book.Pack;
            Survivor owner = _session.Player;
            bool isNear = _orders.IsTogether();

            if (_isMila)
            {
                owner = _session.Mila;
            }

            view.ShowOwner(_isMila, isNear);
            Vitals body = owner.Body;
            view.State.Show(body.Health, body.Stamina, body.Food, body.Water, body.Rest);

            for (int i = 0; i < view.SlotCount; i++)
            {
                Item item = (Item)i;
                view.ShowSlot(i, owner.Pack.Count(item), _parcel.GetAmount(item), _selection == item);
            }

            int quantity = owner.Pack.Count(_selection);
            bool isUsable = body.CanUse(_selection) || _selection == Item.Bedroll;
            isUsable |= (_selection == Item.Lamp || _selection == Item.Rattle) && _isMila == false;
            isUsable &= quantity > 0 && (_isMila == false || isNear) && body.IsDown == false;
            bool isTradeable = isNear && (quantity > 0 || _parcel.Count > 0) && _session.Mila.Body.IsDown == false;
            view.ShowSelection(_names.GetName(_selection) + "    ×" + quantity, _names.Describe(_selection),
                isUsable, isTradeable);
            view.ShowPacket(quantity, _parcel.GetAmount(_selection), _parcel.Count, _isMila);

            for (int i = 0; i < _session.Workshop.Recipes.Count; i++)
            {
                Recipe recipe = _session.Workshop.Recipes[i];
                string cost = GetIngredient(owner.Pack, recipe.First, recipe.Cost);

                if (recipe.Extra > 0)
                {
                    cost += "   +   " + GetIngredient(owner.Pack, recipe.Second, recipe.Extra);
                }

                bool isAvailable = _session.CheckRecipe(i, _isMila, isNear) == TransferResult.Done;
                string name = _names.GetName(recipe.Result) + "    ×" + recipe.Amount;
                view.ShowRecipe(i, (int)recipe.Result, name, cost, isAvailable);
            }
        }

        private string GetIngredient(Bag bag, Item item, int cost)
        {
            int stock = bag.Count(item);
            string count = stock + "/" + cost;

            if (stock < cost)
            {
                count = "<color=#932715>" + count + "</color>";
            }

            return _names.GetName(item) + " " + count;
        }

        private void ShowPartner()
        {
            Vitals body = _session.Mila.Body;
            PartnerView view = _book.Partner;
            string frame = "Smile";
            string location = "Вдали от вас";
            string fire = "Запретить огонь";

            if (_orders.IsTogether())
            {
                location = "Рядом";
            }

            if (_session.IsHoldingFire)
            {
                fire = "Разрешить огонь";
            }

            if (body.IsDown)
            {
                frame = "Down";
                location = "Без сознания";
            }
            else if (_brain.Target != null)
            {
                frame = "Ready";
            }

            if (_session.PartnerArms.IsCarbineEquipped() && body.IsDown == false)
            {
                frame = "WatchRifle";
            }

            Weapon weapon = _session.PartnerArms.Current;
            string gear = $"{_names.GetName(weapon.Id)}\n{weapon.Loaded} / {_session.Mila.Pack.Count(weapon.Ammo)}";

            if (_session.PartnerArms.IsCarbineAvailable)
            {
                string backup = "пистолет";

                if (_session.PartnerArms.IsCarbineEquipped() == false)
                {
                    backup = "карабин";
                }

                gear += "\n+ " + backup;
            }
            view.State.Show(body.Health, body.Stamina, body.Food, body.Water, body.Rest);
            Bag stock = _session.Mila.Pack;
            string supplies = $"Вода  ×{stock.Count(Item.Water)}       Тушёнка  ×{stock.Count(Item.Stew)}";
            supplies += $"\nБинты  ×{stock.Count(Item.Bandage)}       Аптечки  ×{stock.Count(Item.Medkit)}";
            view.Show(frame, location, _names.GetName(_session.Activity), gear, supplies);
            view.ShowOrders((int)_session.Order, fire);
        }

        private string GetPercent(float value)
        {
            return Mathf.RoundToInt(value * 100) + "%";
        }
    }
}
