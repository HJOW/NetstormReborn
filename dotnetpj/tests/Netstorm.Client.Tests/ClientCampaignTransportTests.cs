// 수송 생성·재결합·Publish의 실제 원문 순서를 같은 분배기에 잇는 부모를 검증한다.
// cpppj/src/client/ClientCampaignTransport.cpp 의 MakeClientCampaignTransport(004b4710)와
// CompositeMissionTransport::Create·SharesNetwork·RebindWorld·SharedNetwork를 대조한다.
// 0.967에서 R4-6 전송·수신(수송 팩토리) 묶음용으로 추가됐다.
using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
using Netstorm.Core.Display;
using Netstorm.Core.Original;
using Netstorm.Net;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 ClientCampaignTransportTests, Scene 형식이 있다.
namespace Netstorm.Client.Tests;

// 수송 팩토리의 실제 설치·후크·재결합·Publish를 확인한다.
public sealed class ClientCampaignTransportTests
{
    /// <summary>같은 장기 Client 장치와 실제 CS 소유자를 묶는다.</summary>
    private sealed class Scene
    {
        /// <summary>같은 실제 두 구독자 DWORD다.</summary>
        public readonly ClientSubscriberGlobals Subscribers = new();

        /// <summary>같은 실제 Player/권한/현재 세션 소유자다.</summary>
        public readonly ClientGameplayGlobals Game;

        /// <summary>같은 실제 State/동기화 장기 주소다.</summary>
        public readonly ClientLocalStateGlobals Local;

        /// <summary>같은 실제 연결 Registry/Source 장부다.</summary>
        public readonly ClientConnectionGlobals Connections;

        /// <summary>같은 실제 표면/시계/커널이다.</summary>
        public readonly ClientSurfaceGlobals Surface;

        /// <summary>창이 없어도 존재하는 실제 마스크/현재 UI 슬롯이다.</summary>
        public readonly ClientChatWindowGlobals Chat = new();

        /// <summary>같은 Client 수명으로 유지하는 실제 CS 슬롯·할당 owner다.</summary>
        public readonly ClientChallengeGlobals Challenge = new();

        /// <summary>원점/정지 상태를 복제하지 않는 실제 Client 시계다.</summary>
        public readonly OriginalGameClock Clock = new(0);

        /// <summary>실제 장기 Client 장치만 읽으며 실제 수신 UI/진단/활동 장치를 묶는다.</summary>
        public Scene()
        {
            Game = new(Subscribers); Local = new(Game, new()); Connections = new(Local); Surface = new(Game, new(Local), new Kernel(), () => 1000);
        }

        /// <summary>같은 장기 Client 장치로 실제 수송을 만든다.</summary>
        public CompositeMissionTransport Make(
            CompositeTransportRole role = CompositeTransportRole.InternalMission,
            Func<uint>? wallMilliseconds = null,
            List<(bool Outgoing, PacketConnection Node, byte[] Packet, ushort Length)>? records = null,
            MissionNetwork? network = null, Action<uint>? refreshMetaObject = null, Action<uint>? updateMetaBattle = null, Action? refreshMetaInfo = null,
            Func<ClientMetaBattleCreateHooks>? createMetaBattle = null, Action<uint>? leaveMetaBattle = null, Action<uint>? forgetMetaChat = null, Action<uint, bool>? leaveMetaParticipant = null, Func<string, string>? translateMetaSail = null, Action<uint, string>? noteMetaSail = null, Action<uint, uint>? updateMetaParticipant = null, Action? metaGuySound = null, Action<ReadOnlyMemory<byte>>? moveMetaParticipant = null, ClientMetaMoveAudioHooks? metaMoveAudio = null, Action? refreshMetaBattleChatMembers = null, Action<uint>? refreshMetaBattleChatMode = null, Action<Memory<byte>, ReadOnlyMemory<byte>>? constructMetaParticipant = null, Action<uint, ReadOnlyMemory<byte>, uint>? addMetaParticipantChat = null, IWallClock? wallClock = null)
        {
            wallMilliseconds ??= () => 100u;
            records ??= [];
            return ClientCampaignTransport.Make(Game, Connections, Surface, Chat, _ => { }, (_, _, _) => { },
                new() { WallSeconds = () => 100.0, FrameNumber = () => 100, Server = () => Game.Authority.Server, EraseStatus = (_, _) => { } },
                Challenge, role, wallClock ?? Clock, wallMilliseconds,
                (outgoing, node, packet, length) => records.Add((outgoing, node, packet.ToArray(), length)), network, refreshMetaObject, updateMetaBattle, updateMetaParticipant, refreshMetaInfo, createMetaBattle, leaveMetaBattle, forgetMetaChat, leaveMetaParticipant, translateMetaSail, noteMetaSail, metaGuySound, moveMetaParticipant, metaMoveAudio, refreshMetaBattleChatMembers, refreshMetaBattleChatMode, constructMetaParticipant, addMetaParticipantChat);
        }
    }

    /// <summary>검사용 생성 장치 뒤 0x20은 실제 채널에 전체 구독자와 이름을 저장한다.</summary>
    [Fact]
    public void ParticipantAddWritesRealChatChannels()
    {
        var scene = new Scene(); scene.Game.PlayerRecords.Initialize((_, _) => { }); scene.Challenge.Prepare();
        scene.Surface.Storage.OwnerMode.Challenge = true; scene.Subscribers.MySubscriber.Value = 1;
        byte[] records = new byte[Netstorm.Client.Chat.RawChatChannels.Bytes];
        var channels = new Netstorm.Client.Chat.RawChatChannels(OriginalEdition.Patch1078, records, () => scene.Subscribers.MySubscriber.Value);
        using var transport = scene.Make(constructMetaParticipant: (_, _) => { },
            addMetaParticipantChat: (subscriber, name, flags) => ClientMetaBattleChat.AddParticipant(channels, () => scene.Subscribers.MySubscriber.Value, subscriber, name, flags),
            updateMetaParticipant: (_, _) => { }, refreshMetaInfo: () => { });
        byte[] packet = new byte[0x3b]; packet[1] = 0x20; packet[4] = 2;
        BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(5), 0x12345678);
        System.Text.Encoding.Latin1.GetBytes("Pilot\0").CopyTo(packet, 0x35);
        transport.Dispatch.SnapshotReceiver(0x20)!.Invoke(0, null, packet);
        Assert.Equal(0x12345678u, BinaryPrimitives.ReadUInt32LittleEndian(records.AsSpan(0x2c, 4)));
        Assert.Equal("Pilot", System.Text.Encoding.Latin1.GetString(records, 0, 5));
    }

    /// <summary>수송 재결합 뒤 기존 0x20 수신기는 현재 생성·Chat 장치를 선택한다.</summary>
    [Fact]
    public void RebindUsesCurrentParticipantAddDevices()
    {
        var scene = new Scene(); scene.Game.PlayerRecords.Initialize((_, _) => { }); scene.Challenge.Prepare();
        scene.Surface.Storage.OwnerMode.Challenge = true; scene.Subscribers.MySubscriber.Value = 1;
        using var transport = scene.Make(constructMetaParticipant: (_, _) => { }, addMetaParticipantChat: (_, _, _) => throw new InvalidOperationException("이전 참가자 Chat"));
        var receiver = transport.Dispatch.SnapshotReceiver(0x20)!; byte[] packet = new byte[0x36]; packet[1] = 0x20; packet[4] = 2; packet[5] = 3;
        Assert.Equal("이전 참가자 Chat", Assert.Throws<InvalidOperationException>(() => receiver.Invoke(0, null, packet)).Message);
        var rebound = scene.Make(network: transport.SharedNetwork(), constructMetaParticipant: (_, _) => { }, addMetaParticipantChat: (_, _, _) => throw new InvalidOperationException("현재 참가자 Chat"));
        Assert.Same(transport, rebound);
        Assert.Equal("현재 참가자 Chat", Assert.Throws<InvalidOperationException>(() => receiver.Invoke(0, null, packet)).Message);
    }

    /// <summary>수송 재결합 뒤 기존 0x22 수신기는 새로운 실제 Rig 이동 장치를 선택한다.</summary>
    [Fact]
    public void RebindUsesCurrentParticipantRigMovement()
    {
        var scene = new Scene(); scene.Game.PlayerRecords.Initialize((_, _) => { });
        Assert.True(scene.Challenge.Prepare()); scene.Surface.Storage.OwnerMode.Challenge = true;
        using var transport = scene.Make(moveMetaParticipant: _ => throw new InvalidOperationException("이전 Rig"));
        var receiver = transport.Dispatch.SnapshotReceiver(0x22)!;
        byte[] packet = new byte[17]; packet[1] = 0x22; packet[4] = 1;
        BinaryPrimitives.WriteSingleLittleEndian(packet.AsSpan(7, 4), 2);
        Assert.Equal("이전 Rig", Assert.Throws<InvalidOperationException>(() => receiver.Invoke(0, null, packet)).Message);
        var rebound = scene.Make(network: transport.SharedNetwork(), moveMetaParticipant: _ => throw new InvalidOperationException("현재 Rig"));
        Assert.Same(transport, rebound);
        BinaryPrimitives.WriteSingleLittleEndian(packet.AsSpan(7, 4), 4);
        Assert.Equal("현재 Rig", Assert.Throws<InvalidOperationException>(() => receiver.Invoke(0, null, packet)).Message);
    }

    /// <summary>수송 재결합 뒤 기존 0x22 수신기는 새로운 전역 음향 장치를 선택한다.</summary>
    [Fact]
    public void RebindUsesCurrentParticipantMoveAudio()
    {
        var scene = new Scene(); scene.Game.PlayerRecords.Initialize((_, _) => { });
        Assert.True(scene.Challenge.Prepare()); scene.Surface.Storage.OwnerMode.Challenge = true;
        scene.Game.Player.BattleOwner = 0;
        BinaryPrimitives.WriteUInt32LittleEndian(scene.Challenge.Participant(0).Span.Slice(0xa4), 3);
        using var transport = scene.Make(metaMoveAudio: new() { Sound = (_, _) => throw new InvalidOperationException("이전 이동음") });
        var receiver = transport.Dispatch.SnapshotReceiver(0x22)!;
        byte[] packet = new byte[17]; packet[1] = 0x22; packet[5] = 2; packet[0xf] = 3;
        Assert.Equal("이전 이동음", Assert.Throws<InvalidOperationException>(() => receiver.Invoke(0, null, packet)).Message);
        var rebound = scene.Make(network: transport.SharedNetwork(), metaMoveAudio: new() { Sound = (name, priority) => { Assert.Equal("dropPiece.wav", name); Assert.Equal(0u, priority); throw new InvalidOperationException("현재 이동음"); } });
        Assert.Same(transport, rebound);
        Assert.Equal("현재 이동음", Assert.Throws<InvalidOperationException>(() => receiver.Invoke(0, null, packet)).Message);
    }

    /// <summary>수송 재결합 뒤 기존 0x22 수신기는 새로운 전투 Chat 목록 장치를 선택한다.</summary>
    [Fact]
    public void RebindUsesCurrentBattleChatMembers()
    {
        var scene = new Scene(); scene.Game.PlayerRecords.Initialize((_, _) => { }); scene.Challenge.Prepare();
        scene.Surface.Storage.OwnerMode.Challenge = true; scene.Game.Player.BattleOwner = 0; scene.Game.Player.PlayerKnown = 1;
        BinaryPrimitives.WriteUInt32LittleEndian(scene.Challenge.Participant(0).Span.Slice(0xa4), 3);
        BinaryPrimitives.WriteUInt32LittleEndian(scene.Challenge.Participant(1).Span.Slice(0xa4), 3);
        scene.Challenge.Battle(3).Span[0] = 1; BinaryPrimitives.WriteUInt32LittleEndian(scene.Challenge.Battle(3).Span.Slice(0x38), 1);
        using var transport = scene.Make(updateMetaBattle: _ => { }, refreshMetaBattleChatMembers: () => throw new InvalidOperationException("이전 전투 Chat"));
        var receiver = transport.Dispatch.SnapshotReceiver(0x22)!; byte[] packet = new byte[17]; packet[1] = 0x22; packet[4] = 1;
        Assert.Equal("이전 전투 Chat", Assert.Throws<InvalidOperationException>(() => receiver.Invoke(0, null, packet)).Message);
        BinaryPrimitives.WriteUInt32LittleEndian(scene.Challenge.Participant(1).Span.Slice(0xa4), 3);
        BinaryPrimitives.WriteUInt32LittleEndian(scene.Challenge.Battle(3).Span.Slice(0x38), 1);
        var rebound = scene.Make(network: transport.SharedNetwork(), updateMetaBattle: _ => { }, refreshMetaBattleChatMembers: () => throw new InvalidOperationException("현재 전투 Chat"));
        Assert.Same(transport, rebound);
        Assert.Equal("현재 전투 Chat", Assert.Throws<InvalidOperationException>(() => receiver.Invoke(0, null, packet)).Message);
    }

    /// <summary>수송 재결합 뒤 자기 참가자 이탈은 현재 Chat 대상 장치에 모드0을 전달한다.</summary>
    [Fact]
    public void RebindUsesCurrentBattleChatMode()
    {
        var scene = new Scene(); scene.Game.PlayerRecords.Initialize((_, _) => { }); scene.Challenge.Prepare();
        scene.Surface.Storage.OwnerMode.Challenge = true; scene.Game.Player.BattleOwner = 1;
        BinaryPrimitives.WriteUInt32LittleEndian(scene.Challenge.Participant(1).Span.Slice(0xa4), 3);
        scene.Challenge.Battle(3).Span[0] = 1; BinaryPrimitives.WriteUInt32LittleEndian(scene.Challenge.Battle(3).Span.Slice(0x38), 1);
        using var transport = scene.Make(updateMetaBattle: _ => { }, refreshMetaBattleChatMode: mode => { Assert.Equal(0u, mode); throw new InvalidOperationException("이전 Chat 모드"); });
        var receiver = transport.Dispatch.SnapshotReceiver(0x22)!; byte[] packet = new byte[17]; packet[1] = 0x22; packet[4] = 1;
        Assert.Equal("이전 Chat 모드", Assert.Throws<InvalidOperationException>(() => receiver.Invoke(0, null, packet)).Message);
        BinaryPrimitives.WriteUInt32LittleEndian(scene.Challenge.Participant(1).Span.Slice(0xa4), 3);
        BinaryPrimitives.WriteUInt32LittleEndian(scene.Challenge.Battle(3).Span.Slice(0x38), 1);
        var rebound = scene.Make(network: transport.SharedNetwork(), updateMetaBattle: _ => { }, refreshMetaBattleChatMode: mode => { Assert.Equal(0u, mode); throw new InvalidOperationException("현재 Chat 모드"); });
        Assert.Same(transport, rebound);
        Assert.Equal("현재 Chat 모드", Assert.Throws<InvalidOperationException>(() => receiver.Invoke(0, null, packet)).Message);
    }

    /// <summary>수신 방향 관찰기를 준비한다.</summary>
    private static RawPacketDispatch Dispatch() => new(OriginalEdition.Patch1078,
        new() { Now = () => 0, Record = (_, _, _) => { }, Terminate = _ => { }, Close = _ => { }, Release = _ => { } });

    /// <summary>미연결 장치는 일반 성공으로 꾸미지 않는다. 0.967에서 추가됐다.</summary>
    [Fact]
    public void MissingDevicesFailExplicitly()
    {
        var scene = new Scene();
        scene.Game.PlayerRecords.Initialize((_, _) => { });
        var hooks = new PacketDispatchHooks { Now = () => 0, Record = (_, _, _) => { }, Terminate = _ => { }, Close = _ => { }, Release = _ => { } };
        Assert.Throws<ArgumentNullException>(() => ClientCampaignTransport.Make(null!, scene.Connections, scene.Surface, scene.Chat, _ => { }, (_, _, _) => { }, new(), scene.Challenge, CompositeTransportRole.InternalMission, scene.Clock, () => 0, (_, _, _, _) => { }, null));
        Assert.Throws<ArgumentNullException>(() => ClientCampaignTransport.Make(scene.Game, null!, scene.Surface, scene.Chat, _ => { }, (_, _, _) => { }, new(), scene.Challenge, CompositeTransportRole.InternalMission, scene.Clock, () => 0, (_, _, _, _) => { }, null));
        Assert.Throws<ArgumentNullException>(() => new CompositeMissionTransport(CompositeTransportRole.InternalMission, new byte[1620], null!, hooks, scene.Connections.Registry, new object()));
        Assert.Null(new MissionNetwork().Composite);
        Assert.Null(new MissionNetwork().Lifetime);
    }

    /// <summary>0x25 고정 수신은 같은 수송 재결합 뒤 현재 번역·안내·참가자 장치를 순서대로 사용한다.</summary>
    [Fact]
    public void ReboundTransportUsesCurrentSailObjectHint()
    {
        var scene = new Scene(); scene.Game.PlayerRecords.Initialize((_, _) => { });
        Assert.True(scene.Challenge.Prepare()); scene.Surface.Storage.OwnerMode.Challenge = true;
        Memory<byte> participant = scene.Challenge.Participant(2);
        BinaryPrimitives.WriteUInt32LittleEndian(participant.Span, 2);
        BinaryPrimitives.WriteUInt32LittleEndian(participant.Span[4..], 0x1234);
        BinaryPrimitives.WriteUInt32LittleEndian(participant.Span[0xb8..], 44);
        scene.Subscribers.MySubscriber.Value = 0x1234;
        var calls = new List<string>();
        using var transport = scene.Make(
            translateMetaSail: text => { calls.Add("이전번역:" + text); return "이전"; },
            noteMetaSail: (id, text) => calls.Add($"이전안내:{id}:{text}"),
            updateMetaParticipant: (id, mask) => calls.Add($"이전참가자:{id}:{mask}"));
        var receiver = transport.Dispatch.SnapshotReceiver(0x25)!;
        byte[] packet = new byte[8]; packet[1] = 0x25; BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(6), 1);
        receiver.Invoke(0, null, packet);
        Assert.Equal(new[] { "이전번역:You have been kicked off!", "이전안내:44:이전", "이전참가자:2:255" }, calls);
        calls.Clear();
        var rebound = scene.Make(network: transport.SharedNetwork(),
            translateMetaSail: text => { calls.Add("현재번역:" + text); return "현재"; },
            noteMetaSail: (id, text) => calls.Add($"현재안내:{id}:{text}"),
            updateMetaParticipant: (id, mask) => calls.Add($"현재참가자:{id}:{mask}"));
        Assert.Same(transport, rebound);
        receiver.Invoke(0, null, packet);
        Assert.Equal(new[] { "현재번역:You have been kicked off!", "현재안내:44:현재", "현재참가자:2:255" }, calls);
    }

    /// <summary>0x67 고정 수신은 수송 재결합 뒤 현재 확인 음향을 선택한다.</summary>
    [Fact]
    public void ReboundTransportUsesCurrentBattleOptionSound()
    {
        var scene = new Scene(); scene.Game.PlayerRecords.Initialize((_, _) => { });
        Assert.True(scene.Challenge.Prepare()); scene.Challenge.Battle(2).Span[0] = 1; scene.Game.Player.BattleOwner = 7;
        using var transport = scene.Make(metaGuySound: () => throw new InvalidOperationException("이전 음향"));
        var receiver = transport.Dispatch.SnapshotReceiver(0x67)!;
        byte[] packet = new byte[15]; packet[1] = 0x67; packet[4] = 2; BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(5), 8);
        Assert.Equal("이전 음향", Assert.Throws<InvalidOperationException>(() => receiver.Invoke(9, null, packet)).Message);
        var rebound = scene.Make(network: transport.SharedNetwork(), metaGuySound: () => throw new InvalidOperationException("현재 음향"));
        Assert.Same(transport, rebound);
        Assert.Equal("현재 음향", Assert.Throws<InvalidOperationException>(() => receiver.Invoke(9, null, packet)).Message);
    }

    /// <summary>기존 고정 수신기는 수송 재결합 뒤에도 새 전투 생성 장치를 선택한다.</summary>
    [Fact]
    public void ReboundTransportUsesCurrentBattleCreationDevices()
    {
        var scene = new Scene(); scene.Game.PlayerRecords.Initialize((_, _) => { });
        Assert.True(scene.Challenge.Prepare()); scene.Surface.Storage.OwnerMode.Challenge = true;
        var calls = new List<string>();
        // 전투 타입 요청 시 label을 기록하고 예외를 던지는 장치를 만든다.
        ClientMetaBattleCreateHooks Hooks(string label) => new()
        {
            Challenge = scene.Challenge, Log = _ => { },
            BattleType = () => { calls.Add(label); throw new InvalidOperationException(label); },
        };
        using var transport = scene.Make(createMetaBattle: () => Hooks("이전"));
        var fixedReceiver = transport.Dispatch.SnapshotReceiver(0x23)!;
        byte[] packet = new byte[20]; packet[1] = 0x23; packet[4] = 2;
        Assert.Throws<InvalidOperationException>(() => fixedReceiver.Invoke(0, null, packet));
        scene.Challenge.Battle(2).Span.Clear();
        var rebound = scene.Make(network: transport.SharedNetwork(), createMetaBattle: () => Hooks("현재"));
        Assert.Same(transport, rebound);
        Assert.Throws<InvalidOperationException>(() => fixedReceiver.Invoke(0, null, packet));
        Assert.Equal(new[] { "이전", "현재" }, calls);
    }

    /// <summary>고정 제거 수신기는 수송 재결합 뒤 현재 하차 장치를 선택한다.</summary>
    [Fact]
    public void ReboundTransportUsesCurrentBattleLeave()
    {
        var scene = new Scene(); scene.Game.PlayerRecords.Initialize((_, _) => { });
        Assert.True(scene.Challenge.Prepare()); scene.Surface.Storage.OwnerMode.Challenge = true;
        var calls = new List<string>(); Memory<byte> battle = scene.Challenge.Battle(2);
        battle.Span[0] = 1; battle.Span[0x20] = 7;
        using var transport = scene.Make(leaveMetaBattle: sid => calls.Add("이전:" + sid));
        var fixedReceiver = transport.Dispatch.SnapshotReceiver(0x24)!;
        byte[] packet = [1, 0x24, 5, 0, 2]; fixedReceiver.Invoke(0, null, packet);
        battle.Span[0] = 1; battle.Span[0x20] = 8;
        var rebound = scene.Make(network: transport.SharedNetwork(), leaveMetaBattle: sid => calls.Add("현재:" + sid));
        Assert.Same(transport, rebound); fixedReceiver.Invoke(0, null, packet);
        Assert.Equal(new[] { "이전:7", "현재:8" }, calls);
    }

    /// <summary>실제 채팅 기록을 지운 뒤 하차가 실패하며 재결합 시 현재 저장소를 사용한다.</summary>
    [Fact]
    public void ReboundParticipantRemovalUsesCurrentChatRecords()
    {
        var scene = new Scene(); scene.Game.PlayerRecords.Initialize((_, _) => { });
        Assert.True(scene.Challenge.Prepare()); scene.Surface.Storage.OwnerMode.Challenge = true;
        Memory<byte> participant = scene.Challenge.Participant(2); participant.Span[0x64] = 1;
        BinaryPrimitives.WriteUInt32LittleEndian(participant.Span.Slice(4, 4), 123);
        var first = new ClientChatGlobals(OriginalEdition.Patch1078, () => 999);
        var second = new ClientChatGlobals(OriginalEdition.Patch1078, () => 999);
        Assert.Equal(0, first.Channels.Add(123, "Alpha", 1)); Assert.Equal(0, second.Channels.Add(123, "Beta", 1));
        using var transport = scene.Make(forgetMetaChat: first.Channels.Forget);
        var fixedReceiver = transport.Dispatch.SnapshotReceiver(0x21)!; byte[] packet = [1, 0x21, 6, 0, 1, 2];
        Assert.Throws<InvalidOperationException>(() => fixedReceiver.Invoke(0, null, packet));
        Assert.All(first.Records[..48], value => Assert.Equal(0, value)); Assert.NotEqual(0, second.Records[0]);
        Assert.Equal(1, participant.Span[0x64]);
        Assert.Equal(0, first.Channels.Add(123, "Alpha", 1));
        var rebound = scene.Make(network: transport.SharedNetwork(), forgetMetaChat: second.Channels.Forget);
        Assert.Same(transport, rebound); Assert.Throws<InvalidOperationException>(() => fixedReceiver.Invoke(0, null, packet));
        Assert.NotEqual(0, first.Records[0]); Assert.All(second.Records[..48], value => Assert.Equal(0, value));
        Assert.Equal(1, participant.Span[0x64]);
    }

    /// <summary>참가자 제거의 고정 수신기는 수송 재결합 뒤 현재 방향별 하차 장치를 사용한다.</summary>
    [Fact]
    public void ReboundParticipantRemovalUsesCurrentLeave()
    {
        var scene = new Scene(); scene.Game.PlayerRecords.Initialize((_, _) => { });
        Assert.True(scene.Challenge.Prepare()); scene.Surface.Storage.OwnerMode.Challenge = true;
        Memory<byte> peer = scene.Challenge.Participant(2); peer.Span[0x64] = 1; peer.Span[0xb8] = 7;
        var calls = new List<string>(); byte[] packet = [1, 0x21, 6, 0, 1, 2];
        using var transport = scene.Make(refreshMetaInfo: () => { }, forgetMetaChat: _ => { },
            leaveMetaParticipant: (sid, downward) => calls.Add($"이전:{sid}:{downward}"));
        var fixedReceiver = transport.Dispatch.SnapshotReceiver(0x21)!; fixedReceiver.Invoke(0, null, packet);
        peer.Span[0x64] = 0x21; peer.Span[0xb8] = 8;
        var rebound = scene.Make(network: transport.SharedNetwork(), refreshMetaInfo: () => { }, forgetMetaChat: _ => { },
            leaveMetaParticipant: (sid, downward) => calls.Add($"현재:{sid}:{downward}"));
        Assert.Same(transport, rebound); fixedReceiver.Invoke(0, null, packet);
        Assert.Equal(new[] { "이전:7:True", "현재:8:False" }, calls);
    }

    /// <summary>항해 오류는 번역 뒤 안내에서 멈추고 재결합 뒤 현재 번역 장치를 선택한다.</summary>
    [Fact]
    public void ReboundSailUsesCurrentTranslationBeforeNote()
    {
        var scene = new Scene(); scene.Game.PlayerRecords.Initialize((_, _) => { });
        Assert.True(scene.Challenge.Prepare()); scene.Surface.Storage.OwnerMode.Challenge = true;
        scene.Subscribers.MySubscriber.Value = 123;
        BinaryPrimitives.WriteUInt32LittleEndian(scene.Challenge.Participant(2).Span.Slice(4, 4), 123);
        var calls = new List<string>(); byte[] packet = [1, 0x25, 8, 0, 0, 0, 1, 0];
        using var transport = scene.Make(translateMetaSail: text => { calls.Add("이전:" + text); return text; });
        var fixedReceiver = transport.Dispatch.SnapshotReceiver(0x25)!;
        var first = Assert.Throws<InvalidOperationException>(() => fixedReceiver.Invoke(0, null, packet));
        Assert.Contains("안내", first.Message);
        var rebound = scene.Make(network: transport.SharedNetwork(), translateMetaSail: text => { calls.Add("현재:" + text); return text; });
        Assert.Same(transport, rebound); var second = Assert.Throws<InvalidOperationException>(() => fixedReceiver.Invoke(0, null, packet));
        Assert.Contains("안내", second.Message);
        Assert.Equal(new[] { "이전:You have been kicked off!", "현재:You have been kicked off!" }, calls);
    }

    /// <summary>모드 밖에서는 장치를 선택하지 않으며 다른 CS 장치는 기록 전에 거부한다.</summary>
    [Fact]
    public void BattleCreationRejectsDifferentCurrentChallenge()
    {
        var scene = new Scene(); scene.Game.PlayerRecords.Initialize((_, _) => { }); Assert.True(scene.Challenge.Prepare());
        int selections = 0; var other = new ClientChallengeGlobals(); Assert.True(other.Prepare());
        using var transport = scene.Make(createMetaBattle: () => { selections++; return new() { Challenge = other }; });
        byte[] packet = new byte[20]; packet[1] = 0x23; packet[4] = 2;
        transport.Dispatch.InvokeDirect(0x23, 0, null, packet); Assert.Equal(0, selections);
        scene.Surface.Storage.OwnerMode.Challenge = true;
        Assert.Throws<InvalidOperationException>(() => transport.Dispatch.InvokeDirect(0x23, 0, null, packet));
        Assert.Equal(1, selections); Assert.Equal(0, scene.Challenge.Battle(2).Span[0]); Assert.Equal(0, other.Battle(2).Span[0]);
    }

    /// <summary>지원하지 않는 열거 역할은 명시 실패하며 Editor·단독 LAN 역할은 유효한 수송을 만들고 정리한다. 0.967/1.810에서 갱신됐다.</summary>
    [Fact]
    public void FactoryValidatesRoleAndConstructsEditorAndStandaloneLanTransports()
    {
        var scene = new Scene();
        scene.Game.PlayerRecords.Initialize((_, _) => { });
        var hooks = new PacketDispatchHooks { Now = () => 0, Record = (_, _, _) => { }, Terminate = _ => { }, Close = _ => { }, Release = _ => { } };
        Assert.Throws<ArgumentOutOfRangeException>(() => scene.Make((CompositeTransportRole)99));
        Assert.Throws<ArgumentOutOfRangeException>(() => new CompositeMissionTransport((CompositeTransportRole)99, new byte[1620], () => false, hooks, scene.Connections.Registry, new object()));

        // 편집기와 LAN 호스트·참가자 역할의 수송을 차례로 만들어 확인한다.
        foreach (var role in new[] { CompositeTransportRole.Editor, CompositeTransportRole.LanHost, CompositeTransportRole.LanClient })
        {
            using var transport = scene.Make(role);
            Assert.Equal(role, transport.Role);
            Assert.Same(scene.Connections.Registry, transport.Registry);
            Assert.NotNull(transport.Dispatch.SnapshotReceiver(0x1a));
            if (role == CompositeTransportRole.Editor)
            {
                Assert.Same(transport.EditorTransport, transport.SharedNetwork().Editor);
                Assert.Null(transport.SharedNetwork().Tcp);
            }
            else
            {
                Assert.NotNull(transport.SharedNetwork().Tcp);
                Assert.Null(transport.SharedNetwork().Udp);
            }
            transport.CloseRoom();
        }
    }

    /// <summary>미초기화 Player로는 수송을 만들지 않는다. 0.967에서 추가됐다.</summary>
    [Fact]
    public void UninitializedPlayersFailExplicitly()
    {
        var scene = new Scene();
        Assert.False(scene.Game.PlayerRecords.Initialized);
        Assert.Throws<InvalidOperationException>(() => scene.Make());
    }

    /// <summary>같은 기본 표를 채운 새 수송을 만들고 Source 장부에 공개한다. 0.967에서 추가됐다.</summary>
    [Fact]
    public void CreatePathInstallsDefaultsAndPublishes()
    {
        var scene = new Scene();
        scene.Game.PlayerRecords.Initialize((_, _) => { });
        var transport = scene.Make();
        Assert.False(transport.Released);
        Assert.Equal(CompositeTransportRole.InternalMission, transport.Role);
        Assert.Same(scene.Connections.Registry, transport.Registry);
        Assert.Equal(0x0042dc90u, transport.Dispatch.SnapshotReceiver(0x41)!.NativeEntry);
        Assert.Equal(0x004b4790u, transport.Dispatch.SnapshotReceiver(0x7b)!.NativeEntry);
        Assert.Equal(0x004b2cc0u, transport.Dispatch.SnapshotReceiver(0x7c)!.NativeEntry);
        Assert.Equal(0x0048f7f0u, transport.Dispatch.SnapshotReceiver(0x77)!.NativeEntry);
        Assert.Equal(0x00444af0u, transport.Dispatch.SnapshotReceiver(0x3e)!.NativeEntry);
        Assert.Equal(0x0044dc20u, transport.Dispatch.SnapshotReceiver(0x32)!.NativeEntry);
        Assert.NotNull(transport.Dispatch.SnapshotReceiver(0x0b));
        // 같은 Source 장부의 최신 경로로 선택된다.
        using (Assert.IsType<NativeBattleSource>(scene.Connections.PacketSources.Resolve(transport.InternalTransport.Client))) { }
        transport.Dispose();
        Assert.True(transport.Released);
    }

    /// <summary>수송 생성과 같은 owner 재결합 모두 현재 표시 장치를 실제 0x71 표에 설치한다.</summary>
    [Fact]
    public void CreateAndRebindInstallCurrentMetaDisplay()
    {
        var scene = new Scene(); scene.Game.PlayerRecords.Initialize((_, _) => { }); Assert.True(scene.Challenge.Prepare());
        Memory<byte> battle = scene.Challenge.Battle(2); battle.Span[0] = 1; battle.Span[0x20] = 7;
        scene.Surface.Storage.OwnerMode.Challenge = true; var calls = new List<string>();
        byte[] packet = [1, 0x71, 12, 0, 2, 0, 0, 0, 0, 2, (byte)'a', 0]; byte[] remove = [1, 0x21, 5, 0, 0];
        using var transport = scene.Make(refreshMetaObject: sid => calls.Add("first-object:" + sid), updateMetaBattle: id => calls.Add("first-battle:" + id), refreshMetaInfo: () => calls.Add("first-info"));
        transport.Dispatch.InvokeDirect(0x71, 7, null, packet);
        transport.Dispatch.InvokeDirect(0x21, 7, null, remove);
        Assert.Equal(new[] { "first-object:7", "first-battle:2", "first-info" }, calls); calls.Clear();
        var rebound = scene.Make(network: transport.SharedNetwork(), refreshMetaObject: sid => calls.Add("next-object:" + sid), updateMetaBattle: id => calls.Add("next-battle:" + id), refreshMetaInfo: () => calls.Add("next-info"));
        Assert.Same(transport, rebound); rebound.Dispatch.InvokeDirect(0x71, 7, null, packet);
        rebound.Dispatch.InvokeDirect(0x21, 7, null, remove);
        Assert.Equal(new[] { "next-object:7", "next-battle:2", "next-info" }, calls);
        scene.Make(network: transport.SharedNetwork());
        var error = Assert.Throws<InvalidOperationException>(() => transport.Dispatch.InvokeDirect(0x71, 7, null, packet));
        Assert.Contains("표시 갱신", error.Message);
        var infoError = Assert.Throws<InvalidOperationException>(() => transport.Dispatch.InvokeDirect(0x21, 7, null, remove));
        Assert.Contains("NSInfo", infoError.Message);
    }

    /// <summary>송신 후크는 방향1 기록을 남긴다. 0.967에서 추가됐다.</summary>
    [Fact]
    public void SentHookRecordsOutgoingDirection()
    {
        var scene = new Scene();
        scene.Game.PlayerRecords.Initialize((_, _) => { });
        scene.Game.Authority.Server = true;
        var records = new List<(bool Outgoing, PacketConnection Node, byte[] Packet, ushort Length)>();
        using var transport = scene.Make(records: records);
        transport.InternalTransport.RegisterLogin((_, _, _) => { });
        transport.Serve(6799);
        transport.Connect(new byte[20], 6799);
        Assert.Equal(0, transport.Poll());
        transport.Assign(-1, 1);
        byte[] packet = [1, 0x24, 5, 0, 77];
        Assert.True(transport.Send(9, packet));
        var sent = Assert.Single(records);
        Assert.True(sent.Outgoing);
        Assert.Equal(5, sent.Length);
        Assert.Equal((byte)0x24, sent.Packet[1]);
    }

    /// <summary>수신 후크는 방향0 기록을 남긴다. 0.967에서 추가됐다.</summary>
    [Fact]
    public void ReceiveHookRecordsIncomingDirection()
    {
        var scene = new Scene();
        scene.Game.PlayerRecords.Initialize((_, _) => { });
        var records = new List<(bool Outgoing, PacketConnection Node, byte[] Packet, ushort Length)>();
        using var transport = scene.Make(records: records);
        transport.Dispatch.RegisterCanonicalDirect(0x24, 0x9999, static (_, _, _) => { });
        var connection = new PacketConnection();
        byte[] packet = [1, 0x24, 5, 0, 77];
        Assert.True(transport.Dispatch.Dispatch(connection, packet));
        var received = Assert.Single(records);
        Assert.False(received.Outgoing);
        Assert.Equal(5, received.Length);
    }

    /// <summary>벽시계 후크는 같은 실제 시계로 현재 DWORD를 만든다. 0.967에서 추가됐다.</summary>
    [Fact]
    public void NowHookUsesClientClock()
    {
        var scene = new Scene();
        scene.Game.PlayerRecords.Initialize((_, _) => { });
        uint wall = 123456u;
        using var transport = scene.Make(wallMilliseconds: () => wall);
        transport.InternalTransport.RegisterLogin((_, _, _) => { });
        transport.Serve(6799);
        transport.Connect(new byte[20], 6799);
        uint expected = unchecked((uint)scene.Clock.WallSeconds(wall));
        Assert.Equal(expected, transport.InternalTransport.Client.Received);
        Assert.Equal(expected, transport.InternalTransport.Client.Heartbeat);
    }

    /// <summary>실제 Client 장기 시계를 빌리므로 수송 생성 뒤 바뀐 원점도 접속 시각에 반영한다.</summary>
    [Fact]
    public void NowHookUsesCurrentSurfaceClockAfterReinitialize()
    {
        var scene = new Scene(); scene.Game.PlayerRecords.Initialize((_, _) => { }); uint wall = 123456;
        var clock = scene.Surface.Clock.Clock; using var transport = scene.Make(wallMilliseconds: () => wall, wallClock: clock);
        clock.Initialize(100000); transport.InternalTransport.RegisterLogin((_, _, _) => { }); transport.Serve(6799); transport.Connect(new byte[20], 6799);
        Assert.Equal(23u, transport.InternalTransport.Client.Received); Assert.Equal(23u, transport.InternalTransport.Client.Heartbeat);
    }

    /// <summary>종료 후크는 원문 flags 0x40만 세운다. 0.967에서 추가됐다.</summary>
    [Fact]
    public void TerminateHookSetsCloseFlag()
    {
        var scene = new Scene();
        scene.Game.PlayerRecords.Initialize((_, _) => { });
        var records = new List<(bool Outgoing, PacketConnection Node, byte[] Packet, ushort Length)>();
        using var transport = scene.Make(records: records);
        transport.Dispatch.Version(0x41, 9, 8);
        var connection = new PacketConnection();
        Assert.False(transport.Dispatch.Dispatch(connection, new byte[] { 1, 0x41, 4, 0 }));
        Assert.Equal(0x40u, connection.Flags & 0x40u);
        Assert.Empty(records);
    }

    /// <summary>닫기·반납 후크는 이 수송이 갖지 않은 노드에서도 예외 없이 기록만 한다. 실제 정리는 노드를 가진 쪽이 한다. 0.967에서 추가했고 2.466에서 cpppj처럼 바꿨다.</summary>
    [Fact]
    public void CloseAndReleaseHooksOnlyRecord()
    {
        var scene = new Scene();
        scene.Game.PlayerRecords.Initialize((_, _) => { });
        using var transport = scene.Make();
        transport.Dispatch.RegisterCanonicalDirect(0x24, 0x9999, static (_, node, _) => node!.Flags |= 0x40u);
        var connection = new PacketConnection();
        transport.Dispatch.Dispatch(connection, new byte[] { 1, 0x24, 5, 0, 0 });
        Assert.Equal(0x40u, connection.Flags & 0x40u);
    }

    /// <summary>같은 owner 재진입은 같은 수송을 돌려주고 후크를 바꾼다. 0.967에서 추가됐다.</summary>
    [Fact]
    public void RebindPathReusesTransportAndSwapsHooks()
    {
        var scene = new Scene();
        scene.Game.PlayerRecords.Initialize((_, _) => { });
        scene.Game.Authority.Server = true;
        var first = new List<(bool Outgoing, PacketConnection Node, byte[] Packet, ushort Length)>();
        using var transport = scene.Make(records: first);
        transport.InternalTransport.RegisterLogin((_, _, _) => { });
        transport.Serve(6799);
        transport.Connect(new byte[20], 6799);
        Assert.Equal(0, transport.Poll());
        transport.Assign(-1, 1);
        var second = new List<(bool Outgoing, PacketConnection Node, byte[] Packet, ushort Length)>();
        var network = transport.SharedNetwork();
        Assert.True(transport.SharesNetwork(network));
        var rebound = scene.Make(records: second, network: network);
        Assert.Same(transport, rebound);
        byte[] packet = [1, 0x24, 5, 0, 77];
        Assert.True(rebound.Send(9, packet));
        Assert.Empty(first);
        Assert.Single(second);
    }

    /// <summary>다른 Registry·경로는 재결합을 거부한다. 0.967에서 추가됐다.</summary>
    [Fact]
    public void RebindWithForeignOwnerFailsExplicitly()
    {
        var scene = new Scene();
        scene.Game.PlayerRecords.Initialize((_, _) => { });
        using var transport = scene.Make();
        var other = new Scene();
        other.Game.PlayerRecords.Initialize((_, _) => { });
        var foreign = new MissionNetwork { Composite = transport };
        Assert.Throws<InvalidOperationException>(() => scene.Make(network: foreign));
        var stranger = new Scene();
        stranger.Game.PlayerRecords.Initialize((_, _) => { });
        var otherTransport = stranger.Make();
        try
        {
            var crossed = new MissionNetwork { Composite = otherTransport, Lifetime = otherTransport.SharedNetwork().Lifetime };
            Assert.Throws<InvalidOperationException>(() => scene.Make(network: crossed));
        }
        finally
        {
            otherTransport.Dispose();
        }
    }

    /// <summary>같은 network 식별 규칙을 공유한다. 0.967에서 추가됐다.</summary>
    [Fact]
    public void SharesNetworkMatchesSameCoordinator()
    {
        var scene = new Scene();
        scene.Game.PlayerRecords.Initialize((_, _) => { });
        using var transport = scene.Make();
        Assert.False(transport.SharesNetwork(null));
        Assert.False(transport.SharesNetwork(new MissionNetwork()));
        var network = transport.SharedNetwork();
        Assert.Same(transport, network.Composite);
        Assert.True(transport.SharesNetwork(network));
        using var other = scene.Make();
        Assert.False(transport.SharesNetwork(other.SharedNetwork()));
        Assert.False(transport.SharesNetwork(new MissionNetwork { Composite = transport, Lifetime = new object() }));
    }

    /// <summary>콜백 진행 중 재인계는 명시 실패한다. 0.967에서 추가됐다.</summary>
    [Fact]
    public void RebindDuringCallbackFailsExplicitly()
    {
        var scene = new Scene();
        scene.Game.PlayerRecords.Initialize((_, _) => { });
        using var transport = scene.Make();
        using var lease = transport.BindSession(scene.Game);
        using var pin = lease.Pin();
        var hooks = new Netstorm.Net.PacketDispatchHooks { Now = () => 0, Record = (_, _, _) => { }, Terminate = _ => { }, Close = _ => { }, Release = _ => { } };
        Assert.Throws<InvalidOperationException>(() => transport.RebindWorld(CompositeTransportRole.InternalMission, new byte[1620], () => false, hooks, new object()));
    }

    /// <summary>재결합 인자 누락·역할·길이는 원문 순서로 거부한다. 0.967에서 추가됐다.</summary>
    [Fact]
    public void RebindValidatesArgumentsExplicitly()
    {
        var scene = new Scene();
        scene.Game.PlayerRecords.Initialize((_, _) => { });
        using var transport = scene.Make();
        var hooks = new Netstorm.Net.PacketDispatchHooks { Now = () => 0, Record = (_, _, _) => { }, Terminate = _ => { }, Close = _ => { }, Release = _ => { } };
        Assert.Throws<ArgumentNullException>(() => transport.RebindWorld(CompositeTransportRole.InternalMission, new byte[1620], null!, hooks, new object()));
        Assert.Throws<ArgumentNullException>(() => transport.RebindWorld(CompositeTransportRole.InternalMission, new byte[1620], () => false, null!, new object()));
        Assert.Throws<ArgumentNullException>(() => transport.RebindWorld(CompositeTransportRole.InternalMission, new byte[1620], () => false, hooks, null!));
        Assert.Throws<NotSupportedException>(() => transport.RebindWorld(CompositeTransportRole.Editor, new byte[1620], () => false, hooks, new object()));
        Assert.Throws<ArgumentOutOfRangeException>(() => transport.RebindWorld((CompositeTransportRole)99, new byte[1620], () => false, hooks, new object()));
        Assert.Throws<ArgumentException>(() => transport.RebindWorld(CompositeTransportRole.InternalMission, new byte[10], () => false, hooks, new object()));
        var broken = new Netstorm.Net.PacketDispatchHooks { Now = null, Record = (_, _, _) => { }, Terminate = _ => { }, Close = _ => { }, Release = _ => { } };
        Assert.Throws<ArgumentException>(() => transport.RebindWorld(CompositeTransportRole.InternalMission, new byte[1620], () => false, broken, new object()));

        // 기존 InternalMission 수송을 Make(..., LanHost, existing)으로 재결합해도 같은 coordinator와 소켓 부재/준비 상태를 유지한다.
        var network = transport.SharedNetwork();
        var rebound = scene.Make(CompositeTransportRole.LanHost, network: network);
        Assert.Same(transport, rebound);
        Assert.Equal(CompositeTransportRole.LanHost, transport.Role);
        Assert.NotNull(transport.SharedNetwork().Tcp);
    }

    /// <summary>수송 팩토리도 같은 기본 표에 2번 연결 종료를 공유한다. 0.969에서 추가됐다.</summary>
    [Fact]
    public void FactorySharesConnectionEndedEntry()
    {
        var scene = new Scene();
        scene.Game.PlayerRecords.Initialize((_, _) => { });
        using var transport = scene.Make();
        Assert.Equal(0x004b6660u, transport.Dispatch.SnapshotReceiver(2)!.NativeEntry);
        Assert.Null(transport.Dispatch.Registration(2).Observer);
        Assert.Null(transport.Dispatch.Registration(2).PacketObserver);
    }

    /// <summary>수송 팩토리도 같은 기본 표에 1a/1b 전투 시작을 공유한다. 0.970에서 추가됐다.</summary>
    [Fact]
    public void FactorySharesBattleStartEntries()
    {
        var scene = new Scene();
        scene.Game.PlayerRecords.Initialize((_, _) => { });
        using var transport = scene.Make();
        Assert.Equal(0x004b4df0u, transport.Dispatch.SnapshotReceiver(0x1a)!.NativeEntry);
        Assert.Equal(0x004b8b20u, transport.Dispatch.SnapshotReceiver(0x1b)!.NativeEntry);
        Assert.NotNull(transport.Dispatch.Registration(0x1a).PacketObserver);
        Assert.NotNull(transport.Dispatch.Registration(0x1b).Observer);
    }

    /// <summary>수송 팩토리도 같은 기본 표에 0x66 서버 발견·0x26 메타 geometry를 공유한다. 0.971에서 추가됐다.</summary>
    [Fact]
    public void FactorySharesDiscoveryAndGeometryEntries()
    {
        var scene = new Scene();
        scene.Game.PlayerRecords.Initialize((_, _) => { });
        using var transport = scene.Make();
        Assert.Equal(0x004b8a10u, transport.Dispatch.SnapshotReceiver(0x66)!.NativeEntry);
        Assert.Equal(12, transport.Dispatch.Registration(0x66).Length);
        Assert.Equal(0x004b45a0u, transport.Dispatch.SnapshotReceiver(0x26)!.NativeEntry);
        Assert.Equal(ushort.MaxValue, transport.Dispatch.Registration(0x26).Length);
    }

    /// <summary>수송 팩토리도 같은 기본 표에 0x1d 챌린지 로그인 응답을 공유한다. 0.973에서 추가됐다.</summary>
    [Fact]
    public void FactorySharesChallengeReplyEntry()
    {
        var scene = new Scene();
        scene.Game.PlayerRecords.Initialize((_, _) => { });
        using var transport = scene.Make();
        Assert.Equal(0x004b8ac0u, transport.Dispatch.SnapshotReceiver(0x1d)!.NativeEntry);
        Assert.Equal(13, transport.Dispatch.Registration(0x1d).Length);
        Assert.NotNull(transport.Dispatch.Registration(0x1d).Observer);
    }

    /// <summary>수송 팩토리도 같은 기본 표에 0x0f Root 로그인을 공유한다. 0.974에서 추가됐다.</summary>
    [Fact]
    public void FactorySharesRootReplyEntry()
    {
        var scene = new Scene();
        scene.Game.PlayerRecords.Initialize((_, _) => { });
        using var transport = scene.Make();
        Assert.Equal(0x004b4250u, transport.Dispatch.SnapshotReceiver(0x0f)!.NativeEntry);
        Assert.Equal(ushort.MaxValue, transport.Dispatch.Registration(0x0f).Length);
        Assert.NotNull(transport.Dispatch.Registration(0x0f).PacketObserver);
    }

    /// <summary>수송 팩토리도 같은 기본 표에 0x71 전투 설명·0x21 참가자 제거를 공유한다. 0.975에서 추가됐다.</summary>
    [Fact]
    public void FactorySharesDescriptionAndRemoveEntries()
    {
        var scene = new Scene();
        scene.Game.PlayerRecords.Initialize((_, _) => { });
        using var transport = scene.Make();
        Assert.Equal(0x004b49c0u, transport.Dispatch.SnapshotReceiver(0x71)!.NativeEntry);
        Assert.Equal(ushort.MaxValue, transport.Dispatch.Registration(0x71).Length);
        Assert.Equal(0x004b46d0u, transport.Dispatch.SnapshotReceiver(0x21)!.NativeEntry);
        Assert.Equal(ushort.MaxValue, transport.Dispatch.Registration(0x21).Length);
        Assert.NotNull(transport.Dispatch.Registration(0x21).PacketObserver);
    }

    /// <summary>수송 팩토리도 같은 기본 표에 0x88 참가자 이름·0x67 전투 옵션을 공유한다. 0.977에서 추가됐다.</summary>
    [Fact]
    public void FactorySharesNameAndOptionsEntries()
    {
        var scene = new Scene();
        scene.Game.PlayerRecords.Initialize((_, _) => { });
        using var transport = scene.Make();
        Assert.Equal(0x004b4680u, transport.Dispatch.SnapshotReceiver(0x88)!.NativeEntry);
        Assert.Equal(98, transport.Dispatch.Registration(0x88).Length);
        Assert.Equal(0x004b4900u, transport.Dispatch.SnapshotReceiver(0x67)!.NativeEntry);
        Assert.Equal(ushort.MaxValue, transport.Dispatch.Registration(0x67).Length);
    }

    /// <summary>수송 팩토리도 같은 기본 표에 0x20 참가자 추가·0x22 참가자 이동을 공유한다. 0.978에서 추가됐다.</summary>
    [Fact]
    public void FactorySharesAddAndMoveEntries()
    {
        var scene = new Scene();
        scene.Game.PlayerRecords.Initialize((_, _) => { });
        using var transport = scene.Make();
        Assert.Equal(0x004b4710u, transport.Dispatch.SnapshotReceiver(0x20)!.NativeEntry);
        Assert.Equal(ushort.MaxValue, transport.Dispatch.Registration(0x20).Length);
        Assert.Equal(0x004b4820u, transport.Dispatch.SnapshotReceiver(0x22)!.NativeEntry);
        Assert.Equal(17, transport.Dispatch.Registration(0x22).Length);
    }

    /// <summary>수송 팩토리도 같은 기본 표에 0x23 전투 생성·0x24 전투 제거·0x25 항해 오류를 공유한다. 0.979에서 추가됐다.</summary>
    [Fact]
    public void FactorySharesCreateRemoveAndSailEntries()
    {
        var scene = new Scene();
        scene.Game.PlayerRecords.Initialize((_, _) => { });
        using var transport = scene.Make();
        Assert.Equal(0x004b4640u, transport.Dispatch.SnapshotReceiver(0x23)!.NativeEntry);
        Assert.Equal(20, transport.Dispatch.Registration(0x23).Length);
        Assert.Equal(0x004b4600u, transport.Dispatch.SnapshotReceiver(0x24)!.NativeEntry);
        Assert.Equal(5, transport.Dispatch.Registration(0x24).Length);
        Assert.Equal(0x004b47e0u, transport.Dispatch.SnapshotReceiver(0x25)!.NativeEntry);
        Assert.Equal(8, transport.Dispatch.Registration(0x25).Length);
    }

    /// <summary>LAN client가 같은 메타 TCP/UDP를 유지한 채 host로 승격해 내부 Serve/Connect를 사용할 수 있다.</summary>
    /// <remarks>2026-12-06 1.806에서 b3e 역할 전환의 실제 수송 경계를 검사하려고 추가했다.</remarks>
    [Fact]
    public void LanClientPromotesToHostAndServesSameNetwork()
    {
        var scene = new Scene();
        scene.Game.PlayerRecords.Initialize((_, _) => { });
        RawConnectionRegistry registry = scene.Connections.Registry;
        var tcp = new LocalTcpTransport(); var udp = new LocalUdpTransport();
        using var meta = new MetaConnectionTransport(tcp, udp, registry);
        tcp.BindNativeRegistry(registry); udp.BindNativeRegistry(registry);
        scene.Connections.PacketSources.Publish(meta);
        var network = new MissionNetwork { Tcp = tcp, Udp = udp, Lifetime = meta };
        using var transport = scene.Make(CompositeTransportRole.LanClient, network: network);
        Assert.True(transport.CanPromoteToLanHost); Assert.Equal(CompositeTransportRole.LanClient, transport.Role);
        var hooks = new PacketDispatchHooks
        {
            Now = () => 1, Record = (_, _, _) => { }, Terminate = _ => { }, Close = _ => { }, Release = _ => { },
        };
        Assert.Throws<ArgumentException>(() => transport.PromoteToLanHost(new byte[10], () => true, hooks, new object()));
        Assert.Equal(CompositeTransportRole.LanClient, transport.Role);
        transport.PromoteToLanHost(scene.Game.PlayerRecords.Records, () => true, hooks, new object());
        Assert.False(transport.CanPromoteToLanHost); Assert.Equal(CompositeTransportRole.LanHost, transport.Role);
        Assert.Throws<NotSupportedException>(() => transport.PromoteToLanHost(scene.Game.PlayerRecords.Records, () => true, hooks, new object()));
        // 실제 같은 포트에 내부 listener를 열고 host 기본 local 연결을 시작한다.
        var probe = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0); probe.Start();
        int port = ((IPEndPoint)probe.LocalEndpoint).Port; probe.Stop();
        transport.Serve(unchecked((uint)port));
        Assert.True(transport.InternalTransport.IsOpen());
        transport.Connect(new byte[20], unchecked((uint)port));
        Assert.True(transport.InternalTransport.IsOpen());
    }
}
