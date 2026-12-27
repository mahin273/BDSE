using UnityEngine;

namespace BDSE.Audio
{
    /// <summary>
    /// Optional audio clip set per bus class. Safe to use before final licensed/recorded SFX are assigned.
    /// </summary>
    [CreateAssetMenu(fileName = "Audio_Bus_ClipSet", menuName = "BDSE/Audio/Bus Audio Clip Set")]
    public sealed class BusAudioClipSet : ScriptableObject
    {
        [Header("Engine")]
        public AudioClip engineLoop;
        [Range(0.5f, 1.5f)] public float engineMinPitch = 0.75f;
        [Range(1.0f, 3.0f)] public float engineMaxPitch = 1.85f;
        [Range(0f, 1f)] public float engineIdleVolume = 0.35f;
        [Range(0f, 1f)] public float engineMaxVolume = 0.85f;

        [Header("Cabin & Controls")]
        public AudioClip doorOpen;
        public AudioClip doorClose;
        public AudioClip indicatorTick;
        public AudioClip horn;

        [Header("Brakes & Impacts")]
        public AudioClip parkingBrakeToggle;
        public AudioClip retarderLoop;
        public AudioClip collisionThud;
    }
}
