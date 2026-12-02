// State 확정 뒤 50개 메시지를 실제 Session 수명 관문·패킷 대여 아래에서 등록하고 반납한다.
using Netstorm.Core.Original;
using Netstorm.Net;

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
    /// <remarks>사용법은 State 확정 뒤(H-1f1c2가 참조) 탐침의 명시 `NativeSessionPacketReceivers.Bind` 호출 대신 사용한다. 원문 일반 수신 등록(BeginLocalConnection의 login 생성 뒤 `RegisterCarrierCommands`·`RegisterConstructionCommands`·`RegisterFactoryResearchCommands`)과 Editor 확정 등록(`CommitExistingEditorInstall`의 명령·연결·채팅·전투 종료 등록)처럼 실제 일반 수신이 도달하기 전에 같은 Session/전송 등록표를 준비한다. 부분 실패는 앞선 대여를 유지한 채 호출자에게 전달하며 호출자의 반납이 복원한다. 2026-12-02 H-1f1b21b4에서 추가됐다.</remarks>
    public PacketRegistrationLease BindNativeSessionPackets(HostSession session, RawPacketDispatch dispatch, RawSurfaceStorage storage)
    {
        PacketRegistrationLease lease = BeginNativeSessionPacketLease(session, dispatch, storage);
        NativeSessionPacketReceivers.Bind(dispatch, session.Gameplay, storage, session);
        return lease;
    }

    /// <summary>실제 현재 Session을 검사하고 수신 등록 전에 같은 세대의 대여를 확보한다.</summary>
    /// <remarks>사용법은 등록 소유자가 반환된 대여를 보관한 뒤 수신을 설치할 때 호출한다.</remarks>
    private PacketRegistrationLease BeginNativeSessionPacketLease(HostSession session, RawPacketDispatch dispatch, RawSurfaceStorage storage)
    {
        ArgumentNullException.ThrowIfNull(session); ArgumentNullException.ThrowIfNull(dispatch); ArgumentNullException.ThrowIfNull(storage);
        if (!ReferenceEquals(session.Gameplay.RequireSession(), session))
            throw new InvalidOperationException("Session 등록의 실제 현재 Runtime 미공개");
        if (session.PlayerRecordViewsReleased)
            throw new ObjectDisposedException(nameof(session), "Session 등록의 Player 뷰가 반납됨");
        if (session.NativeLoaded)
            throw new InvalidOperationException("Session 등록의 최종 공개 뒤 재등록");
        return dispatch.Registrations.BindSession(session);
    }
}
