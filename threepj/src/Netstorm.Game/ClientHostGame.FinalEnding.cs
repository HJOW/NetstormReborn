using System.Text;
using Netstorm.Client.Audio;
using Netstorm.Client.Display;
using Netstorm.Client.Input;
using Netstorm.Client.Mission;

// 11.01 최종 캠페인 승리 뒤의 전체 화면 엔딩을 실제 입력·출력·음악·전투 이탈에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>최종 승리 안내 확인 → 전체 화면 엔딩 → 종료 입력 → 메인 메뉴 순서의 제품 결선이다.</summary>
/// <remarks>
/// 원본 10.78과 다른 사용자 승인 흐름이다. 근거: cpppj client/UberGump.cpp의 finalEnding_ 결선과 docs/final-campaign-ending-1101-contract.md.
/// 엔딩 중에는 월드 프레임과 일반 입력을 모두 보류하고, 종료 입력 뒤 기존 LeaveBattle(2)·State3 정리 경로를 그대로 쓴다.
/// 2026-12-19 2.284 DN-END-01에서 추가했다.
/// </remarks>
public sealed partial class ClientHostGame
{
    /// <summary>미션 수명 동안의 무장·표시 상태다.</summary>
    private readonly FinalCampaignEnding _finalEnding = new();
    /// <summary>표시 중이거나 메뉴로 넘어가기 전까지 화면에 다시 그릴 전체 화면 그림이다. 없으면 엔딩이 아니다.</summary>
    private IndexedImage? _finalEndingFrame;

    /// <summary>엔딩 화면이 현재 화면을 차지하는지 여부다. 종료 입력 뒤 메뉴로 넘어가기 전도 포함한다.</summary>
    internal bool NativeFinalEndingShowing => _finalEndingFrame is not null;

    /// <summary>엔딩 상태를 검사와 진단에서 읽기 위한 현재 객체다.</summary>
    internal FinalCampaignEnding NativeFinalEnding => _finalEnding;

    /// <summary>실제 승패 안내가 만들어졌을 때 최종 미션의 성공이면 확인 대기 상태로 만든다.</summary>
    /// <param name="runtime">현재 미션의 Guide 상태다.</param>
    /// <param name="script">안내를 만든 현재 미션 대본이다.</param>
    /// <param name="section">실제 열린 섹션 이름이다.</param>
    private void ArmNativeFinalEnding(GuideMissionRuntime runtime, MissionScript script, string section)
    {
        // Edit의 Test Battle은 Guide의 편집 시험 표식(mode 1)으로 구별해 최종 엔딩을 띄우지 않는다. (2.296)
        _finalEnding.Arm(new FinalEndingContext(script.Name, _gameplay.World.MissionPost, runtime.Gate.Demo != 0,
            TestBattle: runtime.Mode != 0, Editor: _missionSession is null, Lan: !_gameplay.World.MissionPost), section);
    }

    /// <summary>일반 입력 분배보다 먼저 엔딩 확인·종료 입력을 소비한다.</summary>
    /// <param name="input">입력 큐의 현재 사건이다.</param>
    /// <returns>사건을 엔딩이 소비했으면 참이다.</returns>
    private bool DispatchNativeFinalEnding(InputEvent input)
    {
        bool showing = NativeFinalEndingShowing;
        bool closed = _finalEnding.Input(input);
        if (showing)
        {
            // 마지막 그림을 유지하는 동안에는 자기가 예약한 전투 이탈 명령만 기존 분배기에 넘긴다.
            if (!_finalEnding.Active && !closed && (input.Code & 0x03ffffff) == MissionGuideInput.LeaveBattleCommand && input.Y == 2) return false;
            if (closed) _driver.Input.PushCommand(MissionGuideInput.LeaveBattleCommand, 2, 2);
            return true;
        }

        if (!_finalEnding.Confirm(input, LoadNativeFinalEndingImage)) return false;
        var startup = _startup ?? throw new InvalidOperationException("최종 엔딩의 시작 장치 없음");
        CloseNativeGuidePopups();
        _htmlWindows?.RequestCloseAll();
        // 원본 메뉴의 승리 GIF와 같은 fort 팔레트를 선택한다.
        ChangeNativeFortPalette(Encoding.UTF8.GetBytes(startup.Configuration.PathSpec("fortPal") + '\0'));
        RequestNativeFinalEndingMusic();
        _finalEndingFrame = _finalEnding.Fit(_driver.Screen.Width, _driver.Screen.Height);
        _menuDirty = true;
        return true;
    }

    /// <summary>승리 배경 GIF의 첫 그림을 현재 가상 파일에서 읽는다.</summary>
    private IndexedImage LoadNativeFinalEndingImage()
    {
        int width = 0, height = 0;
        return ReadNativeBackgroundGif("d/victory.gif", ref width, ref height);
    }

    /// <summary>원본 음악 감독의 승리 관문을 잠시 열어 팡파르를 요청한 뒤 원래 결과 값을 되돌린다.</summary>
    private void RequestNativeFinalEndingMusic()
    {
        if (_missionAudio is not { } audio) return;
        uint previous = audio.Scene.ResultState;
        audio.Scene.ResultState = 1;
        try { NativeStateAudio.RequestSceneMusic(SceneMusic.FanfareMusic); }
        finally { audio.Scene.ResultState = previous; }
    }

    /// <summary>엔딩 중인 프레임을 실행한다. 월드·메뉴 갱신 없이 입력을 소비하고 그림만 그린다.</summary>
    /// <returns>앱 종료를 요청받았으면 참이다.</returns>
    private bool RunNativeFinalEndingFrame()
    {
        bool quit = _driver.ProcessInput();
        PresentNativeFinalEnding();
        return quit;
    }

    /// <summary>엔딩 그림을 논리 화면 전체에 그린다. 전투를 떠나 월드가 반납됐으면 엔딩을 끝낸다.</summary>
    private void PresentNativeFinalEnding()
    {
        if (_finalEndingFrame is not { } frame) return;
        if (!_finalEnding.Active && _missionSession is null)
        {
            // 메뉴가 열렸다. 보류한 메뉴 화면을 다시 그리게 한다.
            ResetNativeFinalEnding();
            _menuDirty = true;
            return;
        }

        var area = new ScreenRect(0, 0, frame.Width, frame.Height);
        _driver.Screen.SetClip(0, 0, _driver.Screen.Width, _driver.Screen.Height);
        _driver.Screen.Lock();
        try
        {
            _driver.Screen.BlitBuffer(0, 0, frame.Indices, frame.Width, area);
            // 늘린 그림은 새 배열이므로 원본 경로로 두 배 그림을 찾는다. 2026-12-25 DN-ENH-3
            if (_driver.Screen.Enhanced.Assets?.Picture("d/victory.gif") is { } picture)
                _driver.Screen.EnhancePicture(picture, 0, 0, frame.Width, frame.Height, area);
        }
        finally { _driver.Screen.Unlock(); }
        _driver.Screen.Update(area);
    }

    /// <summary>미션 교체·종료 때 무장·그림·누름 기록을 함께 비운다.</summary>
    private void ResetNativeFinalEnding()
    {
        _finalEnding.Reset();
        _finalEndingFrame = null;
    }
}
