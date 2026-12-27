using System;
using Landing.Application;
using Landing.Audio;
using Landing.Behaviour;
using Landing.Combat;
using Landing.Survival;
using Landing.World;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Landing.Presentation
{
    public partial class BookPresenter : IDisposable
    {
        private readonly FieldBook _book;
        private readonly Stationery _pen;
        private readonly FieldPresenter _field;
        private readonly FieldSimulation _simulation;
        private readonly Expedition _session;
        private readonly FieldNames _names;
        private readonly FieldOptions _options;
        private readonly Soundstage _audio;
        private readonly FieldFeedback _feedback;
        private readonly MilaOrders _orders;
        private readonly MilaDirector _brain;
        private readonly SupplyActions _supplies;
        private readonly Conversation _lines;
        private readonly LabActions _lab;
        private readonly WeaponPlates _plates;
        private readonly RebuildTrial _trial;
        private Item _selection;
        private string _reply;
        private int _closedAt = -4;
        private bool _isMila;
        private bool _isLeaving;
        private bool _isConfirming;

        public BookPresenter(FieldBook book, Stationery pen, FieldPresenter field, FieldSimulation simulation,
            Expedition session, FieldNames names, FieldOptions options, Soundstage audio, FieldFeedback feedback,
            MilaOrders orders, MilaDirector brain, SupplyActions supplies, Conversation lines, LabActions lab,
            WeaponPlates plates, RebuildTrial trial)
        {
            _book = book;
            _pen = pen;
            _field = field;
            _simulation = simulation;
            _session = session;
            _names = names;
            _options = options;
            _audio = audio;
            _feedback = feedback;
            _orders = orders;
            _brain = brain;
            _supplies = supplies;
            _lines = lines;
            _lab = lab;
            _plates = plates;
            _trial = trial;
            _pen.Pressed += OnPressed;
        }

        public BookPage Current { get; private set; }

        public void Start()
        {
            ApplyLevels();
            SetPause(false);
        }

        public bool Consume(FieldInput input)
        {
            if (_isLeaving || Time.frameCount <= _closedAt + 1)
            {
                return true;
            }

            if (input.IsHint)
            {
                _options.ToggleHints();
            }

            if (input.IsPause)
            {
                if (Current != BookPage.Closed)
                {
                    Open(BookPage.Closed);
                    return true;
                }

                Open(BookPage.Pause);
                return true;
            }

            if (input.IsCards)
            {
                Toggle(BookPage.Exercises);
                return true;
            }

            if (input.IsArmory && _session.Player.Body.IsDown == false)
            {
                Toggle(BookPage.Armory);
                return true;
            }

            if (input.IsPack && _session.Player.Body.IsDown == false)
            {
                Toggle(BookPage.Supplies);
                return true;
            }

            if (input.IsCommand && _session.Player.Body.IsDown == false)
            {
                Toggle(BookPage.Partner);
                return true;
            }

            if (Current == BookPage.Closed)
            {
                return false;
            }

            if (Current == BookPage.Partner && input.Selected >= 1 && input.Selected <= 3)
            {
                Ask(input.Selected - 1);
                Refresh();
            }
            else if (Current == BookPage.Armory && input.Selected >= 1)
            {
                _inspected = (WeaponId)(input.Selected - 1);
                Refresh();
            }
            else if (Current == BookPage.Armory && input.IsReturn)
            {
                EquipInspected();
            }
            else if (Current == BookPage.Exercises && input.TestNumber >= 2)
            {
                Test(input.TestNumber);
            }
            else if (input.IsHint)
            {
                Refresh();
            }

            return true;
        }

        public void Open(BookPage page)
        {
            bool isPrivate = page == BookPage.Partner || page == BookPage.Supplies || page == BookPage.Armory;

            if (_session.Player.Body.IsDown && isPrivate)
            {
                _book.Write("Подождите помощи или вернитесь к лифту");
                return;
            }

            _isConfirming = false;
            bool isOpening = Current == BookPage.Closed;
            Current = page;
            _book.Show(page);
            _simulation.ReleaseInput();
            SetPause(page != BookPage.Closed);

            if (Current == BookPage.Closed)
            {
                _closedAt = Time.frameCount;
                _audio.Play("bookClose", .54f, 1, Bus.Interface);
                return;
            }

            string cue = "bookFlip1";

            if (isOpening)
            {
                cue = "bookOpen";
            }

            _audio.Play(cue, .65f, 1, Bus.Interface);
            _book.Write("Игра остановлена     ·     Esc   вернуться на площадку");

            if (Current == BookPage.Partner)
            {
                _reply = GetAnswer(0);
            }
            else if (Current == BookPage.Armory)
            {
                _inspected = _session.Arms.Current.Id;
                _book.Write("1 — 6    выбрать оружие      ·      Enter    взять в руки");
            }

            Refresh();
        }

        public void Dispose()
        {
            _pen.Pressed -= OnPressed;
        }

        private void Toggle(BookPage target)
        {
            if (target == Current)
            {
                Open(BookPage.Closed);
                return;
            }

            Open(target);
        }

        private void SetPause(bool isPaused)
        {
            _field.SetVisible(isPaused == false);
            Cursor.visible = isPaused;

            if (isPaused)
            {
                Cursor.lockState = CursorLockMode.None;
                _audio.Speech.Interrupt();
                Time.timeScale = 0;
                return;
            }

            Cursor.lockState = CursorLockMode.Locked;
            Time.timeScale = 1;
        }

        private void OnPressed(MenuTap tap)
        {
            if (Current == BookPage.Closed || _isLeaving)
            {
                return;
            }

            int index = tap.Index;
            _audio.Play("bookFlip1", .28f, 1.16f, Bus.Interface);

            if (tap.Request != BookAction.Replay)
            {
                _isConfirming = false;
            }

            switch (tap.Request)
            {
                case BookAction.Page:
                    Open((BookPage)index);
                    return;

                case BookAction.Close:
                    Open(BookPage.Closed);
                    return;

                case BookAction.Select:
                    _selection = (Item)index;
                    _book.Write(_names.Describe(_selection));
                    break;

                case BookAction.Owner:
                    _isMila = index == 1;
                    Open(BookPage.Supplies);
                    return;

                case BookAction.Use:
                    UseSelected();
                    return;

                case BookAction.Trade:
                    Transfer();
                    break;

                case BookAction.Craft:
                    Craft(index);
                    break;

                case BookAction.Order:
                    _orders.Direct((Order)index);
                    Open(BookPage.Closed);
                    return;

                case BookAction.Fire:
                    _orders.ToggleFire();
                    _reply = _feedback.Line;
                    break;

                case BookAction.FirstAid:
                    ApplyAid(index == 1);
                    return;

                case BookAction.Dialogue:
                    Ask(index);
                    break;

                case BookAction.Inspect:
                    _inspected = (WeaponId)index;
                    break;

                case BookAction.Equip:
                    EquipInspected();
                    return;

                case BookAction.Test:
                    Test(index);
                    return;

                case BookAction.Hints:
                    _options.ToggleHints();
                    break;

                case BookAction.Increase:
                    Adjust(index, 1);
                    break;

                case BookAction.Decrease:
                    Adjust(index, -1);
                    break;

                case BookAction.Replay:
                    Replay();
                    return;

                case BookAction.Finish:
                    Finish();
                    return;
            }

            Refresh();
        }

        private void Test(int number)
        {
            Open(BookPage.Closed);
            _lab.Execute(number);
        }

        private void Replay()
        {
            if (_isConfirming == false)
            {
                _book.Write("Начать заново? Нажми «Повторить вступление» ещё раз, чтобы подтвердить");
                _isConfirming = true;
                return;
            }

            _isLeaving = true;
            Open(BookPage.Closed);
            SceneManager.LoadSceneAsync("Prologue");
        }

        private void Finish()
        {
            _isLeaving = true;
            Open(BookPage.Closed);
    #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
    #else
            UnityEngine.Application.Quit();
    #endif
        }
    }
}
