using System.Buffers.Binary;
using Netstorm.Core.Original;

// 같은 Native 블록의 인트로39~42와 실제 영상/타이틀 장치 경계를 구분한다.
namespace Netstorm.Client;

/// <summary>현재 상태와 실제 Fort/권한/이름 물리를 빌리는 원문 전역이다.</summary>
public sealed class NativeIntroStateGlobals
{
    /// <summary>같은 다섯144BYTE다. current+8c는 준비 여부다.</summary>
    public required LocalMissionStateStorage State { get; init; }
    /// <summary>State41이 첫BYTE만 지우는 실제 pending 할당이다.</summary>
    public required Memory<byte> PendingName { get; init; }
    /// <summary>00594fb8의 실제 현재 Fort 쓰기다.</summary>
    public required Action<bool> SetFort { get; init; }
    /// <summary>00540bc0의 실제 현재 서버 권한 쓰기다.</summary>
    public required Action<bool> SetServer { get; init; }
    /// <summary>00540bc4의 실제 현재 Boss 쓰기다.</summary>
    public required Action<bool> SetBoss { get; init; }
}
/// <summary>원문이 선택한 위치에서만 요구하는 인트로/영상/타이틀 효과다.</summary>
public sealed class NativeIntroStateHooks
{
    /// <summary>현재 World의 reason0 정리다.</summary>
    public Action? Cleanup { get; init; }
    /// <summary>현재 Chat 입력줄의 숨김이다.</summary>
    public Action? HideChatInput { get; init; }
    /// <summary>현재 Chat 부모의 숨김이다.</summary>
    public Action? HideChat { get; init; }
    /// <summary>현재 Player Fort/Core(1,1) 선택이다.</summary>
    public Action? Core { get; init; }
    /// <summary>현재 실제 Renderer 초기화다.</summary>
    public Action? Renderer { get; init; }
    /// <summary>현재 실제 GumpInput HUD1이다.</summary>
    public Action? Hud { get; init; }
    /// <summary>introMovie의 실제 ConfigPath다. 빈 값도 유지한다.</summary>
    public Func<string>? MoviePath { get; init; }
    /// <summary>이름이 있을 때만 실행하는 ConfigSet(intro,1)이다.</summary>
    public Action? MarkIntro { get; init; }
    /// <summary>실제 영상 열기다. 원문은 열기 실패도 즉시40으로 진행한다.</summary>
    public Action<string>? OpenMovie { get; init; }
    /// <summary>Kill 예약과 구별한 실제 Movie singleton의 존재다.</summary>
    public Func<bool>? MovieActive { get; init; }
    /// <summary>같은 분배기의 immediate 요청이다.</summary>
    public Action<uint>? Request { get; init; }
    /// <summary>State42의 실제 초기 bitmap 수명이다.</summary>
    public Action? TitleSplash { get; init; }
    /// <summary>State42의 로그29/fortPal→GamePalSpec/clear1 복원이다.</summary>
    public Action? RestoreTitlePalette { get; init; }
    /// <summary>State42 앞 숨김과 정상 끝 보임이다.</summary>
    public Action<bool>? TitleCursor { get; init; }
}
/// <summary>NativeIntroState.cpp의 선택 효과와 앞선 쓰기/예외 접두를 보존한다.</summary>
public static class NativeIntroState
{
    /// <summary>도달한 실제 장치만 요구한다.</summary>
    private static T Need<T>(T? hook) where T : Delegate => hook ?? throw new InvalidOperationException("Native 인트로의 선택된 실제 장치 미연결");
    /// <summary>공통144BYTE 확정은 호출자에게 맡기고 현재39/40/41/42만 실행한다.</summary>
    public static LocalMissionParentResult Install(NativeIntroStateGlobals globals, NativeIntroStateHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(globals); ArgumentNullException.ThrowIfNull(hooks);
        switch (BinaryPrimitives.ReadUInt32LittleEndian(globals.State.Current.Span))
        {
            case 42:
                Need(hooks.TitleCursor)(false); Need(hooks.TitleSplash)(); Need(hooks.Request)(41);
                BinaryPrimitives.WriteUInt32LittleEndian(globals.State.Immediate.Span[140..], 0);
                Need(hooks.RestoreTitlePalette)(); Need(hooks.TitleCursor)(true); break;
            case 39:
                if (BinaryPrimitives.ReadUInt32LittleEndian(globals.State.Current.Span[140..]) != 0)
                {
                    Need(hooks.Cleanup)(); Need(hooks.HideChatInput)(); Need(hooks.HideChat)();
                    globals.SetFort(true); globals.SetServer(true); globals.SetBoss(true);
                    Need(hooks.Core)(); Need(hooks.Renderer)(); Need(hooks.Hud)();
                    string path = Need(hooks.MoviePath)();
                    if (path.Length != 0) { Need(hooks.MarkIntro)(); Need(hooks.OpenMovie)(path); Need(hooks.Request)(40); break; }
                }
                Need(hooks.Request)(41); break;
            case 40:
                if (Need(hooks.MovieActive)()) BinaryPrimitives.WriteUInt32LittleEndian(globals.State.Next.Span, 40);
                else Need(hooks.Request)(41);
                break;
            case 41:
                if (globals.PendingName.IsEmpty) throw new ArgumentOutOfRangeException(nameof(globals), "Native 인트로 pending 이름 물리 없음");
                globals.PendingName.Span[0] = 0; Need(hooks.Request)(3); break;
            default: throw new InvalidOperationException("Native 인트로 State39/40/41/42 계약");
        }
        return LocalMissionParentResult.Commit;
    }
}
