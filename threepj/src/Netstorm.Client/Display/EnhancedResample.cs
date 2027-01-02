using System.Runtime.InteropServices;

namespace Netstorm.Client.Display; // 두 배 층을 그보다 작은 출력 크기로 줄인다.

/// <summary>
/// RGBA 그림을 넓이 평균으로 줄인다. 두 배 층(예: 2560×1440)을 1920×1080처럼 1~2배 사이의 출력에 맞출 때 쓴다.
/// 사용법: 같은 크기로 계속 줄일 때 한 인스턴스를 재사용하고 <see cref="Reduce"/>를 부른다.
/// </summary>
/// <remarks>2026-12-25 DN-ENH-2에서 추가했다. FSR EASU는 확대용이라 줄이는 데 쓰지 않는다.</remarks>
public sealed class EnhancedResample
{
    /// <summary>가중치의 고정소수점 1이다.</summary>
    private const int One = 256;

    /// <summary>현재 표가 맞는 크기다.</summary>
    private int _sourceWidth, _sourceHeight, _width, _height;

    /// <summary>출력 칸마다의 첫 입력 칸과 입력 칸별 가중치(합 256)다.</summary>
    private (int First, int[] Weights)[] _columns = [], _rows = [];

    /// <summary>줄인 결과다.</summary>
    private byte[] _output = [];

    /// <summary>입력을 지정한 크기로 줄인다. 결과 배열은 다음 호출까지 유효하다.</summary>
    /// <param name="source">입력 RGBA 픽셀이다.</param>
    /// <param name="sourceWidth">입력 폭이다.</param>
    /// <param name="sourceHeight">입력 높이다.</param>
    /// <param name="width">출력 폭이다. 입력보다 크지 않아야 한다.</param>
    /// <param name="height">출력 높이다. 입력보다 크지 않아야 한다.</param>
    /// <returns>폭×높이×4바이트의 불투명 RGBA다.</returns>
    public byte[] Reduce(uint[] source, int sourceWidth, int sourceHeight, int width, int height)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (width < 1 || height < 1 || width > sourceWidth || height > sourceHeight || source.Length != checked(sourceWidth * sourceHeight))
            throw new ArgumentException("향상 출력 축소 크기 오류");
        if (_sourceWidth != sourceWidth || _sourceHeight != sourceHeight || _width != width || _height != height)
        {
            _columns = Axis(sourceWidth, width); _rows = Axis(sourceHeight, height);
            _output = new byte[width * height * sizeof(uint)];
            (_sourceWidth, _sourceHeight, _width, _height) = (sourceWidth, sourceHeight, width, height);
        }
        // 출력 행끼리는 서로 읽지 않는다.
        Parallel.For(0, height, y =>
        {
            var (firstRow, rowWeights) = _rows[y];
            ReadOnlySpan<uint> input = source;
            Span<uint> target = MemoryMarshal.Cast<byte, uint>(_output.AsSpan()).Slice(y * width, width);
            // 출력 칸이 덮는 입력 칸을 넓이만큼 섞는다.
            for (int x = 0; x < width; x++)
            {
                var (firstColumn, columnWeights) = _columns[x];
                uint red = 0, green = 0, blue = 0;
                // 걸친 입력 행이다.
                for (int j = 0; j < rowWeights.Length; j++)
                {
                    int at = (firstRow + j) * sourceWidth + firstColumn;
                    // 걸친 입력 열이다.
                    for (int i = 0; i < columnWeights.Length; i++)
                    {
                        uint weight = (uint)(rowWeights[j] * columnWeights[i]), color = input[at + i];
                        red += (color & 255) * weight; green += (color >> 8 & 255) * weight; blue += (color >> 16 & 255) * weight;
                    }
                }
                target[x] = (red + 32768 >> 16) | (green + 32768 >> 16) << 8 | (blue + 32768 >> 16) << 16 | 0xff000000u;
            }
        });
        return _output;
    }

    /// <summary>한 축의 넓이 가중치를 만든다. 칸마다 합이 정확히 256이다.</summary>
    private static (int First, int[] Weights)[] Axis(int source, int target)
    {
        var result = new (int, int[])[target];
        // 출력 칸 하나의 입력 구간은 [i·source, (i+1)·source)/target이다.
        for (int i = 0; i < target; i++)
        {
            long from = (long)i * source, to = from + source;
            int first = (int)(from / target), last = (int)((to - 1) / target);
            var weights = new int[last - first + 1];
            int used = 0, largest = 0;
            // 입력 칸이 구간과 겹치는 길이를 가중치로 쓴다.
            for (int k = 0; k < weights.Length; k++)
            {
                long low = Math.Max(from, (long)(first + k) * target), high = Math.Min(to, (long)(first + k + 1) * target);
                weights[k] = (int)((high - low) * One / source);
                used += weights[k];
                if (weights[k] > weights[largest]) largest = k;
            }
            weights[largest] += One - used;
            result[i] = (first, weights);
        }
        return result;
    }
}
