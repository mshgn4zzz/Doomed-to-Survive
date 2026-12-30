using Landing.Application;
using Landing.Audio;
using Landing.Survival;
using UnityEngine;

namespace Landing.Presentation
{
    public partial class BookPresenter
    {
        private void UseSelected()
        {
            if (_parcel.Count > 0)
            {
                _parcel.Clear();
                _book.Write("Стопка разобрана. Все вещи на месте");
                Refresh();
                return;
            }

            FinishRequest(_supplies.Start(_selection, _isMila));
        }

        private void FinishRequest(TransferResult result)
        {
            if (result == TransferResult.Done)
            {
                Open(BookPage.Closed);
                return;
            }

            _book.Write(_names.Explain(result));
        }

        private void PackSelected(bool isAdding)
        {
            Bag bag = _session.Player.Pack;
            if (_isMila)
            {
                bag = _session.Mila.Pack;
            }

            int count = _parcel.GetAmount(_selection);
            int size = _session.Gift.GetBundle(_selection);
            if (isAdding)
            {
                int spare = bag.Count(_selection) - count;
                if (spare <= 0)
                {
                    _book.Write("Больше нет в этом вещмешке");
                    return;
                }

                _parcel.Pack(_selection, Mathf.Min(spare, size));
            }
            else
            {
                int amount = count % size;
                if (amount == 0)
                {
                    amount = size;
                }

                _parcel.Unpack(_selection, amount);
            }

            _book.Write("Выбирай вещи и меняй количество кнопками − и +");
        }

        private void Transfer()
        {
            if (_parcel.Count == 0)
            {
                FinishTrade(_supplies.PassItem(_selection, _isMila));
                return;
            }

            FinishTrade(_supplies.PassItems(_parcel, _isMila));
        }

        private void FinishTrade(TransferResult result)
        {
            if (result == TransferResult.Unsafe)
            {
                _book.Write("Враги рядом. Обменяемся, когда станет тише");
                return;
            }

            FinishRequest(result);
        }

        private void Craft(int index)
        {
            if (_parcel.Count > 0)
            {
                _book.Write("Сначала передай стопку или разбери её");
                return;
            }

            TransferResult result = _session.Assemble(index, _isMila, _orders.IsTogether());

            if (result == TransferResult.Missing)
            {
                _book.Write("Не хватает материалов в выбранном вещмешке");
                return;
            }

            if (result != TransferResult.Done)
            {
                _book.Write(_names.Explain(result));
                return;
            }

            Recipe recipe = _session.Workshop.Recipes[index];
            _selection = recipe.Result;
            _book.Write("Собрано    /    " + _names.GetName(_selection) + "   ×" + recipe.Amount);
            _audio.Play("Ready", .39f, .88f, Bus.Interface);
        }

        private void ApplyAid(bool isForMila)
        {
            FinishRequest(_supplies.Aid(isForMila == false, true));
        }

        private void Adjust(int index, int delta)
        {
            switch (index)
            {
                case 0:
                    _options.ChangeSensitivity(delta);
                    break;

                case 1:
                    _options.ChangeFov(delta);
                    break;

                case 2:
                    _options.ChangeShake(delta);
                    break;

                case 3:
                    _options.ChangeVolume(delta);
                    break;

                case 4:
                    _options.ChangePiano(delta);
                    break;
            }

            ApplyLevels();
        }

        private void ApplyLevels()
        {
            _audio.Mixer.SetFloat("MasterVolume", GetDecibels(_options.Volume));
            _audio.Mixer.SetFloat("MusicVolume", GetDecibels(_options.Piano));
        }

        private float GetDecibels(float level)
        {
            return Mathf.Log10(Mathf.Max(.0001f, level)) * 20;
        }
    }
}
