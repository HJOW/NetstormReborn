using System.Buffers.Binary;
using Netstorm.Core.Original;

// 일반 전투 복귀 State6의 결과 배경·정리 전 지역값과 Fort 뒤 옵션·결과 안내를 연결한다.
namespace Netstorm.Client;

/// <summary>004b6dd0 case6이 현재 장기 전역에서 읽고 쓰는 실제 상태 묶음이다.</summary>
/// <remarks>2026-12-06 1.808 H-1f3a3b3d1에서 cpppj `client/NativeBattleReturnState.h`를 이식했다.</remarks>
public sealed class NativeBattleReturnGlobals
{
    /// <summary>실제 현재6·이전 phase14와 같은 다섯 블록이다.</summary>
    public LocalMissionStateStorage State { get; }
    /// <summary>0055a420의 현재 출처 상자다.</summary>
    public UIntBox SourceType { get; }
    /// <summary>005c85ac의 현재 결과 상자다.</summary>
    public UIntBox Outcome { get; }
    /// <summary>00594fbc의 현재 전투 여부 조회다.</summary>
    public Func<bool> Battle { get; }
    /// <summary>00565e70의 현재 NUL 배경 문자열 물리다.</summary>
    public Memory<byte> Background { get; }

    /// <summary>실제 상태·출처·결과·전투 조회와 배경 저장소를 빌린다.</summary>
    public NativeBattleReturnGlobals(LocalMissionStateStorage state, UIntBox sourceType, UIntBox outcome, Func<bool> battle, Memory<byte> background)
    {
        State = state ?? throw new ArgumentNullException(nameof(state));
        SourceType = sourceType ?? throw new ArgumentNullException(nameof(sourceType));
        Outcome = outcome ?? throw new ArgumentNullException(nameof(outcome));
        Battle = battle ?? throw new ArgumentNullException(nameof(battle));
        Background = background;
    }
}

/// <summary>정리 전에 보관한 일반 복귀의 결과·출처 지역값이다.</summary>
/// <remarks>2026-12-06 1.808 H-1f3a3b3d1에서 cpppj `client/NativeBattleReturnState.h`를 이식했다.</remarks>
public sealed class NativeBattleReturnSnapshot
{
    /// <summary>cleanup 전에 보관한 결과 코드다.</summary>
    public uint Outcome { get; set; }
    /// <summary>cleanup 전에 보관한 출처이며 없는 출처 배경은 이 지역 값만 0으로 바꾼다.</summary>
    public uint Source { get; set; }
}

/// <summary>004b6dd0 case6 앞단의 선택된 삭제·음악·출처 배경·이탈 통지·Fort 설치 훅이다.</summary>
/// <remarks>2026-12-06 1.808 H-1f3a3b3d1에서 cpppj `client/NativeBattleReturnState.h`를 이식했다.</remarks>
public sealed class NativeBattleReturnHooks
{
    /// <summary>승패/출처가 선택한 저장 복구 파일 삭제다.</summary>
    public Action? DeleteSavedState { get; set; }
    /// <summary>이전 Battle14 실제 52h 이탈 통지다.</summary>
    public Action? LeaveBattle { get; set; }
    /// <summary>공통 Fort prefix(PrepareNativeFortState(false))다.</summary>
    public Action? Prefix { get; set; }
    /// <summary>승패/출처가 요청하는 현재 음악 장치다.</summary>
    public Action<string>? RequestMusic { get; set; }
    /// <summary>현재 TYPE의 `.gif` 실파일 존재를 판정해 이름만 돌려준다.</summary>
    public Func<uint, string?>? SourceBackground { get; set; }
    /// <summary>실제 파일·Player·월드·덱·후반 UI를 같은 부모에서 이어간다.</summary>
    public Func<NativeBattleReturnSnapshot, LocalMissionParentResult>? InstallFort { get; set; }
}

/// <summary>Fort 뒤 HUD1·주변음 기한·ser22 이후 결과 0이면 옵션, 비영이면 조건부 안내를 부르는 훅이다.</summary>
/// <remarks>2026-12-06 1.808 H-1f3a3b3d1에서 cpppj `client/NativeBattleReturnState.h`를 이식했다.</remarks>
public sealed class NativeBattleReturnTailHooks
{
    /// <summary>004ccf30의 실제 Multiplayer Options 공장이다.</summary>
    public Action? MultiplayerOptions { get; set; }
    /// <summary>현재 `BattleOver%d` 섹션의 실제 Tell 장치다.</summary>
    public Action<string>? Tell { get; set; }
}

/// <summary>cpppj `client/NativeBattleReturnState`의 일반 전투 복귀 State6 앞뒤 순서를 실행한다.</summary>
/// <remarks>
/// 사용법은 State6 부모에서 <see cref="Install"/>을 호출하고, 체크포인트 뒤 꼬리에서 <see cref="Complete"/>를 호출한다.
/// 2026-12-06 1.808 H-1f3a3b3d1에서 로그인 타이머 Abort/LeaveBattle 뒤 State6 복귀가 `BattleOver3`를 정상 표시하게 하려고 추가했다.
/// </remarks>
public static class NativeBattleReturnState
{
    /// <summary>도달한 선택 장치가 없으면 명시 실패한다.</summary>
    private static T Need<T>(T? hook) where T : class =>
        hook ?? throw new InvalidOperationException("일반 전투 복귀의 실제 장치 미연결");

    /// <summary>원문 strcpy처럼 NUL까지만 쓰며 뒤쪽 기존 바이트는 보존한다.</summary>
    private static void WriteBackground(Span<byte> bytes, string text)
    {
        if (text.Length >= bytes.Length) throw new ArgumentOutOfRangeException(nameof(text), "일반 복귀 배경 이름의 실제 물리 범위");
        // HTML 파서와 같은 Latin1 단일 바이트를 앞에서부터 복사한다.
        for (int index = 0; index < text.Length; index++) bytes[index] = checked((byte)text[index]);
        bytes[text.Length] = 0;
    }

    /// <summary>004b6dd0 case6의 정리 전 캡처→배경·음악→이전 전투 통지→공통 prefix→실제 Fort 연속 실행이다.</summary>
    public static LocalMissionParentResult Install(NativeBattleReturnGlobals globals, NativeBattleReturnHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(globals);
        ArgumentNullException.ThrowIfNull(hooks);
        if (BinaryPrimitives.ReadUInt32LittleEndian(globals.State.Current.Span) != 6)
        {
            throw new InvalidOperationException("일반 복귀의 현재 State6 계약");
        }
        var saved = new NativeBattleReturnSnapshot
        {
            Outcome = globals.Outcome.Value,
            Source = NativeMainMenuState.ReadNativeFortEntrySource(
                BinaryPrimitives.ReadUInt32LittleEndian(globals.State.Phase.Span), globals.SourceType),
        };
        Span<byte> background = globals.Background.Span;
        if (background.IsEmpty) throw new ArgumentOutOfRangeException(nameof(globals), "일반 복귀 배경 첫BYTE 범위");
        background[0] = 0;
        if (saved.Outcome == 1)
        {
            Need(hooks.DeleteSavedState)();
            WriteBackground(background, "victory");
            Need(hooks.RequestMusic)("fanfare.mus");
        }
        else if (saved.Outcome == 2)
        {
            Need(hooks.DeleteSavedState)();
            WriteBackground(background, "defeat");
            Need(hooks.RequestMusic)("defeat.mus");
        }
        else if (saved.Outcome != 0)
        {
            WriteBackground(background, "titleMenu");
        }
        globals.Outcome.Value = 0;
        if (saved.Source != 0)
        {
            Need(hooks.DeleteSavedState)();
            Need(hooks.RequestMusic)("fanfare.mus");
            if (Need(hooks.SourceBackground)(globals.SourceType.Value) is { } name) WriteBackground(background, name);
            else saved.Source = 0;
        }
        NativeMainMenuState.NotifyNativeFortEntryLeave(globals.State, globals.Battle(), hooks.LeaveBattle);
        Need(hooks.Prefix)();
        return Need(hooks.InstallFort)(saved);
    }

    /// <summary>공통 HUD1·주변음 기한·ser22 뒤 결과 0이면 옵션, 비영이면 조건부 안내 뒤 현재 결과 0을 쓴다.</summary>
    public static void Complete(NativeBattleReturnSnapshot saved, UIntBox outcome, NativeBattleReturnTailHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(saved);
        ArgumentNullException.ThrowIfNull(outcome);
        ArgumentNullException.ThrowIfNull(hooks);
        if (saved.Outcome == 0)
        {
            Need(hooks.MultiplayerOptions)();
            return;
        }
        if (saved.Source == 0) Need(hooks.Tell)("BattleOver" + unchecked((int)saved.Outcome).ToString(System.Globalization.CultureInfo.InvariantCulture));
        outcome.Value = 0;
    }
}
