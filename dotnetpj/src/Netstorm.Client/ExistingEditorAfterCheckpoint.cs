using System.Buffers.Binary;
using Netstorm.Client.Input;
using Netstorm.Core.Original;

// 원문 호출 위치마다 같은 현재 상태를 다시 읽고 다음 루프의 입력만 예약한다.
namespace Netstorm.Client;

/// <summary>기존 Editor/Fort checkpoint 뒤 실제 도달한 UI/음악/palette/섬 장치만 요구한다.</summary>
public sealed class ExistingEditorAfterCheckpointEffects
{
    /// <summary>현재 명령/1/0/includeHidden1로 실행하는 원문 GumpInput이다.</summary>
    public Action<uint>? Hud { get; init; }
    /// <summary>같은 Client의 매호출 벽시각이다.</summary>
    public Func<double>? WallSeconds { get; init; }
    /// <summary>결과곡 보호를 유지하는 실제 음악 요청이다.</summary>
    public Action<string>? RequestMusic { get; init; }
    /// <summary>PathSpec fortPal 뒤 전체004b6100 부모다.</summary>
    public Action? FortPalette { get; init; }
    /// <summary>현재 RawIslandRuntime.Count이며 다른 목록 수로 대신하지 않는다.</summary>
    public Func<uint>? IslandCount { get; init; }
    /// <summary>현재6의 실제 결과/옵션 안내 부모다.</summary>
    public Action? BattleOver { get; init; }
}

/// <summary>ExistingEditorAfterCheckpoint.cpp의 현재 상태 재조회와 다음4/일반 입력 고리 예약이다.</summary>
public static class ExistingEditorAfterCheckpoint
{
    /// <summary>이미 실행한 앞선 효과를 유지하고 도달한 장치 누락에서만 중단한다.</summary>
    private static T Need<T>(T? value) where T : Delegate => value ?? throw new InvalidOperationException("기존 Editor checkpoint 이후 실제 장치 누락");
    /// <summary>같은 실제 상태 블록의 첫DWORD를 읽는다.</summary>
    private static uint Current(ClientLocalStateGlobals globals) => BinaryPrimitives.ReadUInt32LittleEndian(globals.State.Current.Span);
    /// <summary>checkpoint 정상 복귀 뒤 공통 후반만 실행하며 State 확정/Poll/loaded를 앞당기지 않는다.</summary>
    public static void Apply(ClientLocalStateGlobals globals, InputQueue input, ExistingEditorAfterCheckpointEffects effects)
    {
        ArgumentNullException.ThrowIfNull(globals); ArgumentNullException.ThrowIfNull(input); ArgumentNullException.ThrowIfNull(effects);
        Need(effects.Hud)(globals.HudModeCommand.Value);
        RawAmbientSound.ResetDeadline(globals.AmbientSound, Need(effects.WallSeconds));
        Need(effects.RequestMusic)("ser22.mus");
        if (Current(globals) == 6) { Need(effects.BattleOver)(); return; }
        Need(effects.FortPalette)(); uint current = Current(globals);
        BinaryPrimitives.WriteUInt32LittleEndian(globals.State.Next.Span, 4);
        if (current == 3 || Need(effects.IslandCount)() != 0) return;
        input.PushCommand(globals.AddIslandCommand.Value, 0, 0);
    }
}
