// cpppj/src/o/RawBoardApproach.cpp의 현재 Graph와 사각형 접근점 순회를 복원한다.
namespace Netstorm.Core.Original;

/// <summary>원문 Boardcoord의 사각형 가장자리와 안쪽 재탐색을 수행한다.</summary>
public sealed class RawBoardApproach
{
    /// <summary>호출 위치마다 현재 좌표의 실제 Graph를 읽는다.</summary>
    private readonly Func<float, float, uint> _graph;
    /// <summary>현재 진단이 켜졌고 점이 가장자리 밖일 때만 호출한다.</summary>
    private readonly Action? _assertion;

    /// <summary>실제 Graph 조회기와 선택적인 원문 진단을 빌린다.</summary>
    public RawBoardApproach(Func<float, float, uint> graph, Action? assertion = null)
    {
        _graph = graph ?? throw new ArgumentNullException(nameof(graph)); _assertion = assertion;
    }

    /// <summary>x87 signed64 변환의 낮은 DWORD를 반환하며 범위 밖은 원문의 0을 사용한다.</summary>
    private static int Integer(double value)
        => !double.IsFinite(value) || value < -9223372036854775808d || value >= 9223372036854775808d ? 0 : unchecked((int)(uint)(long)value);

    /// <summary>네 방향의 중간점을 원문 순서대로 float에 저장한다.</summary>
    private static ConstructionNoticePoint Side(float[] rectangle, uint side) => side switch
    {
        0 or 4 => new((float)(((double)rectangle[2] - rectangle[0]) * .5 + rectangle[0]), rectangle[side == 0 ? 1 : 3]),
        2 or 6 => new(rectangle[side == 2 ? 2 : 0], (float)(((double)rectangle[3] - rectangle[1]) * .5 + rectangle[1])),
        _ => throw new InvalidOperationException("접근점의 비정상 방향"),
    };

    /// <summary>현재 Graph에 닿는 가장자리 점을 찾고 실패하면 원래 사각형 안쪽을 재탐색한다.</summary>
    /// <param name="rectangle">같은 호출 중 변경·복구되는 왼쪽, 위, 오른쪽, 아래 네 float다.</param>
    /// <param name="x">접근할 현재 원점 X다.</param>
    /// <param name="y">접근할 현재 원점 Y다.</param>
    /// <param name="flags">원문 확장·측면 선택 플래그다.</param>
    /// <param name="checking">선택된 진단 위치에서 다시 읽는 현재 checking 뷰다.</param>
    public ConstructionNoticePoint Find(float[] rectangle, float x, float y, uint flags, RawCheckingFlag? checking = null)
    {
        ArgumentNullException.ThrowIfNull(rectangle);
        if (rectangle.Length != 4 || !float.IsFinite(x) || !float.IsFinite(y) || rectangle[2] < rectangle[0] || rectangle[3] < rectangle[1])
            throw new ArgumentException("접근점 사각형/좌표 오류");
        float[] original = (float[])rectangle.Clone();
        float centerX = (float)(((double)rectangle[0] + rectangle[2]) * .5), centerY = (float)(((double)rectangle[1] + rectangle[3]) * .5);
        uint side = unchecked((uint)(RawSquidNeighbors.Direction(x, y, centerX, centerY) - 4)) & 7u;
        uint destinationGraph = _graph(x, y);
        if ((flags & 4) != 0)
        {
            rectangle[0] = (float)((double)rectangle[0] - 1); rectangle[1] = (float)((double)rectangle[1] - 1);
            rectangle[2] = (float)((double)rectangle[2] + 1); rectangle[3] = (float)((double)rectangle[3] + 1);
        }
        ConstructionNoticePoint point = Side(rectangle, side);
        float px = point.X, py = point.Y;
        if (!(px >= 1)) px = 1; if (!(py >= 1)) py = 1; if (px > 255) px = 255; if (!(py <= 255)) py = 255;
        if ((flags & 2) != 0 && side == 0) px = ((double)rectangle[0] + rectangle[2]) * .5 <= x ? rectangle[2] : rectangle[0];
        if (rectangle[2] < px) px = rectangle[2]; if (px < rectangle[0]) px = rectangle[0];
        if (rectangle[3] < py) py = rectangle[3]; if (py < rectangle[1]) py = rectangle[1];
        uint remaining = unchecked((uint)Integer(((double)rectangle[3] - rectangle[1]) * ((double)rectangle[2] - rectangle[0])));
        // 둘레가 아닌 원문 면적 DWORD만큼 현재 가장자리를 순회한다.
        while (remaining != 0)
        {
            if (_graph(px, py) == destinationGraph) { Array.Copy(original, rectangle, 4); return new(px, py); }
            if (Integer(py) == Integer(rectangle[1]))
            {
                if (Integer(rectangle[0]) == Integer(px)) py = (float)((double)py + 1); else px = (float)((double)px - 1);
            }
            else if (Integer(px) == Integer(rectangle[2])) py = (float)((double)py - 1);
            else if (Integer(py) == Integer(rectangle[3])) px = (float)((double)px + 1);
            else if (Integer(px) == Integer(rectangle[0])) py = (float)((double)py + 1);
            else
            {
                if (checking?.IsEnabled == true) (_assertion ?? throw new InvalidOperationException("접근점 가장자리 실제 진단 미연결"))();
                px = rectangle[0]; py = rectangle[1];
            }
            remaining--;
        }
        float[] inner = [(float)((double)original[0] + 1), (float)((double)original[1] + 1), (float)((double)original[2] - 1), (float)((double)original[3] - 1)];
        if (((double)inner[2] - inner[0]) * ((double)inner[3] - inner[1]) > 4) return Find(inner, x, y, flags, checking);
        return new(px, py);
    }
}
