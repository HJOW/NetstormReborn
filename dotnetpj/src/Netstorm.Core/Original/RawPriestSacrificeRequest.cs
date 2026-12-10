// 사제의 실제 희생 요청 wrapper를 같은 풀/타입/전역에 연결한다.

namespace Netstorm.Core.Original;

// AI 사제 희생 요청 모듈을 담는 네임스페이스다. 2026-12-10 R6-live4c18 희생 요청 본체 이식에서 추가됐다.
// 근거: cpppj o/RawPriestSacrificeRequest.h/.cpp의 RawPriestSacrificeRequest다. 세션 결선은 R6 후속에서 잇는다.

// 실제 Dais 자격 판정과 너겟 제거·의식 명령·음악 요청을 같은 풀에서 수행한다.
// 근거: cpppj o/RawPriestSacrificeRequest.h의 PriestSacrificeRequestHooks다. 2026-12-10 R6-live4c18 희생 요청 본체 이식에서 추가됐다.
public sealed class PriestSacrificeRequestHooks
{
    /// <summary>현재 다이스의 실제 사제 자격 판정이다. 원문 4498e0의 별도 래퍼는 두지 않는다. 2026-12-10 R6-live4c18 희생 요청 본체 이식에서 추가됐다.</summary>
    public Func<Sid, Sid, bool>? Allowed { get; set; }

    /// <summary>부모 내용물에서 현재 너겟 종류를 빼는 조회다. 원문 4b26f0(parent,현재너겟종류,0,1)과 같은 순서다. 2026-12-10 R6-live4c18 희생 요청 본체 이식에서 추가됐다.</summary>
    public Action<Sid, uint, uint, uint>? Remove { get; set; }

    /// <summary>같은 다이스의 실제 의식 명령이다. 다리 건설이 아니며 희생 값을 1로 고정한다. 2026-12-10 R6-live4c18 희생 요청 본체 이식에서 추가됐다.</summary>
    public Action<Sid, Sid, uint>? Command { get; set; }

    /// <summary>로컬 사제일 때만 요청하는 실제 음악이다. 2026-12-10 R6-live4c18 희생 요청 본체 이식에서 추가됐다.</summary>
    public Action<string>? Music { get; set; }
}

// 원문 wrapper의 하위 요청 순서와 현재 owner 재독을 보존한다.
// 근거: cpppj o/RawPriestSacrificeRequest.h/.cpp의 RawPriestSacrificeRequest다. 2026-12-10 R6-live4c18 희생 요청 본체 이식에서 추가됐다.
public sealed class RawPriestSacrificeRequest
{
    /// <summary>현재 부모/목표 원문을 읽는 같은 실제 풀이다. 2026-12-10 R6-live4c18 희생 요청 본체 이식에서 추가됐다.</summary>
    private readonly RawSidPool _pool;

    /// <summary>호출 때마다 다시 읽는 현재 너겟 종류다. 원문 DAT5412c0 참조와 같다. 2026-12-10 R6-live4c18 희생 요청 본체 이식에서 추가됐다.</summary>
    private readonly Func<uint> _nuggetType;

    /// <summary>호출 때마다 다시 읽는 현재 로컬 owner다. 원문 DAT540c70 참조와 같다. 2026-12-10 R6-live4c18 희생 요청 본체 이식에서 추가됐다.</summary>
    private readonly Func<uint> _localOwner;

    /// <summary>도달한 실제 하위만 호출하며 누락을 성공으로 대신하지 않는다. 2026-12-10 R6-live4c18 희생 요청 본체 이식에서 추가됐다.</summary>
    private readonly PriestSacrificeRequestHooks _hooks;

    /// <summary>같은 PATCH 풀과 현재 너겟·로컬 owner 참조를 빌린다.</summary>
    /// <param name="pool">현재 부모/목표의 실제 풀이다.</param>
    /// <param name="nuggetType">호출 때마다 읽는 현재 너겟 종류다.</param>
    /// <param name="localOwner">호출 때마다 읽는 현재 로컬 owner다.</param>
    /// <param name="hooks">도달한 실제 하위다.</param>
    public RawPriestSacrificeRequest(RawSidPool pool, Func<uint> nuggetType, Func<uint> localOwner, PriestSacrificeRequestHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool);
        ArgumentNullException.ThrowIfNull(nuggetType);
        ArgumentNullException.ThrowIfNull(localOwner);
        ArgumentNullException.ThrowIfNull(hooks);
        if (pool.Edition != OriginalEdition.Patch1078)
        {
            throw new ArgumentException("사제 희생 요청 PATCH 풀 누락", nameof(pool));
        }

        _pool = pool;
        _nuggetType = nuggetType;
        _localOwner = localOwner;
        _hooks = hooks;
    }

    /// <summary>선택된 실제 하위 누락을 가짜 결과로 처리하지 않는다.</summary>
    /// <typeparam name="T">장치 대리자 형식이다.</typeparam>
    /// <param name="function">확인할 장치다.</param>
    /// <returns>연결된 장치다.</returns>
    private static T Need<T>(T? function) where T : class => function ?? throw new InvalidOperationException("사제 희생 요청 실제 하위 미연결");

    /// <summary>원문 wrapper는 같은 현재 자격 판정 결과를 그대로 전달한다.</summary>
    /// <param name="dais">조회할 다이스 SID다.</param>
    /// <param name="priest">비교할 사제 SID다.</param>
    /// <returns>자격이 있으면 참이다.</returns>
    public bool Allowed(Sid dais, Sid priest) => Need(_hooks.Allowed)(dais, priest);

    /// <summary>너겟 내용물 제거·의식 명령 뒤 로컬 사제일 때만 음악을 요청한다. 별도 자격 검사를 덧붙이지 않는다.</summary>
    /// <param name="priest">희생할 사제 SID다.</param>
    /// <param name="dais">의식을 올릴 다이스 SID다.</param>
    public void Begin(Sid priest, Sid dais)
    {
        Need(_hooks.Remove)(priest, Need(_nuggetType)(), 0, 1);
        Need(_hooks.Command)(dais, priest, 1);
        if (_pool.Slot(priest.Value)[34] == Need(_localOwner)())
        {
            Need(_hooks.Music)("sacrifice.mus");
        }
    }

    /// <summary>같은 실제 풀 연결을 확인한다.</summary>
    /// <returns>이 몸체가 쓰는 슬롯 풀이다.</returns>
    public RawSidPool Pool => _pool;
}
