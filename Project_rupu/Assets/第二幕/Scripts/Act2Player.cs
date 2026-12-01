using UnityEngine;

namespace Rupu.Act2
{
    public class Act2Player : MonoBehaviour
    {
        public Act2Director director;
        public float moveSpeed = 3.8f;
        public float lookSpeed = 2.2f;
        public float gravity = -22f;
        public float startYaw = 0f;
        public float cameraDistance = 3.2f;
        public float cameraHeight = 1.65f;
        public float cameraRadius = 0.24f;
        public LayerMask cameraCollisionMask = ~(1 << 2);
        private float currentCameraDistance = 3.2f;

        private CharacterController controller;
        private Camera playerCamera;
        private Animator visualAnimator;
        private float yaw;
        private float pitch = 8f;
        private float verticalVelocity;
        private Transform focus;
        private Vector3 savedCameraLocal;

        public Camera PlayerCamera => playerCamera;
        public Animator VisualAnimator => visualAnimator;

        public void FocusOn(Transform target)
        {
            focus = target;
            if (playerCamera != null) savedCameraLocal = playerCamera.transform.localPosition;
        }

        public void ClearFocus()
        {
            focus = null;
            if (playerCamera != null) playerCamera.transform.localPosition = savedCameraLocal;
        }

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
            bool blocked = director != null && director.BlocksMovement;
            if (!blocked)
            {
                yaw += Input.GetAxis("Mouse X") * lookSpeed;
                pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * lookSpeed, -20f, 38f);
            }
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            if (focus != null && playerCamera != null)
            {
                Vector3 p = focus.position + new Vector3(0f, 2.1f, -2.3f);
                playerCamera.transform.position = p;
                playerCamera.transform.LookAt(focus.position + Vector3.up * 0.9f);
                return;
            }

            UpdateCameraCollision();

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

        private void UpdateCameraCollision()
        {
            if (playerCamera == null) return;
            Vector3 head = transform.position + Vector3.up * cameraHeight;
            Quaternion rot = transform.rotation * Quaternion.Euler(pitch, 0f, 0f);
            Vector3 desired = head + rot * Vector3.back * cameraDistance;
            Vector3 dir = desired - head;
            float distance = dir.magnitude;
            if (distance < 0.05f) return;
            RaycastHit hit;
            float allowed = distance;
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

        public void LookAt(Vector3 target, float duration)
        {
            // 第二幕的镜头只做一次性转向，保持原型简单。
            Vector3 direction = target - transform.position;
            if (direction.sqrMagnitude < 0.01f) return;
            yaw = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        }

        public void PlayGesture(string state, float seconds)
        {
            if (visualAnimator == null) return;
            visualAnimator.CrossFade(state, 0.15f);
            CancelInvoke("BackToLocomotion");
            Invoke("BackToLocomotion", Mathf.Max(0.2f, seconds));
        }

        private void BackToLocomotion()
        {
            if (visualAnimator != null) visualAnimator.CrossFade("Locomotion", 0.15f);
        }
    }
}
