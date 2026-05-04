using System;
using System.Reflection;
using UnityEngine;

namespace PepelulkaRacers.Vehicle
{
    [DisallowMultipleComponent]
    public sealed class PlayerVehicleInput : MonoBehaviour
    {
        private static readonly Type InputSystemKeyboardType = Type.GetType("UnityEngine.InputSystem.Keyboard, Unity.InputSystem");
        private static readonly PropertyInfo InputSystemKeyboardCurrentProperty = InputSystemKeyboardType?.GetProperty("current", BindingFlags.Public | BindingFlags.Static);
        private static readonly PropertyInfo InputSystemIsPressedProperty = Type.GetType("UnityEngine.InputSystem.Controls.ButtonControl, Unity.InputSystem")?.GetProperty("isPressed");

        public VehicleInputState ReadInputState()
        {
            float throttle = IsPressed(KeyCode.UpArrow, "upArrowKey") ? 1f : 0f;
            float steering = 0f;
            if (IsPressed(KeyCode.LeftArrow, "leftArrowKey"))
            {
                steering -= 1f;
            }

            if (IsPressed(KeyCode.RightArrow, "rightArrowKey"))
            {
                steering += 1f;
            }

            float brake = IsPressed(KeyCode.DownArrow, "downArrowKey") ? 1f : 0f;
            bool nitroPressed = IsPressed(KeyCode.LeftShift, "leftShiftKey");
            bool handbrakePressed = IsPressed(KeyCode.Space, "spaceKey");
            return new VehicleInputState(throttle, steering, brake, nitroPressed, handbrakePressed);
        }

        private static bool IsPressed(KeyCode legacyKey, string inputSystemKeyProperty)
        {
            if (TryReadInputSystemKey(inputSystemKeyProperty, out bool inputSystemPressed))
            {
                return inputSystemPressed;
            }

            try
            {
                return Input.GetKey(legacyKey);
            }
            catch (InvalidOperationException)
            {
                return false;
            }
        }

        private static bool TryReadInputSystemKey(string inputSystemKeyProperty, out bool isPressed)
        {
            isPressed = false;
            if (InputSystemKeyboardCurrentProperty == null || InputSystemIsPressedProperty == null)
            {
                return false;
            }

            object keyboard = InputSystemKeyboardCurrentProperty.GetValue(null);
            if (keyboard == null)
            {
                return false;
            }

            PropertyInfo keyProperty = keyboard.GetType().GetProperty(inputSystemKeyProperty, BindingFlags.Instance | BindingFlags.Public);
            object keyControl = keyProperty?.GetValue(keyboard);
            if (keyControl == null)
            {
                return false;
            }

            object value = InputSystemIsPressedProperty.GetValue(keyControl);
            if (value is bool typed)
            {
                isPressed = typed;
                return true;
            }

            return false;
        }
    }
}
