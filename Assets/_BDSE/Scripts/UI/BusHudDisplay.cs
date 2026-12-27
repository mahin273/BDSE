using BDSE.Input;
using BDSE.Vehicle;
using TMPro;
using UnityEngine;

namespace BDSE.UI
{
    /// <summary>
    /// Displays speed, gear, parking brake / retarder status, and blinking indicators.
    /// Uses pre-allocated char buffers fed to TMP_Text.SetCharArray (zero allocations in Update).
    /// </summary>
    public sealed class BusHudDisplay : MonoBehaviour
    {
        private const int BufferSize = 32;
        private const float BlinkPeriodSeconds = 0.5f;

        private static readonly char[] SuffixKmh = " km/h".ToCharArray();
        private static readonly char[] GearReverse = "R".ToCharArray();
        private static readonly char[] GearNeutral = "N".ToCharArray();
        private static readonly char[] StatusNone = "--".ToCharArray();
        private static readonly char[] StatusPb = "PB".ToCharArray();
        private static readonly char[] StatusRet = "RET".ToCharArray();
        private static readonly char[] StatusPbRet = "PB RET".ToCharArray();

        private static readonly Color IndicatorOnColor = new Color(1.0f, 0.72f, 0.12f, 1f);
        private static readonly Color IndicatorOffColor = new Color(0.45f, 0.48f, 0.52f, 0.35f);

        [Header("References")]
        [SerializeField] private BusController bus;
        [SerializeField] private BusInputController inputController;
        [SerializeField] private TMP_Text speedText;
        [SerializeField] private TMP_Text gearText;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private TMP_Text leftIndicatorText;
        [SerializeField] private TMP_Text rightIndicatorText;

        [Header("Timing")]
        [SerializeField, Range(0.05f, 0.5f)] private float refreshInterval = 0.1f;

        private readonly char[] _speedBuffer = new char[BufferSize];
        private readonly char[] _gearBuffer = new char[8];

        private float _refreshTimer;
        private float _blinkTimer;
        private bool _blinkPhase;
        private int _lastSpeed = -1;
        private GearMode _lastGear = (GearMode)99;
        private int _lastAutoGear = -1;
        private int _lastStatusKey = -1;

        private void Awake()
        {
            RefreshDisplay(true);
            ApplyIndicatorColors(false, false);
        }

        private void Update()
        {
            UpdateIndicators();

            _refreshTimer += Time.unscaledDeltaTime;
            if (_refreshTimer < refreshInterval)
            {
                return;
            }

            _refreshTimer = 0f;
            RefreshDisplay(false);
        }

        private void UpdateIndicators()
        {
            IndicatorState state = inputController != null ? inputController.Indicator : IndicatorState.Off;
            if (state == IndicatorState.Off)
            {
                _blinkTimer = 0f;
                _blinkPhase = false;
                ApplyIndicatorColors(false, false);
                return;
            }

            _blinkTimer += Time.unscaledDeltaTime;
            if (_blinkTimer >= BlinkPeriodSeconds)
            {
                _blinkTimer = 0f;
                _blinkPhase = !_blinkPhase;
            }

            bool leftOn = _blinkPhase && (state == IndicatorState.Left || state == IndicatorState.Hazard);
            bool rightOn = _blinkPhase && (state == IndicatorState.Right || state == IndicatorState.Hazard);
            ApplyIndicatorColors(leftOn, rightOn);
        }

        private void ApplyIndicatorColors(bool leftOn, bool rightOn)
        {
            if (leftIndicatorText != null)
            {
                leftIndicatorText.color = leftOn ? IndicatorOnColor : IndicatorOffColor;
            }

            if (rightIndicatorText != null)
            {
                rightIndicatorText.color = rightOn ? IndicatorOnColor : IndicatorOffColor;
            }
        }

        private void RefreshDisplay(bool force)
        {
            if (bus == null)
            {
                return;
            }

            int speed = Mathf.RoundToInt(bus.SpeedKmh);
            if (speedText != null && (force || speed != _lastSpeed))
            {
                _lastSpeed = speed;
                int len = WriteInt(_speedBuffer, 0, speed);
                len = WriteChars(_speedBuffer, len, SuffixKmh);
                speedText.SetCharArray(_speedBuffer, 0, len);
            }

            GearMode gear = bus.CurrentGear;
            int autoGear = bus.AutoGearNumber;
            if (gearText != null && (force || gear != _lastGear || autoGear != _lastAutoGear))
            {
                _lastGear = gear;
                _lastAutoGear = autoGear;
                int len;
                if (gear == GearMode.Reverse)
                {
                    len = WriteChars(_gearBuffer, 0, GearReverse);
                }
                else if (gear == GearMode.Neutral)
                {
                    len = WriteChars(_gearBuffer, 0, GearNeutral);
                }
                else
                {
                    _gearBuffer[0] = 'D';
                    len = WriteInt(_gearBuffer, 1, Mathf.Max(1, autoGear));
                }

                gearText.SetCharArray(_gearBuffer, 0, len);
            }

            int statusKey = (bus.ParkingBrakeEngaged ? 1 : 0) | (bus.RetarderEngaged ? 2 : 0);
            if (statusText != null && (force || statusKey != _lastStatusKey))
            {
                _lastStatusKey = statusKey;
                char[] chars = statusKey switch
                {
                    1 => StatusPb,
                    2 => StatusRet,
                    3 => StatusPbRet,
                    _ => StatusNone
                };
                statusText.SetCharArray(chars, 0, chars.Length);
            }
        }

        private static int WriteChars(char[] buffer, int index, char[] source)
        {
            for (int i = 0; i < source.Length && index < buffer.Length; i++)
            {
                buffer[index++] = source[i];
            }

            return index;
        }

        private static int WriteInt(char[] buffer, int index, int value)
        {
            if (value <= 0)
            {
                if (index < buffer.Length) buffer[index++] = '0';
                return index;
            }

            int start = index;
            while (value > 0 && index < buffer.Length)
            {
                buffer[index++] = (char)('0' + (value % 10));
                value /= 10;
            }

            int left = start;
            int right = index - 1;
            while (left < right)
            {
                char tmp = buffer[left];
                buffer[left] = buffer[right];
                buffer[right] = tmp;
                left++;
                right--;
            }

            return index;
        }
    }
}
