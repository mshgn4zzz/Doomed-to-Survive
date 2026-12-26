using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Landing.PlayTests
{
    public class VirtualInput : IDisposable
    {
        private readonly InputSettings.BackgroundBehavior _background;
        private readonly InputSettings.EditorInputBehaviorInPlayMode _editorMode;
        private readonly Keyboard _keys;
        private readonly Mouse _mouse;

        public VirtualInput()
        {
            InputSettings settings = InputSystem.settings;
            _background = settings.backgroundBehavior;
            _editorMode = settings.editorInputBehaviorInPlayMode;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            _keys = InputSystem.AddDevice<Keyboard>();
            _mouse = InputSystem.AddDevice<Mouse>();
        }

        public void Keys(params Key[] keys)
        {
            InputSystem.QueueStateEvent(_keys, new KeyboardState(keys));
        }

        public void Aim(bool isShooting, bool isAiming, float horizontal = 0, float vertical = 0)
        {
            var state = new MouseState { delta = new Vector2(horizontal, vertical) };
            state = state.WithButton(MouseButton.Left, isShooting);
            state = state.WithButton(MouseButton.Right, isAiming);
            InputSystem.QueueStateEvent(_mouse, state);
        }

        public void Scroll(float distance)
        {
            InputSystem.QueueStateEvent(_mouse, new MouseState { scroll = Vector2.up * distance });
        }

        public void Point(Vector2 screenPosition, bool isPressed)
        {
            var state = new MouseState { position = screenPosition };
            InputSystem.QueueStateEvent(_mouse, state.WithButton(MouseButton.Left, isPressed));
        }

        public void Dispose()
        {
            InputSystem.settings.backgroundBehavior = _background;
            InputSystem.settings.editorInputBehaviorInPlayMode = _editorMode;

            if (_keys.added)
            {
                InputSystem.RemoveDevice(_keys);
            }

            if (_mouse.added)
            {
                InputSystem.RemoveDevice(_mouse);
            }
        }
    }
}
