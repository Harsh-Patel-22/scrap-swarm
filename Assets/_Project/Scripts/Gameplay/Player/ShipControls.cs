using System;
using UnityEngine.InputSystem;

namespace ScrapSwarm.Gameplay
{
    /// <summary>
    /// The player's input actions, defined in code so every binding is visible in one place.
    /// The on-screen stick (touch) pretends to be a gamepad left stick, so the gamepad binding covers it too.
    /// The Vent action is added here in M3.
    /// </summary>
    public sealed class ShipControls : IDisposable
    {
        public InputAction Move { get; }

        public ShipControls()
        {
            Move = new InputAction("Move", InputActionType.Value, expectedControlType: "Vector2");

            Move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");

            Move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow")
                .With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow")
                .With("Right", "<Keyboard>/rightArrow");

            Move.AddBinding("<Gamepad>/leftStick");
        }

        public void Enable() => Move.Enable();

        public void Disable() => Move.Disable();

        public void Dispose() => Move.Dispose();
    }
}
