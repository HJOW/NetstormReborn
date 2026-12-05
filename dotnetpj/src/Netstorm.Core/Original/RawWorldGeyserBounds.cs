using System.Buffers.Binary;

// 실제 세계의 현재 모드·청크·옵션·공유 여백을 빌리는 간헐천 범위 계산이다.
namespace Netstorm.Core.Original;

/// <summary>별도 지도 사본 없이 같은 실제 세션의 전역 주소를 보관한다.</summary>
public sealed record WorldGeyserBoundsState
{
    /// <summary>청크 조회 뒤 현재 미션 배치 모드를 읽는다.</summary>
    public required Func<bool> MissionPost { get; init; }
    /// <summary>점 유효성 검사의 실제 열린 상한이다.</summary>
    public required IntBox MapLimit { get; init; }
    /// <summary>현재 간격-2를 먼저 기록하는 실제00542654 주소다.</summary>
    public required IntBox SpacingMargin { get; init; }
}

/// <summary>전체 청크 지도와 현재 옵션 getter만 외부 효과로 둔다.</summary>
public sealed record WorldGeyserBoundsHooks
{
    /// <summary>실제 섬 존재 진단을 포함하는 현재 청크 범위다.</summary>
    public Func<int, ChunkRect>? ChunkBounds { get; init; }
    /// <summary>선택된 분기에서만 현재 옵션6의 간격을 조회한다.</summary>
    public Func<int>? Spacing { get; init; }
}

/// <summary>cpppj/src/o/RawWorldGeyserBounds.cpp의00485bc0/00485cc0 및 실제 Player 예산이다.</summary>
public sealed class RawWorldGeyserBounds
{
    /// <summary>게임의3분할 외 손상된 입력에서 무한에 가까운 순회를 막는 호스트 상한이다.</summary>
    private const int MaximumHostGrid = 4096;
    /// <summary>PATCH의 실제 Player 한 행 폭이다.</summary>
    private const int PlayerStride = 0xb4;
    /// <summary>현재 전역 주소만 값 복사한 같은 세션 상태다.</summary>
    private readonly WorldGeyserBoundsState _state;
    /// <summary>실제 선택된 지점까지 호출을 미루는 하위 함수다.</summary>
    private readonly WorldGeyserBoundsHooks _hooks;

    /// <summary>판본과 참조만 검증하며 모드·지도·간격을 사전 조회하지 않는다.</summary>
    public RawWorldGeyserBounds(OriginalEdition edition, WorldGeyserBoundsState state, WorldGeyserBoundsHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(hooks);
        if (edition != OriginalEdition.Patch1078 || state.MissionPost is null || state.MapLimit is null || state.SpacingMargin is null)
            throw new ArgumentException("전체 간헐천 범위의10.78 실제 전역 누락");
        _state = state with { }; _hooks = hooks with { };
    }
    /// <summary>선택된 하위의 누락만 거부하고 앞선 실제 효과를 보존한다.</summary>
    private static T Need<T>(T? effect) where T : Delegate => effect ?? throw new InvalidOperationException("전체 간헐천 범위의 실제 하위 미연결");
    /// <summary>원본 signed64 절삭의 하위DWORD이며 불확정값은 하위0이다.</summary>
    private static int Truncate(double value) => !double.IsFinite(value) || value < -9223372036854775808.0 || value >= 9223372036854775808.0 ? 0 : unchecked((int)(uint)(long)value);
    /// <summary>INT_MIN도 NEG의 원래 감긴 비트를 유지한다.</summary>
    private static int Absolute(int value) => value < 0 ? unchecked(-value) : value;
    /// <summary>청크 좌표DWORD를16배 감은 뒤 각 좌표를 단정도로 저장한다.</summary>
    private FortRandomRectangle Cells(int region)
    {
        ChunkRect raw = Need(_hooks.ChunkBounds)(region);
        return new(unchecked(raw.Left << 4), unchecked(raw.Top << 4), unchecked(raw.Right << 4), unchecked(raw.Bottom << 4));
    }
    /// <summary>실제 간격 getter 뒤 공유 여백 쓰기를 먼저 수행한다.</summary>
    private int Padding()
    {
        _state.SpacingMargin.Value = unchecked(Need(_hooks.Spacing)() - 2); return unchecked(_state.SpacingMargin.Value << 4);
    }
    /// <summary>원문00531928의 두 축 열린 범위를 현재 주소에서 읽는다.</summary>
    private bool Valid(float x, float y)
    {
        float bound = _state.MapLimit.Value; return x > 0 && x < bound && y > 0 && y < bound;
    }
    /// <summary>입력1~255 clamp 뒤 현재 유효성·min/max 순서대로 범위를 확장한다.</summary>
    private void Extend(ref FortRandomRectangle rectangle, float x, float y)
    {
        x = Math.Clamp(x, 1f, 255f); y = Math.Clamp(y, 1f, 255f);
        float left = rectangle.Left, top = rectangle.Top, right = rectangle.Right, bottom = rectangle.Bottom;
        if (!Valid(left, top)) { left = x; top = y; } else { left = x < left ? x : left; top = y < top ? y : top; }
        if (!Valid(right, bottom)) { right = x; bottom = y; } else { right = x > right ? x : right; bottom = y > bottom ? y : bottom; }
        rectangle = new(left, top, right, bottom);
    }
    /// <summary>지역0 뒤의 현재 모드로 지역1 결합 또는 간격 여백을 선택한다.</summary>
    public FortRandomRectangle Whole()
    {
        FortRandomRectangle result = Cells(0);
        if (_state.MissionPost()) { FortRandomRectangle other = Cells(1); Extend(ref result, other.Left, other.Top); Extend(ref result, other.Right, other.Bottom); }
        else
        {
            int padding = Padding(), leading = unchecked(padding - 16);
            result = new((float)((double)result.Left - leading), (float)((double)result.Top - leading), (float)((double)result.Right + padding), (float)((double)result.Bottom + padding));
        }
        return result;
    }
    /// <summary>fallback도 첫 지역0 조회를 보존하며 원문의 x 단정도/y 배정밀도 분할을 실행한다.</summary>
    public FortRandomRectangle Partition(int cell, int grid)
    {
        FortRandomRectangle rectangle = Cells(0); int count = unchecked(grid * grid);
        if (_state.MissionPost() || cell > count) return Whole();
        if (grid < 1 || grid > MaximumHostGrid) throw new ArgumentOutOfRangeException(nameof(grid), "세계 간헐천 분할의 호스트 반복 범위");
        int padding = Padding(), leading = unchecked(padding - 16);
        float first = (float)((double)rectangle.Left - leading), last = (float)((double)rectangle.Right + padding);
        double top = (double)rectangle.Top - leading, bottom = (double)rectangle.Bottom + padding, inverse = 1.0 / grid;
        float width = (float)(Absolute(Truncate((double)last - first)) * inverse); double height = Absolute(Truncate(bottom - top)) * inverse;
        int column = 1, row = 1;
        // cell<=0은 원문처럼 전체 순회 뒤 열/행을 그대로 사용한다.
        for (int current = 1; current <= count; current++) { if (column > grid) { column = 1; row++; } if (current == cell) break; column++; }
        return new((float)((column - 1) * (double)width + first), (float)((row - 1) * height + top), (float)((double)last - (grid - column) * (double)width), (float)(bottom - (grid - row) * height));
    }
    /// <summary>현재 Player+2c/숨김BYTE로 예산을 계산한다. 스커미시 인원·10차 단조 보정은 명시 선택한다.</summary>
    public static int Budget(OriginalEdition edition, bool battle, ReadOnlySpan<byte> players, ReadOnlySpan<byte> options, uint assumedPlayers = 0, bool monotone = false)
    {
        if (edition != OriginalEdition.Patch1078 || players.Length != 9 * PlayerStride || options.Length != 87) throw new ArgumentException("세계 간헐천 예산의 PATCH Player/옵션 물리 범위");
        int count = 0;
        if (battle)
        {
            // flags50나 지역 대신 실제1~8의+2c 비영과 숨김0만 센다.
            for (int owner = 1; owner <= 8; owner++) if (BinaryPrimitives.ReadUInt32LittleEndian(players.Slice(owner * PlayerStride + 0x2c, 4)) != 0 && options[62 + owner] == 0) count++;
        }
        if (!battle && assumedPlayers != 0) count = (int)Math.Min(assumedPlayers, 8u);
        return monotone && count > 6 ? 6 * count : (12 - count) * count;
    }
}
