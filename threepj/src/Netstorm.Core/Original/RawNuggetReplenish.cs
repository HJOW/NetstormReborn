// 원문485e40의 현재 권한/모드 관문·실제 지역0 Canon 범위와 무작위 보충 경계다.
namespace Netstorm.Core.Original;

/// <summary>호출 중 진단이 바꾼 전역도 다음 조회에서 다시 읽는 실제 참조다.</summary>
public sealed class NuggetReplenishState
{
    /// <summary>현재 생성 권한이다.</summary>
    public Func<bool>? Boss { get; set; }
    /// <summary>현재 단독 미션 모드다.</summary>
    public Func<bool>? Single { get; set; }
    /// <summary>현재 요새 모드다.</summary>
    public Func<bool>? Fort { get; set; }
    /// <summary>현재 Editor DWORD다.</summary>
    public Func<uint>? Editor { get; set; }
    /// <summary>현재 지역 확장 signed단위다.</summary>
    public Func<int>? ArchipelagoSpan { get; set; }
    /// <summary>함수 참조를 값 복사하고 같은 실제 전역을 계속 빌린다.</summary>
    internal NuggetReplenishState Copy() => (NuggetReplenishState)MemberwiseClone();
}
/// <summary>원문 권한 진단과 비미션의 실제 무작위 배치다.</summary>
public sealed class NuggetReplenishHooks
{
    /// <summary>246 진단 뒤 현재 boss를 다시 읽는다.</summary>
    public Action<uint>? Assertion { get; set; }
    /// <summary>0040e050의 실제 사각형 네float와 수량1을 받는다.</summary>
    public Action<FortRandomRectangle, uint>? Place { get; set; }
    /// <summary>함수 묶음만 값 복사하고 실제 선택된 효과는 지연한다.</summary>
    internal NuggetReplenishHooks Copy() => (NuggetReplenishHooks)MemberwiseClone();
}
/// <summary>같은 현재 Bounds를 모드 관문 뒤에만 요구하는 보충 부모다.</summary>
public sealed class RawNuggetReplenish
{
    /// <summary>선택된 위치에서만 현재 장기 지도를 조회한다.</summary>
    private readonly Func<RawPlayerGeyserBounds>? _bounds;
    /// <summary>현재 전역의 동일 소유자를 빌린다.</summary>
    private readonly NuggetReplenishState _state;
    /// <summary>선택된 진단/배치의 함수 사본이다.</summary>
    private readonly NuggetReplenishHooks _hooks;
    /// <summary>고정된 같은 Bounds를 빌리며 실행 전에는 조회하지 않는다.</summary>
    public RawNuggetReplenish(RawPlayerGeyserBounds bounds, NuggetReplenishState state, NuggetReplenishHooks hooks) : this(() => bounds, state, hooks) { ArgumentNullException.ThrowIfNull(bounds); }
    /// <summary>모드 관문이 반환하면 지도/Player·배치 장치를 요구하지 않는다.</summary>
    public RawNuggetReplenish(Func<RawPlayerGeyserBounds>? bounds, NuggetReplenishState state, NuggetReplenishHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(hooks); _bounds = bounds; _state = state.Copy(); _hooks = hooks.Copy();
    }
    /// <summary>선택된 실제 전역/큰 하위 누락만 거부한다.</summary>
    private static T Need<T>(T? hook) where T : Delegate => hook ?? throw new InvalidOperationException("너겟 보충의 실제 현재 경계 미연결");
    /// <summary>원문 signed DWORD<<4 뒤 float 저장을 수행한다.</summary>
    private static float Cell(int value) => unchecked((int)((uint)value << 4));
    /// <summary>권한 재확인→모드→현재 지역0/원점 배치→현재 정수 확장→실제 수량1 배치 순서다.</summary>
    public void Run()
    {
        if (!Need(_state.Boss)()) { Need(_hooks.Assertion)(0x246); if (!Need(_state.Boss)()) return; }
        if (Need(_state.Single)() || Need(_state.Fort)() || Need(_state.Editor)() != 0) return;
        RawPlayerGeyserBounds bounds = Need(_bounds)(); byte[] record = bounds.RegionRecord(0); ChunkRect area = bounds.OriginPlacement(record);
        uint scaled = unchecked((uint)Need(_state.ArchipelagoSpan)() << 4); int trim = unchecked((int)(scaled - 16));
        var rectangle = new FortRandomRectangle((float)((double)Cell(area.Left) - trim), (float)((double)Cell(area.Top) - trim), (float)((double)Cell(area.Right) + unchecked((int)scaled)), (float)((double)Cell(area.Bottom) + unchecked((int)scaled)));
        Need(_hooks.Place)(rectangle, 1);
    }
}
