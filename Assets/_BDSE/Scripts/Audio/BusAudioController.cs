using BDSE.Input;
using BDSE.Save;
using BDSE.UI;
using BDSE.Vehicle;
using UnityEngine;

namespace BDSE.Audio
{
    /// <summary>
    /// Manages pre-allocated bus AudioSources driven by vehicle state and GameSettingsService.
    /// Zero allocations in Update.
    /// </summary>
    public sealed class BusAudioController : MonoBehaviour
    {
        private const float IndicatorTickIntervalSeconds = 0.45f;
        private const float PitchSmoothingSpeed = 6.0f;
        private const float ImpactVolumeRefSpeed = 12.0f;

        [Header("Data")]
        [SerializeField] private BusAudioClipSet clipSet;

        [Header("Sources")]
        [SerializeField] private BusController busController;
        [SerializeField] private BusDoorController doorController;
        [SerializeField] private BusInputController inputController;
        [SerializeField] private BusCollisionRelay collisionRelay;
        [SerializeField] private GameSettingsService settingsService;

        [Header("Tuning")]
        [SerializeField] private float referenceMaxSpeedKmh = 90f;

        private AudioSource _engineSource;
        private AudioSource _retarderSource;
        private AudioSource _sfxSource;
        private AudioSource _indicatorSource;

        private float _sfxVolume = 1.0f;
        private float _engineVolume = 0.85f;
        private bool _lastParkingBrake;
        private float _indicatorTimer;
        private bool _muted;

        public float SfxVolume => _sfxVolume;
        public float EngineVolume => _engineVolume;
        public float CurrentEnginePitch => _engineSource != null ? _engineSource.pitch : 0f;
        public bool IsMuted => _muted;

        private void Awake()
        {
            if (busController == null) busController = GetComponent<BusController>();
            if (doorController == null) doorController = GetComponent<BusDoorController>();
            if (collisionRelay == null) collisionRelay = GetComponent<BusCollisionRelay>();

            _engineSource = CreateChannel("Audio_Engine", true);
            _retarderSource = CreateChannel("Audio_Retarder", true);
            _sfxSource = CreateChannel("Audio_Sfx", false);
            _indicatorSource = CreateChannel("Audio_Indicator", false);

            if (clipSet != null)
            {
                if (clipSet.engineLoop != null)
                {
                    _engineSource.clip = clipSet.engineLoop;
                    _engineSource.pitch = clipSet.engineMinPitch;
                    _engineSource.Play();
                }

                if (clipSet.retarderLoop != null)
                {
                    _retarderSource.clip = clipSet.retarderLoop;
                    _retarderSource.volume = 0f;
                    _retarderSource.Play();
                }
            }

            if (busController != null)
            {
                _lastParkingBrake = busController.ParkingBrakeEngaged;
            }
        }

        private void OnEnable()
        {
            if (doorController != null)
            {
                doorController.OnFrontDoorChanged += HandleDoorChanged;
                doorController.OnRearDoorChanged += HandleDoorChanged;
            }

            if (collisionRelay != null)
            {
                collisionRelay.OnImpact += HandleImpact;
            }

            if (settingsService != null)
            {
                settingsService.OnSettingsChanged += ApplySettings;
                ApplySettings(settingsService.Data);
            }
        }

        private void OnDisable()
        {
            if (doorController != null)
            {
                doorController.OnFrontDoorChanged -= HandleDoorChanged;
                doorController.OnRearDoorChanged -= HandleDoorChanged;
            }

            if (collisionRelay != null)
            {
                collisionRelay.OnImpact -= HandleImpact;
            }

            if (settingsService != null)
            {
                settingsService.OnSettingsChanged -= ApplySettings;
            }
        }

        private void Update()
        {
            if (clipSet == null)
            {
                return;
            }

            float dt = Time.deltaTime;
            UpdateEngineAndRetarder(dt);
            UpdateParkingBrakeClick();
            UpdateIndicatorTick(dt);
        }

        public void ApplySettings(GameSettingsData data)
        {
            if (data == null)
            {
                return;
            }

            _sfxVolume = Mathf.Clamp01(data.sfxVolume);
            _engineVolume = Mathf.Clamp01(data.engineVolume);
        }

        public void PlayHorn()
        {
            if (_muted || clipSet == null || clipSet.horn == null || _sfxSource == null)
            {
                return;
            }

            _sfxSource.PlayOneShot(clipSet.horn, _sfxVolume);
        }

        public void SetMuted(bool muted)
        {
            _muted = muted;
            if (_engineSource != null) _engineSource.mute = muted;
            if (_retarderSource != null) _retarderSource.mute = muted;
            if (_sfxSource != null) _sfxSource.mute = muted;
            if (_indicatorSource != null) _indicatorSource.mute = muted;
        }

        private AudioSource CreateChannel(string childName, bool loop)
        {
            var child = new GameObject(childName);
            child.transform.SetParent(transform, false);
            var source = child.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.spatialBlend = 0f;
            return source;
        }

        private void UpdateEngineAndRetarder(float dt)
        {
            if (busController == null)
            {
                return;
            }

            float speedRatio = referenceMaxSpeedKmh > 0.01f
                ? Mathf.Clamp01(busController.SpeedKmh / referenceMaxSpeedKmh)
                : 0f;
            float loadFactor = Mathf.Clamp01(speedRatio * 0.65f + busController.ThrottleInput * 0.35f);

            if (_engineSource != null)
            {
                float targetPitch = Mathf.Lerp(clipSet.engineMinPitch, clipSet.engineMaxPitch, loadFactor);
                float lerpT = 1f - Mathf.Exp(-PitchSmoothingSpeed * dt);
                _engineSource.pitch = Mathf.Lerp(_engineSource.pitch, targetPitch, lerpT);
                float targetVol = Mathf.Lerp(clipSet.engineIdleVolume, clipSet.engineMaxVolume, loadFactor) * _engineVolume;
                _engineSource.volume = _muted ? 0f : targetVol;
            }

            if (_retarderSource != null)
            {
                bool retarderActive = busController.RetarderEngaged
                                      && busController.ThrottleInput <= 0.05f
                                      && busController.SpeedKmh > 3f;
                float targetRetarderVol = (!_muted && retarderActive) ? (0.45f * _sfxVolume * speedRatio) : 0f;
                _retarderSource.volume = targetRetarderVol;
            }
        }

        private void UpdateParkingBrakeClick()
        {
            if (busController == null)
            {
                return;
            }

            bool engaged = busController.ParkingBrakeEngaged;
            if (engaged != _lastParkingBrake)
            {
                _lastParkingBrake = engaged;
                if (!_muted && clipSet.parkingBrakeToggle != null && _sfxSource != null)
                {
                    _sfxSource.PlayOneShot(clipSet.parkingBrakeToggle, _sfxVolume);
                }
            }
        }

        private void UpdateIndicatorTick(float dt)
        {
            if (inputController == null || inputController.Indicator == IndicatorState.Off)
            {
                _indicatorTimer = 0f;
                return;
            }

            _indicatorTimer -= dt;
            if (_indicatorTimer <= 0f)
            {
                _indicatorTimer = IndicatorTickIntervalSeconds;
                if (!_muted && clipSet.indicatorTick != null && _indicatorSource != null)
                {
                    _indicatorSource.PlayOneShot(clipSet.indicatorTick, _sfxVolume * 0.65f);
                }
            }
        }

        private void HandleDoorChanged(bool isOpen)
        {
            if (_muted || clipSet == null || _sfxSource == null)
            {
                return;
            }

            AudioClip clip = isOpen ? clipSet.doorOpen : clipSet.doorClose;
            if (clip != null)
            {
                _sfxSource.PlayOneShot(clip, _sfxVolume);
            }
        }

        private void HandleImpact(float relativeSpeed)
        {
            if (_muted || clipSet == null || clipSet.collisionThud == null || _sfxSource == null)
            {
                return;
            }

            float intensity = Mathf.Clamp01(relativeSpeed / ImpactVolumeRefSpeed);
            if (intensity > 0.08f)
            {
                _sfxSource.PlayOneShot(clipSet.collisionThud, _sfxVolume * intensity);
            }
        }
    }
}
