using Netstorm.Client.Display;

// 메뉴·스크립트의 소리 설정을 실제 장기 음향 장치에 적용하는 네임스페이스다.
namespace Netstorm.Client.Host;

/// <summary>화면 공통 효과음과 소리 옵션을 미션 음향과 같은 한 재생기에 잇는다.</summary>
/// <remarks>근거: cpppj ClientMain.cpp의 Client::ApplyAudioOptions와 UberGump.cpp의 WorldAudio().Sounds() 호출이다.
/// 전에는 단추 소리만 별도 MonoGame 재생기를 써서 옵션이 미션 효과음·음악에 닿지 않았다. 2026-12-27 DN 2.482에서 추가했다.</remarks>
public sealed partial class ClientHostGame
{
    /// <summary>소리 메뉴 행을 고를 수 있는지 읽는다. 장치를 연 적이 없거나 실패했으면 거짓이다.</summary>
    private bool NativeSoundOptionsAvailable => _missionAudio?.OptionsAvailable == true;

    /// <summary>메뉴·단추·HTML 창의 이름 있는 효과음을 같은 재생기의 전역 소리로 낸다.</summary>
    /// <param name="name">sound 폴더 기준 파일 이름이다. 감쇠 접미사(-500 등)는 재생기가 해석한다.</param>
    private void PlayNativeInterfaceSound(string name) => _missionAudio?.PlayGlobal(name);

    /// <summary>현재 Config의 소리·음악·음량·좌우 바꿈을 실제 장치와 현재 곡에 바로 적용한다.</summary>
    /// <remarks>사용법은 옵션 메뉴나 스크립트가 Config를 바꾼 직후 한 번 부르는 것이다. 음향이 아직 없으면 시작 때 같은 Config를 읽는다.</remarks>
    private void ApplyNativeAudioOptions()
    {
        if (_missionAudio is not { } audio) return;
        // 최초 장치와 같은 SDL 창의 실제 HWND를 다시 빌린다.
        nint window = OperatingSystem.IsWindows() ? WindowsSdlWindow.NativeHandle(Window.Handle) : Window.Handle;
        audio.Interpret(window, audio.ReadOptions());
    }
}
