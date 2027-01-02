using System.Buffers.Binary;
using Netstorm.Core.Original;

// 캠페인 미션을 준비하고 진행하는 네임스페이스다. 이 파일에는 RawCampaignGunQueries 형식이 있다.
namespace Netstorm.Client.Mission;

/// <summary>cpppj/src/client/RawCampaignGunQueries.cpp·h의 캠페인 GunProcess 조회·발사 간격 훅이다.</summary>
/// <remarks>2026-12-18 2.268에서 R4-2b Gun 서버 관문에 필요한 원문 조회 묶음을 이식했다. 현재 Pool/TYPE/시각 표시를 호출 시점에 읽으며 큰 전투 효과나 판정값을 합성하지 않는다.</remarks>
public static class RawCampaignGunQueries
{
    /// <summary>현재 float 비트를 little-endian DWORD로 그대로 읽는다.</summary>
    private static uint Position(ReadOnlySpan<byte> raw, int offset) => BinaryPrimitives.ReadUInt32LittleEndian(raw[offset..]);

    /// <summary>현재 프레임 DWORD/CD BYTE를 발사 문맥 마지막 DWORD로 읽는다.</summary>
    private static uint Frame(RawSidPool pool, ReadOnlySpan<byte> raw) =>
        pool.Edition == OriginalEdition.Patch1078 ? BinaryPrimitives.ReadUInt32LittleEndian(raw[36..]) : raw[34];

    /// <summary>현재 raw 좌표/중심/TYPE/방향/소유자/프레임 8DWORD 발사 문맥을 조립한다.</summary>
    /// <param name="pool">현재 SID 풀과 판본이다.</param>
    /// <param name="mode">현재 공격 방향 getter다.</param>
    /// <param name="target">현재 표적 중심 getter를 가진 목표 본체다.</param>
    /// <param name="sid">발사 부모 SID다.</param>
    /// <returns>원문 shotContext 8DWORD와 같은 순서의 배열이다.</returns>
    /// <remarks>2026-12-18 2.269에서 제품 GunProcess 훅이 같은 조립을 재사용하도록 공개했다.</remarks>
    public static uint[] ShotContext(RawSidPool pool, RawGunMode mode, RawGunTarget target, ushort sid)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(mode); ArgumentNullException.ThrowIfNull(target);
        ReadOnlySpan<byte> raw = pool.Slot(sid); var center = target.Center(sid);
        int owner = raw[pool.Edition == OriginalEdition.Patch1078 ? 34 : 32];
        uint[] words = [Position(raw, 14), Position(raw, 18), BitConverter.SingleToUInt32Bits(center.X), BitConverter.SingleToUInt32Bits(center.Y),
            raw[10], mode.Get(sid), unchecked((uint)owner), Frame(pool, raw)];
        return target.NeedsSource ? [.. words, sid] : words; // 유닛별 배율 장치가 있을 때만 시설 SID를 덧붙인다. 2026-12-29 DN 2.505(DN-KYIS-08)
    }

    /// <summary>현재 발사 TYPE의 float 간격을 double로 읽는다.</summary>
    /// <param name="pool">현재 SID 풀이다.</param>
    /// <param name="firingIntervals">TYPE별 delayBetweenShots float 표다.</param>
    /// <param name="sid">발사 부모 SID다.</param>
    /// <returns>현재 TYPE의 발사 간격이다.</returns>
    public static double FiringInterval(RawSidPool pool, IReadOnlyList<float> firingIntervals, ushort sid)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(firingIntervals);
        int type = pool.Slot(sid)[10];
        if (type >= firingIntervals.Count) throw new ArgumentOutOfRangeException(nameof(sid), "캠페인 Gun 발사 간격 TYPE 범위 오류");
        return firingIntervals[type];
    }

    /// <summary>원문 MakeCampaignGunQueryHooks처럼 GunProcess 조회·검증·발사 문맥 훅을 현재 장치에 연결한다.</summary>
    /// <param name="core">현재 Pool/Hash/TYPE/이웃/다리 상태를 빌리는 월드 코어다.</param>
    /// <param name="mode">현재 공격 방향 getter다.</param>
    /// <param name="target">현재 목표 탐색·발사 판정 본체다.</param>
    /// <param name="hit">현재 피해 시각 갱신 본체다.</param>
    /// <param name="state">현재 GunProcess 상태와 checking·시각을 가진 표다.</param>
    /// <param name="firingIntervals">TYPE별 delayBetweenShots float 표다.</param>
    /// <param name="hooks">기존 훅 사본을 출발점으로 사용할 원본 묶음이다.</param>
    /// <returns>조회·검증·발사 문맥 훅을 채운 새 사본이다. 원본 hooks는 바꾸지 않는다.</returns>
    public static GunProcessHooks MakeHooks(RawWorldCore core, RawGunMode mode, RawGunTarget target, RawGunHit hit,
        GunProcessState state, IReadOnlyList<float> firingIntervals, GunProcessHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(core); ArgumentNullException.ThrowIfNull(mode); ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(hit); ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(firingIntervals); ArgumentNullException.ThrowIfNull(hooks);
        if (!ReferenceEquals(mode.Pool, core.Pool) || !ReferenceEquals(target.Pool, core.Pool) || !ReferenceEquals(hit.Pool, core.Pool) || firingIntervals.Count != core.Types.Count)
            throw new ArgumentException("캠페인 Gun query의 실제 Pool/TYPE 자료 불일치", nameof(core));
        GunProcessHooks result = hooks.Copy();
        // 원문 checkForms: 자산 부모와 자식 Form 체인이 live/free/void인지 현재 Pool에서 확인한다.
        result.CheckForms = sid =>
        {
            if (!RawCheckingDiagnostics.CheckRawObjectForms(core.Pool, sid))
                throw new InvalidOperationException("Gunprocess.cpp parent.checkForms() 원문 진단");
        };
        // 원문 validateIslandOwners: 현재 checking·TYPE·owner·noIsland를 다시 읽어 footprint를 검사한다.
        result.ValidateIslandOwners = sid => RawCheckingDiagnostics.DiagnoseRawGunIslandOwners(core.Pool, core.Hash, core.Types,
            sid, core.Neighbors.Footprint(sid), state.Checking, core.BridgeState.NoIslandType,
            line => throw new InvalidOperationException($"Gunprocess.cpp noIsland 원문 진단 줄={line}"));
        // 원문 targetingMode/findTarget은 현재 mode와 target을 그대로 호출한다.
        result.TargetingMode = (sid, _) => mode.Get(sid);
        result.FindTarget = (x, y, type, direction, owner) => target.FindTarget(x, y, type, unchecked((int)direction), owner);
        result.FindTargetFrom = (sid, x, y, type, direction, owner) => target.FindTarget(x, y, type, unchecked((int)direction), owner, sid);
        // 원문 refreshRange는 현재 GunProcess 시각으로 피해 표시 시각을 갱신한다.
        result.RefreshRange = sid => hit.SetTime(sid, state.Now);
        // 원문 shotContext는 현재 raw 좌표/중심/TYPE/방향/소유자/프레임 8DWORD를 호출 시점에 조립한다.
        result.ShotContext = sid => ShotContext(core.Pool, mode, target, sid);
        // 원문 firingInterval은 현재 발사 TYPE의 float 간격을 double로 그대로 읽는다.
        result.FiringInterval = sid => FiringInterval(core.Pool, firingIntervals, sid);
        return result;
    }
}
