using Landing.Application;
using Landing.Survival;
using UnityEngine;

namespace Landing.World
{
    public class StudyRoutines
    {
        private readonly Workshop _workshop = new Workshop();
        private readonly FieldCraft _craft = new FieldCraft();
        private readonly ItemUse _use = new ItemUse();
        private readonly MilaArms _arms;
        private readonly Survivor _model = new Survivor();
        private float _previous = -1;

        public StudyRoutines(MilaArms arms)
        {
            _arms = arms;
        }

        public void Reset()
        {
            _craft.Cancel();
            _use.Cancel();
            _previous = -1;
        }

        public void Play(StudyPlayback playback, Vector3 position, Vector3 heading)
        {
            float now = playback.Seconds;
            _arms.IsRelief = playback.Relief;
            Vector3 target = position + heading * 2.5f + Vector3.up * 1.32f;
            if (playback.Motion == StudyMotion.Talk)
            {
                _arms.RehearseSpeech(target, now);
                return;
            }

            if (playback.Motion == StudyMotion.Defend)
            {
                float phase = Mathf.Clamp01((now - .392f) / .414f);
                _arms.Defend(target, true, phase);
                return;
            }

            bool isCrafting = playback.Motion >= StudyMotion.Roll;
            float dt = now - _previous;
            if (_previous < 0 || dt < 0)
            {
                dt = now;
                Start(GetItem(playback.Motion), isCrafting);
            }

            _previous = now;
            if (isCrafting)
            {
                _craft.Advance(dt, true);
                _arms.Improvise(_craft, heading, 0);
                return;
            }

            UseStep step = _use.Advance(dt, _model.Body, _model.Body, true, true);
            if (step == UseStep.Applied)
            {
                _use.Confirm();
            }

            if (_use.Item == Item.Water || _use.Item == Item.Broth)
            {
                _arms.TakeMeal(_use, heading);
            }
            else
            {
                _arms.TreatSelf(_use, heading, 0);
            }
        }

        private void Start(Item item, bool isCrafting)
        {
            if (isCrafting)
            {
                Recipe recipe = _workshop.Find(item);
                Refill(recipe.First, recipe.Cost);
                Refill(recipe.Second, recipe.Extra);
                _model.Pack.TryRemove(item, _model.Pack.Count(item));
                _craft.Begin(recipe, _model);
                return;
            }

            _use.Begin(item, _model.Body, _model.Body, UseIntent.Self, true);
        }

        private void Refill(Item item, int amount)
        {
            int need = amount - _model.Pack.Count(item);
            if (need > 0)
            {
                _model.Pack.Add(item, need);
            }
        }

        private Item GetItem(StudyMotion motion)
        {
            switch (motion)
            {
                case StudyMotion.Drink:
                case StudyMotion.Decant:
                    return Item.Water;

                case StudyMotion.Lunch:
                    return Item.Broth;

                case StudyMotion.Medicine:
                    return Item.Medkit;

                case StudyMotion.Tablets:
                    return Item.Tablets;

                case StudyMotion.Filter:
                    return Item.Filter;

                default:
                    return Item.Bandage;
            }
        }
    }
}
