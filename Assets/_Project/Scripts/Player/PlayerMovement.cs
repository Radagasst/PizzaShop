using UnityEngine;

namespace PizzaShop.Player
{
    /// <summary>
    /// CharacterController ile yürüme, koşma, zıplama ve yerçekimi.
    /// Hareket, kameranın baktığı yöne göre hesaplanır.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerMovement : MonoBehaviour
    {
        [Header("Hız")]
        [SerializeField] private float walkSpeed = 4f;
        [SerializeField] private float sprintSpeed = 7f;
        [SerializeField] private float acceleration = 12f;
        [SerializeField] private float rotationSpeed = 12f;

        [Header("Zıplama ve Yerçekimi")]
        [SerializeField] private float jumpHeight = 1.2f;
        [SerializeField] private float gravity = -20f;

        [Header("Bağlantılar")]
        [SerializeField] private PlayerInputReader input;
        [Tooltip("Hareket yönü bu kameraya göre hesaplanır. Boşsa ana kamera kullanılır.")]
        [SerializeField] private Transform cameraTransform;

        private CharacterController controller;
        private Vector3 horizontalVelocity;
        private float verticalVelocity;

        public bool IsGrounded => controller.isGrounded;
        public float CurrentSpeed => horizontalVelocity.magnitude;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            if (input == null) input = GetComponent<PlayerInputReader>();
        }

        private void Start()
        {
            if (cameraTransform == null && Camera.main != null)
                cameraTransform = Camera.main.transform;
        }

        private void Update()
        {
            if (input == null) return;
            Simulate(input.Current, Time.deltaTime);
        }

        /// <summary>
        /// Bir karelik hareketi hesaplar. Girdi dışarıdan verildiği için
        /// ileride sunucu tarafında da aynı fonksiyon çalıştırılabilir.
        /// </summary>
        public void Simulate(PlayerInputData data, float deltaTime)
        {
            // Kameraya göre ileri/sağ yönleri (yatay düzlemde)
            Vector3 forward = Vector3.forward;
            Vector3 right = Vector3.right;
            if (cameraTransform != null)
            {
                forward = Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up).normalized;
                right = Vector3.ProjectOnPlane(cameraTransform.right, Vector3.up).normalized;
            }

            Vector3 moveDir = forward * data.Move.y + right * data.Move.x;
            float targetSpeed = data.Sprint ? sprintSpeed : walkSpeed;
            Vector3 targetVelocity = moveDir * targetSpeed;

            horizontalVelocity = Vector3.MoveTowards(
                horizontalVelocity, targetVelocity, acceleration * targetSpeed * deltaTime);

            // Karakteri hareket yönüne döndür
            if (moveDir.sqrMagnitude > 0.001f)
            {
                Quaternion targetRot = Quaternion.LookRotation(moveDir, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotationSpeed * deltaTime);
            }

            // Yerçekimi ve zıplama
            if (controller.isGrounded && verticalVelocity < 0f)
                verticalVelocity = -2f; // Yere yapışık kalsın

            if (controller.isGrounded && data.JumpPressed)
                verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);

            verticalVelocity += gravity * deltaTime;

            Vector3 velocity = horizontalVelocity + Vector3.up * verticalVelocity;
            controller.Move(velocity * deltaTime);
        }
    }
}
