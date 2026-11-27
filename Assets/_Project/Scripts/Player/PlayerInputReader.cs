using UnityEngine;
using UnityEngine.InputSystem;

namespace PizzaShop.Player
{
    /// <summary>
    /// Bir karede oyuncudan okunan girdiler.
    /// Ayrı bir struct olarak tutuluyor ki ileride ağ (Netcode) üzerinden
    /// sunucuya gönderilebilsin.
    /// </summary>
    public struct PlayerInputData
    {
        public Vector2 Move;     // WASD (-1..1)
        public Vector2 Look;     // Fare hareketi (piksel)
        public bool Sprint;      // Shift basılı mı
        public bool JumpPressed; // Bu karede Space'e basıldı mı
    }

    /// <summary>
    /// Klavye ve fareden girdiyi okur. Sadece yerel oyuncuda aktif olmalı.
    /// </summary>
    public class PlayerInputReader : MonoBehaviour
    {
        public PlayerInputData Current { get; private set; }

        private void Update()
        {
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            var data = new PlayerInputData();

            if (keyboard != null)
            {
                Vector2 move = Vector2.zero;
                if (keyboard.wKey.isPressed) move.y += 1f;
                if (keyboard.sKey.isPressed) move.y -= 1f;
                if (keyboard.dKey.isPressed) move.x += 1f;
                if (keyboard.aKey.isPressed) move.x -= 1f;
                data.Move = Vector2.ClampMagnitude(move, 1f);
                data.Sprint = keyboard.leftShiftKey.isPressed;
                data.JumpPressed = keyboard.spaceKey.wasPressedThisFrame;
            }

            // İmleç kilitli değilse (menüdeyken) kamera dönmesin
            if (mouse != null && Cursor.lockState == CursorLockMode.Locked)
            {
                data.Look = mouse.delta.ReadValue();
            }

            Current = data;
        }
    }
}
