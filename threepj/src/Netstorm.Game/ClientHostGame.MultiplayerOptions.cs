using System.Buffers.Binary;
using Netstorm.Client.Input;
using Netstorm.Client.Mission;
using Netstorm.Core.Original;

// 메인 메뉴 Multiplayer의 온라인 Fort 읽기와 Multiplayer Options 창 결선이다.
// 근거: cpppj src/client/UberGump.cpp MultiplayerOptionsEvent와 UberEditor.inc OpenMultiplayerOptions다. 2026-12-20 2.334에서 추가했다.
namespace Netstorm.Client.Host;

/// <summary>게임 창을 담당하는 부분 클래스다.</summary>
public sealed partial class ClientHostGame
{
    // 열려 있는 Multiplayer Options 창이다.
    private HostMultiplayerOptionsWindow? _multiplayerOptions;

    /// <summary>마지막 온라인 Fort를 읽는 State6을 예약한다. 설치가 끝나면 일반 복귀 꼬리가 옵션 창을 연다.</summary>
    /// <remarks>원본 일반 Connect(y0)의 마지막 Fort→pending→next6 순서다. 2026-12-20 2.334에서 추가했다.</remarks>
    private void RequestNativeMultiplayerFort()
    {
        var startup = _startup ?? throw new InvalidOperationException("멀티플레이 Fort 읽기의 실제 시작 설정 없음");
        if (BinaryPrimitives.ReadUInt32LittleEndian(_localState.State.Next.Span) != 0)
            throw new InvalidOperationException("멀티플레이 Fort 읽기 앞의 실제 다음 State 잔존");
        // 원본 설정 자료가 기본 이름을 주며, 값이 없을 때만 같은 이름을 쓴다.
        string name = startup.Configuration.Configuration.Get("lastMultiplayerFort") is { Length: > 0 } configured ? configured : "MyOnlineGame";
        FortSelection.SetPendingFortName(_stateResources.FortNames.PendingMemory.Span,
            [.. ExtendedText.EncodeDisplayText(name), 0]);
        _editor!.State.Mode = 0;
        BinaryPrimitives.WriteUInt32LittleEndian(_localState.State.Next.Span, 6);
    }

    /// <summary>원문 GoMultiplayer 명령을 처리한다. 전투 결과 창의 Continue와 ToggleMyFirewall이 보낸다.</summary>
    /// <param name="input">입력 큐에서 꺼낸 명령이다. y가 0이면 메인 메뉴 경로, 0이 아니면 서버 접속이다.</param>
    /// <returns>이 명령이면 참이다.</returns>
    /// <remarks>
    /// 사용법: HostMenuInput.GoMultiplayer에 연결한다. y 0은 마지막 온라인 Fort를 읽고 Multiplayer Options를 열며,
    /// 1~6은 LAN 선택·대기실 동작이다(2.397, cpppj UberGump와 같다). 다음 State가 이미 예약돼 있으면 기록만 남긴다.
    /// 2026-12-23 DN 2.393에서 추가했다. 그전에는 이름이 없어 BattleOver의 Continue 뒤 화면이 멈췄다.
    /// </remarks>
    private bool DispatchNativeGoMultiplayer(InputEvent input)
    {
        if ((input.Code & 0x03ffffff) != 0x020000c4) return false;
        if ((input.Code & InputCode.Release) != 0) return true;
        if (BinaryPrimitives.ReadUInt32LittleEndian(_localState.State.Next.Span) != 0)
            ErrorLog.Note("GoMultiplayer 무시: 다음 State가 이미 예약됨");
        else if (input.Y == 0) RequestNativeMultiplayerFort();
        else DispatchNativeLanCommand(unchecked((int)input.Y));
        return true;
    }

    /// <summary>일반 State6 설치 뒤 Multiplayer Options 창을 연다.</summary>
    /// <remarks>2026-12-20 2.334에서 추가했다.</remarks>
    private void OpenNativeMultiplayerOptions()
    {
        CloseNativeLanLobby();
        var menu = _mainMenu ?? throw new InvalidOperationException("Multiplayer Options의 실제 메뉴 없음");
        var text = _htmlText ?? throw new InvalidOperationException("Multiplayer Options의 실제 문자 장치 없음");
        _multiplayerOptions?.Close();
        _multiplayerOptions ??= new HostMultiplayerOptionsWindow(menu, text, _driver.Screen, NativeMultiplayerOptionsDevices());
        var config = _startup!.Configuration.Configuration;
        config.Set("lastMultiplayerFort", _stateResources.FortNames.Current());
        _multiplayerOptions.Open();
        // 원문은 창을 붙인 끝에서 이름이 Unnamed면 이름 입력을 바로 연다.
        if (string.Equals(CurrentMultiplayerPlayerName(), TranslateOuter("Unnamed"), StringComparison.OrdinalIgnoreCase))
            ShowNativeMultiplayerNameInput();
    }

    /// <summary>창이 읽는 현재 값과 선택 처리를 만든다. 2026-12-20 2.334에서 추가했다.</summary>
    private HostMultiplayerOptionsDevices NativeMultiplayerOptionsDevices() => new()
    {
        Translate = key => TranslateOuter(key),
        FortName = () => _stateResources.FortNames.Current(),
        PlayerName = CurrentMultiplayerPlayerName,
        ServerName = () => _startup!.Configuration.Configuration.Get("lanServerAddress") is { Length: > 0 } address
            ? address : TranslateOuter("Find Local Server"),
        Choose = ChooseNativeMultiplayer,
        Changed = () => _menuDirty = true,
    };

    /// <summary>현재 월드의 로컬 플레이어 이름을 읽는다. 2026-12-20 2.334에서 추가했다.</summary>
    private string CurrentMultiplayerPlayerName()
    {
        byte[] handle = (_missionSession ?? throw new InvalidOperationException("Multiplayer Options의 실제 월드 없음")).HandleBuffer;
        int end = Array.IndexOf(handle, (byte)0);
        return ExtendedText.DecodeDisplayText(handle.AsSpan(0, end < 0 ? handle.Length : end));
    }

    /// <summary>창의 선택을 처리한다. 2026-12-20 2.334에서 추가했다.</summary>
    private void ChooseNativeMultiplayer(HostMultiplayerChoice choice)
    {
        switch (choice)
        {
            case HostMultiplayerChoice.ChooseFort:
                // 고른 Fort는 일반 읽기(mode 0)라 State6을 다시 거쳐 이 창으로 돌아온다.
                _editor!.State.Mode = 0;
                (_menuInput ?? throw new InvalidOperationException("저장 게임 선택의 실제 Tell 소비자 없음")).ShowTell("LoadMultiplayer");
                break;
            case HostMultiplayerChoice.ChooseName:
                ShowNativeMultiplayerNameInput();
                break;
            case HostMultiplayerChoice.ChooseServer:
                ShowNativeLanAddressInput();
                break;
            case HostMultiplayerChoice.Connect:
                // 원문처럼 인자 1의 Connect를 다음 입력 소비자가 처리해 LAN 선택 창을 연다.
                _driver.Input.PushCommand(0x020000c4, 0, 1);
                break;
            case HostMultiplayerChoice.Cancel:
                // 원본처럼 정상 State3 복귀를 일반 입력 큐에 예약한다.
                _driver.Input.PushCommand(MissionGuideInput.LeaveBattleCommand, 2, 2);
                break;
        }
    }

    /// <summary>플레이어 이름 입력창을 띄우고 확정하면 현재 구독자 이름을 바꾼다. 2026-12-20 2.334에서 추가했다.</summary>
    private void ShowNativeMultiplayerNameInput()
    {
        var dialog = _saveFortDialog ?? throw new InvalidOperationException("이름 입력의 실제 대화상자 없음");
        _ = dialog.ShowInput(1, "Player Name?", new SaveFortDialogContext
        {
            EditorAccept = name =>
            {
                HostSession session = _missionSession ?? throw new InvalidOperationException("이름 확정의 실제 월드 없음");
                if (name.Trim().Length == 0) return false;
                // 이름 변경 본체가 쓰는 설정 저장·창 제목 갱신·구독자 등록만 공급한다. 나머지 개발자 명령 효과는 연결하지 않는다.
                var config = _startup!.Configuration.Configuration;
                session.BindDeveloperCommandDevices(new HostDeveloperCommandEffects
                {
                    SetConfig = (key, value) =>
                    {
                        int end = value.Span.IndexOf((byte)0);
                        config.Set(key, ExtendedText.DecodeDisplayText(value.Span[..(end < 0 ? value.Length : end)]));
                    },
                    RefreshTitle = RefreshNativeWindowTitle,
                    SubscriberRegistration = BuildNativeFortSubscriberRegistration(),
                });
                session.ChangeFortSubscriber(session.WorldGlobals.MySubscriber, [.. ExtendedText.EncodeDisplayText(name.Trim()), 0]);
                _multiplayerOptions?.Refresh();
                return true;
            },
        });
    }
}
