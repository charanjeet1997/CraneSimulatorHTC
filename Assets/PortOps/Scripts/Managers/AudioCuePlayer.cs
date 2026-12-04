using PortOps.Data;
using ServiceLocatorFramework;
using UnityEngine;

namespace PortOps.Managers
{
    /// <summary>Plays one-shot cues from a pooled set of AudioSources (VECTOR AudioCueManager pattern). Registered in ServiceLocator.</summary>
    public sealed class AudioCuePlayer : MonoBehaviour
    {
        [SerializeField] private AudioCueLibrary library;
        [SerializeField] private int poolSize = 12;

        private AudioSource[] pool;
        private int next;

        public AudioCueLibrary Library => library;
        public void Configure(AudioCueLibrary lib) => library = lib;

        public static void PlayCue(AudioCue cue, Vector3? at = null)
        {
            if (ServiceLocator.Current != null && ServiceLocator.Current.IsExist(out AudioCuePlayer p)) p.Play(cue, at);
        }

        private void Awake()
        {
            if (ServiceLocator.Current.Has<AudioCuePlayer>()) { Destroy(this); return; }
            ServiceLocator.Current.Register(this);
            pool = new AudioSource[poolSize];
            for (int i = 0; i < poolSize; i++)
            {
                var g = new GameObject("Cue" + i); g.transform.SetParent(transform, false);
                pool[i] = g.AddComponent<AudioSource>(); pool[i].playOnAwake = false;
            }
        }

        private void OnDestroy()
        {
            if (ServiceLocator.Current != null && ServiceLocator.Current.IsExist(out AudioCuePlayer p) && p == this)
                ServiceLocator.Current.Unregister<AudioCuePlayer>();
        }

        public void Play(AudioCue cue, Vector3? at = null)
        {
            if (!library || cue == AudioCue.None) return;
            var e = library.Get(cue);
            if (e == null || e.clips == null || e.clips.Length == 0) return;
            var src = pool[next]; next = (next + 1) % pool.Length;
            src.transform.position = at ?? transform.position;
            src.spatialBlend = at.HasValue ? e.spatialBlend : 0f;
            src.outputAudioMixerGroup = e.mixerGroup;
            src.pitch = Random.Range(e.pitchRange.x, e.pitchRange.y);
            src.PlayOneShot(e.clips[Random.Range(0, e.clips.Length)], e.volume);
        }

        /// <summary>Configures a dedicated looping source for a cue (motors, ambience).</summary>
        public AudioSource CreateLoop(AudioCue cue, Transform parent)
        {
            var e = library ? library.Get(cue) : null;
            if (e == null || e.clips == null || e.clips.Length == 0) return null;
            var g = new GameObject("Loop_" + cue); g.transform.SetParent(parent, false);
            var s = g.AddComponent<AudioSource>();
            s.clip = e.clips[0]; s.loop = true; s.spatialBlend = e.spatialBlend; s.volume = e.volume;
            s.outputAudioMixerGroup = e.mixerGroup; s.dopplerLevel = 0; s.Play();
            return s;
        }
    }
}
