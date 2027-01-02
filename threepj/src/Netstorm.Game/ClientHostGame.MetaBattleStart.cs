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

    /// <summary>구역 응답의 Source를 약하게 기억하고 상대 1b의 현재7 동기 진입을 수행한다.</summary>
    /// <param name="source">현재 패킷이 실제로 빌린 같은 Source다.</param>
    /// <param name="direct">상대 전투의 즉시 State7 요청이면 참이다.</param>
    /// <remarks>
    /// 2026-12-07 1.812에서 H-1f3a3b4(b4) 동기 진입을 연결했다. 거짓이면 기존처럼 다음7을 약하게 예약하고,
    /// 참이면 현재7을 같은 프레임의 실제 World 설치로 동기 실행한다. cpppj UberGump::DispatchNativeBattleStart의
    /// direct 분기(RunNativeBattleState→RunStarting→LoadNativeBattleWorldBody)와 같은 순서이며,
    /// DN은 로그인 분배기가 Phase를 소유하므로 바깥 메뉴 분배기 RunStarting으로 감싸지 않고
    /// 같은 설치 본체에 직접 진입한다. 실패 시 설치 본체의 반납 뒤 빌린 배송 참조만 반납한다.
    /// </remarks>
    public void DispatchOwnedNativeBattleStart(NativeBattleSource source, bool direct)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (!direct)
        {
            using (source)
            {
                _pendingNativeBattleSource = new WeakNativeBattleSource(source);
                _pendingNativeBattleZone = BinaryPrimitives.ReadUInt32LittleEndian(_localState.State.Next.Span[0x80..]);
            }

            return;
        }

        using (source)
        {
            // 1b 수신 본체(ReceivePeer)가 서버/예약 관문을 먼저 통과하므로 여기서는 현재7 계약만 확인한다.
            if (BinaryPrimitives.ReadUInt32LittleEndian(_localState.State.Current.Span) != 7)
                throw new InvalidOperationException("현재7의 실제 동기 진입 계약 오류");
            if (_pendingNativeBattleSource is not null)
                throw new InvalidOperationException("동기 진입 중 실제 다음7 예약 잔존");
            RunOwnedNativeBattleDirect(source);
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
