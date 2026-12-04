using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace PortOps
{
    /// <summary>Every sound the game can make. Gameplay code asks for a cue, never for a clip.</summary>
    public enum AudioCue
    {
        None, UiClick, UiHover, Success, StepComplete, Warning, Alarm,
        LockClunk, UnlockRelease, SpreaderContact, Placement,
        MotorHoist, MotorTrolley, MotorGantry, PortAmbience, CabinAmbience
    }
}

namespace PortOps.Data
{
    [Serializable]
    public sealed class AudioCueEntry
    {
        public AudioCue cue;
        public AudioClip[] clips;
        [Range(0, 1)] public float volume = 0.8f;
        public Vector2 pitchRange = new Vector2(0.97f, 1.03f);
        [Tooltip("0 = 2D (UI, cabin alerts), 1 = fully 3D (machines, environment)")] [Range(0, 1)] public float spatialBlend;
        public bool loop;
        public AudioMixerGroup mixerGroup;
    }

    [Serializable]
    public sealed class SpreaderStateCue { public SpreaderState state; public AudioCue cue; }

    /// <summary>
    /// Data for all audio: which clips a cue uses, and which game events trigger which cue.
    /// Swap clips (synthesized starters → licensed recordings) here without touching code.
    /// </summary>
    [CreateAssetMenu(menuName = "PORT OPS/Audio Cue Library", fileName = "AudioCueLibrary")]
    public sealed class AudioCueLibrary : ScriptableObject
    {
        public List<AudioCueEntry> cues = new List<AudioCueEntry>();

        [Header("Event → cue bindings")]
        public List<SpreaderStateCue> spreaderStateCues = new List<SpreaderStateCue>();
        public AudioCue interlockDenied = AudioCue.Warning;
        public AudioCue emergencyStop = AudioCue.Alarm;
        public AudioCue missionStepComplete = AudioCue.StepComplete;
        public AudioCue jobComplete = AudioCue.Success;

        [Header("Motor loops (driven by axis speed)")]
        public Vector2 motorPitch = new Vector2(0.6f, 1.4f);
        public Vector2 motorVolume = new Vector2(0f, 0.7f);

        private Dictionary<AudioCue, AudioCueEntry> map;
        public AudioCueEntry Get(AudioCue cue)
        {
            if (map == null) { map = new Dictionary<AudioCue, AudioCueEntry>(); foreach (var e in cues) if (e != null) map[e.cue] = e; }
            return map.TryGetValue(cue, out var v) ? v : null;
        }
        private void OnValidate() => map = null;
    }
}
