using UnityEngine;
using UnityEngine.InputSystem;

namespace Landing.World
{
    public class DeviceInput
    {
        private readonly Key[] _slots =
        {
            Key.Digit1,
            Key.Digit2,
            Key.Digit3,
            Key.Digit4,
            Key.Digit5,
            Key.Digit6
        };

        private readonly Key[] _studyKeys = { Key.Digit7, Key.Digit8, Key.Digit9, Key.Digit0 };

        private readonly Key[] _testKeys =
        {
            Key.F1,
            Key.F2,
            Key.F3,
            Key.F4,
            Key.F5,
            Key.F6,
            Key.F7,
            Key.F8,
            Key.F9,
            Key.F10,
            Key.F11,
            Key.F12
        };

        public FieldInput Read(bool isStudy = false)
        {
            FieldInput input = default;
            Keyboard keyboard = Keyboard.current;
            Mouse mouse = Mouse.current;

            if (keyboard != null)
            {
                input.Move = new Vector2(GetAxis(keyboard.aKey, keyboard.dKey), GetAxis(keyboard.sKey, keyboard.wKey));
                input.Lean = GetAxis(keyboard.qKey, keyboard.eKey);
                input.IsPreviousPage = keyboard.qKey.wasPressedThisFrame;
                input.IsNextPage = keyboard.eKey.wasPressedThisFrame;
                input.IsSprint = keyboard.leftShiftKey.isPressed;
                input.IsCrouch = keyboard.leftCtrlKey.isPressed;
                input.IsJump = keyboard.spaceKey.wasPressedThisFrame;
                input.IsBash = keyboard.vKey.wasPressedThisFrame;
                input.IsReload = keyboard.rKey.wasPressedThisFrame;
                input.IsUse = keyboard.fKey.wasPressedThisFrame;
                input.IsUseHeld = keyboard.fKey.isPressed;
                input.IsPack = keyboard.tabKey.wasPressedThisFrame || keyboard.iKey.wasPressedThisFrame;
                input.IsMap = keyboard.mKey.wasPressedThisFrame;
                input.IsCommand = keyboard.cKey.wasPressedThisFrame;
                input.IsLight = keyboard.tKey.wasPressedThisFrame;
                input.IsLayerSwitch = keyboard.lKey.wasPressedThisFrame;
                input.IsLure = keyboard.nKey.wasPressedThisFrame;
                input.IsAid = keyboard.hKey.wasPressedThisFrame;
                input.IsPause = keyboard.escapeKey.wasPressedThisFrame;
                input.IsArmory = keyboard.kKey.wasPressedThisFrame;
                input.IsHint = keyboard.zKey.wasPressedThisFrame;
                input.IsObserving = keyboard.leftAltKey.isPressed;
                input.IsCards = keyboard.f1Key.wasPressedThisFrame;
                input.IsRecall = keyboard.xKey.wasPressedThisFrame;
                input.IsPoint = keyboard.gKey.wasPressedThisFrame;
                input.IsFireOrder = keyboard.bKey.wasPressedThisFrame;
                input.IsReturn = keyboard.enterKey.wasPressedThisFrame;
                input.Selected = ReadIndex(keyboard, _slots);

                if (isStudy && input.Selected == 0)
                {
                    int study = ReadIndex(keyboard, _studyKeys);

                    if (study > 0)
                    {
                        input.Selected = _slots.Length + study;
                    }
                }

                input.TestNumber = ReadIndex(keyboard, _testKeys);
            }

            if (mouse != null)
            {
                input.Pointer = mouse.position.ReadValue();
                input.Look = mouse.delta.ReadValue();
                input.IsHeld = mouse.leftButton.isPressed;
                input.IsPressed = mouse.leftButton.wasPressedThisFrame;
                input.IsAiming = mouse.rightButton.isPressed;
                input.IsHeavy = mouse.rightButton.wasPressedThisFrame;
                input.IsBash |= mouse.middleButton.wasPressedThisFrame;
                float scroll = mouse.scroll.ReadValue().y;

                if (Mathf.Abs(scroll) > .05f)
                {
                    input.Wheel = -(int)Mathf.Sign(scroll);
                }
            }

            return input;
        }

        private int ReadIndex(Keyboard keyboard, Key[] controls)
        {
            for (int i = 0; i < controls.Length; i++)
            {
                if (keyboard[controls[i]].wasPressedThisFrame)
                {
                    return i + 1;
                }
            }

            return 0;
        }

        private int GetAxis(UnityEngine.InputSystem.Controls.ButtonControl negative,
            UnityEngine.InputSystem.Controls.ButtonControl positive)
        {
            int value = 0;

            if (positive.isPressed)
            {
                value++;
            }

            if (negative.isPressed)
            {
                value--;
            }

            return value;
        }
    }
}
