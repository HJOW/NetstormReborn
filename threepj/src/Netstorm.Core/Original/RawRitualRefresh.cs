// 의식·포획 처리 뒤 현재 로컬 완료 분기가 부르는 실제 의식 갱신을 원문 순서로 실행한다.
namespace Netstorm.Core.Original; // 의식 뒤 로컬 Core/CoreData/snapshot 갱신 공통 본체.

/// <summary>의식 뒤 로컬 갱신 원문이 현재 Session/Client 장치를 조회하는 선택 경계다.</summary>
/// <remarks>근거: cpppj/src/o/RawRitualRefresh.h. 2026-12-17 2.220에서 R4-4 남음 2b Dais 의식 뒤 갱신 종단용으로 포트했다.</remarks>
public sealed class RitualRefreshHooks
{
    /// <summary>현재 기술 bit와 다이스 count를 갱신하는 실제 Core 장치다.</summary>
    public Action? Core { get; set; }
    /// <summary>현재 Template owner를 읽는 실제 getter다.</summary>
    public Func<uint>? TemplateOwner { get; set; }
    /// <summary>현재 Template owner의 실제 CoreData를 기록하는 장치다.</summary>
    public Action<uint>? CoreData { get; set; }
    /// <summary>현재 독립 Battle/Fort snapshot을 다시 쓰는 장치다.</summary>
    public Action? Snapshot { get; set; }
}

/// <summary>원문 449d98~449dc5 로컬 의식 갱신 본체를 옮긴 공통 규칙이다.</summary>
/// <remarks>근거: cpppj/src/o/RawRitualRefresh.cpp. 2026-12-17 2.220에서 포트했다.</remarks>
public static class RawRitualRefresh
{
    /// <summary>선택된 원문 경계가 없으면 먼저 부분 효과를 남기지 않고 명시 실패한다.</summary>
    /// <typeparam name="T">필수 콜백 종류다.</typeparam>
    /// <param name="callback">호출자가 공급한 실제 장치다.</param>
    /// <param name="name">실패 문구에 남길 장치 이름이다.</param>
    /// <returns>검증된 실제 장치다.</returns>
    private static T Need<T>(T? callback, string name) where T : Delegate =>
        callback ?? throw new InvalidOperationException("의식 뒤 로컬 갱신의 실제 선택 장치 미연결: " + name);

    /// <summary>Core 기술 bit/다이스 count 갱신 뒤 현재 Template CoreData 기록과 전체 snapshot을 실행한다.</summary>
    /// <param name="edition">실제 10.78 판본이어야 한다.</param>
    /// <param name="hooks">현재 Session/Client 장치를 제공하는 실제 경계다.</param>
    /// <remarks>근거: cpppj/src/o/RawRitualRefresh.cpp RefreshLocalRitualData. 2026-12-17 2.220에서 포트했다.</remarks>
    public static void RefreshLocalRitualData(OriginalEdition edition, RitualRefreshHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(hooks);
        // 원문은 10.78 경계만 허용한다.
        if (edition != OriginalEdition.Patch1078) throw new ArgumentException("의식 뒤 로컬 갱신은 실제 10.78 경계가 필요하다", nameof(edition));
        Need(hooks.Core, nameof(hooks.Core))();
        uint owner = Need(hooks.TemplateOwner, nameof(hooks.TemplateOwner))();
        Need(hooks.CoreData, nameof(hooks.CoreData))(owner);
        // 마지막 snapshot 전에 Template owner를 다시 읽는 원문 호출 순서를 보존한다.
        _ = Need(hooks.TemplateOwner, nameof(hooks.TemplateOwner))();
        Need(hooks.Snapshot, nameof(hooks.Snapshot))();
    }
}
