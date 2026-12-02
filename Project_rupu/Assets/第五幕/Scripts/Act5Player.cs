using UnityEngine;
using Rupu.Act4;

namespace Rupu.Act5
{
    /// <summary>
    /// 第四幕玩家：第三人称走动（同第三幕 Act3Player 的做法：CharacterController + 镜头球形碰撞），
    /// 外加：Speed 参数驱动走跑、手上托物（carry）、脚本位移（爬梯/下井时关掉 CharacterController）、
    /// V 键切俯视（隐藏屋顶，由 Act5Director 处理）。
    /// </summary>
    public class Act5Player : MonoBehaviour
    {
        public Act5Director director;
        public float moveSpeed = 3.2f;
        public float lookSpeed = 2.2f;
        public float gravity = -22f;
        public float startYaw = 180f;
        public float cameraDistance = 3.0f;
        public float cameraHeight = 1.6f;
        public float cameraRadius = 0.22f;
        public Transform carry;           // 托物挂点（胸前）
        public bool topDown;
        public float topDownHeight = 22f;
        public Vector3? cameraOverride;      // 结局镜头：导演直接给位置
        public Quaternion cameraOverrideRot;

        private CharacterController controller;
        private Camera playerCamera;
        private Animator animator;
        private float yaw;
        private float pitch = 10f;
        private float verticalVelocity;
        private float currentCameraDistance = 3f;
        private bool scripted;
        private string holding = "";
        private float gestureUntil = -1f;

        public Animator Anim { get { if (animator == null) animator = GetComponentInChildren<Animator>(); return animator; } }
        public Camera Cam { get { return playerCamera; } }
        public bool Scripted { get { return scripted; } }
        public float Yaw { get { return yaw; } }

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            animator = GetComponentInChildren<Animator>();
            yaw = startYaw;
        }

        private void Start()
        {
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            playerCamera = Camera.main;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private void Update()
        {
            bool blocked = director != null && director.BlocksMovement;
            if (!blocked && !topDown)
            {
                yaw += Input.GetAxis("Mouse X") * lookSpeed;
                pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * lookSpeed, -25f, 45f);
            }
            if (!scripted) transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            if (gestureUntil > 0f && Time.time > gestureUntil)
            {
                gestureUntil = -1f;
                if (holding.Length == 0) Play("");
            }

            Vector3 move = Vector3.zero;
            if (!scripted && controller != null && controller.enabled)
            {
                if (!blocked)
                {
                    float h = Input.GetAxisRaw("Horizontal");
                    float v = Input.GetAxisRaw("Vertical");
                    Vector3 fwd = topDown ? Vector3.forward : transform.forward;
                    Vector3 right = topDown ? Vector3.right : transform.right;
                    move = (right * h + fwd * v).normalized * moveSpeed;
                    if (topDown && move.sqrMagnitude > 0.01f)
                    {
                        yaw = Mathf.Atan2(move.x, move.z) * Mathf.Rad2Deg;
                        transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                    }
                }
                if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
                verticalVelocity += gravity * Time.deltaTime;
                Vector3 m = move; m.y = verticalVelocity;
                controller.Move(m * Time.deltaTime);
            }
            if (Anim != null && Anim.runtimeAnimatorController != null)
                Anim.SetFloat("Speed", new Vector2(move.x, move.z).magnitude);
        }

        private void LateUpdate()
        {
            UpdateCamera();
        }

        private void UpdateCamera()
        {
            if (playerCamera == null) return;
            if (cameraOverride.HasValue)
            {
                playerCamera.transform.position = Vector3.Lerp(playerCamera.transform.position, cameraOverride.Value, 2.5f * Time.deltaTime);
                playerCamera.transform.rotation = Quaternion.Slerp(playerCamera.transform.rotation, cameraOverrideRot, 2.5f * Time.deltaTime);
                return;
            }
            if (topDown)
            {
                Vector3 target = transform.position + new Vector3(0f, topDownHeight, -topDownHeight * 0.32f);
                playerCamera.transform.position = Vector3.Lerp(playerCamera.transform.position, target, 8f * Time.deltaTime);
                playerCamera.transform.rotation = Quaternion.Slerp(playerCamera.transform.rotation, Quaternion.Euler(72f, 0f, 0f), 8f * Time.deltaTime);
                return;
            }
            Vector3 head = transform.position + Vector3.up * cameraHeight;
            Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 desired = head + rot * Vector3.back * cameraDistance;
            Vector3 dir = desired - head;
            float distance = dir.magnitude;
            float allowed = distance;
            RaycastHit hit;
            if (Physics.SphereCast(head, cameraRadius, dir.normalized, out hit, distance, ~(1 << 2), QueryTriggerInteraction.Ignore))
                allowed = Mathf.Clamp(hit.distance - 0.1f, 0.6f, distance);
            currentCameraDistance = Mathf.Lerp(currentCameraDistance, allowed, 12f * Time.deltaTime);
            if (currentCameraDistance > allowed) currentCameraDistance = allowed;
            playerCamera.transform.position = head + dir.normalized * currentCameraDistance;
            playerCamera.transform.rotation = rot;
        }

        // ------------------------------------------------------------ 供导演调用
        public void Teleport(Vector3 position, float newYaw)
        {
            bool was = controller != null && controller.enabled;
            if (controller != null) controller.enabled = false;
            transform.position = position;
            yaw = newYaw;
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            Physics.SyncTransforms();
            if (controller != null && was && !scripted) controller.enabled = true;
            verticalVelocity = 0f;
        }

        public void Face(Vector3 target)
        {
            Vector3 d = target - transform.position; d.y = 0f;
            if (d.sqrMagnitude < 0.0004f) return;
            yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        }

        /// <summary>脚本位移（爬梯、下井）：关掉 CharacterController，由导演直接改 position。</summary>
        public void SetScripted(bool on)
        {
            scripted = on;
            if (controller != null) controller.enabled = !on;
            if (!on) { verticalVelocity = 0f; Physics.SyncTransforms(); }
        }

        /// <summary>播一个动作 seconds 秒后回到走跑；state 为空直接回走跑。</summary>
        public void Gesture(string state, float seconds)
        {
            holding = "";
            Play(state);
            gestureUntil = string.IsNullOrEmpty(state) ? -1f : Time.time + Mathf.Max(0.2f, seconds);
        }

        /// <summary>一直保持某个动作（按住 E 时的循环、爬梯），直到 Release。</summary>
        public void Hold(string state)
        {
            if (holding == state) return;
            holding = state ?? "";
            gestureUntil = -1f;
            Play(holding);
        }

        public void Release()
        {
            if (holding.Length == 0) return;
            holding = "";
            Play("");
        }

        void Play(string state)
        {
            var a = Anim;
            if (a == null || a.runtimeAnimatorController == null) return;
            string s = string.IsNullOrEmpty(state) ? "Locomotion" : state;
            int hash = Animator.StringToHash(s);
            if (a.HasState(0, hash)) a.CrossFadeInFixedTime(hash, 0.2f, 0);
        }
    }
}
