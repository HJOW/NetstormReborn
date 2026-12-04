using System.Buffers.Binary;
using Netstorm.Net;

// 전투 시작의 실제 Source를 같은 Game 상태 수명에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>메타 전투 시작의 지연 Source와 상태 토큰을 보유한다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>예약된 다음 State7의 원래 Source이며 소유 수명을 늘리지 않는다.</summary>
    private WeakNativeBattleSource? _pendingNativeBattleSource;
    /// <summary>같은 State7에 복제한 실제 구역 패킷 토큰이다.</summary>
    private uint _pendingNativeBattleZone;

    /// <summary>다음 상태와 구역 토큰이 아직 같은 전투 시작 예약인지 확인한다.</summary>
    /// <returns>원래 Source의 State7 예약이 현재 상태에 남아 있으면 참이다.</returns>
    public bool NativeBattleStartPending()
    {
        var next = _localState.State.Next.Span;
        return BinaryPrimitives.ReadUInt32LittleEndian(next) == 7 && _pendingNativeBattleSource is not null
            && BinaryPrimitives.ReadUInt32LittleEndian(next[0x80..]) == _pendingNativeBattleZone;
    }

    /// <summary>구역 응답의 Source를 약하게 기억하고 동기 전투 시작의 미연결을 알린다.</summary>
    /// <param name="source">현재 패킷이 실제로 빌린 같은 Source다.</param>
    /// <param name="direct">상대 전투의 즉시 State7 요청이면 참이다.</param>
    public void DispatchOwnedNativeBattleStart(NativeBattleSource source, bool direct)
    {
        ArgumentNullException.ThrowIfNull(source);
        using (source)
        {
            if (direct) throw new InvalidOperationException("현재7의 실제 전투 World 부모 미연결");
            _pendingNativeBattleSource = new WeakNativeBattleSource(source);
            _pendingNativeBattleZone = BinaryPrimitives.ReadUInt32LittleEndian(_localState.State.Next.Span[0x80..]);
        }
    }
    /// <summary>같은 다음7의 Source를 빌린 뒤 예약을 지우고 실제 State Poll의 월드 부모를 실행한다.</summary>
    /// <param name="loadWorld">선택된 실제 Source 또는 이미 반납된 경우 null을 받는 월드 부모다.</param>
    public void PollPendingNativeBattleStart(Action<NativeBattleSource?> loadWorld)
    {
        ArgumentNullException.ThrowIfNull(loadWorld);
        if (!NativeBattleStartPending()) throw new InvalidOperationException("현재 전투 시작의 실제 다음7 예약 없음");
        NativeBattleSource? source = _pendingNativeBattleSource!.Lock();
        _pendingNativeBattleSource = null; _pendingNativeBattleZone = 0;
        try { EnsureNativeStateDispatcher().PollStarting(() => loadWorld(source)); }
        catch (Exception failure)
        {
            try { source?.Dispose(); }
            catch (Exception cleanup)
            {
                try { failure.Data["BattleSourceDisposeException"] = cleanup; }
                catch { /* 진단 기록 실패가 최초 오류를 대체하지 않게 한다. */ }
            }
            throw;
        }
        source?.Dispose();
    }
}
