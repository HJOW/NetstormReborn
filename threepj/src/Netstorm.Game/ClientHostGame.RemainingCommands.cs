using System.Buffers.Binary;
using System.Text;
using Netstorm.Client.Gump;
using Netstorm.Client.Input;

// 큐에는 들어가지만 받는 곳이 없던 일반 명령을 현재 Game 장치에 잇는다. 근거: cpppj UberGump.cpp의 같은 입력 분배다.
namespace Netstorm.Client.Host;

/// <summary>팁 창·신전 하강·메타맵 구역과 전투 설명·강제 동맹·미니맵 전환의 명령 처리다. 2026-12-25 DN 2.471(DN-PMAP-5-04)에서 추가했다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>미니맵만 따로 닫거나 다시 여는 명령이다.</summary>
    private const uint ToggleMinimapCommand = 0x02000037u;

    /// <summary>메타맵 구역 확인창의 "예"다.</summary>
    private const uint DescendZoneCommand = 0x020000a4u;

    /// <summary>메타맵 구역 목록을 다시 받는 명령이다.</summary>
    private const uint RefreshZonesCommand = 0x020000c6u;

    /// <summary>내 전투의 설명을 바꾸는 명령이다.</summary>
    private const uint BattleDescriptionCommand = 0x020000f3u;

    /// <summary>팀 전투 시작 때 서버에 보내는 강제 동맹 명령이다.</summary>
    private const uint ForcedAllianceCommand = 0x02000122u;

    /// <summary>언어가 바뀐 뒤 채팅 창에 보내는 알림이다.</summary>
    private const uint LanguageChangedCommand = 0x020000a6u;

    /// <summary>언어 변경 알림을 큐에 넣고 메타맵을 다시 그리게 한다.</summary>
    /// <remarks>근거: cpppj LanguageRequest.cpp의 RequestOriginalLanguage와 같은 순서다.</remarks>
    private void NotifyNativeLanguageChanged()
    {
        _driver.Input.PushCommand(LanguageChangedCommand, 0, 0);
        _localState.MetaRefresh.Value++;
    }

    /// <summary>남은 일반 명령을 처리한다.</summary>
    /// <param name="input">일반 입력 사건이다.</param>
    /// <returns>이 파일이 받는 명령이면 참이다. 뗌은 효과 없이 소비한다.</returns>
    /// <remarks>사용법: HostMenuInput.RemainingCommand에 한 번 연결한다.</remarks>
    private bool DispatchNativeRemainingCommand(InputEvent input)
    {
        if (TellTipInput.Dispatch(input, _localState.TipNumber,
            (key, value) => (_startup ?? throw new InvalidOperationException("팁 번호의 실제 설정 없음")).Configuration.Set(key, value), ShowNativeRemainingTell)) return true;
        if (VortexCommandInput.DispatchViewMetaInput(input, _localState.ViewMetaCommand.Value, new ViewMetaInputHooks
        {
            ServerCount = () => _nsInfoGlobals.Servers.Count,
            InvalidServer = () =>
            {
                WriteNativeDiagnosticLog(19, "An invalid server is selected. Forcing number 0.\n");
                (_startup ?? throw new InvalidOperationException("서버 선택의 실제 설정 없음")).Configuration.Set("curServer", "0");
            },
            Descend = territory => DescendNativeFort(territory),
        })) return true;
        uint code = input.Code & 0x03ffffffu;
        if (code == UtilityCommandInput.MoveIslandCommand)
        {
            // 메타맵 내 섬 메뉴의 "전투 떠나기"다. 다음 클릭을 섬이 옮겨 갈 자리로 받는다. 근거: cpppj UberGump.cpp의 utility.highlight. 2026-12-27 DN 2.486
            if ((input.Code & InputCode.Release) != 0 || _missionSession is not { } current) return true;
            if (!current.HasActiveSelection) _ = EnsureNativeUserSelection(current, _surfaceGlobals.Storage.Types, _surfaceGlobals.Storage);
            (_nativeUserHighlight ?? throw new InvalidOperationException("섬 옮기기의 실제 선택 강조 없음")).Highlight(6);
            return true;
        }

        if (code == LanguageChangedCommand) { NativeChatWindows.NotifyLanguageChanged(); _htmlFactory?.InvalidateLanguageFiles(); return true; } // 원문 채팅 처리기는 뗌도 같게 받는다.
        if (code is not (ToggleMinimapCommand or DescendZoneCommand or RefreshZonesCommand or BattleDescriptionCommand
            or ForcedAllianceCommand or GameMenuCommands.RecheckCdCommand)) return false;
        if ((input.Code & InputCode.Release) != 0) return true;
        bool metamap = _surfaceGlobals.Storage.OwnerMode.Challenge;
        switch (code)
        {
            case ToggleMinimapCommand: NativeMinimap.Toggle(); break;
            case DescendZoneCommand: if (metamap) DescendNativeMetaZone(input.Y); break;
            case RefreshZonesCommand:
                if (metamap) ClientMetaRootLogin.Send(11, BindNativeMetaRootLoginHooks(SendNativeMetaPacket));
                else WriteNativeDiagnosticLog(9, "The commandMetaRefresh only works in metamap mode.\n");
                break;
            case BattleDescriptionCommand: ShowNativeMetaBattleDescription(unchecked((uint)input.Y)); break;
            case ForcedAllianceCommand:
                HostSession session = _missionSession ?? throw new InvalidOperationException("강제 동맹 요청의 현재 Session 없음");
                _ = session.SendMissionRequest(9, new byte[] { 1, 0x78, 6, 0, unchecked((byte)(input.Y >> 16)), unchecked((byte)input.Y) });
                break;
            default: CloseNativeCdNotice(); break;
        }

        return true;
    }

    /// <summary>현재 메뉴 입력으로 안내 창을 연다. 없는 이름은 조용히 넘긴다.</summary>
    /// <param name="section">안내 이름이다.</param>
    private void ShowNativeRemainingTell(string section) =>
        _ = (_menuInput ?? throw new InvalidOperationException("명령 안내의 메뉴 입력 없음")).TryShowTell(section);

    /// <summary>현재 연결 표를 거쳐 메타 패킷을 보낸다.</summary>
    /// <param name="target">연결 번호다.</param><param name="packet">보낼 바이트다.</param><returns>보냈으면 참이다.</returns>
    private bool SendNativeMetaPacket(int target, Memory<byte> packet) =>
        _connections.Registry.SendMutableNative(target, packet, _gameplay.PlayerRecords.Records, _surfaceGlobals.Storage.AssertDisplay);

    /// <summary>요새 신전의 Descend를 저장하고 메타맵 상태를 예약한다.</summary>
    /// <param name="territory">신전이 서 있는 지역 번호다.</param>
    private void DescendNativeFort(ushort territory)
    {
        HostSession session = _missionSession ?? throw new InvalidOperationException("Descend의 현재 Session 없음");
        session.RequestFortDescend(territory, _nsInfoGlobals.ServerSelection.Value, WriteNativeDiagnosticLog, SnapshotNativeFort);
    }

    /// <summary>고른 구역으로 내려간다. 메타맵일 때만 부른다.</summary>
    /// <param name="zone">구역 번호다.</param>
    private void DescendNativeMetaZone(int zone) => NativeMetaZoneDescend.Run(zone, _localState.MetaZoneRecords, _localState.State.Current, new()
    {
        Subscriber = () => CurrentSubscriber,
        Tell = ShowNativeRemainingTell,
        SendStatus = packet => _ = SendNativeMetaPacket(11, packet),
        Sail = (x, y) => BindNativeMetaSailInput().Sail(x, y),
        LeaveDisplay = () => NativeMetaDisplayCleanup.LeaveCurrent(_challenge, _surfaceGlobals, _localState),
        RunState = () => EnsureNativeStateDispatcher().Run(),
    });

    /// <summary>전투 설명 입력창을 열고 확정한 글을 메타 서버에 보낸다.</summary>
    /// <param name="parameter">처음 채울 글의 자리다. 0이면 안내 글, 최상위 비트가 있으면 도전 자료의 위치, 아니면 HTML 문자열이다.</param>
    /// <remarks>근거: cpppj UberMeta.inc의 OpenMetaBattleDescription이다.</remarks>
    private void ShowNativeMetaBattleDescription(uint parameter)
    {
        byte[]? initial = null;
        if ((parameter & 0x80000000u) != 0)
        {
            ReadOnlySpan<byte> tail = _challenge.Bytes.Span[checked((int)(parameter & 0x7fffffffu))..];
            int end = tail.IndexOf((byte)0);
            initial = tail[..(end < 0 ? throw new InvalidOperationException("전투 설명의 NUL 누락") : end)].ToArray();
        }
        else if (parameter != 0) initial = Encoding.Latin1.GetBytes(_scriptStrings.Resolve(parameter));
        _ = (_saveFortDialog ?? throw new InvalidOperationException("전투 설명의 실제 입력창 없음")).ShowDescription(initial, text =>
            NativeMetaBattleDescription.Send(_challenge, _gameplay.Player.BattleOwner, text, () => ShowNativeRemainingTell("MayNotBattleUpdate"), packet => _ = SendNativeMetaPacket(11, packet)));
        _menuDirty = true;
    }

    /// <summary>열려 있던 CD 안내 창을 닫고 기억한 번호를 지운다. CD를 다시 찾지는 않는다(원문과 같음).</summary>
    private void CloseNativeCdNotice()
    {
        var tree = (_mainMenu ?? throw new InvalidOperationException("CD 안내의 실제 트리 없음")).Tree;
        uint token = tree.Reference(_nativeCdGlobals.RecheckSerial.Value);
        if (token != 0) tree.Lifetime.Kill(token);
        _nativeCdGlobals.RecheckSerial.Value = 0;
    }
}
