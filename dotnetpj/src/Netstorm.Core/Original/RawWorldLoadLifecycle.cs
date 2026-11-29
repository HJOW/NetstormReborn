// World 적재의 시작/Graph 이후 종료/변경 소비 본체를 같은 실제 자료에 재사용한다.
namespace Netstorm.Core.Original;

/// <summary>RawSurfaceWorld의 기존 flag/장부/깊이 쓰기 순서를 공유한다. World·Pool·Player를 생성하지 않는다.</summary>
public static class RawWorldLoadLifecycle
{
    /// <summary>중복 적재를 먼저 거부하고 Graph 활성화→loading→실제 깊이1 순서로 시작한다. 깊이 효과 실패의 앞선 쓰기는 유지한다.</summary>
    public static void Begin(bool loaded, ref bool loading, RawPostPopState bookkeeping, Action<uint> setDepth)
    {
        if (loaded || loading) throw new InvalidOperationException("원본 월드 중복 적재 시작입니다.");
        ArgumentNullException.ThrowIfNull(bookkeeping); ArgumentNullException.ThrowIfNull(setDepth);
        bookkeeping.GraphsEnabled = true;
        loading = true;
        setDepth(1);
    }

    /// <summary>부모의 실제 Graph 처리 뒤 장부→깊이0→loading 해제→loaded→changed를 쓴다. Graph를 다시 실행하지 않는다.</summary>
    public static void FinishAfterGraph(ref bool loading, ref bool loaded, ref bool changed, RawPostPopState bookkeeping, Action<uint> setDepth)
    {
        if (!loading || loaded) throw new InvalidOperationException("원본 월드 적재 종료 순서가 잘못됐습니다.");
        ArgumentNullException.ThrowIfNull(bookkeeping); ArgumentNullException.ThrowIfNull(setDepth);
        bookkeeping.GraphsEnabled = true;
        setDepth(0);
        loading = false;
        loaded = true;
        changed = true;
    }

    /// <summary>현재 changed를 한 번 반환하고 지운다. 표시 억제나 Source 적재 상태는 읽지 않는다.</summary>
    public static bool TakeChanged(ref bool changed)
    {
        bool previous = changed;
        changed = false;
        return previous;
    }
}
