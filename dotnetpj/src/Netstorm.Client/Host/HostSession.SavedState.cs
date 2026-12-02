using Netstorm.Core.Original;

namespace Netstorm.Client.Host;

// 일반 전투 !state.dat 쓰기와 저장 상태 복원을 같은 세션 전역·파일 장치에 연결한다.
public sealed partial class HostSession
{
    /// <summary>쓰기 실행이 복원 owner 출력을 쓰는 같은 상자다. 읽기 전역과 공유한다.</summary>
    public UIntBox SavedStateRestoreOwner => LocalState.RestoreOwner;

    /// <summary>쓰기 실행이 복원 구독자를 쓰는 같은 상자다. 읽기 전역과 공유한다.</summary>
    public UIntBox SavedStateRestoreSubscriber => LocalState.RestoreSubscriber;

    /// <summary>쓰기 실행이 이전 이름을 복사하는 같은 64바이트다. 읽기 전역과 공유한다.</summary>
    public byte[] SavedStatePreviousHandle => LocalState.PreviousHandleBuffer;

    /// <summary>같은 세션 전역으로 조립한 쓰기 전역이다. 비어 있으면 미조립이다.</summary>
    private SavedStateWriteGlobals? _savedStateWriteGlobals;

    /// <summary>같은 세션 전역으로 조립한 쓰기 장치다. 비어 있으면 미조립이다.</summary>
    private SavedStateWriteHooks? _savedStateWriteHooks;

    /// <summary>같은 세션 전역으로 조립한 읽기 전역이다. 비어 있으면 미조립이다.</summary>
    private SavedStateReadGlobals? _savedStateReadGlobals;

    /// <summary>같은 세션 전역으로 조립한 읽기 장치다. 비어 있으면 미조립이다.</summary>
    private SavedStateReadHooks? _savedStateReadHooks;

    /// <summary>실제 전투 저장 주기를 세는 세션 소유 기한이다. 전투 진입 때 0으로 둔다.</summary>
    private double _savedStateDeadline;

    /// <summary>실제 입력 경로가 저장을 요청하는 같은 세션 쓰기 전역이다.</summary>
    public SavedStateWriteGlobals SavedStateWriteGlobals => _savedStateWriteGlobals ?? throw new InvalidOperationException("세션 저장 쓰기 전역 미연결");

    /// <summary>실제 입력 경로가 저장을 요청하는 같은 세션 쓰기 장치다.</summary>
    public SavedStateWriteHooks SavedStateWriteHooks => _savedStateWriteHooks ?? throw new InvalidOperationException("세션 저장 쓰기 장치 미연결");

    /// <summary>실제 입력 경로가 복원을 요청하는 같은 세션 읽기 전역이다.</summary>
    public SavedStateReadGlobals SavedStateReadGlobals => _savedStateReadGlobals ?? throw new InvalidOperationException("세션 저장 읽기 전역 미연결");

    /// <summary>실제 입력 경로가 복원을 요청하는 같은 세션 읽기 장치다.</summary>
    public SavedStateReadHooks SavedStateReadHooks => _savedStateReadHooks ?? throw new InvalidOperationException("세션 저장 읽기 장치 미연결");

    /// <summary>같은 세션 전역으로 저장 쓰기·읽기 본체를 연결한다. 파일 장치는 호출자가 공급한다.</summary>
    /// <param name="writeHooks">실제 파일·Fort·SP·벽시각·진단 경계다. 파일 열기·쓰기·닫기·존재·읽기를 포함한다.</param>
    /// <param name="readHooks">실제 파일·Core·메타데이터 경계다. 파일 열기·읽기·닫기·존재·경로·초기화·복제를 포함한다.</param>
    /// <param name="writeGlobals">호출자가 미리 묶은 쓰기 전역이다. 비어 있으면 세션 실제 값으로 채운다.</param>
    /// <param name="readGlobals">호출자가 미리 묶은 읽기 전역이다. 비어 있으면 세션 실제 값으로 채운다.</param>
    /// <remarks>2026-11-26 1.061에서 SL-8용으로 추가했다. 근거: F2d RawSavedState의 쓰기·읽기 본체다. 복구 출력과 세 꼬리는 같은 장기 Client 전역을 사용하며 실제 파일 장치는 호출자가 제공한다.</remarks>
    public void BuildSavedStateDevices(SavedStateWriteHooks writeHooks, SavedStateReadHooks readHooks, SavedStateWriteGlobals? writeGlobals = null, SavedStateReadGlobals? readGlobals = null)
    {
        ArgumentNullException.ThrowIfNull(writeHooks); ArgumentNullException.ThrowIfNull(readHooks);
        if (_savedStateWriteGlobals is not null || _savedStateWriteHooks is not null || _savedStateReadGlobals is not null || _savedStateReadHooks is not null)
            throw new InvalidOperationException("세션 저장 장치 중복 연결");
        _savedStateWriteGlobals = writeGlobals ?? CreateSavedStateWriteGlobals();
        _savedStateWriteHooks = writeHooks;
        _savedStateReadGlobals = readGlobals ?? new()
        {
            Owner = () => SavedStateRestoreOwner,
            Subscriber = () => SavedStateRestoreSubscriber,
            PreviousHandle = () => SavedStatePreviousHandle,
            Players = () => PlayerRecords,
            Tail = [() => GameAux.SavedGeyserCountBox, () => LocalState.SourceType, () => LocalState.GameTicks],
        };
        _savedStateReadHooks = readHooks;
    }

    /// <summary>같은 현재 Client 복구 슬롯과 Session 값을 읽는 원문 쓰기 전역을 만든다.</summary>
    private SavedStateWriteGlobals CreateSavedStateWriteGlobals() => new()
        {
            MissionPost = () => WorldGlobals.MissionPost,
            PlayerKnown = () => MissionPlayer.PlayerKnown != 0,
            Checking = () => AiChecking.Read() != 0,
            LocalOwner = () => MissionPlayer.BattleOwner,
            MySubscriber = () => Gameplay.Subscribers?.MySubscriber.Value ?? throw new InvalidOperationException("저장 상태의 실제 구독자 미연결"),
            Handle = ReadPlayerHandle,
            Players = () => PlayerRecords,
            SetRestoreOwner = value => SavedStateRestoreOwner.Value = value,
            SetRestoreSubscriber = value => SavedStateRestoreSubscriber.Value = value,
            PreviousHandle = SavedStatePreviousHandle,
            Tail = [() => GameAux.SavedGeyserCountBox.Value, () => LocalState.SourceType.Value, () => LocalState.GameTicks.Value],
            LoginEnd = () => LocalState.LoginEnd.Value,
        };

    /// <summary>원본 저장 앞의 현재 SP 추적·표본·잔여 진단을 같은 상태에서 수행한다.</summary>
    public void DiagnoseSavedStateSp()
    {
        RequireWorldEffectLifetime(); PriestRegenPatchState patch = PriestState.Regen.Patch; UIntBox diagnostic = Gameplay.PatchDiagnostic;
        uint expected = unchecked((uint)Sp.TrackingOffsetCurrent.Value), actual = Sp.OffsetCurrent, fallback = patch.ReadSample();
        if (actual != expected) diagnostic.Value = fallback;
        if (patch.Remaining != 0)
        {
            float amount = SavedStateLocalSp(); fallback = patch.ReadSample();
            if (amount > 7000f) diagnostic.Value = fallback; patch.Remaining--;
        }
        if (Sp.FirstPoolCurrent is null) diagnostic.Value = fallback;
        if (Sp.Permutation[0] == -1) diagnostic.Value = fallback;
    }

    /// <summary>현재 Session의 실제 전역과 SP 진단을 같은 파일 장치에 직접 기록한다.</summary>
    /// <param name="hooks">현재 사용자 파일·시각·Fort와 진단 장치다.</param>
    public void WriteCurrentSavedState(SavedStateWriteHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(hooks); RequireWorldEffectLifetime();
        hooks.Diagnose = DiagnoseSavedStateSp; hooks.LocalSp = SavedStateLocalSp;
        RawSavedState.WriteSavedState(CreateSavedStateWriteGlobals(), hooks);
    }

    /// <summary>현재 소유자 기록의 NUL 포함 이름 32바이트를 복사한다.</summary>
    /// <returns>이름 사본이다.</returns>
    private byte[] ReadPlayerHandle()
    {
        byte[] name = new byte[32];
        Array.Copy(PlayerRecords, checked((int)(MissionPlayer.BattleOwner * 180 + 12)), name, 0, name.Length);
        return name;
    }

    /// <summary>현재 PlayerKnown/owner를 다시 읽으며 미known은 0이다. 호출자의 LocalSp 갈고리에 연결한다.</summary>
    /// <returns>로컬 SP 단정도 값이다.</returns>
    /// <remarks>2026-11-26 1.061에서 SL-8용으로 추가했다. 근거: F2d RawSavedState의 LocalSp 호출 규약이다.</remarks>
    public float SavedStateLocalSp()
    {
        if (MissionPlayer.PlayerKnown == 0) return 0f;
        return BitConverter.UInt32BitsToSingle(Sp.Get(MissionPlayer.BattleOwner));
    }

    /// <summary>전투 중이면 기한 뒤 쓰기를 한 번 실행하고 10초를 예약한다. 입력 경로의 Poll 호출자다.</summary>
    /// <param name="battle">현재 전투 중이면 참이다.</param>
    public void PollSavedStateWrite(bool battle) =>
        RawSavedState.PollSavedStateWrite(battle, ref _savedStateDeadline, SavedStateWriteHooks.WallSeconds, () => RawSavedState.WriteSavedState(SavedStateWriteGlobals, SavedStateWriteHooks));

    /// <summary>실제 파일에서 저장 상태를 복원한다. 입력 경로의 Read 호출자다.</summary>
    /// <param name="scratch">명시 초기화한 392바이트다.</param>
    /// <returns>참가자 2명 이상일 때의 signed 저장 시각이며 그 밖은 0이다.</returns>
    public int ReadSavedState(byte[] scratch) => RawSavedState.ReadSavedState(scratch, SavedStateReadGlobals, SavedStateReadHooks);
}
