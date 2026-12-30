using System.Buffers.Binary;
using Netstorm.Core.Original;

// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 HostSession 형식이 있다.
namespace Netstorm.Client.Host;

// 기존 Editor 최종 공개 직전의 State 공통 확정과 실제 Editor 수신 등록을 연결한다.
public sealed partial class HostSession
{
    /// <summary>같은 실제 checkpoint/UI/tail/현재 사제·건설 본체에서 State 공통 확정을 확인한다.</summary>
    /// <param name="owner">같은 실제 State owner다.</param>
    /// <remarks>사용법은 실제 Editor 수신 등록 전에 호출한다. 여섯 준비·꼬리가 모두 정상 복귀한 뒤에만 통과하며, 미설치 장치는 빈 성공으로 대신하지 않고 명시 실패한다. 2026-12-02 H-1f1c2에서 추가됐다.</remarks>
    public void ConfirmExistingEditorInstall(ClientLocalStateGlobals owner)
    {
        ArgumentNullException.ThrowIfNull(owner);
        RequireWorldEffectLifetime();
        if (!OwnerMode.Fort || OwnerMode.Battle || OwnerMode.Challenge) throw new InvalidOperationException("기존 Editor 확정의 실제 Fort/일반 모드 계약");
        if (!ReferenceEquals(owner, LocalState)) throw new InvalidOperationException("기존 Editor 확정의 같은 실제 State owner 필요");
        if (NativeLoaded) throw new InvalidOperationException("기존 Editor 확정의 최종 공개 뒤 재확정");
        if (!_editorCheckpointReady || !_editorWorldLoaded || _editorCheckpointRunning) throw new InvalidOperationException("기존 Editor 확정의 같은 완료 checkpoint 필요");
        if (!_editorUiPrepared || !_editorUiTailReady || _editorUiInstalling) throw new InvalidOperationException("기존 Editor 확정의 같은 UI 준비·꼬리 필요");
        if (!UsesEditorUiState(owner)) throw new InvalidOperationException("기존 Editor 확정의 준비 때 State owner 필요");
        if (_editorUiRequest is null || _editorUiPreviousPhase is null) throw new InvalidOperationException("기존 Editor 확정의 준비 때 요청 보관 필요");
        uint entry = BinaryPrimitives.ReadUInt32LittleEndian(_editorUiRequest.AsSpan());
        if (!ExistingEditorCommitState.IsExistingFortEntry(entry, _editorUiOrdinary)) throw new InvalidOperationException("기존 Editor 확정의 편집1/2·일반6 진입 계약");
        _ = CursorLifecycle;
        _ = WorldConstructionBuilder;
        ExistingEditorCommitState.Confirm(_editorUiRequest, _editorUiPreviousPhase, owner.State.Current, owner.State.Immediate, owner.State.Next, owner.State.Phase, owner.State.Old);
    }

    /// <summary>위 확정·등록이 끝난 뒤에만 유일한 NativeLoaded를 공개한다.</summary>
    /// <param name="owner">같은 실제 State owner다.</param>
    /// <remarks>사용법은 수신 등록 대여를 쥔 채 마지막에 한 번 호출한다. 캠페인 적재 공개와 달리 Editor 경로는 이 한 곳에서만 쓰며, 강제 쓰기 없이 같은 완료 checkpoint·준비·꼬리·확정을 다시 확인한다. 대여 세대의 확인은 호출하는 Game 부모가 맡는다. 2026-12-02 H-1f1c3에서 추가됐다.</remarks>
    public void PublishNativeEditorLoaded(ClientLocalStateGlobals owner)
    {
        // 공개 자체가 확정 계약을 포함하므로 등록 대여 전에도 같은 실패 접두로 멈춘다.
        ConfirmExistingEditorInstall(owner);
        if (NativeLoaded) throw new InvalidOperationException("이미 공개된 세션 최종 공개 중복");
        _nativeLoaded = true;
    }
}
