// State 확정 뒤 50개 메시지를 실제 Session 수명 관문·패킷 대여 아래에서 등록하고 반납한다.
using Netstorm.Core.Original;
using Netstorm.Net;

// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 ClientHostGame 형식이 있다.
namespace Netstorm.Client.Host;

// Session 고정 수신 등록의 제품 자동 호출을 담는 네임스페이스다. 2026-12-02 H-1f1b21b4에서 추가됐다.

// State 확정 뒤 실제 Session 등록의 제품 Game 부모다. 2026-12-02 H-1f1b21b4에서 추가됐다.
public sealed partial class ClientHostGame
{
    /// <summary>State 확정 뒤 50개 메시지를 실제 Session 수명 관문·패킷 대여 아래에서 등록하고 반납 대여를 돌려준다.</summary>
    /// <param name="session">같은 실제 Game에 공개된 현재 Session이다.</param>
    /// <param name="dispatch">같은 실제 전송의 공유 패킷 분배기다.</param>
    /// <param name="storage">같은 실제 전송·게임·풀의 Native 저장소다.</param>
    /// <returns>50행 대여. 호출자가 State 수명 끝에서 반납하면 이전 고정 F로 복원되고 반납 뒤 호출이 거부된다.</returns>
    /// <remarks>사용법은 State 확정 뒤 같은 Session/전송 등록표를 준비할 때 호출한다. 등록 실패 시 원문의 Editor 등록처럼 부분 수신을 즉시 복원하고 예외를 전달한다.</remarks>
    public PacketRegistrationLease BindNativeSessionPackets(HostSession session, RawPacketDispatch dispatch, RawSurfaceStorage storage)
    {
        ArgumentNullException.ThrowIfNull(session); ArgumentNullException.ThrowIfNull(dispatch); ArgumentNullException.ThrowIfNull(storage);
        if (!ReferenceEquals(session.Gameplay.RequireSession(), session))
            throw new InvalidOperationException("Session 등록의 실제 현재 Runtime 미공개");
        if (session.PlayerRecordViewsReleased)
            throw new ObjectDisposedException(nameof(session), "Session 등록의 Player 뷰가 반납됨");
        if (session.NativeLoaded)
            throw new InvalidOperationException("Session 등록의 최종 공개 뒤 재등록");
        PacketRegistrationLease lease = dispatch.Registrations.BindSession(session);
        try { NativeSessionPacketReceivers.Bind(dispatch, session.Gameplay, storage, session); return lease; }
        catch { lease.Dispose(); throw; }
    }
}
