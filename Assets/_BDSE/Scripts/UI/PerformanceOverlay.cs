using TMPro;
using UnityEngine;
using UnityEngine.Profiling;

namespace BDSE.UI
{
    /// <summary>
    /// Displays FPS and memory usage with zero per-frame allocations in Update.
    /// </summary>
    public sealed class PerformanceOverlay : MonoBehaviour
    {
        private const int BufferSize = 64;
        private const float BytesPerMegabyte = 1024f * 1024f;

        private static readonly char[] PrefixFps = "FPS: ".ToCharArray();
        private static readonly char[] PrefixAlloc = " | Alloc: ".ToCharArray();
        private static readonly char[] PrefixReserved = " MB | Res: ".ToCharArray();
        private static readonly char[] SuffixMb = " MB".ToCharArray();

        [SerializeField] private TMP_Text readoutText;
        [SerializeField, Range(0.1f, 2f)] private float updateInterval = 0.5f;

        private readonly char[] _buffer = new char[BufferSize];
        private float _elapsed;
        private int _frameCount;

        private void Awake()
        {
            if (readoutText != null)
            {
                WriteReadout(0, 0, 0);
            }
        }

        private void Update()
        {
            if (readoutText == null)
            {
                return;
            }

            _elapsed += Time.unscaledDeltaTime;
            _frameCount++;

            if (_elapsed < updateInterval)
            {
                return;
            }

            int fps = Mathf.RoundToInt(_frameCount / _elapsed);
            int allocMb = Mathf.RoundToInt(Profiler.GetTotalAllocatedMemoryLong() / BytesPerMegabyte);
            int reservedMb = Mathf.RoundToInt(Profiler.GetTotalReservedMemoryLong() / BytesPerMegabyte);

            WriteReadout(fps, allocMb, reservedMb);

            _elapsed = 0f;
            _frameCount = 0;
        }

        private void WriteReadout(int fps, int allocMb, int reservedMb)
        {
            int index = 0;
            index = AppendChars(index, PrefixFps);
            index = AppendInt(index, fps);
            index = AppendChars(index, PrefixAlloc);
            index = AppendInt(index, allocMb);
            index = AppendChars(index, PrefixReserved);
            index = AppendInt(index, reservedMb);
            index = AppendChars(index, SuffixMb);

            readoutText.SetCharArray(_buffer, 0, index);
        }

        private int AppendChars(int index, char[] source)
        {
            for (int i = 0; i < source.Length && index < BufferSize; i++)
            {
                _buffer[index++] = source[i];
            }

            return index;
        }

        private int AppendInt(int index, int value)
        {
            if (index >= BufferSize)
            {
                return index;
            }

            if (value < 0)
            {
                _buffer[index++] = '-';
                value = -value;
            }

            if (value == 0)
            {
                _buffer[index++] = '0';
                return index;
            }

            int start = index;
            while (value > 0 && index < BufferSize)
            {
                _buffer[index++] = (char)('0' + (value % 10));
                value /= 10;
            }

            int left = start;
            int right = index - 1;
            while (left < right)
            {
                char temp = _buffer[left];
                _buffer[left] = _buffer[right];
                _buffer[right] = temp;
                left++;
                right--;
            }

            return index;
        }
    }
}
