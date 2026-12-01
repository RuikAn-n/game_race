using UnityEngine;

namespace Rupu.Act3
{
    /// <summary>第三幕独立玩家控制器：移动、镜头、枪击手势、受击/闪避。</summary>
    public class Act3Player : MonoBehaviour
    {
        public Act3Director director;
        public float moveSpeed = 3.8f;
        public float lookSpeed = 2.2f;
        public float gravity = -22f;
        public float startYaw = 0f;
        public float cameraDistance = 3.3f;
        public float cameraHeight = 1.65f;
        public float cameraRadius = 0.24f;
        public LayerMask cameraCollisionMask = ~(1 << 2);

        public float health = 100f;
        public float invulnerableUntil;
        public float attackReadyAt;
        public bool blocking;

        private CharacterController controller;
        private Camera playerCamera;
        private Animator visualAnimator;
        private float yaw;
        private float pitch = 8f;
        private float verticalVelocity;
        private float currentCameraDistance = 3.3f;

        public Animator VisualAnimator { get { return visualAnimator; } }
        public Camera PlayerCamera { get { return playerCamera; } }

        private void Start()
        {
            controller = GetComponent<CharacterController>();
            visualAnimator = GetComponentInChildren<Animator>();
            yaw = startYaw;
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            playerCamera = Camera.main;
            if (playerCamera != null)
            {
                playerCamera.transform.SetParent(transform, false);
                playerCamera.transform.localPosition = new Vector3(0f, 1.7f, -3.2f);
                playerCamera.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            }
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private void Update()
        {
            blocking = Input.GetMouseButton(1);
            bool blocked = director != null && director.BlocksMovement;
            if (!blocked)
            {
                yaw += Input.GetAxis("Mouse X") * lookSpeed;
                pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * lookSpeed, -20f, 38f);
            }
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            UpdateCamera();
            if (controller == null || !controller.enabled) return;

            Vector3 move = Vector3.zero;
            if (!blocked)
            {
                float h = Input.GetAxisRaw("Horizontal");
                float v = Input.GetAxisRaw("Vertical");
                move = (transform.right * h + transform.forward * v).normalized * moveSpeed;
            }
            if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
            verticalVelocity += gravity * Time.deltaTime;
            move.y = verticalVelocity;
            controller.Move(move * Time.deltaTime);
        }

        private void UpdateCamera()
        {
            if (playerCamera == null) return;
            Vector3 head = transform.position + Vector3.up * cameraHeight;
            Quaternion rot = transform.rotation * Quaternion.Euler(pitch, 0f, 0f);
            Vector3 desired = head + rot * Vector3.back * cameraDistance;
            Vector3 dir = desired - head;
            float distance = dir.magnitude;
            float allowed = distance;
            RaycastHit hit;
            if (Physics.SphereCast(head, cameraRadius, dir.normalized, out hit, distance, cameraCollisionMask, QueryTriggerInteraction.Ignore))
                allowed = Mathf.Clamp(hit.distance - 0.12f, 1.25f, distance);
            currentCameraDistance = Mathf.Lerp(currentCameraDistance, allowed, 12f * Time.deltaTime);
            if (currentCameraDistance > allowed) currentCameraDistance = allowed;
            currentCameraDistance = Mathf.Max(1.1f, currentCameraDistance);
            playerCamera.transform.position = head + dir.normalized * currentCameraDistance;
            playerCamera.transform.rotation = rot;
        }

        public void Teleport(Vector3 position, float newYaw)
        {
            if (controller != null) controller.enabled = false;
            transform.position = position;
            yaw = newYaw;
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            Physics.SyncTransforms();
            if (controller != null) controller.enabled = true;
        }

        public void LookAt(Vector3 target)
        {
            Vector3 d = target - transform.position;
            d.y = 0f;
            if (d.sqrMagnitude < 0.01f) return;
            yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        }

        public void PlayGesture(string state, float seconds)
        {
            if (visualAnimator == null) return;
            visualAnimator.CrossFade(state, 0.12f);
            CancelInvoke("BackToLocomotion");
            Invoke("BackToLocomotion", Mathf.Max(0.2f, seconds));
        }

        private void BackToLocomotion()
        {
            if (visualAnimator != null) visualAnimator.CrossFade("Locomotion", 0.12f);
        }

        public void TakeDamage(float amount)
        {
            if (Time.time < invulnerableUntil) return;
            if (blocking) amount *= 0.3f;
            health = Mathf.Max(0f, health - Mathf.Max(0f, amount));
        }

        public void HealFull()
        {
            health = 100f;
        }

        public void Dodge()
        {
            invulnerableUntil = Time.time + 0.35f;
            PlayGesture("A2_SpearParry", 0.35f);
        }
    }
}
