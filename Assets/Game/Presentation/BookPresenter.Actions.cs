using Landing.Application;
using Landing.Audio;
using Landing.Behaviour;
using Landing.Survival;
using UnityEngine;

namespace Landing.Presentation
{
    public partial class BookPresenter
    {
        private void UseSelected()
        {
            TransferResult result = _session.Use(_selection, _isMila, _orders.IsTogether(), _enemies.IsSafe());

            if (result != TransferResult.Done)
            {
                _book.Write(_names.Explain(result));
                return;
            }

            if (_selection == Item.Bedroll)
            {
                _feedback.ShowRest();
                _feedback.Tell("Удалось немного поспать");
            }

            if (_selection == Item.Water || _selection == Item.Tablets)
            {
                _audio.Play("impactGlass_light_000", .39f, 1.08f, Bus.Interface);
            }
            else
            {
                _audio.Play("cloth2", .52f);
            }

            _book.Write("Использовано    /    " + _names.GetName(_selection));
        }

        private void Transfer()
        {
            TransferResult result = _session.Exchange(_selection, _isMila, _orders.IsTogether());

            if (result != TransferResult.Done)
            {
                _book.Write(_names.Explain(result));
                return;
            }

            _audio.Play("beltHandle1", .6f);
            string verb = "Мила получила";

            if (_isMila)
            {
                verb = "Мила передала";
            }

            _book.Write(verb + "    /    " + _names.GetName(_selection));
        }

        private void Craft(int index)
        {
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
            TransferResult result = _session.Treat(isForMila, _orders.IsTogether());

            if (result != TransferResult.Done)
            {
                _book.Write(_names.Explain(result));
                return;
            }

            _audio.Play("cloth1");
            _reply = "Так лучше? Посиди пока, я погляжу по сторонам.";

            if (isForMila)
            {
                _reply = "Ай… Спасибо. Теперь вроде держится.";
            }

            _feedback.Say(_reply);
            _book.Write("Перевязка завершена");
        }

        private string GetAnswer(int question)
        {
            Breed? breed = null;

            if (_brain.Target != null && _brain.Target.Mind.IsDead == false)
            {
                breed = _brain.Target.Mind.Kind;
            }

            return _lines.Answer(question, breed, _orders.IsTogether());
        }

        private void Ask(int question)
        {
            _reply = GetAnswer(question);

            if (_session.Mila.Body.IsDown == false)
            {
                _feedback.Say(_reply, 4.1f);
            }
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
