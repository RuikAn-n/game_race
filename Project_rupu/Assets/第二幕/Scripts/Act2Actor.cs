using UnityEngine;

namespace Rupu.Act2
{
    public class Act2Actor : MonoBehaviour
    {
        public string actorName;
        public Transform player;
        public float faceRadius = 5f;
        public string ambient = "Idle";

        private Animator animator;
        private Quaternion home;
        private float speed;

        private void Start()
        {
            animator = GetComponentInChildren<Animator>();
            home = transform.rotation;
        }

        private void Update()
        {
            if (player != null && Vector3.Distance(player.position, transform.position) < faceRadius)
            {
                Vector3 d = player.position - transform.position;
                d.y = 0f;
                if (d.sqrMagnitude > 0.01f)
                    transform.rotation = Quaternion.RotateTowards(transform.rotation,
                        Quaternion.LookRotation(d), 140f * Time.deltaTime);
            }
            if (animator != null)
            {
                float now = transform.position.sqrMagnitude;
                if (Time.frameCount % 10 == 0) speed = Mathf.Lerp(speed, 0f, 0.3f);
                animator.SetFloat("Speed", speed);
            }
        }

        public void Speak(string title)
        {
            if (animator != null) animator.CrossFade("TalkLoop", 0.15f);
        }

        public void StopSpeak()
        {
            if (animator != null) animator.CrossFade("Locomotion", 0.15f);
        }

        public void Play(string state, float seconds)
        {
            if (animator != null) animator.CrossFade(state, 0.15f);
            CancelInvoke("StopSpeak");
            Invoke("StopSpeak", Mathf.Max(0.2f, seconds));
        }
    }
}
