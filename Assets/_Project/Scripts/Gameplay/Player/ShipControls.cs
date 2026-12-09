using System;
using UnityEngine.InputSystem;

namespace ScrapSwarm.Gameplay
{
    /// <summary>
    /// The player's input actions, defined in code so every binding is visible in one place.
    /// The on-screen stick and Vent button (touch) pretend to be a gamepad's left stick and South button,
    /// so the gamepad bindings cover touch too.
    /// </summary>
    public sealed class ShipControls : IDisposable
    {
        public InputAction Move { get; }
        public InputAction Vent { get; }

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

            Vent = new InputAction("Vent", InputActionType.Button);
            Vent.AddBinding("<Keyboard>/space");
            Vent.AddBinding("<Gamepad>/buttonSouth");
        }

        public void Enable()
        {
            Move.Enable();
            Vent.Enable();
        }

        public void Disable()
        {
            Move.Disable();
            Vent.Disable();
        }

        public void Dispose()
        {
            Move.Dispose();
            Vent.Dispose();
        }
    }
}
