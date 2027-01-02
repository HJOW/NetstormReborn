using System.Text;
using Netstorm.Client.Chat;

// 실제 Chat 점 명령 분배 효과를 같은 Root 장치에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>UberGump의 실제 Chat 제출 부모를 미션 진입 경로가 아닌 공통 메뉴 경로에 설치한다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>같은 장기 0.0.0.0 수신 guard다. 원문 공유 zero 배열과 같이 송신보다 먼저 무장한다.</summary>
    private readonly byte[] _chatZeroAddress = new byte[20];
    /// <summary>같은 실제 메뉴 트리/음향/채팅 창에 점 명령 분배 효과를 한 번 연결한다. 일반 송신은 현재 Session의 요청 경로를 쓴다.</summary>
    /// <remarks>근거: cpppj ClientChatRuntime.cpp 174~212행. 같은 치트 상자·설정·입력줄·메뉴·say·진단·번개 owner를 빌린다. 0.995에서 추가했고1.219에서 번개를 연결했다. 일반 송신은 2.389에서 이었다.</remarks>
    private void InitializeNativeChatSubmit()
    {
        if (_nativeChatSubmit is not null) throw new InvalidOperationException("Chat 제출 부모 중복 설치");
        var windows = _nativeChatWindows ?? throw new InvalidOperationException("Chat 제출의 실제 채팅 창 없음");
        var identity = _nativeChatIdentity ?? throw new InvalidOperationException("Chat 제출의 실제 Identity 없음");
        ChatPacketHooks packet = _chatManagerGlobals.MakePacketHooks();
        packet.CurrentName = () => Encoding.Latin1.GetBytes(CurrentNativeChatName() + '\0');
        packet.Read = address => address switch
        {
            RawChatPacket.SubscriberAddress => _subscriberGlobals.MySubscriber.Value,
            RawChatPacket.BattleAddress => _surfaceGlobals.Storage.OwnerMode.Battle ? 1u : 0,
            RawChatPacket.ChannelOneAddress => _surfaceGlobals.Storage.OwnerMode.Fort ? 1u : 0,
            RawChatPacket.MetamapAddress => _surfaceGlobals.Storage.OwnerMode.Challenge ? 1u : 0,
            0x544c5cu => 0u,
            0x52edf6u => 0x41u,
            _ => throw new ArgumentOutOfRangeException(nameof(address), "Chat 제출의 실제 패킷 전역 미연결"),
        };
        packet.Send = SendNativeChatPacket;
        packet.Log = (level, text) => ErrorLog.Note("Chat 종류" + level.ToString(System.Globalization.CultureInfo.InvariantCulture) + ": " + text);
        packet.ZeroAddress = () => { Array.Clear(_chatZeroAddress); _chatZeroAddress[0] = 2; };
        packet.LocalReceive = body => ReceiveNativePacketChat(body);
        _nativeChatMessage = new ClientChatMessageRuntime(_chatManagerGlobals, _subscriberGlobals, identity, CurrentNativeChatName, packet,
            _chatWindowGlobals, (current, visible) => NativeChatGeometry.SetInputVisible(current, visible));
        BindNativeChatSubmit(new ClientChatSubmitDevices
        {
            Resolve = ResolveNativeChatIdentity,
            Translate = TranslateNativeChatText,
            Assertion = line => ErrorLog.RecordAssertion("Chat 원문 진단", ".\\Chat.cpp", line),
            SetInputVisible = (current, visible) => NativeChatGeometry.SetInputVisible(current, visible),
            Flash = brightness => RequestNativeThunderFlash(brightness),
            Sound = name => (_missionAudio ?? throw new InvalidOperationException("Chat 명령의 실제 장기 음향 없음")).PlayGlobal(name),
            MenuCommand = windows.InvokeCommand,
            Message = _nativeChatMessage.Say,
            PrintChat = windows.Print,
            DiagnosticLog = (level, text) => ErrorLog.Note("Chat 종류" + level.ToString(System.Globalization.CultureInfo.InvariantCulture) + ": " + text),
        });
    }

    /// <summary>조합된 채팅 패킷을 메타맵 연결이나 현재 Session의 수송에 보낸다.</summary>
    /// <param name="channel">원문 송신 번호다(1 요새, 9 전투, 11 메타맵).</param>
    /// <param name="body">조합된 채팅 패킷이다.</param>
    /// <remarks>근거: cpppj UberHud.inc의 packet.send(현재 Session의 SendMutableLocalPacket)다. 2026-12-23 DN 2.389(DN-ZIP-02)에서
    /// 미션 중 채팅 Enter가 게임을 종료하던 결함으로 이었다. 수송이 없는 장면에서는 원문의 송신처 없음 처리처럼 자기 화면에만 표시한다.</remarks>
    private void SendNativeChatPacket(int channel, byte[] body)
    {
        if (channel == 11)
        {
            _ = _connections.Registry.SendMutableNative(11, body, _gameplay.PlayerRecords.Records, _surfaceGlobals.Storage.AssertDisplay);
            return;
        }
        // 단일 미션은 서버 채널의 상대가 없어 로컬 요청 큐에 들어가며, 다음 프레임에 자기 수신 처리로 돌아온다.
        if (_missionSession is { } session && session.SendMissionRequest(channel, body)) return;
        ReceiveNativePacketChat(body);
    }
}
