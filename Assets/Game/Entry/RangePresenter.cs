using System;
using Landing.Audio;
using Landing.Presentation;
using Landing.World;
using UnityEngine;
using VContainer.Unity;

namespace Landing.Entry
{
    public class RangePresenter : IStartable, ITickable, IDisposable
    {
        private readonly DeviceInput _input;
        private readonly Soundstage _audio;
        private readonly FieldSimulation _simulation;
        private readonly FieldPresenter _field;
        private readonly BookPresenter _book;
        private readonly FieldInteraction _use;
        private readonly Surveyor _survey;
        private readonly ChartPresenter _chart;

        public RangePresenter(DeviceInput input, Soundstage audio, FieldSimulation simulation,
            FieldPresenter field, BookPresenter book, FieldInteraction use, Surveyor survey,
            ChartPresenter chart)
        {
            _input = input;
            _audio = audio;
            _simulation = simulation;
            _field = field;
            _book = book;
            _use = use;
            _survey = survey;
            _chart = chart;
        }

        public void Start()
        {
            _audio.StartMusic(.23f, 39.5f);
            _audio.StartAmbience(.27f);
            _book.Start();
            _survey.Explore();
        }

        public void Tick()
        {
            FieldInput input = _input.Read();

            if (_book.Current == BookPage.Closed)
            {
                input = _chart.Read(input);
            }

            if (_book.Consume(input))
            {
                return;
            }

            float dt = Mathf.Min(.06f, Time.deltaTime);
            _simulation.Advance(input, dt);
            _survey.Explore();
            _chart.Advance(dt);
            _field.Refresh(Time.deltaTime, input.IsObserving || _chart.IsVisible);

            if (_use.IsTalking)
            {
                _book.Open(BookPage.Partner);
            }
        }

        public void Dispose()
        {
            Time.timeScale = 1;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}
