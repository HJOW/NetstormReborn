using System.Buffers.Binary;
using Netstorm.Client.Input;

// 실제 checkpoint 뒤 여섯 게임 장치와 원문 UI 꼬리를 같은 State 수명에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>PrepareExistingEditorWorldUi의 여섯 실제 준비 경계다. 제품 호출자는 해당 Session의 실제 생성자를 공급해야 한다.</summary>
public sealed class HostEditorUiPreparationHooks
{
    /// <summary>원문 첫 Devastation 연결이다. 선택 위치에서 누락을 거부한다.</summary>
    public Action? Devastation { get; init; }
    /// <summary>같은 실제 CarrierDrop 연결이다.</summary>
    public Action? CarrierDrop { get; init; }
    /// <summary>같은 실제 PriestPrayer 연결이다.</summary>
    public Action? PriestPrayer { get; init; }
    /// <summary>같은 실제 건설 운반 Builder 생성이다.</summary>
    public Action? Builder { get; init; }
    /// <summary>같은 실제 게임 배치 파이프라인 연결이다. 농지 전용 파이프라인으로 대체하지 않는다.</summary>
    public Action? Placement { get; init; }
    /// <summary>같은 실제 Cursor 연결이다.</summary>
    public Action? Cursor { get; init; }
}

/// <summary>RawCampaignSession WithExistingEditorInstallUi의 현재 State/한 번 준비/부분 실패 계약이다.</summary>
public sealed partial class HostSession
{
    /// <summary>실제 준비 factory가 선택한 일반 Fort6 허용 모드다. 이후 Editor DWORD 변화로 바꾸지 않는다.</summary>
    private bool _editorUiOrdinary;
    /// <summary>한 번만 설치한 실제 준비 모드의 존재다.</summary>
    private bool _editorUiEntryBound;
    /// <summary>여섯 장치가 모두 정상 복귀한 뒤에만 켜지는 값이며 NativeLoaded와 구별한다.</summary>
    private bool _editorUiPrepared;
    /// <summary>준비 직전 실제 State owner다. 다른 Client의 동일 바이트는 허용하지 않는다.</summary>
    private ClientLocalStateGlobals? _editorUiStateOwner;
    /// <summary>최종 공통 확정 검사에 사용할 준비 직전 전체144BYTE 요청이다.</summary>
    private byte[]? _editorUiRequest;
    /// <summary>같은 시점의 이전 phase144BYTE다.</summary>
    private byte[]? _editorUiPreviousPhase;
    /// <summary>실제 장치 준비 완료만 조회한다. Source 최종 공개를 의미하지 않는다.</summary>
    public bool EditorUiPrepared => _editorUiPrepared;
    /// <summary>최종 공개가 비교할 준비 직전 전체 요청을 읽기만 빌린다.</summary>
    public ReadOnlyMemory<byte> EditorUiRequest => _editorUiRequest ?? ReadOnlyMemory<byte>.Empty;
    /// <summary>최종 공개가 비교할 이전 phase를 읽기만 빌린다.</summary>
    public ReadOnlyMemory<byte> EditorUiPreviousPhase => _editorUiPreviousPhase ?? ReadOnlyMemory<byte>.Empty;

    /// <summary>최종 공개가 같은 실제 State owner인지 확인한다. 동일한 바이트의 다른 owner는 같지 않다.</summary>
    public bool UsesEditorUiState(ClientLocalStateGlobals owner) => ReferenceEquals(_editorUiStateOwner, owner);

    /// <summary>실제 factory의 ExistingEditor/adoptMainMenuFort 모드만 한 번 보관하며 State/Player를 초기화하지 않는다.</summary>
    public void BindExistingEditorUiEntry(bool ordinary)
    {
        RequireEditorFileLifetime();
        if (_surfaceStorage is null || !OwnerMode.Fort || OwnerMode.Battle || OwnerMode.Challenge || _editorUiEntryBound
            || _editorPrefixUiStarted || _editorCheckpointStarted || _editorWorldLoadStarted)
            throw new InvalidOperationException("기존 Editor UI의 실제 준비 모드 한 번 설치 계약");
        _editorUiOrdinary = ordinary; _editorUiEntryBound = true;
    }

    /// <summary>원문의 편집1/2 또는 명시 일반 Fort6 상태인지 현재 모드와 함께 판정한다.</summary>
    private bool IsExistingEditorUiEntry(uint current) => current is 1 or 2 || (current == 6 && _editorUiOrdinary);

    /// <summary>같은 checkpoint/State를 검증하고 장치→UI→원문 tail을 실행한다. 예외는 동기 scope만 닫는다.</summary>
    public void WithEditorInstallUi(ClientLocalStateGlobals owner, InputQueue input,
        ExistingEditorAfterCheckpointEffects effects, HostEditorUiPreparationHooks devices, Action prepareUi)
    {
        ArgumentNullException.ThrowIfNull(owner); ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(effects); ArgumentNullException.ThrowIfNull(devices); ArgumentNullException.ThrowIfNull(prepareUi);
        RequireEditorFileLifetime();
        if (_surfaceStorage is null || !_editorUiEntryBound || !ReferenceEquals(owner, LocalState) || !OwnerMode.Fort || OwnerMode.Battle || OwnerMode.Challenge
            || !_editorCheckpointReady || !_editorWorldLoaded || _editorWorldLoading || _editorCheckpointRunning || _editorUiStarted
            || !IsExistingEditorUiEntry(BinaryPrimitives.ReadUInt32LittleEndian(owner.State.Current.Span))
            || BinaryPrimitives.ReadUInt32LittleEndian(owner.State.Immediate.Span) != 0)
            throw new InvalidOperationException("기존 Editor UI의 같은 현재 State/checkpoint/한 번 tail 계약");
        _editorUiStarted = true; _editorUiStateOwner = owner;
        _editorUiRequest = owner.State.Current.ToArray(); _editorUiPreviousPhase = owner.State.Phase.ToArray();
        // 원문은 각 앞선 준비의 효과를 보존하며 뒤 장치 누락을 먼저 요구하지 않는다.
        NeedLoadStep(devices.Devastation)(); NeedLoadStep(devices.CarrierDrop)(); NeedLoadStep(devices.PriestPrayer)();
        NeedLoadStep(devices.Builder)(); NeedLoadStep(devices.Placement)(); NeedLoadStep(devices.Cursor)();
        _editorUiPrepared = true;
        _editorUiInstalling = true;
        try
        {
            prepareUi(); ExistingEditorAfterCheckpoint.Apply(owner, input, effects);
            _editorUiInstalling = false; _editorUiTailReady = true;
        }
        finally { _editorUiInstalling = false; }
    }
}
