// State 공통 확정 뒤 실제 Editor 수신을 대여하고 반납한다.
using Netstorm.Core.Original;
using Netstorm.Net;

// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 ClientHostGame 형식이 있다.
namespace Netstorm.Client.Host;

// State 공통 확정과 Editor 수신 등록의 제품 Game 부모다. 2026-12-02 H-1f1c2에서 추가됐다.
public sealed partial class ClientHostGame
{
    /// <summary>자동 Fort 설치가 보유한 실제 수신 등록 세대다. Session 정리 전까지 유지한다.</summary>
    private PacketRegistrationLease? _nativeEditorPacketLease;

    /// <summary>공통 State 확정 뒤 현재 Editor 수신을 설치하고 마지막에 같은 Session을 공개한다.</summary>
    /// <remarks>사용법은 실제 State Poll이 정상 복귀한 뒤 호출한다. 등록이나 공개가 실패하면 수신 대여를 즉시 반납한다.</remarks>
    private void CompleteNativeEditorInstall()
    {
        HostSession session = _missionSession ?? throw new InvalidOperationException("Editor 최종 공개의 실제 Session 없음");
        var dispatch = (_nativeEditorTransport ?? throw new InvalidOperationException("Editor 최종 공개의 실제 전송 없음")).Dispatch;
        if (_nativeEditorPacketLease is not null) throw new InvalidOperationException("Editor 최종 공개의 수신 등록 중복");
        session.ConfirmExistingEditorInstall(_localState);
        // 원문처럼 모든 기존 수신의 소유자를 쓰기 전에 먼저 확인한다.
        NativeSessionPacketReceivers.ValidateEditorRegistrationOwners(dispatch);
        PacketRegistrationLease lease = BindNativeSessionPackets(session, dispatch, _surfaceGlobals.Storage);
        _nativeEditorPacketLease = lease;
        try
        {
            // 원문의 명령 등록 뒤 활성 시간·Chat·전투 이탈 순서로 같은 장기 수신을 대여한다.
            ConnectionActivityRegistration.Register(dispatch, new RawConnectionActivity(_connections.Activity.Tables, NativeConnectionActivityHooks()));
            ClientChatPacketReceiver.Register(_gameplay, _surfaceGlobals, _connections, _chatWindowGlobals, dispatch, ReceiveNativePacketChat);
            RawBattleLeave.Register(dispatch, _gameplay.PlayerRecords.Records);
            PublishNativeEditorLoaded(session, _localState, lease);
            // 생산 패널은 만들 때 유지 Idle을 끄고 적재 뒤 켠다. 편집 설치에는 켜는 곳이 없어 덱에 다리 조각이 생기지 않았고,
            // 다리를 놓을 수 없었다. 2026-12-19 2.326
            if (_missionProduction is { RootToken: not 0 } production && _mainMenu is not null)
                _mainMenu.Tree.Lifetime.SetIdle(production.RootToken, true);
            if (_gameplay.World.Editor != 0) FlushMapNotice(); // Test Battle을 시작하며 저장한 맵의 알림은 편집 화면으로 돌아온 뒤에 보인다.
        }
        catch { ReleaseNativeEditorPackets(); throw; }
    }

    /// <summary>실제 Editor 수신 등록 세대를 한 번 반납하고 이전 등록을 복원한다.</summary>
    private void ReleaseNativeEditorPackets()
    {
        _nativeEditorPacketLease?.Dispose(); _nativeEditorPacketLease = null;
    }

    /// <summary>현재 State 전체 공통 확정 뒤 실제 Editor 수신 등록을 대여한다.</summary>
    /// <param name="session">같은 실제 Game에 공개된 현재 Session이다.</param>
    /// <param name="owner">같은 실제 State owner다.</param>
    /// <param name="dispatch">같은 실제 전송의 공유 패킷 분배기다.</param>
    /// <param name="storage">같은 실제 전송·게임·풀의 Native 저장소다.</param>
    /// <returns>50행 대여. 호출자가 반납하면 이전 고정 F로 복원되고 반납 뒤 호출이 거부된다.</returns>
    /// <remarks>사용법은 WithEditorInstallUi의 여섯 준비·꼬리 뒤, NativeLoaded 공개 전에 호출한다. 원문 `CommitExistingEditorInstall`의 State 확정 뒤 명령·연결·채팅·전투 종료 등록 순서와 같다. 부분 실패는 앞선 대여를 유지한 채 호출자에게 전달하며 호출자의 반납이 복원한다. 반납 뒤 재호출은 대여 세대가 바뀌므로 거부된다. 2026-12-02 H-1f1c2에서 추가됐다.</remarks>
    public PacketRegistrationLease CommitNativeEditorInstall(HostSession session, ClientLocalStateGlobals owner, RawPacketDispatch dispatch, RawSurfaceStorage storage)
    {
        ArgumentNullException.ThrowIfNull(session); ArgumentNullException.ThrowIfNull(owner);
        ArgumentNullException.ThrowIfNull(dispatch); ArgumentNullException.ThrowIfNull(storage);
        session.ConfirmExistingEditorInstall(owner);
        return BindNativeSessionPackets(session, dispatch, storage);
    }

    /// <summary>수신 등록 대여를 쥔 채 유일한 NativeLoaded를 공개한다.</summary>
    /// <param name="session">같은 실제 Game에 공개된 현재 Session이다.</param>
    /// <param name="owner">같은 실제 State owner다.</param>
    /// <param name="lease">대여 중인 실제 등록 세대다. 반납된 대여로는 공개하지 않는다.</param>
    /// <remarks>사용법은 Commit 뒤 대여를 반납하기 전에 한 번 호출한다. 원문 `CommitExistingEditorInstall`의 State 확정 뒤 최종 공개와 같은 순서이며, 반납 뒤 호출은 대여 세대가 바뀌므로 거부된다. 2026-12-02 H-1f1c3에서 추가됐다.</remarks>
    public void PublishNativeEditorLoaded(HostSession session, ClientLocalStateGlobals owner, PacketRegistrationLease lease)
    {
        ArgumentNullException.ThrowIfNull(session); ArgumentNullException.ThrowIfNull(owner); ArgumentNullException.ThrowIfNull(lease);
        if (!lease.Active) throw new InvalidOperationException("반납된 대여로 최종 공개 거부");
        session.PublishNativeEditorLoaded(owner);
    }
}
