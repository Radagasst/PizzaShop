using UnityEngine;
using UnityEngine.InputSystem;
using PizzaShop.Player;

namespace PizzaShop.CameraSystem
{
    /// <summary>
    /// Oyuncunun arkasından takip eden, fareyle döndürülen üçüncü şahıs kamera.
    /// Duvarların içine girmemek için önündeki engelleri kontrol eder.
    /// Esc imleci serbest bırakır, sol tık tekrar kilitler.
    /// </summary>
    public class ThirdPersonCamera : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private PlayerInputReader input;

        [Header("Konum")]
        [SerializeField] private Vector3 pivotOffset = new Vector3(0f, 1.5f, 0f);
        [SerializeField] private float distance = 5f;
        [SerializeField] private float minDistance = 1f;
        [SerializeField] private float collisionRadius = 0.25f;
        [SerializeField] private LayerMask collisionMask = ~0;

        [Header("Fare")]
        [SerializeField] private float sensitivity = 0.15f;
        [SerializeField] private float minPitch = -30f;
        [SerializeField] private float maxPitch = 70f;
        [SerializeField] private bool invertY = false;

        private float yaw;
        private float pitch = 15f;

        public void SetTarget(Transform newTarget, PlayerInputReader newInput)
        {
            target = newTarget;
            input = newInput;
            if (target != null) yaw = target.eulerAngles.y;
        }

        private void Start()
        {
            if (target != null) yaw = target.eulerAngles.y;
            LockCursor(true);
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) LockCursor(false);
            if (mouse != null && mouse.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked)
                LockCursor(true);
        }

        private void LateUpdate()
        {
            if (target == null) return;

            if (input != null)
            {
                Vector2 look = input.Current.Look * sensitivity;
                yaw += look.x;
                pitch += invertY ? look.y : -look.y;
                pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
            }

            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 pivot = target.position + pivotOffset;
            Vector3 direction = rotation * Vector3.back;

            float finalDistance = distance;
            if (Physics.SphereCast(pivot, collisionRadius, direction, out RaycastHit hit, distance,
                    collisionMask, QueryTriggerInteraction.Ignore))
            {
                // Oyuncunun kendi collider'ına çarpmayı yok say
                if (!hit.transform.IsChildOf(target))
                    finalDistance = Mathf.Max(minDistance, hit.distance);
            }

            transform.SetPositionAndRotation(pivot + direction * finalDistance, rotation);
        }

        private static void LockCursor(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
