using Netstorm.Client.Input;

// 현재 편집 세션의 F8 표시 키를 같은 장기 전역과 원본 큐에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>실제 세션에서 표시 키가 사용하는 현재 장치를 제공한다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>공개된 현재 미션의 F2·Shift+F3·F7을 같은 표시 전역과 설정에 전달한다.</summary>
    /// <param name="input">현재 원본 큐의 표시 키 사건이다.</param>
    /// <returns>현재 미션에서 표시 키를 소비했으면 참이다.</returns>
    private bool DispatchNativeMissionViewKey(InputEvent input)
    {
        // 소유권 표시는 같은 UI 관문 뒤 별도의 실제 설정 장치로 전달한다.
        if ((input.Code & 0x03ffffffu) == 0x760000u) return DispatchNativeMissionBannerKey(input);
        // Shift+F3의 섬 테마 Tell은 정지 검사보다 먼저 현재 설정을 읽는다.
        if ((input.Code & 0x03ffffffu) == 0x720000u && (input.Code & (InputCode.Shift | InputCode.Control)) == InputCode.Shift)
        {
            if ((input.Code & InputCode.Release) != 0) return false;
            HostSession? current = _missionSession; if (_nativeLoadingActive || !NativeGameMenuSessionReady(current)) return false;
            var startup = _startup ?? throw new InvalidOperationException("섬 테마 키의 실제 설정 없음");
            return ViewKeyInput.Dispatch(input, _gameplay.HideBuildings, _surfaceGlobals.WorldRedraw, new()
            {
                ReadInt = (string key, ref int value) => startup.Configuration.ReadInt(key, ref value),
                Tell = text => (_menuInput ?? throw new InvalidOperationException("섬 테마 키의 실제 Tell 없음")).ShowTell(text),
                Paused = () => _clientClock.Clock.IsPaused()
            });
        }
        if ((input.Code & 0x03ffffffu) != 0x710000u || (input.Code & InputCode.Release) != 0) return false;
        HostSession? session = _missionSession; if (_nativeLoadingActive || !NativeGameMenuSessionReady(session)) return false;
        return ViewKeyInput.Dispatch(input, _gameplay.HideBuildings, _surfaceGlobals.WorldRedraw, new() { Paused = () => _clientClock.Clock.IsPaused() });
    }
    /// <summary>공통 모달 뒤 준비된 미션·편집 세션의 F8을 원본 표시 키 본체에 전달한다.</summary>
    /// <param name="input">현재 원본 큐의 F8 사건이다.</param>
    /// <returns>공개된 세션의 표시 키가 사건을 소비했으면 참이다.</returns>
    private bool DispatchNativeEditorViewKey(InputEvent input)
    {
        HostSession? session = _missionSession;
        if (_nativeLoadingActive || !NativeGameMenuSessionReady(session)) return false;
        if (session is null) throw new InvalidOperationException("표시 키의 실제 Session 없음");
        using var pin = _gameplay.PinCurrentRuntime(session);
        var startup = _startup ?? throw new InvalidOperationException("표시 키의 실제 설정 없음");
        var hooks = new ViewKeyInputHooks
        {
            Paused = () => _clientClock.Clock.IsPaused(),
            ReadInt = (string key, ref int value) => startup.Configuration.ReadInt(key, ref value),
            Tell = text => (_menuInput ?? throw new InvalidOperationException("표시 키의 실제 Tell 없음")).ShowTell(text),
            Queue = (code, first, second) => _driver.Input.PushCommand(code, first, second),
            Fort = () => _surfaceGlobals.Storage.Links.Mission ? 1u : 0,
            Metamap = () => _surfaceGlobals.Storage.OwnerMode.Challenge ? 1u : 0,
            Editor = () => session.Gameplay.World.Editor,
            Highlight = mode => (_nativeUserHighlight ?? throw new InvalidOperationException("표시 키의 실제 강조 없음")).Highlight(mode),
        };
        return ViewKeyInput.Dispatch(input, session.Gameplay.HideBuildings, _surfaceGlobals.WorldRedraw, hooks);
    }
}
