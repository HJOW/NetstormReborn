using System.Buffers.Binary;
using System.Runtime.Versioning;
using Netstorm.Assets;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Core.Original;
using Netstorm.Net;

// 실제 투하 경로에서 회피와 패킷 수명을 잇는다. 미복원 부모는 일반 경로로 대신하지 않는다.
namespace Netstorm.Client.Tests;

// H-1f1b21c3 자연 투하·회피를 검사한다. 2026-12-02 H-1f1b21c3에서 추가됐다.
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>선택→비용→투하→회피가 실제 장치에서 명시 실패 없이 돈다. 2026-12-02 H-1f1b21c3에서 추가됐다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NaturalDropReceiveRunsRealEscapeWithActualPacketLifetime()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext(actualTransmission: true);
        HostSession session = scene.Session;
        var owner = PreparePickupDependencies(scene);
        var definitions = Assert.IsAssignableFrom<IRawSurfaceSpellAssetSource>(scene.Surface.Storage.Source()).Definitions;
        session.BuildGunTargetWorldDevices(definitions);
        _ = owner.PlacementPipeline();
        session.BuildCarrierDropPointWorldDevices(owner);
        session.BuildCarrierPickupWorldDevices(owner, new InputQueue());
        session.BuildObjectCommandWorldDevices();
        // Motion 전체 부모는 PrepareDudeMotion에서 이미 제품 Root와 같은 묶음으로 설치됐다. 여기서는 실제 회피만 잇는다.
        session.BuildCarrierEscapeWorldDevices();
        var popups = new List<(int Cost, int X, int Y)>();
        var selected = new List<uint>();
        int escapes = 0;
        session.BuildCarrierDropWorldDevices(new()
        {
            Popup = (cost, x, y, _) => popups.Add((cost, x, y)),
            Select = (sid, _, _) => selected.Add(sid),
            Queue = (_, _, _) => { },
            // Game 준비와 같은 실제 회피다. 스텁으로 우회하지 않는다.
            Escape = (sid, delay, ev) => { escapes++; _ = session.EscapeWorldCarrier(sid, delay, unchecked((uint)ev)); },
        });
        scene.Surface.Storage.BindFactoryPostPopLevel(new Audio.SceneMusicVirtualCount(scene.Surface).Count);
        session.BuildConstructionFailureWorldDevices(owner);
        session.BuildConstructionPlaceWorldDevices(owner, new() { SendMoney = (_, _) => throw new IOException("미선택 환불"), Format = (_, _) => throw new IOException("미선택 서식"), TellOthers = (_, _) => throw new IOException("미선택 안내"), TellPlayer = (_, _) => throw new IOException("미선택 안내"), Tell = _ => throw new IOException("미선택 안내"), SendReject = (_, _) => throw new IOException("미선택 취소") });
        int refreshes = 0;
        session.BuildConstructionNoticeWorldDevices(owner, () => refreshes++);
        session.BuildConstructionConfirmWorldDevices(owner, new());
        session.BuildConstructionRequestWorldDevices(owner);
        using var runtime = HostMissionRuntime.Create(session, scene.Surface.Storage);
        int parent = PlacePriest(session, scene.Types, 0, 9);
        // 실제 도장으로 시작과 목적지를 포함하는 연속 지면을 만든 뒤 그래프를 다시 구성한다. 적재 후 찍은 지면은 재구성 전에 경로 탐색에 보이지 않는다.
        TerrainStampHooks stamp = session.BuildTerrainStampHooks(scene.Types);
        // 행마다 실제 다른 지면 SID를 Pop한다. 사제가 선 칸은 건너뛴다.
        for (int y = 59; y <= 61; y++)
            // 열마다 실제 지면 한 칸을 찍는다.
            for (int x = 49; x <= 52; x++) { if (x == 50 && y == 60) continue; int ground = stamp.Create!(97, 1); stamp.Pop!(ground, x, y, 0x02000061); }
        session.RebuildWorldGraph(false);
        session.Gameplay.Player.BattleOwner = 1;
        session.Gameplay.Authority.Server = true;
        session.Gameplay.Authority.Boss = true;
        session.GameAux.MissionSettings[1] = 1;
        session.GameAux.ConstructionDisplaceGenusBox.Value = 0;
        // 주문 내용물은 비용 팝업을, 일반 내용물은 투하·회피를 돈다.
        uint spell = (uint)Enumerable.Range(70, scene.Types.Count - 70).First(i => (scene.Types[i].Flags2 & 0x100) != 0);
        scene.Types[(int)spell].Cost = 100;
        session.SetWorldLoadingDepth(1);
        int spellContent = session.WorldContentCreate.Create(parent, spell, 0, 1, 0, 0);
        uint nugget = session.GameAux.NuggetType;
        int dropContent = session.WorldContentCreate.Create(parent, nugget, 77, 0x20, 0, 0);
        session.SetWorldLoadingDepth(0);
        session.Sp.Set(1, BitConverter.SingleToUInt32Bits(5000));
        // 선택: 메뉴 명령이 같은 부모를 선택한다.
        Assert.Equal(1u, session.CommandWorldCarrierDrop(parent, 0x03000073, parent));
        Assert.Equal(new[] { (uint)parent }, selected);
        // 비용: 주문 요청이 비용 팝업·SP 차감·타이머·실제 9바이트 전송을 원문 순서로 돈다.
        var sent = new List<byte[]>();
        using var source = MeltdownSource(session, sent);
        sent.Clear();
        int cost = session.Reward.TypeCostUnits(spell);
        session.RequestWorldCarrierDrop(parent, spellContent);
        Assert.Equal(5000f - cost, BitConverter.UInt32BitsToSingle(session.Sp.Get(1)));
        Assert.Equal(cost, Assert.Single(popups).Cost);
        Assert.NotNull(session.PlayerProcesses.FindEvent(parent, 0x493));
        byte[] spellPacket = Assert.Single(sent);
        Assert.Equal(9, spellPacket.Length);
        Assert.Equal(0x50, spellPacket[1]);
        // 투하→회피: 일반 내용물의 같은 패킷 수신이 실제 생성·삭제·실제 회피를 돈다.
        sent.Clear();
        session.RequestWorldCarrierDrop(parent, dropContent);
        byte[] packet = Assert.Single(sent);
        Assert.Equal(9, packet.Length);
        Assert.Equal(parent, BinaryPrimitives.ReadUInt16LittleEndian(packet.AsSpan(4)));
        Assert.Equal(dropContent, BinaryPrimitives.ReadUInt16LittleEndian(packet.AsSpan(6)));
        session.ReceiveWorldCarrierDrop(1, packet);
        Assert.Equal(1, escapes);
        Assert.Equal(1, Assert.IsType<RawPathRuntime>(session.CurrentPathRuntime(parent)).MoveAwayDepth);
        Assert.NotEqual(0, session.Pool.Slot(dropContent)[11] & 3);
        int born = Assert.Single(Enumerable.Range(5, session.Pool.Capacity - 5), id => session.Pool.Slot(id)[10] == nugget && (session.Pool.Slot(id)[11] & 7) == 0);
        Assert.Equal(77, BinaryPrimitives.ReadUInt16LittleEndian(session.Pool.Slot(born)[12..]));
        source.Dispose();
    }

    /// <summary>미복원 부모(TYPE187)는 일반 경로로 대신하지 않고 명시 거부한다. 2026-12-02 H-1f1b21c3에서 추가됐다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void UnrecoveredDropParentStaysExplicitWithoutGeneralSubstitution()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext(actualTransmission: true);
        HostSession session = scene.Session;
        var definitions = Assert.IsAssignableFrom<IRawSurfaceSpellAssetSource>(scene.Surface.Storage.Source()).Definitions;
        session.BuildMotionRootDevices(definitions);
        session.BuildCarrierEscapeWorldDevices();
        using var runtime = HostMissionRuntime.Create(session, scene.Surface.Storage);
        // 187번은 복원한 부모(사제·운반체·건설) 어디에도 들지 않아 일반 경로로 대신하지 않고 명시 거부한다.
        int outsider = session.BuildPlayerWorldHooks().Create!(187, 2);
        var failure = Assert.Throws<InvalidOperationException>(() => session.EscapeWorldCarrier(outsider, 1, 2));
        Assert.Contains("187", failure.Message);
        Assert.Contains("미연결", failure.Message);
    }
}
