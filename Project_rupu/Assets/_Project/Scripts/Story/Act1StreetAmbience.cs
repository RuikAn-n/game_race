using UnityEngine;

namespace Rupu
{
    public class Act1StreetAmbience : MonoBehaviour
    {
        public Act1Director director;
        public Act1Player player;
        public float minInterval = 4f;
        public float maxInterval = 8f;

        private AudioSource source;
        private float next;

        private void Start()
        {
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 4f;
            source.maxDistance = 32f;
            source.volume = 0.55f;
            next = Time.time + Random.Range(2f, 5f);
        }

        private void Update()
        {
            if (director == null || director.stage != Act1Director.Stage.Street) return;
            if (director.BlocksMovement)
            {
                if (source != null && source.isPlaying) source.Pause();
                return;
            }
            if (source != null && !source.isPlaying && source.time > 0f) source.UnPause();

            if (Time.time < next) return;
            next = Time.time + Random.Range(minInterval, maxInterval);
            AudioClip clip = Resources.Load<AudioClip>(Random.value > 0.5f ? "Act1Audio/scream" : "Act1Audio/cry");
            if (clip != null) source.PlayOneShot(clip, 0.8f);
        }
    }
}
