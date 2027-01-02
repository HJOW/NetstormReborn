using System.Buffers.Binary;
using Netstorm.Core.Original;

// 실제 Client의 현재 상태와 선택된 하위 장치로 메타 State19를 실행한다.
namespace Netstorm.Client;

/// <summary>cpppj/src/client/NativeMetaState.cpp의 같은 State19 전역을 빌린다.</summary>
public sealed class ClientNativeMetaStateGlobals
{
    /// <summary>같은 원본 다섯 상태 블록이다.</summary>
    public required LocalMissionStateStorage State { get; init; }
    /// <summary>첫 BYTE만 지우는 현재 HTML 배경이다.</summary>
    public required Memory<byte> Background { get; init; }
    /// <summary>메타 전용 CD 확인 결과다.</summary>
    public required UIntBox CdPresent { get; init; }
    /// <summary>같은 실제 메타 소유 모드다.</summary>
    public required SquidOwnerMode OwnerMode { get; init; }
    /// <summary>같은 현재 서버와 방장 모드다.</summary>
    public required RawAuthorityState Authority { get; init; }
    /// <summary>렌더러 초기화 뒤 지우는 현재 요청 수다.</summary>
    public required UIntBox Pending { get; init; }
    /// <summary>같은 현재 Player와 Fort 소유자다.</summary>
    public required PlayerWorldState Player { get; init; }
    /// <summary>HUD 호출 직전에 읽는 현재 명령이다.</summary>
    public required UIntBox HudCommand { get; init; }
    /// <summary>같은 Client의 주변음 기한이다.</summary>
    public required AmbientSoundState Ambient { get; init; }
    /// <summary>같은 실제 CS 할당·재사용 소유자다.</summary>
    public required ClientChallengeGlobals Challenge { get; init; }
}

/// <summary>State19가 도달한 위치에서 선택하는 실제 하위 장치다.</summary>
public sealed class ClientNativeMetaStateHooks
{
    /// <summary>현재 Fort 팔레트 경로를 얻는다.</summary>
    public Func<string>? FortPalette { get; init; }
    /// <summary>같은 화면에 선택한 팔레트를 적용한다.</summary>
    public Action<string>? ApplyPalette { get; init; }
    /// <summary>같은 실제 World를 지정 이유로 정리한다.</summary>
    public Action<uint>? Cleanup { get; init; }
    /// <summary>현재 CD 검사 결과를 읽는다.</summary>
    public Func<uint>? CheckCd { get; init; }
    /// <summary>현재 렌더러 뷰를 초기화한다.</summary>
    public Action? InitializeRenderer { get; init; }
    /// <summary>기존 CS 재사용 진단을 전달한다.</summary>
    public Action<uint>? Assertion { get; init; }
    /// <summary>같은 상태 저장소에 다음 상태를 요청한다.</summary>
    public Action<uint>? Request { get; init; }
    /// <summary>현재 Player의 Core 소유자를 선택한다.</summary>
    public Action<uint, uint>? SelectCore { get; init; }
    /// <summary>현재 Fort 경로를 얻는다.</summary>
    public Func<string>? CurrentFortPath { get; init; }
    /// <summary>선택한 Fort 파일을 같은 저장소에 읽는다.</summary>
    public Action<uint, string>? LoadFort { get; init; }
    /// <summary>현재 Fort 소유자의 Core를 읽는다.</summary>
    public Action<uint, uint>? LoadCore { get; init; }
    /// <summary>현재 HUD에 원문 네 인자를 전달한다.</summary>
    public Action<uint, uint, uint, uint>? Hud { get; init; }
    /// <summary>현재 벽시각을 읽는다.</summary>
    public Func<double>? WallSeconds { get; init; }
    /// <summary>현재 서버의 뉴스 시각을 읽는다.</summary>
    public Action? LoadNewsTime { get; init; }
    /// <summary>같은 전투 채팅 채널을 갱신한다.</summary>
    public Action<uint>? BattleChannel { get; init; }
    /// <summary>현재 채팅 입력줄 표시를 바꾼다.</summary>
    public Action<uint>? InputVisible { get; init; }
}

/// <summary>State19의 실제 준비 순서와 공통 확정 전 반환을 복원한다.</summary>
public static class ClientNativeMetaState
{
    /// <summary>도달한 선택 장치만 요구하며 앞선 부분 효과는 유지한다.</summary>
    private static T Need<T>(T? value) where T : class => value ?? throw new InvalidOperationException("Native State19 선택 장치 미연결");

    /// <summary>같은 현재 상태·장치에서 메타 진입을 준비하고 공통 확정을 호출자에게 넘긴다.</summary>
    /// <param name="globals">현재 Client가 보유한 실제 전역이다.</param>
    /// <param name="hooks">원문 순서에서 선택할 실제 하위 장치다.</param>
    /// <returns>공통 상태 확정을 요청하는 결과다.</returns>
    public static LocalMissionParentResult Install(ClientNativeMetaStateGlobals globals, ClientNativeMetaStateHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(globals); ArgumentNullException.ThrowIfNull(hooks);
        LocalMissionStateStorage state = globals.State;
        if (BinaryPrimitives.ReadUInt32LittleEndian(state.Current.Span) != 19)
            throw new InvalidOperationException("Native State19 실제 current 계약");
        if (globals.Background.IsEmpty) throw new ArgumentOutOfRangeException(nameof(globals), "Native State19 배경 첫 BYTE 물리 부족");
        globals.Background.Span[0] = 0;
        string palette = Need(hooks.FortPalette)(); Need(hooks.ApplyPalette)(palette); Need(hooks.Cleanup)(0);
        globals.CdPresent.Value = Need(hooks.CheckCd)(); globals.OwnerMode.Challenge = true;
        globals.Authority.Server = false; globals.Authority.Boss = false;
        Need(hooks.InitializeRenderer)(); globals.Pending.Value = 0;
        _ = globals.Challenge.Prepare(() => Need(hooks.Assertion)(0x52a));
        uint next = BinaryPrimitives.ReadUInt32LittleEndian(state.Current.Span[0x40..]) != 0 ? 25u :
            BinaryPrimitives.ReadUInt32LittleEndian(state.Current.Span[0x44..]) == uint.MaxValue ? 34u : 21u;
        Need(hooks.Request)(next); BinaryPrimitives.WriteUInt32LittleEndian(state.Immediate.Span[0x40..], 0);
        Need(hooks.SelectCore)(1, 1);
        string path = Need(hooks.CurrentFortPath)(); Need(hooks.LoadFort)(globals.Player.TemplateOwner, path);
        Need(hooks.LoadCore)(globals.Player.TemplateOwner, 0);
        Need(hooks.Hud)(globals.HudCommand.Value, 4, 0, 1); globals.Player.PlayerKnown = 0;
        RawAmbientSound.ResetDeadline(globals.Ambient, Need(hooks.WallSeconds)); Need(hooks.LoadNewsTime)();
        Need(hooks.BattleChannel)(0); Need(hooks.InputVisible)(1);
        return LocalMissionParentResult.Commit;
    }
}
