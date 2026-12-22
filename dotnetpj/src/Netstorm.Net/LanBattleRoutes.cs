// LAN 대기실에서 합의한 참가자별 광고 listen 포트 목록이다.
// 근거: cpppj src/client/LanBattleRoutes.h·cpp다. 2026-12-23 DN 2.396에서 추가했다.
namespace Netstorm.Net;

/// <summary>한 참가자의 불변 경로 한 줄이다.</summary>
/// <param name="Subscriber">0이 아닌 실제 Fort 구독자 ID다.</param>
/// <param name="Port">그 참가자가 광고한 1~65535 게임 listen 포트다.</param>
public sealed record LanBattleRoute(uint Subscriber, ushort Port);

/// <summary>전투 시작 때의 광고 포트만 값 사본으로 가진다. Native 주소 물리와는 별개다.</summary>
/// <remarks>
/// 사용법은 대기실이 시작 명단으로 만들고, 뒤의 전투 연결이 구독자 ID로 <see cref="Resolve"/>를 부르는 것이다.
/// 2026-12-23 DN 2.396에서 추가했다.
/// </remarks>
public sealed class LanBattleRoutes
{
    /// <summary>구독자 ID 오름차순의 검증한 최대 8개 값이다.</summary>
    private readonly LanBattleRoute[] _entries;

    /// <summary>넓은 입력 포트를 먼저 검증한 뒤 독립 사본을 만든다.</summary>
    /// <param name="entries">(구독자, 포트) 목록이다.</param>
    /// <exception cref="ArgumentException">9개 이상, ID 0·중복, 포트 범위 밖이면 거부한다.</exception>
    public LanBattleRoutes(IReadOnlyList<(uint Subscriber, uint Port)> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);
        if (entries.Count > 8) throw new ArgumentException("LAN 경로가 8명을 넘는다", nameof(entries));
        var result = new LanBattleRoute[entries.Count];
        // 포트를 16비트로 자르기 전에 넓은 값을 검사한다.
        for (int index = 0; index < entries.Count; ++index)
        {
            (uint subscriber, uint port) = entries[index];
            if (subscriber == 0 || port == 0 || port > 65535) throw new ArgumentException("LAN 경로의 구독자·포트 오류", nameof(entries));
            result[index] = new(subscriber, (ushort)port);
        }
        Array.Sort(result, static (left, right) => left.Subscriber.CompareTo(right.Subscriber));
        // 같은 포트를 쓰는 다른 PC는 허용하고 같은 ID만 거부한다.
        for (int index = 1; index < result.Length; ++index)
            if (result[index - 1].Subscriber == result[index].Subscriber) throw new ArgumentException("LAN 경로의 구독자 중복", nameof(entries));
        _entries = result;
    }

    /// <summary>검증한 읽기 전용 목록이다.</summary>
    public IReadOnlyList<LanBattleRoute> Entries => _entries;

    /// <summary>목록에 있는 구독자의 광고 포트를 읽는다. 없으면 null이다.</summary>
    public ushort? Find(uint subscriber)
    {
        // 목록이 최대 8개라 차례로 찾는다.
        foreach (LanBattleRoute route in _entries)
            if (route.Subscriber == subscriber) return route.Port;
        return null;
    }

    /// <summary>경로가 있으면 광고 포트를, 없으면 원문의 포트 DWORD를 그대로 돌려준다.</summary>
    public uint Resolve(uint subscriber, uint nativePort) => Find(subscriber) is { } port ? port : nativePort;
}
