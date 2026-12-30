// H-3a1 미션 전환 소비·State7 부모: 메뉴 경로 LoadMissionFort 전환이 다음 루프에 소비되어
// next7→current7 확정·State7 앞부분·이전 Session 부재 관문까지 도는지 검증한다.
// 탐침의 명시 호출 없이(Prepare 직접 호출 없음) 실제 메뉴 입력 분배와 프레임 입력만으로 구동한다.
// 2026-12-07 1.873에서 H-3a1용으로 추가했고 H-3a2(설치·Start·공개)·H-3a3(비튜토리얼·사제 배치)·
// R5-4c3c2(다음 미션 전환의 미니맵 대여 반납·재결속)까지 같은 장면으로 잇는다.
using System.Buffers.Binary;
using System.Reflection;
using System.Text;
using Netstorm.Assets;
using Netstorm.Client;
using Netstorm.Client.Audio;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Client.Mission;
using Netstorm.Client.Player;
using Netstorm.Client.Scripting;
using Netstorm.Core.Original;
using Netstorm.Net;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 HostMissionTransitionTests, TransitionScene, MinimalScene 형식이 있다.
namespace Netstorm.Client.Tests;

// 메뉴 경로 미션 전환의 다음 루프 소비와 State7 부모 진입을 실제 Game 장치로 확인한다.
[Collection("ErrorLogSerial")]
public sealed class HostMissionTransitionTests(ITestOutputHelper output)
{
    /// <summary>실제 1-1 미션을 다섯 난이도로 적재해 적 AI brain의 주기·채취 수·시작 자금과 간헐천 기본량이 적용되는지 확인한다.</summary>
    /// <remarks>2026-12-22 2.371에서 DN-DIFF-1의 실제 제품 호출 경로(StartMission→AI 생성→난이도 적용) 확인으로 추가했다.</remarks>
    [Fact]
    public void MissionStartAppliesSelectedDifficultyToEnemyBrainAndGeyser()
    {
        if (!OperatingSystem.IsWindows()) return;
        // 보통을 기준으로 나머지 단계의 차이를 견준다.
        var normal = StartDifficultyMission(AiDifficultyLevel.Normal);
        Assert.Equal(3000, normal.Geyser);
        // 보통이 아닌 네 난이도마다 미션을 시작해 AI 주기와 간헐천 값을 확인한다.
        foreach (var level in new[] { AiDifficultyLevel.VeryEasy, AiDifficultyLevel.Easy, AiDifficultyLevel.Hard, AiDifficultyLevel.VeryHard })
        {
            var got = StartDifficultyMission(level);
            float interval = level switch
            {
                AiDifficultyLevel.VeryEasy => 4f, AiDifficultyLevel.Easy => 2f, AiDifficultyLevel.VeryHard => 0.5f, _ => 1f,
            };
            Assert.Equal(normal.BridgeDrawRate * interval, got.BridgeDrawRate);
            Assert.Equal(normal.StuffRefreshRate * interval, got.StuffRefreshRate);
            Assert.Equal(normal.TimeBetweenMoves * interval, got.TimeBetweenMoves);
            int money = level switch { AiDifficultyLevel.Hard => 1000, AiDifficultyLevel.VeryHard => 2000, _ => 0 };
            Assert.Equal(normal.StartMoney + money, got.StartMoney);
            int collectors = level switch
            {
                AiDifficultyLevel.VeryEasy => Math.Max(1, normal.Collectors / 2),
                AiDifficultyLevel.Easy => Math.Max(1, normal.Collectors * 2 / 3),
                AiDifficultyLevel.VeryHard => normal.Collectors + 2,
                _ => normal.Collectors + 1,
            };
            Assert.Equal(collectors, got.Collectors);
            Assert.Equal(level == AiDifficultyLevel.VeryEasy ? 4000 : level == AiDifficultyLevel.Easy ? 3000 : 2000, got.Geyser);
        }
    }

    /// <summary>지정한 난이도로 실제 1-1 미션을 적재해 첫 적 AI의 설정값과 간헐천 기본량을 읽는다.</summary>
    /// <param name="level">적용할 난이도다. 양끝 단계는 해금 키를 함께 켠다.</param>
    /// <returns>brain에 복사된 설정값과 같은 미션의 간헐천 기본량이다.</returns>
    /// <remarks>2026-12-22 2.371에서 추가했다.</remarks>
    private static (float BridgeDrawRate, float StuffRefreshRate, float TimeBetweenMoves, int StartMoney, int Collectors, int Geyser)
        StartDifficultyMission(AiDifficultyLevel level)
    {
        using var scene = new TransitionScene(isolateUserData: true);
        var config = scene.Startup.Configuration;
        config.SetInt(AiDifficulty.VeryEasyUnlockedKey, 1);
        config.SetInt(AiDifficulty.VeryHardUnlockedKey, 1);
        config.SetInt("difficulty", checked((int)AiDifficulty.ToValue(level)));
        var session = (HostSession)typeof(ClientHostGame).GetMethod("StartMission", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(scene.Game, ["thewarbegins", "Player", null])!;
        uint brain = Assert.Single(session.AiBrains).Value;
        byte[] raw = session.AiBrainMemory.Bytes(brain);
        int geyser = (int)typeof(ClientHostGame).GetMethod("NativeDifficultyGeyserCapacity", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(scene.Game, [3000])!;
        return (BinaryPrimitives.ReadSingleLittleEndian(raw.AsSpan(0x220)), BinaryPrimitives.ReadSingleLittleEndian(raw.AsSpan(0x224)),
            BinaryPrimitives.ReadSingleLittleEndian(raw.AsSpan(0x228)), BinaryPrimitives.ReadInt32LittleEndian(raw.AsSpan(0x22c)),
            BinaryPrimitives.ReadInt32LittleEndian(raw.AsSpan(0x234)), geyser);
    }

    /// <summary>세 비행 시설이 포함된 실제 요새도 적재 후처리의 재등록·프로세스 생성까지 진행한다.</summary>
    [Theory]
    [InlineData("tutorial5")]
    [InlineData("bc5walkers76")]
    [InlineData("bc8fury76")]
    public void FortFacilitiesUseActualInstalledPostPop(string mission)
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new TransitionScene();
        var session = (HostSession)typeof(ClientHostGame).GetMethod("StartMission", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(scene.Game, [mission, "Player", null])!;
        // 별도 미복원 Crab 등의 경계와 구별해 이미 설치된 생산 시설·풍선의 미배치만 거부한다.
        Assert.DoesNotContain(session.FortPopSkips, entry => entry.Contains("type=89 ") || entry.Contains("type=122 ")
            || entry.Contains("type=123 ") || entry.Contains("type=124 ") || entry.Contains("type=111 ")
            || entry.Contains("type=141 ") || entry.Contains("type=146 "));
    }

    /// <summary>실제 출하 요새의 다이스가 미션 최초 적재에서 배치되고 같은 위치에 제단을 만든다.</summary>
    [Fact]
    public void BreakingThroughFortLoadsDaisAndAltarBeforeMissionStarts()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new TransitionScene();
        var session = (HostSession)typeof(ClientHostGame).GetMethod("StartMission", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(scene.Game, ["breakingthrough", "Player", null])!;
        Assert.DoesNotContain(session.FortPopSkips, entry => entry.Contains("type=165 "));
        int dais = Assert.Single(Enumerable.Range(RawSidPool.FirstOrdinary, session.Pool.Capacity - RawSidPool.FirstOrdinary)
            .Where(sid => session.Pool.Slot(sid)[10] == session.GameAux.DaisTypeBox.Value &&
                (session.Pool.Slot(sid)[11] & (RawSidPool.FreeBit | RawSidPool.VoidBit)) == 0));
        var regular = (RawDaisRegular)typeof(HostSession).GetField("_daisRegular", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(session)!;
        int altar = regular.FindAltarAt(dais);
        Assert.NotEqual(0, altar);
        Assert.Equal(session.Pool.Slot(dais)[34], session.Pool.Slot(altar)[34]);
        Assert.NotNull(session.PlayerProcesses.FindEvent(altar, 21));
        Assert.Equal(0u, session.PostPopDepth);
    }

    /// <summary>직접 구성한 저장 사제 내용물을 실제 요새 로더로 부착해 제단 통지를 확인한다.</summary>
    [Fact]
    public void MissionRestoredPriestContentNotifiesDaisDuringLoading()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new TransitionScene();
        var session = (HostSession)typeof(ClientHostGame).GetMethod("StartMission", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(scene.Game, ["thewarbegins", "Player", null])!;
        var world = session.BuildPlayerWorldHooks();
        int dais = world.Create!(165, 2); world.SetOwner!(dais, 1); world.Pop!(dais, 240, 240, 0);
        var regular = (RawDaisRegular)typeof(HostSession).GetField("_daisRegular", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(session)!;
        int altar = regular.FindAltarAt(dais); Assert.NotEqual(0, altar);
        var loader = (RawFortObjectLoad)typeof(HostSession).GetField("_fortLoader", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(session)!;
        var surface = (ClientSurfaceGlobals)typeof(ClientHostGame).GetField("_surfaceGlobals", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(scene.Game)!;
        Assert.True(session.OwnerMode.Battle);
        Assert.Equal(0u, surface.Storage.Types[165].Flags2 & 0x30000u);
        // 이전 메뉴 명령과 이 내용물 부착이 새로 낸 명령을 구분한다.
        while (!scene.Input.Empty) scene.Input.Pop(false);
        var contents = new FortContentList
        {
            Items = [new Netstorm.Core.Original.FortContent
            {
                Type = checked((int)session.GameAux.PriestTypeBox.Value),
                Quantity = 0x82,
                ListFlags = 0x20,
                ListFlagsStored = true,
            }],
        };
        session.SetWorldLoadingDepth(1);
        try { Assert.True(loader.Contents(dais, contents, 0x10)); }
        finally { session.SetWorldLoadingDepth(0); }
        int priest = session.PriestWorld.Carrier.FindContained(dais, 0, session.GameAux.PriestTypeBox.Value, 0, false);
        Assert.NotEqual(0, priest);
        Assert.True(RawFormLinked.Check(session.Pool, priest, sid => RawContainedLink.CommonContainedParent(session.Pool, sid)));
        Assert.Equal(0x82, BinaryPrimitives.ReadUInt16LittleEndian(session.Pool.Slot(priest)[12..]));
        Assert.Equal(2, BinaryPrimitives.ReadUInt16LittleEndian(session.Pool.Slot(altar)[12..]));
        Assert.Equal(session.WorldFrames[164].Run((byte)'O').First, BinaryPrimitives.ReadInt32LittleEndian(session.Pool.Slot(altar)[36..]));
        Assert.Equal(0x020000d7u, scene.Input.Pop(false).Code);
        Assert.Equal(0u, session.PostPopDepth);
    }

    /// <summary>직접 구성한 Carrier 내용물이 제품 미션의 실제 이름·음향·Tell 안내에 도달한다.</summary>
    [Fact]
    public void MissionCarrierPriestContentUsesActualTakenNoticeDevices()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new TransitionScene();
        var session = (HostSession)typeof(ClientHostGame).GetMethod("StartMission", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(scene.Game, ["thewarbegins", "Player", null])!;
        Assert.True(session.WorldCarrierContentEffectsReady);
        Assert.True(session.OwnerMode.Battle);
        var world = session.BuildPlayerWorldHooks();
        uint type = session.GameAux.BulfTypeBox.Value;
        var surface = (ClientSurfaceGlobals)typeof(ClientHostGame).GetField("_surfaceGlobals", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(scene.Game)!;
        Assert.NotEqual(0u, surface.Storage.Types[(int)type].Flags2 & 0x30000);
        int carrier = world.Create!(type, 0);
        world.SetOwner!(carrier, 2);
        session.SetWorldLoadingDepth(1);
        try
        {
            world.Pop!(carrier, 240, 240, 9);
            session.Gameplay.PriestTakenDeadlines[1] = double.NegativeInfinity;
            int content = session.WorldContentCreate.Create(carrier, session.GameAux.PriestTypeBox.Value, 0x81, 0x20, 0, 0);
            Assert.Equal(content, session.PriestWorld.Carrier.FindContained(carrier, 0x20, session.GameAux.PriestTypeBox.Value, 0));
            Assert.True(double.IsFinite(session.Gameplay.PriestTakenDeadlines[1]));
        }
        finally { session.SetWorldLoadingDepth(0); }
        Assert.False(session.Gameplay.RuntimeCallActive(session));
    }

    /// <summary>실제 미션 커서 내려놓기 저장 연결이 격리 사용자 경로의 복구 파일에 현재 Session 값을 쓴다.</summary>
    /// <remarks>2026-12-18 2.264에서 DN-MP-07의 비용 뒤 복구 저장을 실제 제품 커서 장치와 사용자 파일로 확인하려고 추가했다.</remarks>
    [Fact]
    public void CursorBattleRefreshWritesIsolatedCurrentSessionSavedState()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new TransitionScene(isolateUserData: true);
        var session = (HostSession)typeof(ClientHostGame).GetMethod("StartMission", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(scene.Game, ["thewarbegins", "Player", null])!;
        var surface = (ClientSurfaceGlobals)typeof(ClientHostGame).GetField("_surfaceGlobals", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(scene.Game)!;
        // 실제 미션 메뉴 진입과 같은 선택·커서 준비를 거쳐 제품 내려놓기 hooks를 만든다.
        _ = scene.Game.EnsureNativeUserSelection(session, surface.Storage.Types, surface.Storage);
        scene.Game.PrepareNativeCursorWorld();
        var drop = (RawCursorDrop)typeof(HostSession).GetField("_cursorDrop", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(session)!;
        var hooks = (CursorDropHooks)typeof(RawCursorDrop).GetField("_hooks", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(drop)!;
        string path = Path.Combine(scene.Temp.Root, "user", UserDataRoot.SavesFolder, "!state.dat");
        // 미션 종료 관문은 파일·디렉터리를 만들지 않는다.
        session.WorldGlobals.MissionPost = true;
        hooks.BattleRefresh!();
        Assert.False(File.Exists(path)); Assert.False(Directory.Exists(Path.GetDirectoryName(path)));
        session.WorldGlobals.MissionPost = false;
        session.MissionPlayer.PlayerKnown = 1; session.MissionPlayer.BattleOwner = 1;
        session.Sp.Set(1u, BitConverter.SingleToUInt32Bits(4321f));
        session.HandleBuffer[0] = (byte)'H'; session.HandleBuffer[1] = 0;
        session.GameAux.SavedGeyserCountBox.Value = 71; session.LocalState.SourceType.Value = 72; session.LocalState.GameTicks.Value = 73;
        hooks.BattleRefresh!();
        Assert.True(File.Exists(path));
        byte[] bytes = File.ReadAllBytes(path);
        Assert.Equal(976, bytes.Length);
        Assert.Equal(SavedStateFormat.Signature, BinaryPrimitives.ReadUInt32LittleEndian(bytes));
        Assert.Equal(1u, BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(260)));
        // 원문 writer는 현재 SP 단정도를 signed64 절삭한 DWORD로 기록한다.
        Assert.Equal(4321u, BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(268)));
        Assert.Equal(1u, session.LocalState.RestoreOwner.Value);
        Assert.Equal((byte)'H', session.LocalState.PreviousHandle.Span[0]); Assert.Equal(0, session.LocalState.PreviousHandle.Span[1]);
        Assert.Equal(71u, BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(960)));
        Assert.Equal(72u, BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(964)));
        Assert.Equal(73u, BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(968)));
        // 미확인 Player 관문도 같은 작성자를 지나며 새 파일을 남기지 않는다.
        File.Delete(path);
        session.MissionPlayer.PlayerKnown = 0;
        hooks.BattleRefresh!();
        Assert.False(File.Exists(path));
    }

    /// <summary>받은 심박의 시각은 연결 감시가 비교하는 게임 벽시각과 같은 기준이어야 한다.</summary>
    /// <remarks>2026-12-22 2.380, DN-MP-10. 앱 경과 시각으로 적으면 일반 실행에서 방금 받은 신호도 아주 오래전(2.380 시험 PC에서 약 100만 초)으로
    /// 계산되어 상대·서버가 응답 없음으로 보이고 참가자가 서버를 인수한다.</remarks>
    [Fact]
    public void ConnectionActivityUsesGameWallClock()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new TransitionScene();
        var surface = (ClientSurfaceGlobals)typeof(ClientHostGame).GetField("_surfaceGlobals", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(scene.Game)!;
        var hooks = (Netstorm.Net.ConnectionActivityHooks)typeof(ClientHostGame).GetMethod("NativeConnectionActivityHooks", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(scene.Game, null)!;
        Assert.InRange(hooks.WallSeconds!() - surface.WallSeconds(), -1.0, 1.0);
    }

    /// <summary>실제 제품 미션의 GunProcess가 현재 표적·방향·시각·발사 간격 장치를 사용한다.</summary>
    /// <remarks>2026-12-18 2.269에서 BindGunProcessDevices의 RawCampaignGunQueries류 제품 대체 훅을 실제 미션에서 확인하려고 추가했다.</remarks>
    [Fact]
    public void MissionGunProcessQueryHooksUseActualMissionDevices()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new TransitionScene();
        var session = (HostSession)typeof(ClientHostGame).GetMethod("StartMission", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(scene.Game, ["thewarbegins", "Player", null])!;
        object gun = typeof(HostSession).GetField("_gunProcess", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(session)!;
        var hooks = (GunProcessHooks)typeof(RawGunProcess).GetField("_hooks", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(gun)!;
        var world = session.BuildPlayerWorldHooks();
        int parent = world.Create!(140, 0); world.SetOwner!(parent, 1);
        session.SetWorldLoadingDepth(1);
        try { world.Pop!(parent, 240, 240, 9); }
        finally { session.SetWorldLoadingDepth(0); }
        // 현재 표적 검색은 빈/실제 미션 해시에서 예외 없이 0 또는 후보를 돌려주고, 발사 문맥은 현재 raw 필드를 읽는다.
        _ = hooks.FindTarget!(240f, 240f, 71u, 0u, (byte)1);
        uint[] context = hooks.ShotContext!((ushort)parent);
        Assert.Equal(new uint[] { 140u, 0u, 1u }, new[] { context[4], context[5], context[6] });
        double interval = hooks.FiringInterval!((ushort)parent);
        Assert.True(double.IsFinite(interval));
        hooks.RefreshRange!((ushort)parent);
        hooks.CheckForms!((ushort)parent);
        hooks.ValidateIslandOwners!((ushort)parent);
        hooks.Shoot!(context, 0);
        // 미션 객체 계약이 맞은 표적 훅은 원본 조립 뒤에도 빈 입력으로 대체되지 않는다.
        Assert.NotNull(hooks.FindTarget); Assert.NotNull(hooks.ShotContext); Assert.NotNull(hooks.RefreshRange);
    }

    /// <summary>직접 미션 조립도 Header의 techAllowed 제한을 실제 생산 금지 표에 적용한다.</summary>
    /// <remarks>2026-12-18 2.279에서 직접 진입이 메뉴 Guide Init의 MissionTechnology.Apply를 건너뛰어 tutorial1·tutorial6에 금지된 재고 ContentForm이 생기던 문제를 확인하려고 추가했다.</remarks>
    [Fact]
    public void MissionStartAppliesScriptTechAllowedToProductionRestrictions()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new TransitionScene();
        var session = (HostSession)typeof(ClientHostGame).GetMethod("StartMission", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(scene.Game, ["tutorial1", "Player", null])!;
        Assert.NotEqual(0u, session.Gameplay.ProductionRestrictions[133]);
        Assert.False(session.WorldProduction.Allowed(133));
    }

    /// <summary>제품 미션 세션에 AI·메뉴가 함께 쓰는 시설 업그레이드 요청 본체가 연결된다.</summary>
    /// <remarks>2026-12-19 2.285에서 savetheisland의 AI 시설 업그레이드가 "요청 미연결"로 게임을 종료하던 결함을 고정하려고 추가했다.</remarks>
    [Fact]
    public void MissionStartBindsFactoryUpgradeRequest()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new TransitionScene();
        var session = (HostSession)typeof(ClientHostGame).GetMethod("StartMission", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(scene.Game, ["savetheisland", "Player", null])!;
        Assert.NotNull(session.WorldFactoryUpgradeCommand);
    }

    /// <summary>로컬 미션 시작이 실제 Player에 시작 기술 ContentForm을 추가하고 같은 기술 부모를 기록한다.</summary>
    /// <remarks>2026-12-18 2.273에서 R4-2c ContentForm(6) 누락을 원문 MissionStart 기술 초기화로 확인하려고 추가했다.</remarks>
    [Fact]
    public void MissionStartAddsLocalStartingTechnologyContentForms()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new TransitionScene();
        var session = (HostSession)typeof(ClientHostGame).GetMethod("StartMission", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(scene.Game, ["thewarbegins", "Player", null])!;
        int player = Assert.Single(Enumerable.Range(RawSidPool.FirstOrdinary, session.Pool.Capacity - RawSidPool.FirstOrdinary)
            .Where(sid => session.Pool.Slot(sid)[10] == 152 && session.Pool.Slot(sid)[34] == 1
                && (session.Pool.Slot(sid)[11] & (RawSidPool.FreeBit | RawSidPool.VoidBit)) == 0));
        Assert.NotEqual(0u, session.PlayerWorld.CurrentTechnology());
        var forms = Enumerable.Range(RawSidPool.FirstOrdinary, session.Pool.Capacity - RawSidPool.FirstOrdinary)
            .Where(sid => session.Pool.Slot(sid)[10] == 6 && BinaryPrimitives.ReadUInt16LittleEndian(session.Pool.Slot(sid)[16..]) == player)
            .Select(sid => (Type: BinaryPrimitives.ReadUInt16LittleEndian(session.Pool.Slot(sid)[18..]),
                Flags: BinaryPrimitives.ReadUInt16LittleEndian(session.Pool.Slot(sid)[20..]))).ToArray();
        // 원문 MissionStart의 로컬 myTech는 flags4 기술 내용물로 실제 Player 아래에 생긴다.
        // 다리 조각(flags40)·재고(flags8)는 뒤의 생산 유지/동기화가 만들므로 여기서는 시작 기술만 확인한다.
        Assert.Contains(forms, form => form.Type == 133 && form.Flags == 0x4);
        Assert.Contains(forms, form => form.Type == 76 && form.Flags == 0x4);
    }

    /// <summary>데모 미션 시작은 로컬 소유자에게도 원문 시작 AI와 시작 기술 내용물을 만든다.</summary>
    /// <remarks>2026-12-18 2.275에서 데모 경로가 실제 Guide 데모 값을 AI 생성·설정에 읽지 못하던 누락을 확인하려고 추가했다.</remarks>
    [Fact]
    public void MissionStartDemoCreatesLocalAiWithSettings()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new TransitionScene();
        var session = (HostSession)typeof(ClientHostGame).GetMethod("StartMission", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(scene.Game, ["demostormrages", "Player", 1u])!;
        Assert.True(session.AiBrains.ContainsKey(1));
        int local = Assert.Single(Enumerable.Range(RawSidPool.FirstOrdinary, session.Pool.Capacity - RawSidPool.FirstOrdinary)
            .Where(sid => session.Pool.Slot(sid)[10] == 152 && session.Pool.Slot(sid)[34] == 1
                && (session.Pool.Slot(sid)[11] & (RawSidPool.FreeBit | RawSidPool.VoidBit)) == 0));
        var forms = Enumerable.Range(RawSidPool.FirstOrdinary, session.Pool.Capacity - RawSidPool.FirstOrdinary)
            .Where(sid => session.Pool.Slot(sid)[10] == 6 && BinaryPrimitives.ReadUInt16LittleEndian(session.Pool.Slot(sid)[16..]) == local)
            .Select(sid => (Type: BinaryPrimitives.ReadUInt16LittleEndian(session.Pool.Slot(sid)[18..]),
                Flags: BinaryPrimitives.ReadUInt16LittleEndian(session.Pool.Slot(sid)[20..]))).ToArray();
        Assert.Contains(forms, form => form.Type == 148 && form.Flags == 0x4);
        Assert.Contains(forms, form => form.Type == 77 && form.Flags == 0x4);
    }

    /// <summary>Guide 시작 표식 전에는 AI 프레임이 전략 초기화와 다리·재고 내용물을 만들지 않는다.</summary>
    /// <remarks>2026-12-18 2.276에서 원문 MissionStart의 AI 뇌 생성 뒤 첫 AI 프레임 순서를 제품 Guide 시작 표식으로 맞추기 위해 추가했다.</remarks>
    [Fact]
    public void MissionStartDelaysAiFrameUntilGuideStarted()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new TransitionScene();
        var session = (HostSession)typeof(ClientHostGame).GetMethod("StartMission", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(scene.Game, ["bc2bridging76", "Player", null])!;
        int aiOwner = Assert.Single(Enumerable.Range(RawSidPool.FirstOrdinary, session.Pool.Capacity - RawSidPool.FirstOrdinary)
            .Where(sid => session.Pool.Slot(sid)[10] == 152 && session.Pool.Slot(sid)[34] == 2
                && (session.Pool.Slot(sid)[11] & (RawSidPool.FreeBit | RawSidPool.VoidBit)) == 0));
        // AI 객체(SID aiOwner)에 담긴 내용물(타입 6) 가운데 0x48 비트가 있는 SID를 모두 모아 돌려준다.
        int[] StrategyForms() => Enumerable.Range(RawSidPool.FirstOrdinary, session.Pool.Capacity - RawSidPool.FirstOrdinary)
            .Where(sid => session.Pool.Slot(sid)[10] == 6 && BinaryPrimitives.ReadUInt16LittleEndian(session.Pool.Slot(sid)[16..]) == aiOwner
                && (BinaryPrimitives.ReadUInt16LittleEndian(session.Pool.Slot(sid)[20..]) & 0x48) != 0).ToArray();
        Assert.False(session.AiFrameStarted);
        Assert.Empty(StrategyForms());
        session.RunMissionFrame();
        Assert.Empty(StrategyForms());
        session.BindAiStarted(() => true);
        Assert.True(session.AiFrameStarted);
        session.RunMissionFrame();
        Assert.Contains(StrategyForms(), sid => (BinaryPrimitives.ReadUInt16LittleEndian(session.Pool.Slot(sid)[20..]) & 0x40) != 0);
    }

    /// <summary>사제가 있는 AI 소유자는 Active/aiName 플래그와 무관하게 원문 시작 루프에서 Player와 brain을 만든다.</summary>
    /// <remarks>2026-12-18 2.272에서 R4-2c player(152) 누락의 실제 미션 원인을 확인하려고 추가했다.</remarks>
    [Fact]
    public void MissionStartCreatesAiPlayerForPriestOwnerWithoutActiveFlag()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new TransitionScene();
        var session = (HostSession)typeof(ClientHostGame).GetMethod("StartMission", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(scene.Game, ["tutorial5", "Player", null])!;
        Assert.True(session.AiBrains.ContainsKey(2));
        Assert.Contains(Enumerable.Range(RawSidPool.FirstOrdinary, session.Pool.Capacity - RawSidPool.FirstOrdinary),
            sid => session.Pool.Slot(sid)[10] == 152 && session.Pool.Slot(sid)[34] == 2 && (session.Pool.Slot(sid)[11] & (RawSidPool.FreeBit | RawSidPool.VoidBit)) == 0);
    }

    /// <summary>실제 제품 미션의 Gun 시작 Animation이 현재 전투 공장·미사일·포구·배리어 장치로 부착된다.</summary>
    /// <remarks>2026-12-18 2.271에서 R4-2b ArcherBindings 제품 결선과 지연 전투 훅을 실제 미션에서 확인하려고 추가했다.</remarks>
    [Fact]
    public void MissionArcherCombatBindsGunAnimationWithRealDevices()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new TransitionScene();
        var session = (HostSession)typeof(ClientHostGame).GetMethod("StartMission", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(scene.Game, ["thewarbegins", "Player", null])!;
        Assert.Same(session.Pool, session.ArcherAnimationCombat.Pool);
        Assert.NotNull(typeof(HostSession).GetField("_worldProjectileGeometry", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(session));
        Assert.NotNull(typeof(HostSession).GetField("_worldFenceTarget", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(session));
        int parent = session.BuildPlayerWorldHooks().Create!(128, 0);
        GunProcess gun = RawGunProcess.CreateGunProcess(session.PlayerProcesses, session.GunBody, (ushort)parent, session.GameAux.GunProcessTypeBox.Value)
            ?? throw new InvalidOperationException("미션 GunProcess 부착 실패");
        object logic = typeof(HostSession).GetField("_gunProcess", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(session)!;
        var hooks = (GunProcessHooks)typeof(RawGunProcess).GetField("_hooks", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(logic)!;
        int before = session.Kernel.Size();
        hooks.StartAnimation!(2, (ushort)gun.Form(), 0);
        Assert.True(session.Kernel.Size() > before);
    }

    /// <summary>실제 제품 미션의 자산 후처리·정기 상태가 현재 세션 권한·전투·FortMode·AI checking을 읽는다.</summary>
    /// <remarks>2026-12-18 2.271에서 R4-2b Gun 서버 관문의 SharedAuthority·InBattle·FortMode 결선을 실제 미션에서 확인하려고 추가했다.</remarks>
    [Fact]
    public void MissionAssetStatesShareAuthorityBattleAndFortMode()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new TransitionScene();
        var session = (HostSession)typeof(ClientHostGame).GetMethod("StartMission", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(scene.Game, ["thewarbegins", "Player", null])!;
        var assets = (AssetPostPopState)typeof(HostSession).GetField("_vortexAssetState", BindingFlags.Instance | BindingFlags.NonPublic)!
            .GetValue(session)!;
        Assert.Same(session.Gameplay.Authority, assets.SharedAuthority);
        Assert.True(assets.InBattle);
        Assert.Equal((byte)1, assets.LocalOwner);
        Assert.False(assets.FortMode);
        Assert.Equal(session.AiChecking.Read() != 0, assets.CheckingForms.IsEnabled);
        // 원문 Prepare처럼 매 프레임 현재 Player의 FortMode를 자산 후처리 상태로 옮긴다.
        session.Gameplay.Player.FortMode = true; session.ProcessTime.Value = 5;
        session.RunMissionFrame();
        Assert.True(assets.FortMode); Assert.True(session.GunState.FortMode);
        var regular = (AssetRegularState)typeof(HostSession).GetField("_daisAssetState", BindingFlags.Instance | BindingFlags.NonPublic)!
            .GetValue(session)!;
        Assert.Same(session.Gameplay.Authority, regular.SharedAuthority);
        Assert.Same(session.OwnerMode.FortBox, regular.SharedFortMode);
        Assert.Equal(session.AiChecking.Read() != 0, regular.CheckingForms.IsEnabled);
        session.OwnerMode.Fort = true; Assert.True(regular.FortModeCurrent());
        session.OwnerMode.Fort = false; Assert.False(regular.FortModeCurrent());
    }

    /// <summary>출하 요새의 TYPE156 크랩이 모두 적재되어 0x492 정기를 1초로 예약한다.</summary>
    [Theory]
    [InlineData("bc4bow_rush76", 3)]
    [InlineData("bc5walkers76", 1)]
    [InlineData("thenoose", 3)]
    public void CrabFortLoadsType156AndSchedulesRegular492(string mission, int expected)
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new TransitionScene();
        var session = (HostSession)typeof(ClientHostGame).GetMethod("StartMission", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(scene.Game, [mission, "Player", null])!;
        Assert.DoesNotContain(session.FortPopSkips, entry => entry.Contains("type=156 "));
        int[] crabs = Enumerable.Range(RawSidPool.FirstOrdinary, session.Pool.Capacity - RawSidPool.FirstOrdinary)
            .Where(sid => (session.Pool.Slot(sid)[11] & (RawSidPool.FreeBit | RawSidPool.VoidBit)) == 0
                && session.Pool.Slot(sid)[10] == 156).ToArray();
        Assert.Equal(expected, crabs.Length);
        // 적재된 일곱 크랩 모두 실제 0x492·1.0 정기가 같은 부모에 부착되어야 한다.
        foreach (int sid in crabs)
        {
            Assert.Equal(0x503f20u, BinaryPrimitives.ReadUInt32LittleEndian(session.Pool.Slot(sid)));
            RegularProcess regular = Assert.IsType<RegularProcess>(session.PlayerProcesses.FindEvent(sid, 0x492));
            Assert.Equal(0x492u, regular.Event());
            Assert.Equal(1f, regular.Payload());
            Assert.Equal(0u, regular.Count());
            Assert.Equal(session.ProcessTime.Value, regular.Time());
        }
        Assert.Equal(0u, session.PostPopDepth);
    }

    /// <summary>실제 미션의 TYPE156 크랩 0x492 정기가 위험 다리에서 자연 회피를 예약한다.</summary>
    /// <remarks>2026-12-18 2.263에서 2.260의 예약 정기·위험 다리 판정·회피 결선을 실제 0x492 프레임 실행으로 검증하려고 추가했다.</remarks>
    [Fact]
    public void CrabRegular492RunsNaturalEscapeOnDangerousBridge()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new TransitionScene();
        var session = (HostSession)typeof(ClientHostGame).GetMethod("StartMission", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(scene.Game, ["thewarbegins", "Player", null])!;
        var surface = (ClientSurfaceGlobals)typeof(ClientHostGame).GetField("_surfaceGlobals", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(scene.Game)!;
        var burning = (HostMissionBurning)typeof(ClientHostGame).GetField("_missionBurning", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(scene.Game)!;
        IReadOnlyList<OriginalTypeRecord> types = surface.Storage.Types;
        int bridgeType = checked((int)session.BridgeState.BridgeType);
        Assert.NotEqual(0u, types[bridgeType].Flags2 & 4u);
        int bridgeFrame = Enumerable.Range(0, session.WorldFrames[bridgeType].Codes.Count)
            .First(index => (session.WorldFrames[bridgeType].Codes[index].Flags & 0x20) != 0);
        // 중심 칸만 위험 다리로 두고 주변에 연결된 실제 지면을 만들어 그래프를 구성한다.
        TerrainStampHooks stamp = session.BuildTerrainStampHooks(types);
        // 중심 다리 주변의 세 줄을 돌며 지면을 배치한다.
        for (int y = 59; y <= 61; y++)
            // 중심을 뺀 주변 칸마다 실제 지면을 만든다.
            for (int x = 49; x <= 52; x++)
                if (x != 50 || y != 60) { int ground = stamp.Create!(97, 1); stamp.Pop!(ground, x, y, 0x02000061); }
        int bridge = stamp.Create!((uint)bridgeType, 1); stamp.Pop!(bridge, 50, 60, 0x02000061);
        BinaryPrimitives.WriteInt32LittleEndian(session.Pool.AllocatedBytes(bridge)[36..], bridgeFrame);
        session.RebuildWorldGraph(false);
        var world = session.BuildPlayerWorldHooks();
        int parent = world.Create!(156, 0);
        world.SetOwner!(parent, 1);
        session.SetWorldLoadingDepth(1);
        try { world.Pop!(parent, 50, 60, 9); }
        finally { session.SetWorldLoadingDepth(0); }
        RegularProcess regular = Assert.IsType<RegularProcess>(session.PlayerProcesses.FindEvent(parent, 0x492));
        session.Gameplay.Authority.Boss = true;
        Assert.Equal(bridge, surface.Storage.Hash.BorrowEntries(0)[60 * 256 + 50]);
        Assert.Equal(0x20u, RawCarrierNeedsEscape.Check(session.Pool, types, session.WorldFrames, surface.Storage.Hash.BorrowEntries(0), 50, 60));
        uint parentType = session.Pool.Slot(parent)[10];
        Assert.Equal(0x503f20u, BinaryPrimitives.ReadUInt32LittleEndian(session.Pool.Slot(parent)));
        Assert.True((types[(int)parentType].Flags2 & 0x20000u) == 0, $"type={parentType} flags2={types[(int)parentType].Flags2:x8}");
        Assert.Null(session.CurrentPathRuntime(parent));
        // 실제 프레임 시계와 Kernel을 전진시켜 예약된 0x492 정기를 실행한다.
        burning.PrepareFrame(session.ProcessTime.Value + .025, 1);
        session.AdvanceMissionFrame(.025);
        Assert.Equal(1u, regular.Count());
        RawPathRuntime runtime = Assert.IsType<RawPathRuntime>(session.CurrentPathRuntime(parent));
        Assert.Equal(1, runtime.MoveAwayDepth);
        Assert.Equal(1f, regular.Payload());
        Assert.Equal(session.ProcessTime.Value + 1.0, regular.Time(), 6);
        Assert.False(session.Gameplay.RuntimeCallActive(session));
    }

    /// <summary>실제 직접 미션 적재가 기존 파생 몸체를 사용하고 등록한 자식도 가상 삭제로 반납한다.</summary>
    [Fact]
    public void DissolvedAllianceFortPlacesAllFiftyPreviouslySkippedAssets()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new TransitionScene();
        var session = (HostSession)typeof(ClientHostGame).GetMethod("StartMission", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(scene.Game, ["dissolvedalliance", "Player", null])!;
        Assert.Empty(session.FortPopSkips);
        // 적재된 포탑의 실제 주그림·추가 그림을 연소/파편 캡처에도 같은 몸체로 전달한다.
        var burning = (HostMissionBurning)typeof(ClientHostGame).GetField("_missionBurning", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(scene.Game)!;
        // 원인 조사에서 미배치였던 실제 출하 요새의 열한 TYPE·50개를 적재 직후 확인한다.
        var expected = new Dictionary<byte, int> { [71] = 11, [75] = 2, [76] = 4, [77] = 11,
            [128] = 1, [131] = 5, [140] = 2, [142] = 5, [133] = 6, [135] = 1, [112] = 2 };
        var parents = new List<int>();
        // 같은 실제 풀에서 free/void 상태와 원래 좌표·buried 두 예약을 읽는다.
        foreach (var entry in expected)
        {
            int[] slots = Enumerable.Range(RawSidPool.FirstOrdinary, session.Pool.Capacity - RawSidPool.FirstOrdinary)
                .Where(sid => (session.Pool.Slot(sid)[11] & RawSidPool.FreeBit) == 0 && session.Pool.Slot(sid)[10] == entry.Key).ToArray();
            Assert.Equal(entry.Value, slots.Length);
            // 해당 타입의 살아 있는 객체마다 월드에 올바른 좌표로 배치됐는지 확인한다.
            foreach (int sid in slots)
            {
                ReadOnlySpan<byte> raw = session.Pool.Slot(sid); Assert.Equal(0, raw[11] & RawSidPool.VoidBit);
                Assert.True(BinaryPrimitives.ReadSingleLittleEndian(raw[14..]) > 0);
                Assert.True(BinaryPrimitives.ReadSingleLittleEndian(raw[18..]) > 0);
                if (entry.Key is 71 or 131)
                {
                    ConstructionVisualImage image = burning.Capture.Capture(sid);
                    Assert.Contains(image.Pixels, pixel => pixel != 255);
                }
                if (entry.Key == 112)
                {
                    Assert.Equal(0f, Assert.IsType<RegularProcess>(session.PlayerProcesses.FindEvent(sid, 0)).Payload());
                    Assert.Equal(.01f, Assert.IsType<RegularProcess>(session.PlayerProcesses.FindEvent(sid, 1)).Payload());
                    parents.Add(sid);
                }
                if (entry.Key == 131) parents.Add(sid);
            }
        }
        Assert.Equal(50, expected.Values.Sum());
        // 파편 캡처도 실제 표시 장치의 현재 카메라·viewport를 빌리도록 첫 표시 위치를 준비한다.
        burning.BindCurrentView(new(80, 30, 1024, 672));
        // 적재로 새로 등록된 총·buried의 자식을 실제 가상 삭제가 모두 회수해야 한다.
        foreach (int sid in parents)
        {
            session.DestroyWorldObject(sid, 0);
            Assert.NotEqual(0, session.Pool.Slot(sid)[11] & RawSidPool.FreeBit);
            Assert.Null(session.PlayerProcesses.FindEvent(sid, 0)); Assert.Null(session.PlayerProcesses.FindEvent(sid, 1));
        }
    }

    /// <summary>실제 Game의 메뉴 입력·문자열 고리·설정·자산을 빌려 미션 전환 소비를 묶는다.</summary>
    private sealed class TransitionScene : IDisposable
    {
        /// <summary>검사 중인 실제 Game이다.</summary>
        public ClientHostGame Game { get; }

        /// <summary>같은 Game의 실제 메뉴 입력 분배기다.</summary>
        public HostMenuInput MenuInput { get; }

        /// <summary>실제 입력 큐다.</summary>
        public InputQueue Input { get; } = new();

        /// <summary>실제 문자열 고리다.</summary>
        public ScriptStringRing Strings { get; }

        /// <summary>격리 작업본이다.</summary>
        public EditorTempRoot Temp { get; }

        /// <summary>실제 시작 설정·파일 namespace다. 합성 대본 경로 계산에 쓴다.</summary>
        public HostStartupScene Startup { get; }

        /// <summary>메뉴 객체 부착이 제품과 같은 풀의 폼(TYPE 3)을 만들게 잇는다. 월드를 적재한 뒤 객체 메뉴를 열기 전에 부른다.</summary>
        /// <remarks>2026-12-25 DN 2.472에서 추가했다. 객체 메뉴가 화면에만 붙던 결함을 고치면서 시험 장면에도 같은 연결이 필요해졌다.</remarks>
        public void BindObjectForms()
        {
            // 게임의 HTML 메뉴에 표면 저장소의 Gump Form을 연결한다.
            object Raw(string name) => typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(Game)!;
            ((HostHtmlMenus)Raw("_htmlMenus")).BindObjectForms(((ClientSurfaceGlobals)Raw("_surfaceGlobals")).Storage.GumpForms());
        }

        /// <summary>실제 데이터와 자산으로 Game을 조립한다(State7 앞부분까지 도는 전체 장치).</summary>
        /// <param name="isolateUserData">참이면 사용자 데이터 경로도 이 장면의 임시 루트로 격리한다.</param>
        public TransitionScene(bool isolateUserData = false, params string[] options)
        {
            Temp = new EditorTempRoot(isolateUserData);
            var startup = new HostStartupScene(GameDataLocator.FindDataDirectory()!);
            Startup = startup;
            var screen = new Screen(1024, 768);
            Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet));
            startup.Draw(screen);
            Game = new ClientHostGame(new HostFrameDriver(screen, Input), HostOptions.Parse(options), startup);
            // 게임의 비공개 필드를 읽는다.
            T Field<T>(string name) where T : class => (T)typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(Game)!;
            // 게임의 비공개 필드에 값을 넣는다.
            void Set(string name, object value) => typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(Game, value);
            // 게임의 비공개 초기화 메서드를 이름으로 부른다.
            void Init(string name) => typeof(ClientHostGame).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(Game, null);
            Init("PrepareNativeAssetTables");
            var menu = new HostMainMenu(startup, screen, new() { Now = () => 1, Poll = _ => default, Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0 });
            Set("_mainMenu", menu);
            Strings = Field<ScriptStringRing>("_scriptStrings");
            var windows = new HostHtmlWindows(menu, Input, () => 1, _ => { });
            windows.BindParser(startup, raw => ScriptCommand.QueueScriptCommand(raw, Input, Strings, new() { Lookup = DialogScriptCommands.Lookup, Unknown = _ => { } }));
            var text = new HostHtmlText(menu, windows, screen, _ => default, (_, _) => { }, _ => { }, _ => { });
            text.Bind(windows);
            var menus = new HostHtmlMenus(menu, windows, text, startup, screen, (_, _) => { });
            var factory = new HostHtmlFactory(menu, windows, menus, startup, screen, Input, Strings, () => 1, _ => 0, _ => { });
            Set("_htmlWindows", windows);
            Set("_htmlText", text);
            Set("_htmlMenus", menus);
            Set("_htmlFactory", factory);
            menus.BindInput(Input, _ => { }, (_, _) => { });
            MenuInput = new HostMenuInput(menu, windows, factory, Input, Strings, () => { }, _ => { });
            Set("_menuInput", MenuInput);
            Init("InitializeNativeWarningMessages");
            var surface = Field<ClientSurfaceGlobals>("_surfaceGlobals");
            var colors = Game.ColorSortInput;
            colors.CaptureWithPrimary(screen.LogicalPalette, new byte[0x3800]);
            colors.OwnerTables.Initialize(colors.Primary, surface.Storage.Types.Count, 82, new());
            colors.Rebuild(0);
            Set("_textEntry", new HostTextEntry(menu, windows, text, screen, () => 1, (_, _) => { }));
            Init("InitializeNativeChatEditing");
            Init("InitializeNativeChatGeometry");
            Game.BindNativeMapView(() => menu.CurrentMapView);
            Init("PrepareNativeRenderer");
            Init("InitializeNativeGumpForms");
            Init("InitializeNativeTextPictures");
            Init("InitializeNativeProductionContext");
            Init("InitializeNativeChatWindows");
            Init("InitializeNativeMinimap");
            Init("InitializeNativeHudDock");
            Init("InitializeNativeUberRoot");
            Init("InstallClientPacketDispatch");
            Init("InitializeNativeObjectHints");
            Init("InitializeNativeFloatingSp");
            var resources = Field<ClientStateResources>("_stateResources");
            var audio = new HostMissionAudio(startup, () => 1, resources.Music);
            audio.PushMute();
            Set("_missionAudio", audio);
            Init("BindNativeSceneMusic");
            var workspace = new EditorCatalogWorkspace(new GameFileSystem(Temp.Source, []), Temp.Work);
            var editor = new HostEditorSelection(startup, Strings, _ => { }, workspace: workspace, sharedTemplates: resources.Templates, fortNames: resources.FortNames);
            Set("_editor", editor);
            var gameplay = Field<ClientGameplayGlobals>("_gameplay");
            ClientPlayerRuntime.Initialize(gameplay);
            gameplay.Player.BattleOwner = 1;
            gameplay.Player.TemplateOwner = 1;
            gameplay.Player.PlayerKnown = 1;
            Game.BindNativeGuideCommands();
        }

        /// <summary>소유자1~8의 SP에 서로 다른 0이 아닌 값을 심는다.</summary>
        public void SeedSp()
        {
            // 게임의 비공개 필드를 읽는다.
            T Field<T>(string name) where T : class => (T)typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(Game)!;
            var sp = Field<ClientSpGlobals>("_spGlobals");
            // 소유자 1~8에게 구별되는 SP 값을 미리 넣는다.
            for (uint owner = 1; owner <= 8; owner++) sp.Store.Set(owner, BitConverter.SingleToUInt32Bits(1000f + owner));
        }

        /// <summary>소유자1~8의 현재 SP 비트를 읽는다.</summary>
        public uint[] ReadSp()
        {
            // 게임의 비공개 필드를 읽는다.
            T Field<T>(string name) where T : class => (T)typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(Game)!;
            var sp = Field<ClientSpGlobals>("_spGlobals");
            var values = new uint[9];
            // 소유자 1~8의 현재 SP 비트를 차례로 읽어 담는다.
            for (uint owner = 1; owner <= 8; owner++) values[owner] = sp.Store.Get(owner);
            return values;
        }

        /// <summary>제품의 실제 프레임 입력 위치만 호출한다.</summary>
        public void Frame()
        {
            typeof(ClientHostGame).GetMethod("PrepareNativeFrameInput", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(Game, null);
        }

        /// <summary>실제 Game을 반납한다.</summary>
        public void Dispose()
        {
            Game.Dispose();
            Temp.Dispose();
        }
    }

    /// <summary>실제 Game의 메뉴 입력·문자열 고리·설정·자산을 빌려 전환 계약 위반을 묶는다.</summary>
    private sealed class MinimalScene : IDisposable
    {
        /// <summary>검사 중인 실제 Game이다.</summary>
        public ClientHostGame Game { get; }

        /// <summary>같은 Game의 실제 메뉴 입력 분배기다.</summary>
        public HostMenuInput MenuInput { get; }

        /// <summary>실제 입력 큐다.</summary>
        public InputQueue Input { get; } = new();

        /// <summary>실제 문자열 고리다.</summary>
        public ScriptStringRing Strings { get; }

        /// <summary>실제 데이터와 자산으로 Game을 조립하고 Guide 명령을 묶는다.</summary>
        public MinimalScene()
        {
            var startup = new HostStartupScene(GameDataLocator.FindDataDirectory()!);
            var screen = new Screen(1024, 768);
            Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet));
            startup.Draw(screen);
            Game = new ClientHostGame(new HostFrameDriver(screen, Input), HostOptions.Parse([]), startup);
            // 게임의 비공개 필드를 읽는다.
            T Field<T>(string name) where T : class => (T)typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(Game)!;
            // 게임의 비공개 필드에 값을 넣는다.
            void Set(string name, object value) => typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(Game, value);
            // 게임의 비공개 초기화 메서드를 이름으로 부른다.
            void Init(string name) => typeof(ClientHostGame).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(Game, null);
            Init("PrepareNativeAssetTables");
            Strings = Field<ScriptStringRing>("_scriptStrings");
            var menu = new HostMainMenu(startup, screen, new() { Now = () => 1, Poll = _ => default, Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0 });
            Set("_mainMenu", menu);
            var windows = new HostHtmlWindows(menu, Input, () => 1, _ => { });
            windows.BindParser(startup, raw => ScriptCommand.QueueScriptCommand(raw, Input, Strings, new() { Lookup = DialogScriptCommands.Lookup, Unknown = _ => { } }));
            var text = new HostHtmlText(menu, windows, screen, _ => default, (_, _) => { }, _ => { }, _ => { });
            text.Bind(windows);
            var menus = new HostHtmlMenus(menu, windows, text, startup, screen, (_, _) => { });
            var factory = new HostHtmlFactory(menu, windows, menus, startup, screen, Input, Strings, () => 1, _ => 0, _ => { });
            Set("_htmlWindows", windows);
            Set("_htmlText", text);
            Set("_htmlMenus", menus);
            Set("_htmlFactory", factory);
            menus.BindInput(Input, _ => { }, (_, _) => { });
            MenuInput = new HostMenuInput(menu, windows, factory, Input, Strings, () => { }, _ => { });
            Set("_menuInput", MenuInput);
            Game.BindNativeGuideCommands();
        }

        /// <summary>실제 Game을 반납한다.</summary>
        public void Dispose() => Game.Dispose();
    }

    /// <summary>실제 프레임이 LoadMissionFort 전환을 다음 루프에 소비해 State7 부모·월드 설치·Start까지 잇는다.</summary>
    /// <remarks>
    /// 사용법은 실제 메뉴 입력 분배 뒤 프레임 입력만 호출한다. 원문 `UberGump::LoadMissionWorld`의 10.78 분기 중
    /// 요청 확인·next7→current7 확정·State7 앞부분·이전 Session 부재 관문·월드 본체 설치와 단계 3 Start의
    /// 개시·로딩 공개·순번 전진을 실제 Game 장치로 확인한다. BC1Menu에는 "init" 안내 섹션이 없어 TellGlobal이
    /// 조용히 넘어가 같은 프레임에 Start와 단계 4의 실제 프레임까지 돈다.
    /// </remarks>
    [Fact]
    public void RealFrameConsumesLoadMissionFortThroughState7Parent()
    {
        if (!OperatingSystem.IsWindows())
            return;
        using var scene = new TransitionScene();
        var game = scene.Game;
        // 게임의 비공개 필드를 리플렉션으로 읽는다.
        T Field<T>(string name) where T : class => (T)typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game)!;
        // 게임 객체의 비공개 필드 값을 이름으로 읽어 형 변환 없이 돌려준다.
        object? Raw(string name) => typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game);
        var local = Field<ClientLocalStateGlobals>("_localState");
        Assert.True(MissionGuideInput.QueueControlAction("missionbegin", "BC1Menu", scene.Input, scene.Strings));
        Assert.False(scene.MenuInput.Dispatch(scene.Input.Pop(false)));
        scene.SeedSp();
        // 첫 프레임: 전환 큐가 비어 조용히 넘기고 단계 0 First가 진행 요청 비트만 켠다.
        scene.Frame();
        GuideMissionOwner owner = (GuideMissionOwner)typeof(ClientHostGame).GetField("_nativeGuideOwner", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game)!;
        Assert.Equal(0u, owner.Runtime!.State.Sequence);
        Assert.Equal(1u, owner.Runtime.State.Flags);
        Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(local.State.Next.Span));
        // 둘째 프레임: 단계 1 Init이 Fort 요청·실제 next7·Zone 순번·전환 큐를 예약하고 대기 관문이 다음 전진을 막는다.
        scene.Frame();
        Assert.Equal(1u, owner.Runtime.State.Sequence);
        Assert.Equal(7u, BinaryPrimitives.ReadUInt32LittleEndian(local.State.Next.Span));
        Assert.True(Field<ClientStateTransitionQueue>("_nativeTransitions").Pending);
        // 셋째 프레임: 전환을 다음 루프에 소비해 next7을 확정하고 State7 앞부분 뒤 월드 본체를 설치한다.
        // 이어서 단계 2 TellGlobal("init" 섹션이 없어 조용히 넘김)과 단계 3 Start가 같은 프레임에 돌고,
        // 단계 4의 실제 프레임도 예외 없이 진행한다.
        scene.Frame();
        Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(local.State.Next.Span));
        Assert.Equal(7u, BinaryPrimitives.ReadUInt32LittleEndian(local.State.Current.Span));
        Assert.False(Field<ClientStateTransitionQueue>("_nativeTransitions").Pending);
        // State7 앞부분의 정리(Cleanup)가 같은 경로로 소유자1~8의 SP를 썼다.
        uint[] after = scene.ReadSp();
        // 소유자 1~8의 SP가 미션 시작 정리에서 다시 쓰였는지 확인한다.
        for (uint o = 1; o <= 8; o++)
            Assert.NotEqual(BitConverter.SingleToUInt32Bits(1000f + o), after[o]);
        // 설치된 월드 본체가 현재 Session·Runtime으로 살아 있고 Start가 공개·시작 표식을 남겼다.
        Assert.NotNull(Raw("_missionSession"));
        Assert.NotNull(Raw("_missionRuntime"));
        Assert.False(game.NativeLoadingActive);
        Assert.Equal(1u, owner.Runtime.Gate.Started);
        Assert.True(((HostSession)Raw("_missionSession")!).AiFrameStarted);
        Assert.Equal(4u, owner.Runtime.State.Sequence);
        // Start의 대본 개시 효과가 같은 Guide 전역에 닿았다(BC1Menu 대본 값).
        Assert.Equal(1, owner.StartGlobals.Aux.AllowAnyCapture);
        Assert.Equal(1u, owner.StartGlobals.Aux.OrdinaryGeysers);
    }

    /// <summary>Fort 요청 없이 미션 월드 부모를 단독 호출하면 원문 계약 위반으로 실패한다.</summary>
    [Fact]
    public void StandaloneMissionWorldWithoutFortRequestFails()
    {
        if (!OperatingSystem.IsWindows())
            return;
        using var scene = new MinimalScene();
        var game = scene.Game;
        Assert.True(MissionGuideInput.QueueControlAction("missionbegin", "BC1Menu", scene.Input, scene.Strings));
        Assert.False(scene.MenuInput.Dispatch(scene.Input.Pop(false)));
        var missing = Assert.Throws<InvalidOperationException>(() => game.LoadOwnedNativeMissionWorld("BC1Menu"));
        Assert.Contains("Fort 요청 선행 필요", missing.Message);
    }

    /// <summary>실제 메뉴 Begin(비튜토리얼)이 예고한 전환을 다음 루프에 소비해 같은 부모·본체로 설치하고 공개한다.</summary>
    /// <remarks>
    /// 사용법은 실제 메뉴 입력 분배 뒤 프레임 입력만 호출한다. 비튜토리얼 미션은 단계 반복을 타지 않으므로
    /// Create 직후 `LoadMissionWorld` 전환을 예고하고, 다음 루프에서 요청 즉시 작성·next7 확정·State7 앞부분·
    /// 이전 Session 부재 관문·월드 본체 설치·로딩 공개까지 같은 부모로 잇는다. 단계 Start는 거치지 않는다.
    /// </remarks>
    [Fact]
    public void RealFrameInstallsBattleMissionThroughSameParent()
    {
        if (!OperatingSystem.IsWindows())
            return;
        using var scene = new TransitionScene();
        var game = scene.Game;
        // 게임의 비공개 필드를 리플렉션으로 읽는다.
        T Field<T>(string name) where T : class => (T)typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game)!;
        // 게임 객체의 비공개 필드 값을 이름으로 읽어 형 변환 없이 돌려준다.
        object? Raw(string name) => typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game);
        var local = Field<ClientLocalStateGlobals>("_localState");
        // 합성 전투형 대본으로 Begin한다. 출하 자료에는 비튜토리얼 미션이 없으므로 전환 예고·설치를 검증한다.
        // 대본은 전투 형식·BC1Menu 요새 지정이며 요새 파일은 실제 자료를 쓴다.
        string battlePath = scene.Startup.Configuration.PathSpec("missionSpec", "testbattle");
        byte[] battleBytes = System.Text.Encoding.Latin1.GetBytes("[Header]\r\nmissiontype=\"battle\"\r\nloadFort=\"BC1Menu\"\r\nmystartmoney=0\r\nmyTech=\"\"\r\n[END]\r\n");
        GuideMissionOwner beginOwner = (GuideMissionOwner)typeof(ClientHostGame).GetField("_nativeGuideOwner", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game)!;
        beginOwner.Begin("testbattle", 0, 0, path => string.Equals(path, battlePath, System.StringComparison.Ordinal) ? battleBytes : scene.Startup.Files.TryReadAllBytes(path));
        // Create 직후 비튜토리얼 전환이 예고된다. 단계는 돌지 않는다.
        Assert.True(Field<ClientStateTransitionQueue>("_nativeTransitions").Pending);
        GuideMissionOwner owner = beginOwner;
        Assert.NotNull(owner.Runtime);
        Assert.False(owner.Runtime.Guided);
        Assert.Equal(0u, owner.Runtime.State.Sequence);
        scene.SeedSp();
        // 다음 프레임: 전환을 소비해 요청 즉시 작성·next7 확정·State7 앞부분·본체 설치·로딩 공개까지 잇는다.
        scene.Frame();
        Assert.False(Field<ClientStateTransitionQueue>("_nativeTransitions").Pending);
        Assert.NotNull(Field<MissionFortLoadRequest>("_nativeGuideFortRequest"));
        Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(local.State.Next.Span));
        Assert.Equal(7u, BinaryPrimitives.ReadUInt32LittleEndian(local.State.Current.Span));
        uint[] after = scene.ReadSp();
        // State7 진입 뒤 소유자 1~8의 SP가 초기 시험값과 달라졌는지 확인한다.
        for (uint o = 1; o <= 8; o++)
            Assert.NotEqual(BitConverter.SingleToUInt32Bits(1000f + o), after[o]);
        Assert.NotNull(Raw("_missionSession"));
        Assert.NotNull(Raw("_missionRuntime"));
        Assert.False(game.NativeLoadingActive);
        Assert.Equal(0u, owner.Runtime.Gate.Started);
        // 비튜토리얼 메뉴 미션은 단계 Start 없이 월드 공개로 AI 프레임이 허용된다.
        Assert.True(((HostSession)Raw("_missionSession")!).AiFrameStarted);
        Assert.Equal(0u, owner.Runtime.State.Sequence);
    }

    /// <summary>메뉴 경로 미션의 서버 요청(시설 업그레이드 58h)이 다음 프레임의 로컬 분배를 거쳐 실제 수신 본체에 닿는다.</summary>
    /// <remarks>
    /// 2026-12-19 2.287에서 채널9 요청이 상대 연결이 없어 버려지던 결함을 고정하려고 추가했다.
    /// 요청 때의 사건4 예약 뒤 수신 본체가 사건3을 예약해야 배송된 것이다.
    /// </remarks>
    [Fact]
    public void MenuMissionServerRequestReachesReceiver()
    {
        if (!OperatingSystem.IsWindows())
            return;
        using var scene = new TransitionScene();
        var game = scene.Game;
        // 게임 객체의 비공개 필드 값을 이름으로 읽어 형 변환 없이 돌려준다.
        object? Raw(string name) => typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game);
        Assert.True(MissionGuideInput.QueueControlAction("missionbegin", "savetheisland", scene.Input, scene.Strings));
        Assert.False(scene.MenuInput.Dispatch(scene.Input.Pop(false)));
        // 안내 단계와 월드 설치가 끝날 때까지 실제 프레임을 돌린다.
        for (int frame = 0; frame < 6; frame++) scene.Frame();
        var session = (HostSession)Raw("_missionSession")!;
        var types = ((ClientSurfaceGlobals)Raw("_surfaceGlobals")!).Storage.Types;
        int factory = Enumerable.Range(RawSidPool.FirstOrdinary, session.Pool.Capacity - RawSidPool.FirstOrdinary).First(sid =>
        {
            ReadOnlySpan<byte> raw = session.Pool.Slot(sid);
            return (raw[11] & (RawSidPool.FreeBit | RawSidPool.DeadBit | RawSidPool.VoidBit)) == 0 && raw[10] < types.Count && (types[raw[10]].Flags2 & 0x4000u) != 0;
        });
        session.WorldFactoryUpgradeCommand.Request(factory);
        Assert.True(session.PendingLocalMissionRequests > 0);
        Assert.Null(session.PlayerProcesses.FindEvent(factory, 3));
        scene.Frame();
        Assert.Equal(0, session.PendingLocalMissionRequests);
        Assert.NotNull(session.PlayerProcesses.FindEvent(factory, 3));
    }

    /// <summary>실제 미션에서 Players 메뉴의 All 항목 정적 토큰이 확인 창을 열고, 확정이 전액을 AI 지갑에 넣는다.</summary>
    /// <remarks>
    /// 2026-12-19 2.292에서 DN-SENDALL-1로 추가했다. 웹판의 All 무동작 원인은 정적 토큰 0x005cad98을
    /// 문자열 고리에서만 찾던 것이어서, 같은 토큰 해석과 AI 수신을 실제 세션 장치로 고정한다.
    /// </remarks>
    [Fact]
    public void MissionSendAllReachesAiWallet()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new TransitionScene();
        var game = scene.Game;
        // 게임의 비공개 필드를 리플렉션으로 읽는다.
        T Field<T>(string name) where T : class => (T)typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game)!;
        var session = (HostSession)typeof(ClientHostGame).GetMethod("StartMission", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(game, ["bc2bridging76", "Player", null])!;
        // 시험 미션에서 검사하는 AI 플레이어 번호다.
        const int aiOwner = 2;
        uint local = session.MissionPlayer.BattleOwner;
        session.Sp.Set(local, BitConverter.SingleToUInt32Bits(1234.75f));
        // AI 지갑은 AI 플레이어 기록이 가리키는 뇌 본체의 0x2d8 DWORD다.
        int Wallet()
        {
            uint brain = BinaryPrimitives.ReadUInt32LittleEndian(session.PlayerRecords.AsSpan(aiOwner * 180 + 0xb0, 4));
            Assert.NotEqual(0u, brain);
            // 빌린 현재 Runtime은 읽은 즉시 반납해야 Game을 닫을 수 있다.
            AiWalletMemoryAccess access = session.BorrowAiWalletMemory();
            try { return BinaryPrimitives.ReadInt32LittleEndian(access.Memory!.Bytes(brain).AsSpan(0x2d8, 4)); }
            finally { RawRuntimePin.Release(access.Owner); }
        }
        // 메뉴가 작성한 정적 버퍼의 토큰이 Tell 명령에 실려 온다.
        var state = Field<PlayerMenuState>("_nativePlayerMenuState");
        state.SendMission.AsSpan().Clear();
        "asksend(2)"u8.CopyTo(state.SendMission);
        scene.MenuInput.StaticTellText = state.ResolveText;
        var windows = Field<HostHtmlWindows>("_htmlWindows");
        uint serial = windows.State.CreatedSerial;
        Assert.False(scene.MenuInput.Dispatch(new InputEvent(0x02000095, 0, unchecked((int)state.MissionTextToken))));
        Assert.NotEqual(serial, windows.State.CreatedSerial);
        // 확인 창의 Yes 단추와 같은 명령을 실행한다.
        int before = Wallet();
        Assert.True(game.DispatchNativePlayerSendMoneyCommand(new InputEvent(PlayerSendMoneyInput.SendConfirmAllCommand, 0, aiOwner)));
        Assert.Equal(0.75f, BitConverter.UInt32BitsToSingle(session.Sp.Get(local)));
        Assert.Equal(before + 1234, Wallet());
    }

    /// <summary>개발용 직접 진입 미션을 AI 시작 상태로 만들고 화면 영역을 묶어 고정 0.05초 간격 프레임을 돌린다.</summary>
    /// <remarks>2026-12-19 2.293에서 장시간 AI 배치·비행장 검사용으로 추가했다.</remarks>
    /// <param name="scene">검사 중인 실제 Game 장면이다.</param>
    /// <param name="mission">진입할 미션 이름이다.</param>
    /// <param name="frames">돌릴 프레임 수다.</param>
    /// <param name="placed">새로 생긴 소유자 2~8의 실제 객체를 받는다.</param>
    private static HostSession RunLiveMission(TransitionScene scene, string mission, int frames, Action<HostSession, int> placed)
    {
        var session = (HostSession)typeof(ClientHostGame).GetMethod("StartMission", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(scene.Game, [mission, "Player", null])!;
        session.BindAiStarted(() => true);
        object burning = typeof(ClientHostGame).GetField("_missionBurning", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(scene.Game)!;
        burning.GetType().GetMethod("BindCurrentView")!.Invoke(burning, [new Netstorm.Core.Display.DisplayRect(0, 0, 1024, 768)]);
        // 슬롯이 비어 있지도 VOID 상태도 아닌 살아 있는 객체인지 돌려준다.
        bool Live(int sid) => (session.Pool.Slot(sid)[11] & (RawSidPool.FreeBit | RawSidPool.VoidBit)) == 0;
        var seen = new HashSet<int>();
        // 시작 때 이미 있는 객체는 AI 배치로 세지 않는다.
        for (int sid = RawSidPool.FirstOrdinary; sid < session.Pool.Capacity; sid++) if (Live(sid)) seen.Add(sid);
        // 지정한 프레임 수만큼 게임 시간을 0.05초씩 진행한다.
        for (int frame = 0; frame < frames; frame++)
        {
            session.ProcessTime.Value = frame * 0.05;
            session.RunMissionFrame();
            // 매 프레임 모든 객체 슬롯을 살펴 새로 생긴 AI 배치 객체를 알린다.
            for (int sid = RawSidPool.FirstOrdinary; sid < session.Pool.Capacity; sid++)
            {
                if (!Live(sid)) { seen.Remove(sid); continue; }
                // 내용물(type 6)은 월드 배치가 아니다.
                if (seen.Add(sid) && session.Pool.Slot(sid)[34] is >= 2 and <= 8 && session.Pool.Slot(sid)[10] != 6) placed(session, sid);
            }
        }

        return session;
    }

    /// <summary>실제 AI 프레임이 새로 놓은 객체는 모두 그 자리의 에너지 공급을 받는다.</summary>
    /// <remarks>2026-12-19 2.293에서 DN-AIPOW-1b용으로 추가했다. 에너지 요구가 있는 배치가 한 번 이상 나오는 미션을 쓴다.</remarks>
    [Theory]
    [InlineData("masterofwhirligigs", 3000)]
    [InlineData("breakingthrough", 24000)]
    public void LiveAiPlacementsAreAllPowered(string mission, int frames)
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new TransitionScene();
        var unpowered = new List<string>();
        int demanding = 0;
        RunLiveMission(scene, mission, frames, (session, sid) =>
        {
            ReadOnlySpan<byte> slot = session.Pool.Slot(sid);
            float x = BinaryPrimitives.ReadSingleLittleEndian(slot[14..]), y = BinaryPrimitives.ReadSingleLittleEndian(slot[18..]);
            if (session.EnergySupply.Evaluate(x, y, slot[10], slot[34], out _) == 0) unpowered.Add($"type{slot[10]} owner{slot[34]} ({x},{y})");
            // 공급원이 없는 먼 점에서 거부되는 TYPE은 에너지 요구가 있다.
            if (session.EnergySupply.Evaluate(1f, 1f, slot[10], slot[34], out _) == 0) demanding++;
        });
        Assert.Empty(unpowered);
        Assert.True(demanding > 0, "에너지 요구가 있는 AI 배치가 없어 검사가 비었다");
    }

    /// <summary>실제 세션의 공급 판정은 공급원이 생기면 참, 사라지면 거짓으로 바뀐다.</summary>
    /// <remarks>2026-12-19 2.293에서 cpppj CampaignSession_AiEnergyReportProviderLifecycle에 대응해 추가했다.</remarks>
    [Fact]
    public void SessionEnergyFollowsProviderLifetime()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new TransitionScene();
        var session = (HostSession)typeof(ClientHostGame).GetMethod("StartMission", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(scene.Game, ["thewarbegins", "Player", null])!;
        // 에너지 시험에 쓰는 소비 타입, 생산 타입, 소유자 번호다.
        const byte consumer = 128, generator = 75, owner = 2;
        // 에너지 시험에서 객체를 놓고 조회하는 맵 좌표다.
        const float x = 20f, y = 20f;
        Assert.Equal(0u, session.EnergySupply.Evaluate(x, y, consumer, owner, out _));
        int source = session.BuildPlayerWorldHooks().Create!(generator, 0);
        session.Pool.AllocatedBytes(source)[34] = owner;
        session.PopWorldObject(source, x + 8f, y, 0);
        Assert.NotEqual(0u, session.EnergySupply.Evaluate(x, y, consumer, owner, out _));
        session.DestroyWorldObject(source, 0);
        Assert.Equal(0u, session.EnergySupply.Evaluate(x, y, consumer, owner, out _));
    }

    /// <summary>골렘이 캐 온 수정은 소유자의 SP로 더해진다.</summary>
    /// <remarks>2026-12-19 2.307에서 추가했다. 내용물 삭제의 수입 처리를 건너뛰어 채집해도 SP가 늘지 않던 것을 고정한다.</remarks>
    [Fact]
    public void LiveHarvestAddsStormPower()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new TransitionScene();
        var session = (HostSession)typeof(ClientHostGame).GetMethod("StartMission", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(scene.Game, ["thewarbegins", "Player", (uint?)1u])!;
        session.BindAiStarted(() => true);
        object burning = typeof(ClientHostGame).GetField("_missionBurning", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(scene.Game)!;
        burning.GetType().GetMethod("BindCurrentView")!.Invoke(burning, [new Netstorm.Core.Display.DisplayRect(0, 0, 1024, 768)]);
        float start = BitConverter.UInt32BitsToSingle(session.Sp.Get(2));
        // 골렘 생산·왕복 두 번이면 수입이 생기는 시간을 진행한다.
        for (int frame = 0; frame < 3000; frame++)
        {
            session.ProcessTime.Value = frame * 0.05;
            scene.Frame();
            session.RunMissionFrame();
        }
        Assert.True(BitConverter.UInt32BitsToSingle(session.Sp.Get(2)) > start, "채집 뒤에도 적 SP가 늘지 않음");
    }

    /// <summary>아군 인공지능(데모)이 놓은 골렘은 건설 운반을 받아 완성되고 수정을 캐 온다.</summary>
    /// <remarks>2026-12-19 2.308에서 추가했다. 로컬 건설자 이동 플래그가 통지에 전달되지 않아 아군 AI의 건설이 끝나지 않던 것을 고정한다.</remarks>
    [Fact]
    public void LocalAiConstructionCompletesAndHarvests()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new TransitionScene();
        var session = (HostSession)typeof(ClientHostGame).GetMethod("StartMission", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(scene.Game, ["thewarbegins", "Player", (uint?)1u])!;
        session.BindAiStarted(() => true);
        object burning = typeof(ClientHostGame).GetField("_missionBurning", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(scene.Game)!;
        burning.GetType().GetMethod("BindCurrentView")!.Invoke(burning, [new Netstorm.Core.Display.DisplayRect(0, 0, 1024, 768)]);
        var types = ((ClientSurfaceGlobals)typeof(ClientHostGame).GetField("_surfaceGlobals", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(scene.Game)!).Storage.Types;
        float previous = BitConverter.UInt32BitsToSingle(session.Sp.Get(1));
        bool earned = false;
        // 생산 화면의 유휴 갱신을 함께 돌려 로컬 AI가 전개할 생산 항목을 만든다.
        for (int frame = 0; frame < 6000; frame++)
        {
            session.ProcessTime.Value = frame * 0.05;
            scene.Frame();
            session.RunMissionFrame();
            _ = session.UpdateProductionContents();
            // AI는 수입을 곧 쓰므로 한 번이라도 늘었는지를 본다.
            float current = BitConverter.UInt32BitsToSingle(session.Sp.Get(1));
            earned |= current > previous;
            previous = current;
        }
        bool golem = Enumerable.Range(RawSidPool.FirstOrdinary, session.Pool.Capacity - RawSidPool.FirstOrdinary)
            .Any(sid => (session.Pool.Slot(sid)[11] & (RawSidPool.FreeBit | RawSidPool.VoidBit)) == 0 && session.Pool.Slot(sid)[34] == 1
                && types[session.Pool.Slot(sid)[10]].Name == "sunWalker" && (session.Pool.Slot(sid)[40] & 1) == 0);
        Assert.True(golem, "아군 골렘이 완성되지 않음");
        Assert.True(earned, "아군 SP가 늘지 않음");
    }

    /// <summary>아군 AI는 한 번 전개한 항목의 재충전 뒤 발전기·대포를 더 전개한다.</summary>
    /// <remarks>2026-12-19 2.309에서 추가했다. 내용물 재충전 정기가 처리되지 않아 AI가 골렘 1기 뒤로 아무것도 만들지 못했고,
    /// 비행 유닛이 죽으면 비행장 재배치에서 종료되던 것을 함께 고정한다.</remarks>
    [Fact]
    public void LocalAiBuildsDefencesAfterRecharge()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new TransitionScene();
        var session = (HostSession)typeof(ClientHostGame).GetMethod("StartMission", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(scene.Game, ["thewarbegins", "Player", (uint?)1u])!;
        session.BindAiStarted(() => true);
        object burning = typeof(ClientHostGame).GetField("_missionBurning", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(scene.Game)!;
        burning.GetType().GetMethod("BindCurrentView")!.Invoke(burning, [new Netstorm.Core.Display.DisplayRect(0, 0, 1024, 768)]);
        var types = ((ClientSurfaceGlobals)typeof(ClientHostGame).GetField("_surfaceGlobals", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(scene.Game)!).Storage.Types;
        var built = new Dictionary<int, string>();
        // 재충전과 전투를 포함하는 시간 동안 로컬 AI의 발전기·대포·비행장을 찾는다.
        for (int frame = 0; frame < 16000; frame++)
        {
            session.ProcessTime.Value = frame * 0.05;
            session.SetMissionFrameDelta(0.05f);
            scene.Frame();
            session.RunMissionFrame();
            _ = session.UpdateProductionContents();
            if (frame % 100 != 0) continue;
            // 매 프레임 모든 객체 슬롯을 살펴 새로 생긴 AI 배치 객체를 알린다.
            for (int sid = RawSidPool.FirstOrdinary; sid < session.Pool.Capacity; sid++)
            {
                if ((session.Pool.Slot(sid)[11] & (RawSidPool.FreeBit | RawSidPool.VoidBit)) != 0 || session.Pool.Slot(sid)[34] != 1) continue;
                string name = types[session.Pool.Slot(sid)[10]].Name;
                if (name is "rainBattery" or "sunAviary" or "sunCannon") built[sid] = name;
            }
        }
        // 재충전이 없으면 종류마다 한 번만 전개할 수 있다.
        Assert.True(built.Values.GroupBy(name => name).Any(group => group.Count() > 1),
            "같은 발전기·대포를 두 번 이상 전개하지 못함: " + string.Join(",", built.Values));
    }

    /// <summary>레벨이 붙는 객체(워크샾)의 이름은 현재 레벨을 읽어 만든다.</summary>
    /// <remarks>2026-12-19 2.310에서 추가했다. 레벨 조회가 없어 AI 사제가 이동하며 이름을 기록할 때 종료하던 것을 고정한다.</remarks>
    [Fact]
    public void WorkshopNameIncludesItsLevel()
    {
        using var scene = new TransitionScene();
        // 게임 객체의 비공개 필드 값을 이름으로 읽어 돌려준다.
        object? Raw(string field) => typeof(ClientHostGame).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(scene.Game);
        Assert.True(Netstorm.Client.Mission.MissionGuideInput.QueueControlAction("missionbegin", "thewarbegins", scene.Input, scene.Strings));
        Assert.False(scene.MenuInput.Dispatch(scene.Input.Pop(false)));
        // 월드 적재와 첫 입력 전달이 끝날 때까지 진행한다.
        for (int frame = 0; frame < 6; frame++) scene.Frame();
        var session = (HostSession)Raw("_missionSession")!;
        var storage = ((ClientSurfaceGlobals)Raw("_surfaceGlobals")!).Storage;
        uint workshop = (uint)Enumerable.Range(0, storage.Types.Count).First(index => storage.Types[index].Name == "sunFactory");
        int created = storage.FactoryExecutor().Create(workshop, 0);
        var names = (RawSquidName)typeof(HostSession).GetField("_squidPacketNames", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(session)!;
        Assert.Contains("Level I", Encoding.Latin1.GetString(names.Name(created)));
    }

    /// <summary>시험 전용 아군 AI 옵션은 메뉴로 시작한 미션의 로컬 플레이어에게 AI를 붙여 채집까지 한다.</summary>
    /// <remarks>2026-12-19 2.311에서 추가했다.</remarks>
    [Fact]
    public void TestAllyAiPlaysLocalSide()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new TransitionScene(false, "--test-ally-ai");
        // 게임 객체의 비공개 필드 값을 이름으로 읽어 돌려준다.
        object? Raw(string field) => typeof(ClientHostGame).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(scene.Game);
        Assert.True(Netstorm.Client.Mission.MissionGuideInput.QueueControlAction("missionbegin", "thewarbegins", scene.Input, scene.Strings));
        Assert.False(scene.MenuInput.Dispatch(scene.Input.Pop(false)));
        // 월드 적재와 첫 입력 전달이 끝날 때까지 진행한다.
        for (int frame = 0; frame < 6; frame++) scene.Frame();
        var session = (HostSession)Raw("_missionSession")!;
        session.BindAiStarted(() => true);
        object burning = Raw("_missionBurning")!;
        burning.GetType().GetMethod("BindCurrentView")!.Invoke(burning, [new Netstorm.Core.Display.DisplayRect(0, 0, 1024, 768)]);
        var types = ((ClientSurfaceGlobals)Raw("_surfaceGlobals")!).Storage.Types;
        Assert.True(session.AiBrains.ContainsKey(session.MissionPlayer.BattleOwner), "아군 AI가 생성되지 않음");
        // cpppj는 원본 미션 시작이 끝난 뒤 시험용 아군 AI를 붙이므로 적 AI가 먼저 만들어지고 먼저 갱신된다. (2.473)
        Assert.True(session.AiBrains[2] < session.AiBrains[session.MissionPlayer.BattleOwner], "시험용 아군 AI가 적 AI보다 먼저 생성됨");
        float previous = BitConverter.UInt32BitsToSingle(session.Sp.Get(1));
        bool earned = false;
        // 골렘 전개와 첫 왕복이 끝나는 시간을 진행한다.
        for (int frame = 0; frame < 6000; frame++)
        {
            session.ProcessTime.Value = frame * 0.05;
            scene.Frame();
            session.RunMissionFrame();
            _ = session.UpdateProductionContents();
            float current = BitConverter.UInt32BitsToSingle(session.Sp.Get(1));
            earned |= current > previous;
            previous = current;
        }
        Assert.Contains(Enumerable.Range(RawSidPool.FirstOrdinary, session.Pool.Capacity - RawSidPool.FirstOrdinary), sid =>
            (session.Pool.Slot(sid)[11] & (RawSidPool.FreeBit | RawSidPool.VoidBit)) == 0 && session.Pool.Slot(sid)[34] == 1
            && types[session.Pool.Slot(sid)[10]].Name == "sunWalker");
        Assert.True(earned, "아군 SP가 늘지 않음");
        // 20차(CP-AI20): 테스트 아군은 난이도와 무관하게 개선 전략으로 등록되고, 실제 세션 스냅샷으로 평가가 주기마다 진행된다. 보통 난이도의 적 AI는 기존 전략이다. (2026-12-24 추가)
        string[] plan = session.AiImprovedObservation(session.MissionPlayer.BattleOwner).Split('\t');
        Assert.Equal("improved", plan[0]);
        Assert.Equal(20, plan.Length);
        Assert.True(uint.Parse(plan[8], System.Globalization.CultureInfo.InvariantCulture) >= 100, "개선 전략 평가가 진행되지 않음: " + string.Join(' ', plan));
        Assert.StartsWith("legacy\tnone\t", session.AiImprovedObservation(2), StringComparison.Ordinal);
    }

    /// <summary>아군 AI와 적 AI가 함께 진행하는 캠페인에서 어떤 AI 지갑도 음수가 되지 않는다.</summary>
    /// <param name="mission">캠페인 미션 이름이다.</param>
    /// <param name="frames">0.05초 간격 프레임 수다. 환경 변수 NETSTORM_AI_WALLET_FRAMES가 있으면 그 값을 쓴다.</param>
    /// <param name="upgrades">로컬 시설의 업그레이드 완료를 요구하면 참이다.</param>
    /// <remarks>2026-12-25 2.450에서 DN-AIPROD-1로 추가했다. cpppj 1-5의 Thunder 워크샾 업그레이드에서 지갑이 −1300이 된 장면이 기준이다.</remarks>
    [Theory]
    [InlineData("thunderingpower", 16000, true)]
    [InlineData("savetheisland", 6000, false)]
    public void AiWalletsNeverGoNegative(string mission, int frames, bool upgrades)
    {
        if (!OperatingSystem.IsWindows()) return;
        if (int.TryParse(Environment.GetEnvironmentVariable("NETSTORM_AI_WALLET_FRAMES"), out int longer)) frames = longer;
        using var scene = new TransitionScene(false, "--test-ally-ai");
        // 게임 객체의 비공개 필드 값을 이름으로 읽어 돌려준다.
        object? Raw(string field) => typeof(ClientHostGame).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(scene.Game);
        Assert.True(Netstorm.Client.Mission.MissionGuideInput.QueueControlAction("missionbegin", mission, scene.Input, scene.Strings));
        Assert.False(scene.MenuInput.Dispatch(scene.Input.Pop(false)));
        // 월드 적재와 첫 입력 전달이 끝날 때까지 진행한다.
        for (int frame = 0; frame < 6; frame++) scene.Frame();
        var session = (HostSession)Raw("_missionSession")!;
        session.BindAiStarted(() => true);
        object burning = Raw("_missionBurning")!;
        burning.GetType().GetMethod("BindCurrentView")!.Invoke(burning, [new Netstorm.Core.Display.DisplayRect(0, 0, 1024, 768)]);
        var types = ((ClientSurfaceGlobals)Raw("_surfaceGlobals")!).Storage.Types;
        uint local = session.MissionPlayer.BattleOwner;
        Assert.True(session.AiBrains.ContainsKey(local), "아군 AI가 생성되지 않음");
        int lowest = int.MaxValue, level = 0;
        // 매 프레임 모든 AI의 부호 있는 지갑과 로컬 시설의 단계를 본다.
        for (int frame = 0; frame < frames; frame++)
        {
            session.ProcessTime.Value = frame * 0.05;
            scene.Frame();
            session.RunMissionFrame();
            _ = session.UpdateProductionContents();
            // AI 두뇌마다 지갑 잔액이 음수가 되지 않는지 확인한다.
            foreach ((uint owner, uint brain) in session.AiBrains)
            {
                int wallet = System.Buffers.Binary.BinaryPrimitives.ReadInt32LittleEndian(session.AiBrainMemory.Bytes(brain).AsSpan(0x2d8));
                lowest = Math.Min(lowest, wallet);
                Assert.True(wallet >= 0, $"{mission} 프레임 {frame} owner {owner} 지갑 {wallet}");
            }
            if (frame % 100 != 0) continue;
            // 매 프레임 모든 객체 슬롯을 살펴 새로 생긴 AI 배치 객체를 알린다.
            for (int sid = RawSidPool.FirstOrdinary; sid < session.Pool.Capacity; sid++)
            {
                byte[] raw = session.Pool.Slot(sid).ToArray();
                if ((raw[11] & (RawSidPool.FreeBit | RawSidPool.VoidBit)) == 0 && raw[34] == local && (types[raw[10]].Flags2 & 0x4000) != 0) level = Math.Max(level, raw[11] >> 5);
            }
        }
        output.WriteLine($"{mission} {frames}프레임 최저 지갑 {lowest}, 로컬 시설 최고 단계 {level}");
        if (upgrades) Assert.True(level > 0, "로컬 시설이 업그레이드되지 않음");
    }

    /// <summary>AI만 움직이는 장시간 전투가 미연결 장치로 종료되지 않는다.</summary>
    /// <remarks>2026-12-19에 추가했다. bc1menu76은 비행장 홈 통지 미연결(2.293), totherescue는 섬 낙하의 다리 연결 판정과
    /// 피해 자원 정기 미연결(2.294)로 종료되던 결함을 고정한다. 2.312에서 아이스 캐논 냉각(bc4bow_rush76)과
    /// 바리케이드 장애물 통지(guardmyback)를 더했다.</remarks>
    [Theory]
    [InlineData("bc1menu76", 3000)]
    [InlineData("totherescue", 12000)]
    [InlineData("bc4bow_rush76", 8000)]
    [InlineData("guardmyback", 8000)]
    // 2.320에서 진입 직후 종료하던 미션이다. AI 능력 오타, 30자 AI 이름, 간헐천 목록 범위, 기술 이름 오타와 변수.
    [InlineData("freedom", 600)]
    [InlineData("Home", 600)]
    [InlineData("tnron52a", 600)]
    [InlineData("KQ6", 600)]
    [InlineData("sw_m1", 600)]
    public void LiveBattleSurvives(string mission, int frames)
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new TransitionScene();
        HostSession session = RunLiveMission(scene, mission, frames, (_, _) => { });
        Assert.True(session.ProcessTime.Value > (frames - 1) * 0.05 - 1);
    }

    /// <summary>스커미시 시작은 참가자마다 지면 위의 사제를 두고 간헐천을 만들며 바로 끝나지 않는다.</summary>
    /// <remarks>2026-12-19 2.320에서 섬 생성 중 객체를 읽지 않아 시작과 동시에 승리하던 결함을 고치며 추가했다.</remarks>
    [Fact]
    public void SkirmishStartPlacesPriestsAndGeysers()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new TransitionScene();
        // 게임의 비공개 필드를 리플렉션으로 읽어 돌려준다.
        object? Raw(string name) => typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(scene.Game);
        scene.MenuInput.Skirmish = target => (bool)typeof(ClientHostGame).GetMethod("DispatchSkirmishTell", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(scene.Game, [target])!;
        scene.MenuInput.ShowTell("Patch1101.SkirmishStart");
        // 로딩 안내와 월드 설치가 끝날 때까지 실제 프레임을 돌린다.
        for (int frame = 0; frame < 12; frame++) scene.Frame();
        var session = (HostSession)Raw("_missionSession")!;
        session.UpdateProductionContents();
        var priests = session.PriestState.Priests.GetPriests();
        uint[] sids = priests.Storage[..(int)priests.Count].ToArray();
        Assert.Equal(2, sids.Length);
        // 모든 참가자의 사제가 움직일 수 있는 지면 위에 있다.
        foreach (uint sid in sids) Assert.False(session.PriestWorld.PriestState.GroundImmobile((int)sid));
        int geysers = 0;
        // 매 프레임 모든 객체 슬롯을 살펴 새로 생긴 AI 배치 객체를 알린다.
        for (int sid = RawSidPool.FirstOrdinary; sid < session.Pool.Capacity; sid++)
            if ((session.Pool.Slot(sid)[11] & (RawSidPool.FreeBit | RawSidPool.VoidBit)) == 0 && session.Pool.Slot(sid)[10] == 122) geysers++;
        Assert.True(geysers > 0, "스커미시 간헐천이 없다");
    }

    /// <summary>스커미시의 플레이어와 동맹은 메인 옵션 난이도로 가산·전략을 받고, 적은 자기 난이도만 따른다.</summary>
    /// <param name="level">메인 옵션 난이도다.</param>
    /// <param name="bonus">플레이어와 동맹의 기대 가산이다.</param>
    /// <param name="ally">동맹 AI의 기대 전략 이름이다.</param>
    /// <remarks>2026-12-27 AGENTS.md 11차 변경으로 2.487에서 추가했다. 2번은 보통 난이도의 동맹, 3번은 보통 난이도의 적이다.</remarks>
    [Theory]
    [InlineData(AiDifficultyLevel.VeryEasy, 2000, "improved")]
    [InlineData(AiDifficultyLevel.Easy, 1000, "legacy")]
    [InlineData(AiDifficultyLevel.VeryHard, 0, "legacy")]
    public void SkirmishFriendsFollowMainDifficulty(AiDifficultyLevel level, int bonus, string ally)
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new TransitionScene(isolateUserData: true);
        var config = scene.Startup.Configuration;
        config.SetInt(AiDifficulty.VeryEasyUnlockedKey, 1); config.SetInt(AiDifficulty.VeryHardUnlockedKey, 1);
        config.SetInt("difficulty", checked((int)AiDifficulty.ToValue(level)));
        config.SetInt("skirmishAiCount", 2); config.SetInt("skirmishAi2Diff", 2); config.SetInt("skirmishAi2Ally", 1); config.SetInt("skirmishAi3Diff", 2);
        scene.MenuInput.Skirmish = target => (bool)typeof(ClientHostGame).GetMethod("DispatchSkirmishTell", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(scene.Game, [target])!;
        scene.MenuInput.ShowTell("Patch1101.SkirmishStart");
        // 로딩 안내와 월드 설치가 끝날 때까지 실제 프레임을 돌린다.
        for (int frame = 0; frame < 12; frame++) scene.Frame();
        var session = (HostSession)typeof(ClientHostGame).GetField("_missionSession", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(scene.Game)!;
        // 지정 플레이어의 AI 두뇌에 기록된 시작 자금을 읽는다.
        int Start(uint owner) => BinaryPrimitives.ReadInt32LittleEndian(session.AiBrainMemory.Bytes(session.AiBrains[owner]).AsSpan(0x22c));
        Assert.Equal(5000 + bonus, BitConverter.UInt32BitsToSingle(session.Sp.Get(1)));
        Assert.Equal(5000 + bonus, Start(2)); Assert.Equal(5000, Start(3));
        Assert.StartsWith(ally + "\t", session.AiImprovedObservation(2), StringComparison.Ordinal);
        Assert.StartsWith("legacy\t", session.AiImprovedObservation(3), StringComparison.Ordinal);
    }

    /// <summary>메인 메뉴 Demo로 시작한 미션은 데모 값을 읽어 로컬 플레이어에도 AI 두뇌를 만든다.</summary>
    /// <remarks>2026-12-19 2.296에서 메뉴 경로의 현재 Guide를 읽지 않아 데모의 아군 AI가 빠지던 결함을 고정하려고 추가했다.</remarks>
    [Fact]
    public void MenuDemoCreatesLocalAi()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new TransitionScene();
        var game = scene.Game;
        // 게임 객체의 비공개 필드 값을 이름으로 읽어 형 변환 없이 돌려준다.
        object? Raw(string name) => typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game);
        uint token = scene.Strings.Store("demostormrages");
        Assert.False(scene.MenuInput.Dispatch(new InputEvent(0x020000c0, 0, unchecked((int)token))));
        // 안내 단계와 월드 설치가 끝날 때까지 실제 프레임을 돌린다.
        for (int frame = 0; frame < 6; frame++) scene.Frame();
        var session = (HostSession)Raw("_missionSession")!;
        Assert.Equal(1u, game.CurrentMissionGuide?.Gate.Demo);
        Assert.True(session.AiBrains.ContainsKey(session.MissionPlayer.BattleOwner));
        // 커서를 연 적 없는 데모에서 생산 패널 갱신이 커서 취소를 요청해도 종료하지 않는다.
        session.CancelProductionCursor();
    }

    /// <summary>메뉴 경로 캠페인 미션은 현재 Guide를 읽은 뒤에도 AI 프레임이 시작된다.</summary>
    /// <remarks>2026-12-19 2.296에서 현재 Guide 조회를 메뉴 owner까지 넓히며 AI 시작 관문이 유지되는지 확인하려고 추가했다.</remarks>
    [Theory]
    [InlineData("thewarbegins")]
    [InlineData("savetheisland")]
    public void MenuCampaignMissionStartsAiFrames(string mission)
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new TransitionScene();
        var game = scene.Game;
        // 게임 객체의 비공개 필드 값을 이름으로 읽어 형 변환 없이 돌려준다.
        object? Raw(string name) => typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game);
        Assert.True(MissionGuideInput.QueueControlAction("missionbegin", mission, scene.Input, scene.Strings));
        Assert.False(scene.MenuInput.Dispatch(scene.Input.Pop(false)));
        // 안내 단계와 월드 설치가 끝날 때까지 실제 프레임을 돌린다.
        for (int frame = 0; frame < 6; frame++) scene.Frame();
        var session = (HostSession)Raw("_missionSession")!;
        Assert.NotNull(game.CurrentMissionGuide);
        Assert.True(session.AiFrameStarted);
    }

    /// <summary>메뉴로 시작한 미션의 실제 간헐천은 설정 난이도의 기본 자원량으로 놓인다.</summary>
    /// <param name="level">적용할 난이도다. 아주 쉬움은 해금 키를 함께 켠다.</param>
    /// <param name="capacity">기대하는 간헐천 TYPE의 기본 자원량이다.</param>
    /// <remarks>2026-12-25 2.473에서 추가했다. 메뉴 경로의 대본을 읽지 못해 모든 난이도가 3000이던 결함을 고정한다.
    /// 함수만 부르는 2.371의 시험은 개발용 직접 진입 대본으로 판정해 이 결함을 보지 못했다.</remarks>
    [Theory]
    [InlineData(AiDifficultyLevel.VeryEasy, 4000)]
    [InlineData(AiDifficultyLevel.Normal, 3000)]
    [InlineData(AiDifficultyLevel.Hard, 2000)]
    public void MenuMissionUsesDifficultyGeyserCapacity(AiDifficultyLevel level, int capacity)
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new TransitionScene(isolateUserData: true);
        var game = scene.Game;
        // 게임 객체의 비공개 필드 값을 이름으로 읽어 형 변환 없이 돌려준다.
        object? Raw(string name) => typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game);
        scene.Startup.Configuration.SetInt(AiDifficulty.VeryEasyUnlockedKey, 1);
        scene.Startup.Configuration.SetInt("difficulty", checked((int)AiDifficulty.ToValue(level)));
        Assert.True(MissionGuideInput.QueueControlAction("missionbegin", "thewarbegins", scene.Input, scene.Strings));
        Assert.False(scene.MenuInput.Dispatch(scene.Input.Pop(false)));
        // 안내 단계와 월드 설치가 끝날 때까지 실제 프레임을 돌린다.
        for (int frame = 0; frame < 6; frame++) scene.Frame();
        Assert.NotNull(game.CurrentMissionScript);
        var session = (HostSession)Raw("_missionSession")!;
        var amounts = new HashSet<ushort>();
        // 살아 있는 모든 간헐천(TYPE 122)의 자원량(+0c)을 모은다.
        for (int sid = RawSidPool.FirstOrdinary; sid < session.Pool.Capacity; sid++)
        {
            ReadOnlySpan<byte> raw = session.Pool.Slot(sid);
            if ((raw[11] & (RawSidPool.FreeBit | RawSidPool.VoidBit)) == 0 && raw[10] == 122) amounts.Add(BinaryPrimitives.ReadUInt16LittleEndian(raw[12..]));
        }

        Assert.Equal([(ushort)capacity], amounts);
    }

    /// <summary>메뉴로 시작한 미션의 플레이어 시작 스톰파워는 아주 쉬움 +2000, 쉬움 +1000이고 튜토리얼과 나머지 난이도는 대본 값이다.</summary>
    /// <param name="mission">시작할 미션이다.</param>
    /// <param name="level">적용할 난이도다. 아주 쉬움은 해금 키를 함께 켠다.</param>
    /// <param name="bonus">기대하는 가산이다.</param>
    /// <remarks>2026-12-27 AGENTS.md 11차 변경으로 2.487에서 추가했다. 튜토리얼 1은 보유량으로 단계가 넘어가므로 제외한다.</remarks>
    [Theory]
    [InlineData("thewarbegins", AiDifficultyLevel.VeryEasy, 2000)]
    [InlineData("thewarbegins", AiDifficultyLevel.Easy, 1000)]
    [InlineData("thewarbegins", AiDifficultyLevel.Normal, 0)]
    [InlineData("thewarbegins", AiDifficultyLevel.Hard, 0)]
    [InlineData("Tutorial1", AiDifficultyLevel.VeryEasy, 0)]
    public void MenuMissionAddsFriendlyStartMoney(string mission, AiDifficultyLevel level, int bonus)
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new TransitionScene(isolateUserData: true);
        var game = scene.Game;
        // 게임 객체의 비공개 필드 값을 이름으로 읽어 형 변환 없이 돌려준다.
        object? Raw(string name) => typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game);
        scene.Startup.Configuration.SetInt(AiDifficulty.VeryEasyUnlockedKey, 1);
        scene.Startup.Configuration.SetInt("difficulty", checked((int)AiDifficulty.ToValue(level)));
        Assert.True(MissionGuideInput.QueueControlAction("missionbegin", mission, scene.Input, scene.Strings));
        Assert.False(scene.MenuInput.Dispatch(scene.Input.Pop(false)));
        // 안내 단계와 월드 설치가 끝날 때까지 실제 프레임을 돌린다.
        for (int frame = 0; frame < 6; frame++) scene.Frame();
        var session = (HostSession)Raw("_missionSession")!;
        int script = int.Parse(game.CurrentMissionScript!.Get("myStartMoney")!, System.Globalization.CultureInfo.InvariantCulture);
        Assert.Equal(script + bonus, BitConverter.UInt32BitsToSingle(session.Sp.Get(1)));
    }

    /// <summary>결정을 실은 내 벌프를 우클릭하면 실제 경로 활성·내려놓기 위치 장치로 운반체 메뉴가 열리고 Drop 행이 있다.</summary>
    /// <remarks>2026-12-24 DN 2.427(DN-CP1522-1-02)에서 추가했다. 두 훅이 미연결 예외를 던져 벌프 메뉴가 게임을 종료하던 것을 고정한다.</remarks>
    [Fact]
    public void LoadedBulfMenuOpensWithDropRow()
    {
        using var scene = new TransitionScene();
        var game = scene.Game;
        // 게임 객체의 비공개 필드 값을 이름으로 읽어 형 변환 없이 돌려준다.
        object? Raw(string name) => typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game);
        Assert.True(Netstorm.Client.Mission.MissionGuideInput.QueueControlAction("missionbegin", "thewarbegins", scene.Input, scene.Strings));
        Assert.False(scene.MenuInput.Dispatch(scene.Input.Pop(false)));
        // 월드 적재와 첫 입력 전달이 끝날 때까지 진행한다.
        for (int frame = 0; frame < 6; frame++) scene.Frame();
        var session = (HostSession)Raw("_missionSession")!;
        var types = ((ClientSurfaceGlobals)Raw("_surfaceGlobals")!).Storage.Types;
        uint bulfType = (uint)Enumerable.Range(0, types.Count).First(i => types[i].Name == "bulf");
        int priest = Enumerable.Range(RawSidPool.FirstOrdinary, session.Pool.Capacity - RawSidPool.FirstOrdinary)
            .First(sid => (session.Pool.Slot(sid)[11] & (RawSidPool.FreeBit | RawSidPool.VoidBit)) == 0 && session.Pool.Slot(sid)[34] == 1
                && types[session.Pool.Slot(sid)[10]].Name.Contains("priest", StringComparison.OrdinalIgnoreCase));
        float px = BinaryPrimitives.ReadSingleLittleEndian(session.Pool.Slot(priest)[14..]), py = BinaryPrimitives.ReadSingleLittleEndian(session.Pool.Slot(priest)[18..]);
        // 시험 준비: elecpj E2930과 같이 사제 곁에 내 벌프를 만들고 채집 결과 형식(TYPE 154, 인자 0, 플래그 0x20)의 결정 내용물을 붙인다.
        var factory = (RawSquidFactory)typeof(HostSession).GetField("_terrainFactory", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(session)!;
        int bulf = factory.Create(bulfType, Netstorm.Core.Simulation.SidAllocation.Server); // 단독 미션은 서버 SID로 만든다.
        session.Pool.AllocatedBytes(bulf)[34] = 1; // 로컬 소유자 1이다.
        session.PopWorldObject(bulf, px - 3, py, 0);
        Assert.NotEqual(0, session.WorldContentCreate.Create(bulf, 154, 0, 0x20, 0, 0));
        // 현재 살아 있는 Form 객체(타입 3)의 개수를 센다.
        int Forms() => Enumerable.Range(1, session.Pool.Capacity - 1).Count(sid => (session.Pool.Slot(sid)[11] & (RawSidPool.FreeBit | RawSidPool.VoidBit)) == 0 && session.Pool.Slot(sid)[10] == 3);
        int formsBefore = Forms(); // 안내 창 등이 이미 가진 폼 수다.
        scene.BindObjectForms();
        typeof(ClientHostGame).GetMethod("OpenNativeWorldObjectMenu")!.Invoke(game, [session, bulf, new InputEvent(InputCode.RightButton, 400, 300)]);
        // 열린 메뉴 Gump의 실제 항목 가운데 Drop 명령(0x03000076)이 켜진 행으로 있어야 한다.
        var menus = (HostHtmlMenus)Raw("_htmlMenus")!;
        Assert.True(menus.HasOpenPopup());
        var tree = menus.Tree.Create;
        var commands = tree.Entries.Where(token => token != 0).Select(token => menus.Tree.Node(token)).OfType<MenuGumpNode>()
            .SelectMany(node => node.Items.Take((int)node.ItemCount)).Select(item => item.Command).ToList();
        Assert.Contains(0x03000076u, commands);
        // 메뉴는 벌프에 이어진 폼 객체(TYPE 3)를 갖고, 벌프가 사라지면 함께 닫힌다(2026-12-25 DN 2.472, 그전에는 화면에만 붙어 남았다).
        Assert.Equal(formsBefore + 1, Forms());
        session.DestroyWorldObject(bulf, 0);
        // 지연 삭제와 화면 정리가 끝날 만큼 진행하는 반복문이다.
        for (int frame = 0; frame < 4; frame++) scene.Frame();
        Assert.Equal(formsBefore, Forms());
        Assert.False(menus.HasOpenPopup());
    }

    /// <summary>단일 미션도 월드 적재 전에 기본 전투 옵션의 공급 반경·간헐천량·환불 비율을 적용하고 요새용 기술을 따로 만들지 않는다.</summary>
    /// <remarks>2026-12-25 2.468에서 추가했다. 로그인 0x67 단계를 거치지 않아 공급 반경 22·간헐천 2000·환불 25%로 진행하던 것과
    /// 적재 중 기술 내용물 4개를 중복 생성하던 것을 고정한다. 기대값은 cpppj 같은 시드 덤프와 옵션 표에서 얻었다.</remarks>
    [Fact]
    public void MissionWorldAppliesBattleOptionsBeforeLoad()
    {
        using var scene = new TransitionScene();
        var game = scene.Game;
        // 게임 객체의 비공개 필드 값을 이름으로 읽어 형 변환 없이 돌려준다.
        object? Raw(string name) => typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game);
        Assert.True(Netstorm.Client.Mission.MissionGuideInput.QueueControlAction("missionbegin", "thewarbegins", scene.Input, scene.Strings));
        Assert.False(scene.MenuInput.Dispatch(scene.Input.Pop(false)));
        // 월드 적재와 첫 입력 전달이 끝날 때까지 진행하는 반복문이다.
        for (int frame = 0; frame < 6; frame++) scene.Frame();
        var session = (HostSession)Raw("_missionSession")!;
        Assert.True(session.WorldGlobals.MissionPost);
        Assert.Equal(30f, session.Gameplay.ManaRadius);
        Assert.Equal(900f, session.EnergyState.RadiusSquared);
        Assert.Equal(50u, session.GameAux.RefundPercent);
        // 이 지도의 간헐천 14개가 모두 기본량 3000으로 시작한다.
        uint geyser = session.GameAux.GeyserType;
        int[] geysers = [.. Enumerable.Range(1, session.Pool.Capacity - 1).Where(sid => (session.Pool.Slot(sid)[11] & (RawSidPool.FreeBit | RawSidPool.VoidBit)) == 0
            && session.Pool.Slot(sid)[10] == geyser)];
        Assert.Equal(14, geysers.Length);
        Assert.All(geysers, sid => Assert.Equal(3000, BinaryPrimitives.ReadUInt16LittleEndian(session.Pool.Slot(sid)[12..])));
    }

    /// <summary>표면 유닛이 만든 발판과 종유석이 1번 색(프레임 0)이 아니라 원본과 같은 중립 프레임 8로 시작한다.</summary>
    /// <remarks>2026-12-25 2.468에서 추가했다. 기대값은 cpppj 같은 미션 덤프의 발판 24개·프레임 8이다.</remarks>
    [Fact]
    public void UnitSupportIslandsStartNeutral()
    {
        using var scene = new TransitionScene();
        var game = scene.Game;
        // 게임 객체의 비공개 필드 값을 이름으로 읽어 형 변환 없이 돌려준다.
        object? Raw(string name) => typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game);
        Assert.True(Netstorm.Client.Mission.MissionGuideInput.QueueControlAction("missionbegin", "bc5walkers76", scene.Input, scene.Strings));
        Assert.False(scene.MenuInput.Dispatch(scene.Input.Pop(false)));
        // 월드 적재와 첫 입력 전달이 끝날 때까지 진행하는 반복문이다.
        for (int frame = 0; frame < 6; frame++) scene.Frame();
        var session = (HostSession)Raw("_missionSession")!;
        // 발판(94)과 종유석(95)을 모두 모아 프레임 DWORD를 확인하는 반복문이다.
        foreach (byte type in (byte[])[94, 95])
        {
            int[] frames = [.. Enumerable.Range(1, session.Pool.Capacity - 1).Where(sid => (session.Pool.Slot(sid)[11] & (RawSidPool.FreeBit | RawSidPool.VoidBit)) == 0
                && session.Pool.Slot(sid)[10] == type).Select(sid => BinaryPrimitives.ReadInt32LittleEndian(session.Pool.Slot(sid)[36..]))];
            Assert.Equal(24, frames.Length);
            Assert.All(frames, frame => Assert.Equal(8, frame));
        }
    }

    /// <summary>붙잡힌 사제가 풀려날 때 점유된 칸을 건너뛰어 빈 자리에 한 명만 만들고 종료되지 않는다.</summary>
    /// <remarks>2026-12-25 DN 2.468에서 추가했다. 배치 검사 미연결로 사제가 든 건물이 부서지면 게임이 종료되던 것을 고정한다.</remarks>
    [Fact]
    public void ReleasedPriestFindsFreeCell()
    {
        using var scene = new TransitionScene();
        var game = scene.Game;
        // 게임 객체의 비공개 필드 값을 이름으로 읽어 형 변환 없이 돌려준다.
        object? Raw(string name) => typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game);
        Assert.True(Netstorm.Client.Mission.MissionGuideInput.QueueControlAction("missionbegin", "thewarbegins", scene.Input, scene.Strings));
        Assert.False(scene.MenuInput.Dispatch(scene.Input.Pop(false)));
        // 월드 적재와 첫 입력 전달이 끝날 때까지 진행하는 반복문이다.
        for (int frame = 0; frame < 6; frame++) scene.Frame();
        var session = (HostSession)Raw("_missionSession")!;
        // 살아 있는 사제(158)와 그 칸을 모은다.
        Dictionary<int, (int X, int Y)> Priests() => Enumerable.Range(1, session.Pool.Capacity - 1)
            .Where(sid => (session.Pool.Slot(sid)[11] & (RawSidPool.FreeBit | RawSidPool.VoidBit)) == 0 && session.Pool.Slot(sid)[10] == 158)
            .ToDictionary(sid => sid, sid => ((int)BinaryPrimitives.ReadSingleLittleEndian(session.Pool.Slot(sid)[14..]), (int)BinaryPrimitives.ReadSingleLittleEndian(session.Pool.Slot(sid)[18..])));
        var before = Priests(); Assert.NotEmpty(before);
        // 건물(작업장 또는 신전)이 선 칸에서 풀려나게 한다. 원본도 부모 건물이 아직 있을 때 자리를 찾는다.
        var types = ((ClientSurfaceGlobals)Raw("_surfaceGlobals")!).Storage.Types;
        int building = Enumerable.Range(1, session.Pool.Capacity - 1).First(sid => (session.Pool.Slot(sid)[11] & (RawSidPool.FreeBit | RawSidPool.VoidBit)) == 0
            && (types[session.Pool.Slot(sid)[10]].Flags2 & 0x4200) != 0);
        int x = (int)BinaryPrimitives.ReadSingleLittleEndian(session.Pool.Slot(building)[14..]), y = (int)BinaryPrimitives.ReadSingleLittleEndian(session.Pool.Slot(building)[18..]);
        session.SpawnReleasedPriest(x, y, 158, session.Pool.Slot(building)[34]);
        var added = Priests().Where(pair => !before.ContainsKey(pair.Key)).ToArray();
        var released = Assert.Single(added);
        output.WriteLine($"건물 {types[session.Pool.Slot(building)[10]].Name} ({x},{y}) → 사제 {released.Value}");
        Assert.NotEqual((x, y), released.Value);
        Assert.InRange(Math.Abs(released.Value.X - x), 0, 6); Assert.InRange(Math.Abs(released.Value.Y - y), 0, 6);
    }

    /// <summary>제단에 화면 부품(메뉴·비용 표시의 TYPE 3)이 붙은 채 희생으로 받침이 지워져도 게임이 멈추지 않는다.</summary>
    /// <remarks>2026-12-25 DN 2.472에서 추가했다. 화면 부품을 프로세스로 잘못 읽어 종료되던 것을 고정한다(원본 필터 0x4b1bf0은 건너뛴다).</remarks>
    [Fact]
    public void SacrificeWithGumpOnAltarDoesNotStop()
    {
        using var scene = new TransitionScene();
        var game = scene.Game;
        // 게임 객체의 비공개 필드 값을 이름으로 읽어 형 변환 없이 돌려준다.
        object? Raw(string name) => typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game);
        Assert.True(Netstorm.Client.Mission.MissionGuideInput.QueueControlAction("missionbegin", "thewarbegins", scene.Input, scene.Strings));
        Assert.False(scene.MenuInput.Dispatch(scene.Input.Pop(false)));
        // 월드 적재와 첫 입력 전달이 끝날 때까지 진행한다.
        for (int frame = 0; frame < 6; frame++) scene.Frame();
        var session = (HostSession)Raw("_missionSession")!;
        var types = ((ClientSurfaceGlobals)Raw("_surfaceGlobals")!).Storage.Types;
        uint daisType = session.GameAux.DaisTypeBox.Value;
        uint altarType = session.GameAux.AltarTypeBox.Value;
        Assert.NotEqual(daisType, altarType);
        int priest = Enumerable.Range(RawSidPool.FirstOrdinary, session.Pool.Capacity - RawSidPool.FirstOrdinary)
            .First(sid => (session.Pool.Slot(sid)[11] & (RawSidPool.FreeBit | RawSidPool.VoidBit)) == 0 && session.Pool.Slot(sid)[34] == 1
                && types[session.Pool.Slot(sid)[10]].Name.Contains("priest", StringComparison.OrdinalIgnoreCase));
        float px = BinaryPrimitives.ReadSingleLittleEndian(session.Pool.Slot(priest)[14..]), py = BinaryPrimitives.ReadSingleLittleEndian(session.Pool.Slot(priest)[18..]);
        // 시험 준비: 사제 곁 같은 자리에 받침과 제단을 올린다.
        var factory = (RawSquidFactory)typeof(HostSession).GetField("_terrainFactory", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(session)!;
        int dais = factory.Create(daisType, Netstorm.Core.Simulation.SidAllocation.Server);
        int altar = factory.Create(altarType, Netstorm.Core.Simulation.SidAllocation.Server);
        session.PopWorldObject(dais, px - 4, py, 0);
        session.PopWorldObject(altar, px - 4, py, 0);
        var storage = ((ClientSurfaceGlobals)Raw("_surfaceGlobals")!).Storage;
        var forms = storage.GumpForms();
        int form = forms.Create(2);
        forms.Attach(form, altar, 0);
        // 제단의 첫 후보가 화면 부품인지 확인한 뒤 희생 삭제(0x400000)를 보낸다.
        Assert.Equal(form, BinaryPrimitives.ReadUInt16LittleEndian(session.Pool.Slot(altar)[6..]));
        session.DestroyWorldObject(dais, 0x400000);
        Assert.NotEqual(0, session.Pool.Slot(altar)[11] & 3);
    }

    /// <summary>제단 받침(Dais)을 선택하면 같은 자리 제단으로 선택이 넘어가고 예외가 없다.</summary>
    /// <remarks>2026-12-24 DN 2.429(R6-05)에서 추가했다. 선택의 Altar 훅이 미연결 예외를 던져 받침 좌클릭이 게임을 종료하던 것을 고정한다(cpp RawUserSelection 85행).</remarks>
    [Fact]
    public void SelectingDaisDelegatesToAltar()
    {
        using var scene = new TransitionScene();
        var game = scene.Game;
        // 게임 객체의 비공개 필드 값을 이름으로 읽어 형 변환 없이 돌려준다.
        object? Raw(string name) => typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game);
        Assert.True(Netstorm.Client.Mission.MissionGuideInput.QueueControlAction("missionbegin", "thewarbegins", scene.Input, scene.Strings));
        Assert.False(scene.MenuInput.Dispatch(scene.Input.Pop(false)));
        // 월드 적재와 첫 입력 전달이 끝날 때까지 진행한다.
        for (int frame = 0; frame < 6; frame++) scene.Frame();
        var session = (HostSession)Raw("_missionSession")!;
        var types = ((ClientSurfaceGlobals)Raw("_surfaceGlobals")!).Storage.Types;
        uint daisType = session.GameAux.DaisTypeBox.Value;
        uint altarType = session.GameAux.AltarTypeBox.Value;
        Assert.NotEqual(daisType, altarType);
        int priest = Enumerable.Range(RawSidPool.FirstOrdinary, session.Pool.Capacity - RawSidPool.FirstOrdinary)
            .First(sid => (session.Pool.Slot(sid)[11] & (RawSidPool.FreeBit | RawSidPool.VoidBit)) == 0 && session.Pool.Slot(sid)[34] == 1
                && types[session.Pool.Slot(sid)[10]].Name.Contains("priest", StringComparison.OrdinalIgnoreCase));
        float px = BinaryPrimitives.ReadSingleLittleEndian(session.Pool.Slot(priest)[14..]), py = BinaryPrimitives.ReadSingleLittleEndian(session.Pool.Slot(priest)[18..]);
        // 시험 준비: 사제 곁 같은 자리에 받침과 제단을 올린다.
        var factory = (RawSquidFactory)typeof(HostSession).GetField("_terrainFactory", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(session)!;
        int dais = factory.Create(daisType, Netstorm.Core.Simulation.SidAllocation.Server);
        int altar = factory.Create(altarType, Netstorm.Core.Simulation.SidAllocation.Server);
        session.PopWorldObject(dais, px - 4, py, 0);
        session.PopWorldObject(altar, px - 4, py, 0);
        var storage = ((ClientSurfaceGlobals)Raw("_surfaceGlobals")!).Storage;
        // 안내 미션은 브리핑이 닫히기 전까지 월드 적재 때 잡은 정지 상태라 선택이 되지 않는다(cpppj와 같음, 2.468). 정지를 풀고 선택한다.
        Assert.True(game.NativeGamePaused);
        Assert.Equal(0u, game.EnsureNativeUserSelection(session, storage.Types, storage).Select((uint)dais, 0, 1));
        // 객체를 선택할 수 있도록 게임 일시정지를 모두 해제한다.
        while (game.NativeGamePaused) game.PopNativeGamePause();
        uint selected = game.EnsureNativeUserSelection(session, storage.Types, storage).Select((uint)dais, 0, 1);
        Assert.Equal((uint)altar, session.Gameplay.Selection.Selected.Value);
        Assert.NotEqual(0u, selected);
    }

    /// <summary>사제가 지은 워크샾이 사제 도착 뒤 건설을 시작해 완공된다.</summary>
    /// <remarks>2026-12-19 2.300에서 추가했다. 도착 신호(정기 6700)를 받는 처리기가 없어 워크샾이 체력 0으로 남던 것을 고정한다.</remarks>
    [Fact]
    public void PriestBuiltWorkshopCompletes()
    {
        using var scene = new TransitionScene();
        var game = scene.Game;
        // 게임 객체의 비공개 필드 값을 이름으로 읽어 형 변환 없이 돌려준다.
        object? Raw(string name) => typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game);
        typeof(ClientHostGame).GetField("_cursor", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(game,
            Activator.CreateInstance(typeof(ClientHostGame).Assembly.GetType("Netstorm.Client.Host.HostOriginalCursor", true)!, scene.Startup)!);
        Assert.True(Netstorm.Client.Mission.MissionGuideInput.QueueControlAction("missionbegin", "thewarbegins", scene.Input, scene.Strings));
        Assert.False(scene.MenuInput.Dispatch(scene.Input.Pop(false)));
        // 월드 적재와 첫 입력 전달이 끝날 때까지 진행한다.
        for (int frame = 0; frame < 6; frame++) scene.Frame();
        var session = (HostSession)Raw("_missionSession")!;
        object burning = Raw("_missionBurning")!;
        burning.GetType().GetMethod("BindCurrentView")!.Invoke(burning, [new Netstorm.Core.Display.DisplayRect(0, 0, 1024, 768)]);
        session.BindAiStarted(() => true);
        var types = ((ClientSurfaceGlobals)Raw("_surfaceGlobals")!).Storage.Types;
        uint factory = (uint)Enumerable.Range(0, types.Count).First(i => types[i].Name == "sunFactory");
        int priest = Enumerable.Range(RawSidPool.FirstOrdinary, session.Pool.Capacity - RawSidPool.FirstOrdinary)
            .First(sid => (session.Pool.Slot(sid)[11] & (RawSidPool.FreeBit | RawSidPool.VoidBit)) == 0 && session.Pool.Slot(sid)[34] == 1
                && types[session.Pool.Slot(sid)[10]].Name.Contains("priest", StringComparison.OrdinalIgnoreCase));
        scene.BindObjectForms();
        typeof(ClientHostGame).GetMethod("OpenNativeWorldObjectMenu")!.Invoke(game, [session, priest, new InputEvent(InputCode.RightButton, 520, 383)]);
        Assert.True((bool)typeof(ClientHostGame).GetMethod("HandleNativePriestBuildCommand", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(game, [new InputEvent(0x02000060u, 0, (int)(factory << 16) | priest)])!);
        // 사제가 걸어갈 수 있는 같은 섬에서 첫 배치 가능 지점을 사제 위치(94,108) 둘레의 화면 좌표에서 찾는다.
        bool legal = false;
        for (int y = 988; y <= 1450 && !legal; y += 11)
        {
            // 한 줄의 화면 칸을 왼쪽부터 확인한다.
            for (int x = 1204; x <= 1904 && !legal; x += 16)
            {
                session.MoveCursor(x, y);
                legal = session.Gameplay.CursorGlobals.Placement.PlacementAllowed != 0 && session.Gameplay.Cursor.Legal != 0;
            }
        }
        Assert.True(legal, "워크샾 배치 가능 지점이 없음");
        var before = Enumerable.Range(1, session.Pool.Capacity - 1).Where(sid => (session.Pool.Slot(sid)[11] & 3) == 0).ToHashSet();
        session.DropCursor();
        // 배치 전에는 없던 살아 있는 공장 객체의 SID를 찾아 돌려준다.
        int Built() => Enumerable.Range(RawSidPool.FirstOrdinary, session.Pool.Capacity - RawSidPool.FirstOrdinary)
            .First(sid => !before.Contains(sid) && (session.Pool.Slot(sid)[11] & 3) == 0 && session.Pool.Slot(sid)[10] == factory);
        Assert.NotEqual(0, session.Pool.Slot(Built())[40] & 1);
        // 사제 이동(약 5초)과 건설 시간을 합친 충분한 게임 시간을 진행한다.
        for (int frame = 0; frame < 900; frame++)
        {
            session.ProcessTime.Value = frame * 0.05;
            scene.Frame();
            session.RunMissionFrame();
        }
        // 놓을 때의 임시 번호는 서버 통지로 바뀌므로 완공된 객체를 다시 찾는다.
        int workshop = Built();
        Assert.Equal(0, session.Pool.Slot(workshop)[40] & 1);
        Assert.True(BinaryPrimitives.ReadInt32LittleEndian(session.Pool.Slot(workshop)[26..]) > 0);
        // 완공된 워크샾에서 Sun Cannon 지식을 생산에 넣으면 덱 내용물이 된다. (2026-12-19 2.301: 명령이 무시되던 것을 고정한다.)
        uint cannon = (uint)Enumerable.Range(0, types.Count).First(index => types[index].Name == "sunCannon");
        Assert.False(session.WorldProduction.Contains(cannon));
        Assert.True((bool)typeof(ClientHostGame).GetMethod("HandleNativeObjectCommand", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(game, [new InputEvent(0x03000080u, 0, (int)(cannon << 16) | workshop)])!);
        Assert.True(session.WorldProduction.Contains(cannon));
        // 업그레이드하면 레벨이 오른다. (2.301에서 연결만 했던 명령의 완료까지 확인한다.)
        int level = session.Pool.Slot(workshop)[11] >> 5;
        Assert.True((bool)typeof(ClientHostGame).GetMethod("HandleNativeObjectCommand", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(game, [new InputEvent(0x03000032u, 0, workshop)])!);
        // 업그레이드 그림과 예약 사건이 끝날 때까지 진행한다.
        for (int frame = 900; frame < 1500; frame++)
        {
            session.ProcessTime.Value = frame * 0.05;
            scene.Frame();
            session.RunMissionFrame();
        }
        Assert.True((session.Pool.Slot(workshop)[11] >> 5) > level, "워크샾 업그레이드가 끝나지 않음");
        // 같은 워크샾을 회수하면 사라지고 SP가 돌아온다. (2026-12-19 2.302: 회수 선택이 무시되던 것을 고정한다.)
        float money = BitConverter.UInt32BitsToSingle(session.Sp.Get(1));
        Assert.True((bool)typeof(ClientHostGame).GetMethod("HandleNativeObjectCommand", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(game, [new InputEvent(0x0200005du, 0, workshop)])!);
        // 송신한 회수 요청이 같은 세션에 전달될 때까지 진행한다.
        for (int frame = 1500; frame < 1560; frame++)
        {
            session.ProcessTime.Value = frame * 0.05;
            scene.Frame();
            session.RunMissionFrame();
        }
        Assert.True((session.Pool.Slot(workshop)[11] & 3) != 0 || session.Pool.Slot(workshop)[10] != factory);
        Assert.True(BitConverter.UInt32BitsToSingle(session.Sp.Get(1)) > money);
        // 사제 기도 명령도 종료 없이 진행돼야 한다.
        Assert.True((bool)typeof(ClientHostGame).GetMethod("HandleNativeObjectCommand", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(game, [new InputEvent(0x030000deu, 0, priest)])!);
        // 명령 뒤 240프레임을 더 진행해 동작이 끝나도록 한다.
        for (int frame = 1560; frame < 1800; frame++)
        {
            session.ProcessTime.Value = frame * 0.05;
            scene.Frame();
            session.RunMissionFrame();
        }
    }

    /// <summary>미완성 신전도 건설 시작 신호(정기 6700)를 받으면 다시 지어져 완공된다.</summary>
    /// <remarks>2026-12-19 2.300에서 추가했다. 신전 부모에는 6700을 받는 처리기가 없었다. 이 미션은 SP가 모자라 신전을 새로 지을 수 없으므로
    /// 이미 있는 신전을 미완성 상태로 바꿔 확인한다.</remarks>
    [Fact]
    public void AbstractTempleRestartsFromConstructionSignal()
    {
        using var scene = new TransitionScene();
        // 게임의 비공개 필드를 리플렉션으로 읽어 돌려준다.
        object? Raw(string name) => typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(scene.Game);
        Assert.True(Netstorm.Client.Mission.MissionGuideInput.QueueControlAction("missionbegin", "thewarbegins", scene.Input, scene.Strings));
        Assert.False(scene.MenuInput.Dispatch(scene.Input.Pop(false)));
        // 월드 적재와 첫 입력 전달이 끝날 때까지 진행한다.
        for (int frame = 0; frame < 6; frame++) scene.Frame();
        var session = (HostSession)Raw("_missionSession")!;
        object burning = Raw("_missionBurning")!;
        burning.GetType().GetMethod("BindCurrentView")!.Invoke(burning, [new Netstorm.Core.Display.DisplayRect(0, 0, 1024, 768)]);
        var types = ((ClientSurfaceGlobals)Raw("_surfaceGlobals")!).Storage.Types;
        int temple = Enumerable.Range(RawSidPool.FirstOrdinary, session.Pool.Capacity - RawSidPool.FirstOrdinary)
            .First(sid => (session.Pool.Slot(sid)[11] & (RawSidPool.FreeBit | RawSidPool.VoidBit)) == 0 && session.Pool.Slot(sid)[34] == 1
                && types[session.Pool.Slot(sid)[10]].Name.EndsWith("Vortex", StringComparison.Ordinal));
        session.Pool.AllocatedBytes(temple)[40] |= 1;
        BinaryPrimitives.WriteInt32LittleEndian(session.Pool.AllocatedBytes(temple)[26..], 0);
        _ = session.PlayerProcesses.AddSharedRegular(temple, 6700, 1f);
        // 신호 지연 1초와 건설 시간을 합친 충분한 게임 시간을 진행한다.
        for (int frame = 0; frame < 900; frame++)
        {
            session.ProcessTime.Value = frame * 0.05;
            scene.Frame();
            session.RunMissionFrame();
        }
        Assert.Equal(0, session.Pool.Slot(temple)[40] & 1);
        Assert.True(BinaryPrimitives.ReadInt32LittleEndian(session.Pool.Slot(temple)[26..]) > 0);
    }

    /// <summary>처음부터 있는 내 건물(신전·거주 구역)의 회수가 게임을 종료하지 않고 건물을 없앤다.</summary>
    /// <remarks>2026-12-19 2.302에서 추가했다. 회수 메뉴 명령을 이은 뒤 건물 종류별 삭제 경로를 확인한다.</remarks>
    [Theory]
    [InlineData("rainVortex")]
    [InlineData("residence")]
    public void SalvageOwnBuildingRemovesIt(string name)
    {
        using var scene = new TransitionScene();
        // 게임 객체의 비공개 필드 값을 이름으로 읽어 돌려준다.
        object? Raw(string field) => typeof(ClientHostGame).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(scene.Game);
        Assert.True(Netstorm.Client.Mission.MissionGuideInput.QueueControlAction("missionbegin", "thewarbegins", scene.Input, scene.Strings));
        Assert.False(scene.MenuInput.Dispatch(scene.Input.Pop(false)));
        // 월드 적재와 첫 입력 전달이 끝날 때까지 진행한다.
        for (int frame = 0; frame < 6; frame++) scene.Frame();
        var session = (HostSession)Raw("_missionSession")!;
        object burning = Raw("_missionBurning")!;
        burning.GetType().GetMethod("BindCurrentView")!.Invoke(burning, [new Netstorm.Core.Display.DisplayRect(0, 0, 1024, 768)]);
        var types = ((ClientSurfaceGlobals)Raw("_surfaceGlobals")!).Storage.Types;
        int building = Enumerable.Range(RawSidPool.FirstOrdinary, session.Pool.Capacity - RawSidPool.FirstOrdinary)
            .First(sid => (session.Pool.Slot(sid)[11] & (RawSidPool.FreeBit | RawSidPool.VoidBit)) == 0 && session.Pool.Slot(sid)[34] == 1
                && types[session.Pool.Slot(sid)[10]].Name == name);
        byte type = session.Pool.Slot(building)[10];
        Assert.True((bool)typeof(ClientHostGame).GetMethod("HandleNativeObjectCommand", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(scene.Game, [new InputEvent(0x0200005du, 0, building)])!);
        // 요청 전달과 삭제·환불 뒤 연출까지 충분히 진행한다.
        for (int frame = 0; frame < 600; frame++)
        {
            session.ProcessTime.Value = frame * 0.05;
            scene.Frame();
            session.RunMissionFrame();
        }
        Assert.True((session.Pool.Slot(building)[11] & 3) != 0 || session.Pool.Slot(building)[10] != type, $"{name} 회수 뒤에도 남음");
    }

    /// <summary>사제 대피가 게임을 종료하지 않고 사제를 지면의 다른 위치로 걷게 한다.</summary>
    /// <remarks>2026-12-19 2.303에서 추가했다. 대피의 세 호출 경로가 모두 미연결 예외였던 것을 고정한다.</remarks>
    [Fact]
    public void PriestPanicMovesPriestOnLand()
    {
        using var scene = new TransitionScene();
        // 게임 객체의 비공개 필드 값을 이름으로 읽어 돌려준다.
        object? Raw(string field) => typeof(ClientHostGame).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(scene.Game);
        Assert.True(Netstorm.Client.Mission.MissionGuideInput.QueueControlAction("missionbegin", "thewarbegins", scene.Input, scene.Strings));
        Assert.False(scene.MenuInput.Dispatch(scene.Input.Pop(false)));
        // 월드 적재와 첫 입력 전달이 끝날 때까지 진행한다.
        for (int frame = 0; frame < 6; frame++) scene.Frame();
        var session = (HostSession)Raw("_missionSession")!;
        object burning = Raw("_missionBurning")!;
        burning.GetType().GetMethod("BindCurrentView")!.Invoke(burning, [new Netstorm.Core.Display.DisplayRect(0, 0, 1024, 768)]);
        var types = ((ClientSurfaceGlobals)Raw("_surfaceGlobals")!).Storage.Types;
        int priest = Enumerable.Range(RawSidPool.FirstOrdinary, session.Pool.Capacity - RawSidPool.FirstOrdinary)
            .First(sid => (session.Pool.Slot(sid)[11] & (RawSidPool.FreeBit | RawSidPool.VoidBit)) == 0 && session.Pool.Slot(sid)[34] == 1
                && types[session.Pool.Slot(sid)[10]].Name.Contains("priest", StringComparison.OrdinalIgnoreCase));
        // 사제의 현재 좌표 가운데 지정 오프셋의 float 값을 읽는다.
        float Coordinate(int offset) => BinaryPrimitives.ReadSingleLittleEndian(session.Pool.Slot(priest)[offset..]);
        float x = Coordinate(14), y = Coordinate(18);
        // 대피 위치는 난수라 경로가 없는 곳이 뽑힐 수 있으므로 움직일 때까지 다시 대피시키며 진행한다.
        for (int frame = 0; frame < 600 && Coordinate(14) == x && Coordinate(18) == y; frame++)
        {
            if (frame % 60 == 0) session.RunWorldPriestPanic(priest);
            session.ProcessTime.Value = frame * 0.05;
            scene.Frame();
            session.RunMissionFrame();
        }
        Assert.True(Coordinate(14) != x || Coordinate(18) != y, "사제가 움직이지 않음");
    }

    /// <summary>지면을 잃은 운반체는 게임을 종료하지 않고 아래로 떨어진 뒤 사라진다.</summary>
    /// <remarks>2026-12-19 2.304에서 추가했다. 낙하 본체가 없어 서 있던 다리가 무너지면 종료되던 것을 고정한다.</remarks>
    [Fact]
    public void CarrierFallsAndDisappears()
    {
        using var scene = new TransitionScene();
        // 게임 객체의 비공개 필드 값을 이름으로 읽어 돌려준다.
        object? Raw(string field) => typeof(ClientHostGame).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(scene.Game);
        Assert.True(Netstorm.Client.Mission.MissionGuideInput.QueueControlAction("missionbegin", "thewarbegins", scene.Input, scene.Strings));
        Assert.False(scene.MenuInput.Dispatch(scene.Input.Pop(false)));
        // 월드 적재와 첫 입력 전달이 끝날 때까지 진행한다.
        for (int frame = 0; frame < 6; frame++) scene.Frame();
        var session = (HostSession)Raw("_missionSession")!;
        object burning = Raw("_missionBurning")!;
        burning.GetType().GetMethod("BindCurrentView")!.Invoke(burning, [new Netstorm.Core.Display.DisplayRect(0, 0, 1024, 768)]);
        // 시작 지도에는 운반체가 없어 사제 옆 지면에 Sun Walker(골렘)를 같은 공장으로 만든다.
        var storage = ((ClientSurfaceGlobals)Raw("_surfaceGlobals")!).Storage;
        uint walker = (uint)Enumerable.Range(0, storage.Types.Count).First(index => storage.Types[index].Name == "sunWalker");
        int carrier = storage.FactoryExecutor().Create(walker, 0);
        storage.SetAssetOwner(carrier, 1);
        storage.PopAsset(carrier, 96f, 108f, 0);
        Assert.True(RawCarrierRegular.HandlesVtable(BinaryPrimitives.ReadUInt32LittleEndian(session.Pool.Slot(carrier))));
        byte type = session.Pool.Slot(carrier)[10];
        Assert.True(session.PriestWorld.FallWalker(carrier));
        // 0.05초 간격의 낙하 100회가 끝날 때까지 진행한다.
        for (int frame = 0; frame < 400; frame++)
        {
            session.ProcessTime.Value = frame * 0.05;
            scene.Frame();
            session.RunMissionFrame();
        }
        Assert.True((session.Pool.Slot(carrier)[11] & 3) != 0 || session.Pool.Slot(carrier)[10] != type, "낙하한 운반체가 남음");
    }

    /// <summary>벌룬도 cpppj처럼 운반체 낙하 시작으로 떨어져 사라진다(R6-03, 2026-12-24 DN 2.415). 그전에는 "운반체가 아닌 walker 낙하 미복원"으로 종료했다.</summary>
    [Fact]
    public void BalloonFallsLikeCarrier()
    {
        using var scene = new TransitionScene();
        // 게임 객체의 비공개 필드 값을 이름으로 읽어 돌려준다.
        object? Raw(string field) => typeof(ClientHostGame).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(scene.Game);
        Assert.True(Netstorm.Client.Mission.MissionGuideInput.QueueControlAction("missionbegin", "thewarbegins", scene.Input, scene.Strings));
        Assert.False(scene.MenuInput.Dispatch(scene.Input.Pop(false)));
        // 미션 적재와 첫 입력 전달이 끝나도록 6프레임을 진행한다.
        for (int frame = 0; frame < 6; frame++) scene.Frame();
        var session = (HostSession)Raw("_missionSession")!;
        object burning = Raw("_missionBurning")!;
        burning.GetType().GetMethod("BindCurrentView")!.Invoke(burning, [new Netstorm.Core.Display.DisplayRect(0, 0, 1024, 768)]);
        var storage = ((ClientSurfaceGlobals)Raw("_surfaceGlobals")!).Storage;
        // 벌룬 가상 표를 갖는 생산 벌룬(바람·비·해) 중 첫 TYPE을 같은 공장으로 만든다.
        int balloon = 0;
        // 생산 벌룬 타입을 차례로 생성해 벌룬 가상 표를 쓰는 첫 객체를 찾는다.
        foreach (int index in Enumerable.Range(0, storage.Types.Count).Where(index => storage.Types[index].Name is "windBalloon" or "rainBalloon" or "sunBalloon"))
        {
            int created = storage.FactoryExecutor().Create((uint)index, 0);
            if (created != 0 && RawBalloonBody.HandlesVtable(BinaryPrimitives.ReadUInt32LittleEndian(session.Pool.Slot(created)))) { balloon = created; break; }
        }
        Assert.NotEqual(0, balloon);
        storage.SetAssetOwner(balloon, 1);
        storage.PopAsset(balloon, 96f, 108f, 0);
        byte type = session.Pool.Slot(balloon)[10];
        Assert.True(session.PriestWorld.FallWalker(balloon));
        // 추락시킨 벌룬의 동작이 진행되도록 400프레임을 돌린다.
        for (int frame = 0; frame < 400; frame++)
        {
            session.ProcessTime.Value = frame * 0.05;
            scene.Frame();
            session.RunMissionFrame();
        }
        Assert.True((session.Pool.Slot(balloon)[11] & 3) != 0 || session.Pool.Slot(balloon)[10] != type, "낙하한 벌룬이 남음");
    }

    /// <summary>걷는 유닛을 고른 상태에서 같은 자리의 객체가 갱신돼도 게임이 종료하지 않고 선택이 유지된다.</summary>
    /// <remarks>2026-12-19 2.305에서 추가했다. 선택 재검사가 미연결 예외였던 것을 고정한다.</remarks>
    [Fact]
    public void RepopOfSelectedWalkerKeepsRunning()
    {
        using var scene = new TransitionScene();
        // 게임 객체의 비공개 필드 값을 이름으로 읽어 돌려준다.
        object? Raw(string field) => typeof(ClientHostGame).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(scene.Game);
        typeof(ClientHostGame).GetField("_cursor", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(scene.Game,
            Activator.CreateInstance(typeof(ClientHostGame).Assembly.GetType("Netstorm.Client.Host.HostOriginalCursor", true)!, scene.Startup)!);
        Assert.True(Netstorm.Client.Mission.MissionGuideInput.QueueControlAction("missionbegin", "thewarbegins", scene.Input, scene.Strings));
        Assert.False(scene.MenuInput.Dispatch(scene.Input.Pop(false)));
        // 월드 적재와 첫 입력 전달이 끝날 때까지 진행한다.
        for (int frame = 0; frame < 6; frame++) scene.Frame();
        var session = (HostSession)Raw("_missionSession")!;
        object burning = Raw("_missionBurning")!;
        burning.GetType().GetMethod("BindCurrentView")!.Invoke(burning, [new Netstorm.Core.Display.DisplayRect(0, 0, 1024, 768)]);
        var storage = ((ClientSurfaceGlobals)Raw("_surfaceGlobals")!).Storage;
        uint walker = (uint)Enumerable.Range(0, storage.Types.Count).First(index => storage.Types[index].Name == "sunWalker");
        int golem = storage.FactoryExecutor().Create(walker, 0);
        storage.SetAssetOwner(golem, 1);
        storage.PopAsset(golem, 96f, 108f, 0);
        var selection = scene.Game.EnsureNativeUserSelection(session, storage.Types, storage);
        _ = session.SelectViaActiveSelection(unchecked((uint)golem), 1, 0);
        // 이동 유닛을 고르면 실제 입력처럼 좌표와 TYPE을 기억해 재검사 대상이 된다.
        selection.Remember(BitConverter.SingleToUInt32Bits(96f), BitConverter.SingleToUInt32Bits(108f), walker);
        // 같은 자리에 다시 올려 선택 재검사를 지나가게 한다.
        session.RepopWorldObject(golem, 0);
        storage.PopAsset(storage.FactoryExecutor().Create(walker, 0), 100f, 108f, 0);
        session.RunMissionFrame();
        Assert.Equal(0, session.Pool.Slot(golem)[11] & (RawSidPool.FreeBit | RawSidPool.VoidBit));
    }

    /// <summary>사용자 이동 요청으로 내 사제가 걸어간다.</summary>
    /// <remarks>2026-12-19 2.305에서 추가했다. 이동 수신이 운반체 경로만 시작해 사제를 보내면 게임이 종료됐다.</remarks>
    [Fact]
    public void RequestedPriestMoveStartsWalking()
    {
        using var scene = new TransitionScene();
        // 게임 객체의 비공개 필드 값을 이름으로 읽어 돌려준다.
        object? Raw(string field) => typeof(ClientHostGame).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(scene.Game);
        Assert.True(Netstorm.Client.Mission.MissionGuideInput.QueueControlAction("missionbegin", "thewarbegins", scene.Input, scene.Strings));
        Assert.False(scene.MenuInput.Dispatch(scene.Input.Pop(false)));
        // 월드 적재와 첫 입력 전달이 끝날 때까지 진행한다.
        for (int frame = 0; frame < 6; frame++) scene.Frame();
        var session = (HostSession)Raw("_missionSession")!;
        object burning = Raw("_missionBurning")!;
        burning.GetType().GetMethod("BindCurrentView")!.Invoke(burning, [new Netstorm.Core.Display.DisplayRect(0, 0, 1024, 768)]);
        var types = ((ClientSurfaceGlobals)Raw("_surfaceGlobals")!).Storage.Types;
        int priest = Enumerable.Range(RawSidPool.FirstOrdinary, session.Pool.Capacity - RawSidPool.FirstOrdinary)
            .First(sid => (session.Pool.Slot(sid)[11] & (RawSidPool.FreeBit | RawSidPool.VoidBit)) == 0 && session.Pool.Slot(sid)[34] == 1
                && types[session.Pool.Slot(sid)[10]].Name.Contains("priest", StringComparison.OrdinalIgnoreCase));
        // 사제의 현재 좌표 가운데 지정 오프셋의 float 값을 읽는다.
        float Coordinate(int offset) => BinaryPrimitives.ReadSingleLittleEndian(session.Pool.Slot(priest)[offset..]);
        float x = Coordinate(14);
        session.RequestWorldCarrierMove(priest, new RawPathPoint(x + 6, Coordinate(18)), 0);
        // 요청 전달과 걷기 시간을 진행한다.
        for (int frame = 0; frame < 300; frame++)
        {
            session.ProcessTime.Value = frame * 0.05;
            scene.Frame();
            session.RunMissionFrame();
        }
        Assert.True(Coordinate(14) > x + 3, $"사제가 가지 않음 {Coordinate(14)}");
    }

    /// <summary>메뉴 Multiplayer는 마지막 온라인 Fort를 State6으로 읽고, Fort가 없는 새 사용자에서도 종료하지 않는다.
    /// 2.313의 안내 창을 옵션 창 흐름으로 바꾸며 2026-12-20 2.334에서 고쳤다.</summary>
    [Fact]
    public void MultiplayerRequestsOnlineFortRead()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new TransitionScene();
        var state = (ClientLocalStateGlobals)typeof(ClientHostGame).GetField("_localState", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(scene.Game)!;
        scene.Game.DispatchNativeMainMenuCommand(new MainMenuAction("Multiplayer", ""));
        Assert.Equal(6u, BinaryPrimitives.ReadUInt32LittleEndian(state.State.Next.Span));
    }

    /// <summary>아직 아무것도 든 적이 없는 미션에서 정지와 해제가 종료 없이 된다.</summary>
    /// <remarks>2026-12-19 2.315에서 추가했다. 게임 메뉴 Pause가 "세션 커서 수명 미연결"로 종료하던 결함을 고정한다.</remarks>
    [Fact]
    public void PauseBeforeTakingAnythingDoesNotFail()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new TransitionScene();
        Assert.True(Netstorm.Client.Mission.MissionGuideInput.QueueControlAction("missionbegin", "thewarbegins", scene.Input, scene.Strings));
        Assert.False(scene.MenuInput.Dispatch(scene.Input.Pop(false)));
        // 월드 적재와 첫 입력 전달이 끝날 때까지 진행한다.
        for (int frame = 0; frame < 6; frame++) scene.Frame();
        // 두 번 보내 정지와 해제를 모두 지난다.
        for (int toggle = 0; toggle < 2; toggle++) Assert.True(scene.Game.DispatchNativeGameMenuPause(new(0x020000cfu, 0, 0)));
    }

    /// <summary>원본 설정에서 Help ▸ Technical Help 명령은 아무 일 없이 지나간다.</summary>
    /// <remarks>2026-12-19 2.314에서 추가했다. "기술 도움말 실행 미연결"로 게임을 종료하던 결함을 고정한다.</remarks>
    [Fact]
    public void TechnicalHelpWithoutConfigurationDoesNothing()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new TransitionScene();
        scene.Input.PushCommand(0x02000049, 0, 0);
        Assert.False(scene.MenuInput.Dispatch(scene.Input.Pop(false)));
    }

    /// <summary>미션 덱에 여러 칸짜리 다리 조각이 채워지고, 덱 항목을 처음 잡아도 커서가 설치돼 종료하지 않는다.</summary>
    /// <remarks>2026-12-19 2.297에서 추가했다. 메뉴 경로 덱이 비던 것(생산 유지 Idle 꺼짐)·모든 조각이 1칸이던 것(빈 패턴 표)·
    /// 덱 항목 클릭이 게임을 종료하던 것(커서 미설치)을 고정한다.</remarks>
    [Fact]
    public void MenuMissionDeckShowsBridgeShapesAndTakesPiece()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new TransitionScene();
        var game = scene.Game;
        // 게임 객체의 비공개 필드 값을 이름으로 읽어 형 변환 없이 돌려준다.
        object? Raw(string name) => typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game);
        Assert.True(MissionGuideInput.QueueControlAction("missionbegin", "thewarbegins", scene.Input, scene.Strings));
        Assert.False(scene.MenuInput.Dispatch(scene.Input.Pop(false)));
        // 미션 적재가 끝나도록 6프레임을 진행한다.
        for (int frame = 0; frame < 6; frame++) scene.Frame();
        var session = (HostSession)Raw("_missionSession")!;
        var panel = (HostProductionWindows)Raw("_missionProduction")!;
        var tree = ((HostMainMenu)Raw("_mainMenu")!).Tree;
        // 프레임 입력만 도는 검사 틀이므로 생산 루트의 유지 Idle을 직접 부른다. 켜짐 여부는 아래에서 확인한다.
        Assert.NotEqual(0u, tree.Node(panel.RootToken).Flags & 0x80u);
        // 조각은 시간 간격을 두고 하나씩 채워지며 첫 조각은 항상 1칸이므로 몇 번 더 기다린다.
        for (int round = 0; round < 8; round++)
        {
            panel.Idle(panel.RootToken);
            Thread.Sleep(350);
        }
        var root = (ProductionRootNode)panel.Node(panel.RootToken)!;
        var cells = new List<int>();
        var pieces = new List<int>();
        // 다리 격자의 자식 항목을 차례로 훑어 조각 번호와 칸 수를 모은다.
        for (uint item = panel.Node(root.BridgeGrid)!.Child; item != 0; item = tree.Node(item).Next)
        {
            if (panel.Node(item) is not InventoryItemNode node) continue;
            pieces.Add(unchecked((int)node.Content));
            int count = 0;
            // 재고 항목 하나에 달린 자식 노드 수를 센다.
            for (uint child = node.Child; child != 0; child = tree.Node(child).Next) count++;
            cells.Add(count);
        }
        Assert.NotEmpty(cells);
        Assert.True(cells.Any(count => count > 1), "cells=" + string.Join(",", cells) + " w12=" + string.Join(",", pieces.Select(piece => BinaryPrimitives.ReadUInt16LittleEndian(session.Pool.Slot(piece)[12..]))));
        // 검사 틀은 그래픽 장치를 만들지 않으므로 실제 원본 커서 객체만 공급한다.
        typeof(ClientHostGame).GetField("_cursor", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(game,
            Activator.CreateInstance(typeof(ClientHostGame).Assembly.GetType("Netstorm.Client.Host.HostOriginalCursor", throwOnError: true)!, scene.Startup));
        Assert.False(session.HasCursorRuntimeForState);
        typeof(ClientHostGame).GetMethod("TakeNativeProductionContent", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(game, [(uint)pieces[0], 1u]);
        Assert.True(session.HasCursorRuntimeForState);
        // 든 조각은 월드 목록의 미리보기 항목(본체·설명 한 쌍)으로 모인다. (2.298)
        var preview = Netstorm.Client.Display.CursorPreviewRender.Collect(session.CursorPreviewState!, 5000);
        Assert.NotEmpty(preview);
        Assert.Equal(0, preview.Count % 2);
        Assert.All(preview, entry => Assert.Equal(4, entry.Kind));
    }

    /// <summary>메뉴 경로 미션의 GetTechnology 명령이 로컬 플레이어의 기술 내용물을 더한다.</summary>
    /// <remarks>2026-12-19 2.290에서 사용자 제작 미션의 기술 지급이 무시되던 빈틈을 고정하려고 추가했다.</remarks>
    [Fact]
    public void MenuMissionGetTechnologyAddsContentForm()
    {
        if (!OperatingSystem.IsWindows())
            return;
        using var scene = new TransitionScene();
        var game = scene.Game;
        // 게임 객체의 비공개 필드 값을 이름으로 읽어 형 변환 없이 돌려준다.
        object? Raw(string name) => typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game);
        Assert.True(MissionGuideInput.QueueControlAction("missionbegin", "BC1Menu", scene.Input, scene.Strings));
        Assert.False(scene.MenuInput.Dispatch(scene.Input.Pop(false)));
        // 안내 단계와 월드 설치가 끝날 때까지 실제 프레임을 돌린다.
        for (int frame = 0; frame < 4; frame++) scene.Frame();
        var session = (HostSession)Raw("_missionSession")!;
        uint parent = session.PlayerWorld.CurrentTechnology();
        Assert.NotEqual(0u, parent);
        // 기술 지급 시험에서 배우게 하는 타입 번호다.
        const int learned = 87;
        // 현재 기술 객체에 해당 타입이 담겨 있는지 돌려준다.
        bool Has() => session.PriestWorld.Carrier.FindContained((int)parent, 4, learned, 0) != 0;
        Assert.False(Has());
        uint code = DialogScriptCommands.Lookup("GetTechnology");
        Assert.Equal(0x0200009fu, code);
        Assert.True(game.DispatchNativeKnowledgeCommand(new InputEvent(code, 0, learned)));
        Assert.True(Has());
    }

    /// <summary>대본의 CheatAllTechnology는 고른 원소의 기술만 한 번씩 준다.</summary>
    /// <remarks>2026-12-25 DN 2.462에서 사용자 제작 미션(vn10·vn11·BCFury)의 원소 지급이 무시되던 빈틈을 고정하려고 추가했다.</remarks>
    [Fact]
    public void MenuMissionThemeTechnologyAddsEachMissingTypeOnce()
    {
        if (!OperatingSystem.IsWindows())
            return;
        using var scene = new TransitionScene();
        Assert.True(MissionGuideInput.QueueControlAction("missionbegin", "BC1Menu", scene.Input, scene.Strings));
        Assert.False(scene.MenuInput.Dispatch(scene.Input.Pop(false)));
        // 안내 단계와 월드 설치가 끝날 때까지 실제 프레임을 돌린다.
        for (int frame = 0; frame < 4; frame++) scene.Frame();
        var session = (HostSession)typeof(ClientHostGame).GetField("_missionSession", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(scene.Game)!;
        var surface = (ClientSurfaceGlobals)typeof(ClientHostGame).GetField("_surfaceGlobals", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(scene.Game)!;
        var types = surface.Storage.Types;
        int parent = (int)session.PlayerWorld.CurrentTechnology();
        // 지정 원소에 속하고 그룹 10이 아닌 타입 번호 목록을 돌려준다.
        int[] Themed(int theme) => Enumerable.Range(0, types.Count).Where(type => types[type].Theme == theme && types[type].Group != 10).ToArray();
        // 기술 객체 안에서 해당 타입의 index번째 내용물을 찾아 돌려준다.
        int Found(int type, uint index) => session.PriestWorld.Carrier.FindContained(parent, 4, (uint)type, index);
        int[] others = Themed(3).Where(type => Found(type, 0) == 0).ToArray();
        Assert.NotEmpty(others);
        // 같은 원소를 두 번 줘도 기술은 하나씩만 있어야 한다.
        for (int turn = 0; turn < 2; turn++) session.GiveThemeTechnology(1);
        Assert.NotEmpty(Themed(1));
        Assert.All(Themed(1), type => { Assert.NotEqual(0, Found(type, 0)); Assert.Equal(0, Found(type, 1)); });
        Assert.All(others, type => Assert.Equal(0, Found(type, 0)));
    }

    /// <summary>미션 초기 사제 배치가 실제 설치 월드에서 원문 진단만을 내리는지 확인한다.</summary>
    /// <remarks>
    /// 사용법은 설치된 미션 세션에서 직접 호출한다. 출하 요새(BC1Menu)는 발동 조건(깃발 설정·빈 지역)에
    /// 해당하지 않아 설치 중에는 호출되지 않으므로, 배선 자체를 검증하려고 임의 지역 0~8에 직접 내려본다.
    /// 결과는 성공이거나 원문 배치 불가 진단(MissingPlacement)이어야 하며 DN 장치 미연결 진단이
    /// 나오면 배선이 깨진 것이다. 2026-12-07 H-3a3에서 초기 사제 배치 연결을 고정하려고 추가했다.
    /// </remarks>
    [Fact]
    public void RealMissionPriestPopulatePreservesOriginalDiagnostic()
    {
        if (!OperatingSystem.IsWindows())
            return;
        using var scene = new TransitionScene();
        var game = scene.Game;
        // 게임의 비공개 필드를 리플렉션으로 읽는다.
        T Field<T>(string name) where T : class => (T)typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game)!;
        // 게임 객체의 비공개 필드 값을 이름으로 읽어 형 변환 없이 돌려준다.
        object? Raw(string name) => typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game);
        Assert.True(MissionGuideInput.QueueControlAction("missionbegin", "BC1Menu", scene.Input, scene.Strings));
        Assert.False(scene.MenuInput.Dispatch(scene.Input.Pop(false)));
        scene.Frame();
        scene.Frame();
        // 셋째 프레임에서 설치·Start와 단계 4를 진행한 세션을 검사한다.
        scene.Frame();
        var session = (HostSession)Raw("_missionSession")!;
        var surface = Field<ClientSurfaceGlobals>("_surfaceGlobals");
        // 아홉 구역마다 초기 사제 배치를 시도한다.
        for (int region = 0; region < 9; region++)
        {
            try
            {
                session.PopulateInitialMissionFortPriest(surface, region, null, (kind, text) => { });
            }
            catch (System.InvalidOperationException ex) when (ex.Message.Contains("MissingPlacement"))
            {
                continue;
            }
        }
    }

    /// <summary>두 번째 미션 설치가 이전 세션의 미니맵 대여 없이 같은 자리에 결속되는지 확인한다.</summary>
    /// <remarks>
    /// 사용법은 실제 메뉴 입력 분배 뒤 프레임 입력만 호출한다. 메뉴→미션→다음 미션 전환에서 이전 세션의
    /// 미니맵 대여(추가 실행기 쌍)가 남지 않고 새 세션에 다시 결속됨을 실제 Game 장치로 확인한다(H-3 왕복과 함께).
    /// 대여 중복이면 설치 본체가 `미니맵 월드 대여 중복`으로 실패하므로 설치 성공 자체가 반납의 증거다.
    /// 2026-12-07 R5-4c3c2용으로 추가했다.
    /// </remarks>
    [Fact]
    public void RealSecondMissionInstallReleasesPreviousMinimapLease()
    {
        if (!OperatingSystem.IsWindows())
            return;
        using var scene = new TransitionScene();
        var game = scene.Game;
        // 게임의 비공개 필드를 리플렉션으로 읽는다.
        T Field<T>(string name) where T : class => (T)typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game)!;
        // 게임 객체의 비공개 필드 값을 이름으로 읽어 형 변환 없이 돌려준다.
        object? Raw(string name) => typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game);
        // 미니맵에 추가로 등록된 Pop 항목 수를 돌려준다.
        int AdditionalPairs()
        {
            object minimap = game.NativeMinimap;
            var pairs = (System.Collections.ICollection)minimap.GetType().GetField("_additionalPops", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(minimap)!;
            return pairs.Count;
        }
        // 첫 미션 설치: 미니맵이 새 세션 실행기 쌍에 결속된다.
        Assert.True(MissionGuideInput.QueueControlAction("missionbegin", "BC1Menu", scene.Input, scene.Strings));
        Assert.False(scene.MenuInput.Dispatch(scene.Input.Pop(false)));
        scene.Frame();
        scene.Frame();
        scene.Frame();
        object? first = Raw("_missionSession");
        Assert.NotNull(first);
        Assert.Equal(2, AdditionalPairs());
        // 같은 미션을 다시 시작하면 Begin이 이전 Guide를 반납하고 새로 만든다. 단계 0·1이 돌면 전환이 예약된다.
        // 첫 월드의 AI가 입력 큐에 넣은 요청을 비운다. 남겨 두면 아래 Pop이 MissionBegin 대신 그 사건을 꺼낸다.
        // 서버 권한으로 월드를 조립해 AI가 실제로 동작하게 된 2026-12-20 2.335에서 추가했다.
        for (int drained = 0; drained < 40 && scene.Input.Pop(false).Code != 0; drained++) { }
        Assert.True(MissionGuideInput.QueueControlAction("missionbegin", "BC1Menu", scene.Input, scene.Strings));
        Assert.False(scene.MenuInput.Dispatch(scene.Input.Pop(false)));
        scene.Frame();
        scene.Frame();
        Assert.True(Field<ClientStateTransitionQueue>("_nativeTransitions").Pending);
        Assert.Equal(2, AdditionalPairs());
        Assert.Same(first, Raw("_missionSession"));
        // 다음 루프 설치: 정리가 이전 Runtime·미니맵 대여를 반납하고 새 세션에 결속한다.
        scene.Frame();
        object? second = Raw("_missionSession");
        Assert.NotNull(second);
        Assert.NotSame(first, second);
        Assert.Equal(2, AdditionalPairs());
    }

    /// <summary>설치된 미션의 생산 사건·내용물 정렬·유지 Idle이 명시 실패 없이 도는지 확인한다.</summary>
    /// <remarks>
    /// 사용법은 메뉴 경로 미션 설치 뒤 실제 Game 장치만 쓴다. H-3a 설치는 Load9를 타지 않으므로
    /// 완전 적재 표시(NativeLoaded)는 거짓이지만, 2.273에서 World 적재 완료 관문(CompleteMissionWorldLoad)을
    /// 생산 갱신·유지에 연결해 원문 Session::loaded와 같은 위치에서 내용물 정렬과 유지가 실제로 돈다.
    /// 2026-12-07 R5-4c4b용으로 추가했고 2026-12-18 2.273에서 미션 World 적재 관문에 맞춰 갱신했다.
    /// </remarks>
    [Fact]
    public void RealInstalledMissionProductionEventsAndSortingRunWithoutExplicitFailure()
    {
        if (!OperatingSystem.IsWindows())
            return;
        using var scene = new TransitionScene();
        var game = scene.Game;
        // 게임 객체의 비공개 필드 값을 이름으로 읽어 형 변환 없이 돌려준다.
        object? Raw(string name) => typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game);
        Assert.True(MissionGuideInput.QueueControlAction("missionbegin", "BC1Menu", scene.Input, scene.Strings));
        Assert.False(scene.MenuInput.Dispatch(scene.Input.Pop(false)));
        scene.Frame();
        scene.Frame();
        scene.Frame();
        var session = Assert.IsType<HostSession>(Raw("_missionSession"));
        // H-3a 설치는 Load9(아홉 하위 단계)를 타지 않으므로 완전 적재 표시는 거짓이다(모듈 준비·로그인 완료와 구별).
        Assert.False(session.NativeLoaded);
        Assert.True(session.OwnerMode.Battle);
        Assert.False(session.OwnerMode.Fort);
        Assert.False(session.OwnerMode.Challenge);
        // 미션 World 적재 관문이 열려 내용물 정렬·동기화가 실제로 한 번 돌고 변경 알림을 비운다.
        Assert.True(session.UpdateProductionContents());
        Assert.False(session.UpdateProductionContents());
        var panel = Assert.IsType<HostProductionWindows>(Raw("_missionProduction"));
        Assert.NotEqual(0u, panel.RootToken);
        // 생산 동기 사건(0x0200003d)은 격자만 묶고 동기 요청 0과 1 모두 설치된 세션에서 정상 복귀한다.
        Assert.Equal(0u, panel.Handle(panel.RootToken, 0x0200003d, 0, 0));
        Assert.Equal(0u, panel.Handle(panel.RootToken, 0x0200003d, 1, 0));
        // 루트 유지 Idle은 같은 관문에서 명시 실패 없이 돈다.
        panel.Idle(panel.RootToken);
        // 유지 본체도 설치된 세션에서 만들고 돌릴 수 있다(실제 World 적재 관문에서 유지 실행).
        var maintenance = session.MakeProductionMaintenance(new ProductionMaintenanceGlobals(), new ProductionMaintenancePanel(), () => 1.0, _ => { });
        maintenance.Run();
    }

    /// <summary>미션 진입 Root가 UberRoot 패널(네 자식·메시지 공장)을 소유하는지 확인한다.</summary>
    /// <remarks>
    /// 사용법은 메뉴 경로 미션 설치 뒤 실제 Game 장치만 쓴다. 직접 진입과 달리 메뉴 경로는
    /// State7 앞부분 정리(킬→청소→ReplaceUber)→본체 설치 순서로 돌고, 정리가 부순 패널 자리부터
    /// Replace가 같은 트리에 UberRoot 루트를 세운다. 본체 설치는 임시 직접 생성이 아니라
    /// CurrentNativeMissionHud 경로(RequireChild)로 같은 패널을 잇는다.
    /// 탐침의 명시 호출 없이(Replace 직접 호출 없음) 진입만으로 소유한다.
    /// 2026-12-07 R5-4d2용으로 추가했다.
    /// </remarks>
    [Fact]
    public void RealMissionEntryOwnsUberRootPanels()
    {
        if (!OperatingSystem.IsWindows())
            return;
        using var scene = new TransitionScene();
        var game = scene.Game;
        // 게임 객체의 비공개 필드 값을 이름으로 읽어 형 변환 없이 돌려준다.
        object? Raw(string name) => typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game);
        var menu = (HostMainMenu)typeof(ClientHostGame).GetField("_mainMenu", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game)!;
        uint before = menu.Tree.Create.Entries[0];
        Assert.True(MissionGuideInput.QueueControlAction("missionbegin", "BC1Menu", scene.Input, scene.Strings));
        Assert.False(scene.MenuInput.Dispatch(scene.Input.Pop(false)));
        scene.Frame();
        scene.Frame();
        scene.Frame();
        uint after = menu.Tree.Create.Entries[0];
        Assert.NotEqual(before, after);
        Assert.IsType<UberRootNode>(menu.Tree.Node(after));
        Assert.True(game.NativeUberRoot.Current());
        var root = Assert.IsType<UberRootNode>(HostUberRoot.CurrentRoot(menu.Tree, game.NativeUberRoot));
        Assert.Same(root, menu.Tree.Node(after));
        var missionRoot = typeof(ClientHostGame).GetMethod("CurrentNativeMissionHud", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(game, null);
        Assert.Same(root, missionRoot);
        var minimap = game.NativeMinimap;
        var panel = Assert.IsType<HostProductionWindows>(Raw("_missionProduction"));
        Assert.Equal(root.Minimap, minimap.RootToken);
        Assert.Equal(root.Production, panel.RootToken);
        // 채팅 공장도 같은 교체가 부른다. (2026-12-25 DN 2.466 RU-3b)
        Assert.Equal(root.Chat, game.NativeChatWindows.CurrentRoot);
        Assert.NotEqual(0u, root.Chat);
    }

    /// <summary>설치된 미션의 일반 자산 제출이 실제 출력기로 명시 실패 없이 도는지 확인한다.</summary>
    /// <remarks>
    /// 사용법은 메뉴 경로 미션 설치 뒤 실제 Game 장치만 쓴다. 제품이 묶은 출력기(_worldSprites)와
    /// 효과(_missionBurning)를 그대로 빌려 수집 항목을 제출하고 UI 갈고리는 비워 둔다(수집 없음).
    /// 진입 시점 수집물은 그리기 대상이 없는 표시 항목뿐이므로 픽셀 단언은 두지 않는다(화소 일치는 R5-5 라이브 대조).
    /// 다리 수명 숫자 표시·메타 전용 추가 그림·실제 비행 기한은 별도 원본 근거·R6 의존으로 남긴다.
    /// 2026-12-07 R5-3d용으로 추가했다.
    /// </remarks>
    [Fact]
    public void RealInstalledMissionSubmitKind013WithoutExplicitFailure()
    {
        if (!OperatingSystem.IsWindows())
            return;
        using var scene = new TransitionScene();
        var game = scene.Game;
        // 게임 객체의 비공개 필드 값을 이름으로 읽어 형 변환 없이 돌려준다.
        object? Raw(string name) => typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game);
        Assert.True(MissionGuideInput.QueueControlAction("missionbegin", "BC1Menu", scene.Input, scene.Strings));
        Assert.False(scene.MenuInput.Dispatch(scene.Input.Pop(false)));
        scene.Frame();
        scene.Frame();
        scene.Frame();
        var session = Assert.IsType<HostSession>(Raw("_missionSession"));
        var collected = session.CollectWorldDrawing(new(0, 0, 1024, 768));
        Assert.NotEmpty(collected.Entries);
        Assert.Contains(collected.Entries, entry => entry.Kind == 0);
        var shapesDb = Assert.IsType<Netstorm.Client.Display.ShapeDatabase>(Raw("_worldShapesDb"));
        var sprites = Assert.IsType<SpriteWorldRenderer>(Raw("_worldSprites"));
        var burning = Assert.IsType<HostMissionBurning>(Raw("_missionBurning"));
        typeof(ClientHostGame).GetMethod("RefreshWorldTileModes", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(game, null);
        var modes = Assert.IsType<RawTileDrawModes>(Raw("_worldTileModes"));
        byte[] pixels = new byte[1024 * 768];
        var uiHit = new List<uint>();
        // kind 2 수집이 없으므로 UI 출력기는 호출되지 않아야 한다(라이브와 같은 분리).
        session.SubmitWorldDrawing(pixels, 1024, 768, new(0, 0, 1024, 768), shapesDb, modes, sprites, (token, cut) => burning.DrawCollected(token, cut), ui: uiHit.Add);
        Assert.Empty(uiHit);
    }

    /// <summary>설치된 미션의 건설 과정 수집이 실제 출력기로 명시 실패 없이 도는지 확인한다.</summary>
    /// <remarks>
    /// 사용법은 메뉴 경로 미션 설치 뒤 실제 Game 장치만 쓴다. 라이브와 같이 뷰를 묶은 뒤 건설 과정을
    /// 만들고 수집 항목을 제품이 묶은 출력기(_worldSprites)·효과(_missionBurning)로 제출한다.
    /// UI 갈고리는 수집이 없으므로 호출되지 않아야 한다. 실제 게임 건설 조작(덱 취득·내려놓기)과
    /// CPP 효과 픽셀 대조는 R5-5 실제 플레이 확인으로 남긴다.
    /// 2026-12-07 R5-3e용으로 추가했다.
    /// </remarks>
    [Fact]
    public void RealInstalledMissionConstructionSubmitWithoutExplicitFailure()
    {
        if (!OperatingSystem.IsWindows())
            return;
        using var scene = new TransitionScene();
        var game = scene.Game;
        // 게임 객체의 비공개 필드 값을 이름으로 읽어 형 변환 없이 돌려준다.
        object? Raw(string name) => typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game);
        Assert.True(MissionGuideInput.QueueControlAction("missionbegin", "BC1Menu", scene.Input, scene.Strings));
        Assert.False(scene.MenuInput.Dispatch(scene.Input.Pop(false)));
        scene.Frame();
        scene.Frame();
        scene.Frame();
        var session = Assert.IsType<HostSession>(Raw("_missionSession"));
        var menu = (HostMainMenu)typeof(ClientHostGame).GetField("_mainMenu", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game)!;
        var burning = Assert.IsType<HostMissionBurning>(Raw("_missionBurning"));
        var view = menu.CurrentMapView;
        burning.BindCurrentView(new Netstorm.Core.Display.DisplayRect(view.Left, view.Top, view.Right, view.Bottom));
        int parent = session.BuildPlayerWorldHooks().Create!(85, 2);
        Span<byte> raw = session.Pool.AllocatedBytes(parent); raw[11] &= 0xf8; raw[40] |= 1;
        BinaryPrimitives.WriteSingleLittleEndian(raw[14..], 20); BinaryPrimitives.WriteSingleLittleEndian(raw[18..], 20);
        BinaryPrimitives.WriteInt32LittleEndian(session.Pool.AllocatedBytes(parent)[26..], session.Reward.MaxHitPoints(parent) - 1);
        _ = session.WorldConstruction.Add(parent, false);
        burning.PrepareFrame(1.0, 1);
        // 연소 효과와 프로세스가 진행되도록 24프레임을 준비하고 커널을 돌린다.
        for (int frame = 0; frame < 24; frame++) { burning.PrepareFrame(1.0 + frame * 0.05, (uint)frame); session.Kernel.RunFrame(); }
        var collected = session.CollectWorldDrawing(new(0, 0, 1024, 768));
        Assert.Contains(collected.Entries, entry => entry.Kind == 3);
        var shapesDb = Assert.IsType<Netstorm.Client.Display.ShapeDatabase>(Raw("_worldShapesDb"));
        var sprites = Assert.IsType<SpriteWorldRenderer>(Raw("_worldSprites"));
        typeof(ClientHostGame).GetMethod("RefreshWorldTileModes", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(game, null);
        var modes = Assert.IsType<RawTileDrawModes>(Raw("_worldTileModes"));
        byte[] pixels = new byte[1024 * 768];
        var uiHit = new List<uint>();
        var drawn3 = new List<uint>();
        session.SubmitWorldDrawing(pixels, 1024, 768, new(0, 0, 1024, 768), shapesDb, modes, sprites, (token, cut) => { drawn3.Add(token); burning.DrawCollected(token, cut); }, ui: uiHit.Add);
        Assert.NotEmpty(drawn3);
        Assert.Empty(uiHit);
    }

    /// <summary>원문에 없는 미션 전환 명령은 소비하지 않고 명시 실패한다.</summary>
    [Fact]
    public void UnknownMissionTransitionCommandFails()
    {
        if (!OperatingSystem.IsWindows())
            return;
        using var scene = new MinimalScene();
        var game = scene.Game;
        // 게임의 비공개 필드를 리플렉션으로 읽는다.
        T Field<T>(string name) where T : class => (T)typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game)!;
        Field<ClientStateTransitionQueue>("_nativeTransitions").Post(new ClientDialogAction { Command = "NoSuchCommand", Argument = "x" });
        var unknown = Assert.Throws<InvalidOperationException>(() => game.PollNativeMissionTransition());
        Assert.Contains("원문 명령 위반", unknown.Message);
    }

    /// <summary>메뉴 경로 미션 월드 적재가 내부 수송을 묶되 접속을 앞당기지 않는다.</summary>
    /// <remarks>
    /// 사용법은 실제 메뉴 Begin 뒤 3프레임 설치와 같은 장치를 쓴다. 원문 `UberGump.cpp:1230`처럼
    /// `InternalMission` 역할의 실제 내부 수송을 같은 Runtime 수명으로 대여하며 생성/바인딩으로 접속하지 않는다.
    /// 2026-12-10 1.956에서 R6 SL-9d2a용으로 추가했다.
    /// </remarks>
    [Fact]
    public void RealMissionWorldBindsInternalTransportWithoutAdvancingConnection()
    {
        if (!OperatingSystem.IsWindows())
            return;
        using var scene = new TransitionScene();
        var game = scene.Game;
        // 게임 객체의 비공개 필드를 이름으로 읽어 돌려준다.
        object? Raw(string field) => typeof(ClientHostGame).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game);
        Assert.True(MissionGuideInput.QueueControlAction("missionbegin", "BC1Menu", scene.Input, scene.Strings));
        Assert.False(scene.MenuInput.Dispatch(scene.Input.Pop(false)));
        scene.Frame();
        scene.Frame();
        scene.Frame();
        var session = Assert.IsType<HostSession>(Raw("_missionSession"));
        var runtime = Assert.IsType<HostMissionRuntime>(Raw("_missionRuntime"));

        // 원문 1230처럼 내부 수송이 같은 Runtime 수명으로 묶인다
        Assert.True(session.HasCampaignTransport);
        Assert.Equal(Netstorm.Net.CompositeTransportRole.InternalMission, session.CampaignTransport.Transport.Role);

        // 생성/바인딩으로 접속을 앞당기지 않는다
        Assert.False(session.CampaignTransport.Exists(9));
        Assert.False(session.CampaignTransport.IsOpen(9));
        Assert.Equal(0, session.CampaignTransport.Poll());

        // 중복 바인딩은 거부된다
        Assert.Throws<InvalidOperationException>(() => game.BindNativeCampaignTransport(session, runtime));
    }

    /// <summary>미션 수송 대여가 반납 뒤에 남지 않는다.</summary>
    /// <remarks>
    /// 사용법은 위 설치와 같은 장치를 쓴다. 세션 반납(`DetachCampaignTransport`, 제품 반납은
    /// `ReleasePlayerRecordViewsForState`→`ReleasePlayerRecordViews`에서 같은 대여를 끊는다) 뒤에는
    /// 대여가 남지 않고 조회가 거부된다. 2026-12-10 1.956에서 R6 SL-9d2a용으로 추가했다.
    /// </remarks>
    [Fact]
    public void RealMissionTransportDetachesWithoutLeavingLease()
    {
        if (!OperatingSystem.IsWindows())
            return;
        using var scene = new TransitionScene();
        var game = scene.Game;
        // 게임 객체의 비공개 필드를 이름으로 읽어 돌려준다.
        object? Raw(string field) => typeof(ClientHostGame).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game);
        Assert.True(MissionGuideInput.QueueControlAction("missionbegin", "BC1Menu", scene.Input, scene.Strings));
        Assert.False(scene.MenuInput.Dispatch(scene.Input.Pop(false)));
        scene.Frame();
        scene.Frame();
        scene.Frame();
        var session = Assert.IsType<HostSession>(Raw("_missionSession"));
        Assert.True(session.HasCampaignTransport);

        // 반납 뒤에는 대여가 남지 않는다
        session.DetachCampaignTransport();
        Assert.False(session.HasCampaignTransport);
        Assert.Throws<InvalidOperationException>(() => session.CampaignTransport);
    }

    /// <summary>같은 세션의 로그인 단계를 지정한 값으로 둔다. 원문 단계 합성 없이 현재 값만 바꾼다.</summary>
    /// <param name="session">단계를 바꿀 실제 세션이다.</param>
    /// <param name="phase">지정할 실제 단계다.</param>
    private static void SetMissionFortPhase(HostSession session, uint phase)
    {
        // 내부 로그인 상태는 제품 시작 뒤에만 존재한다
        var login = (HostSessionMissionFortLogin?)typeof(HostSession).GetField("_missionFortLogin", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(session);
        Assert.NotNull(login);
        login.Phase = phase;
    }

    /// <summary>제품 부모의 로그인 시작이 7 확정 뒤 단계 8에 두고 9 이후를 자연 Tick으로 진행한다.</summary>
    /// <remarks>
    /// 사용법은 실제 메뉴 Begin 뒤 3프레임 설치와 같은 장치를 쓴다. 원문 `UberGump.cpp:1239`처럼
    /// 같은 부모에서 `Begin(true)` 상당으로 시작해 7 확정/즉시8 뒤 9 이후를 자연 Tick이 진행한다.
    /// 2026-12-10 1.957에서 R6 SL-9d2b용으로 추가했다.
    /// </remarks>
    [Fact]
    public void RealMissionLoginStartsToPhaseEightAndAdvancesToTenViaNaturalTick()
    {
        if (!OperatingSystem.IsWindows())
            return;
        using var scene = new TransitionScene();
        var game = scene.Game;
        // 게임 객체의 비공개 필드를 이름으로 읽어 돌려준다.
        object? Raw(string field) => typeof(ClientHostGame).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game);
        Assert.True(MissionGuideInput.QueueControlAction("missionbegin", "BC1Menu", scene.Input, scene.Strings));
        Assert.False(scene.MenuInput.Dispatch(scene.Input.Pop(false)));
        scene.Frame();
        scene.Frame();
        scene.Frame();
        var session = Assert.IsType<HostSession>(Raw("_missionSession"));
        var local = (ClientLocalStateGlobals)typeof(ClientHostGame).GetField("_localState", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game)!;

        // 7 확정 뒤 로그인 시작이 단계 8에 둔다
        Assert.Equal(7u, BinaryPrimitives.ReadUInt32LittleEndian(local.State.Current.Span));
        Assert.Equal(8u, session.LocalConnectionPhase);
        Assert.True(session.HasCampaignTransport);
        Assert.False(session.CampaignTransport.Exists(9));

        // 접속 없이 상태 처리는 진행하지 않는다(실제 접속 계약 오류)
        Assert.Throws<InvalidOperationException>(() => session.ProcessMissionFortLoginState());
        Assert.Equal(8u, session.LocalConnectionPhase);

        // 접속 뒤 자연 Tick이 8→9→10으로 진행한다
        session.ConnectMissionFortLogin(new byte[20], 6799u);
        System.Text.Encoding.Latin1.GetBytes("Player\0").CopyTo(session.HandleBuffer, 0);
        var diagnostics = new List<(int Level, string Text)>();
        session.Templates.BindDiagnosticLog((level, text) => diagnostics.Add((level, text)));
        Assert.True(session.ProcessMissionFortLoginState());
        Assert.Equal(9u, session.LocalConnectionPhase);
        var received = new List<byte[]>();
        session.CampaignTransport.Dispatch.RegisterDirect(0x27, (_, _, packet) => received.Add(packet.ToArray()));
        Assert.True(session.ProcessMissionFortLoginState());
        Assert.Equal(10u, session.LocalConnectionPhase);
        Assert.NotEmpty(diagnostics);
        Assert.True(session.PollMissionFortLoginState());
        byte[] sent = Assert.Single(received);
        LocalMissionTransport.LocalMissionLoginView view = LocalMissionPackets.ReadLocalMissionLogin(sent);
        Assert.Equal(1u, view.Subscriber);
        Assert.True(view.FortImage.Length > 0);
        Assert.False(session.PollMissionFortLoginState());
        Assert.False(session.LocalConnectionReady());
    }

    /// <summary>제품 세션의 상태 13에서 Game이 묶음과 Fill 6종을 조립해 14까지 간다.</summary>
    /// <remarks>
    /// 사용법은 위 설치와 같은 장치를 쓴다. 10→13 수신 전이는 여기서 검사하지 않는다.
    /// 2026-12-10 1.957에서 R6 SL-9d2b용으로 추가했다.
    /// </remarks>
    [Fact]
    public void RealMissionStateThirteenAssemblesProductHooksToFourteen()
    {
        if (!OperatingSystem.IsWindows())
            return;
        using var scene = new TransitionScene();
        var game = scene.Game;
        // 게임 객체의 비공개 필드를 이름으로 읽어 돌려준다.
        object? Raw(string field) => typeof(ClientHostGame).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game);
        Assert.True(MissionGuideInput.QueueControlAction("missionbegin", "BC1Menu", scene.Input, scene.Strings));
        Assert.False(scene.MenuInput.Dispatch(scene.Input.Pop(false)));
        scene.Frame();
        scene.Frame();
        scene.Frame();
        var session = Assert.IsType<HostSession>(Raw("_missionSession"));
        Assert.Equal(8u, session.LocalConnectionPhase);
        session.ConnectMissionFortLogin(new byte[20], 6799u);

        // 10→13 수신 전이는 여기서 검사하지 않는다
        SetMissionFortPhase(session, 13u);
        HostSessionMissionFortConnectedHooks hooks = session.BuildMissionFortConnectedHooks(9.5, 0x07);
        Assert.Contains("미연결", Assert.Throws<InvalidOperationException>(() => hooks.LoginTimer!(true)).Message);

        // Game이 상태 13 제품 묶음 Fill 6종을 같은 제품 세션에 조립한다(TransitionScene에서 렌더러까지 준비됨)
        game.FillNativeMissionFortConnectedUiHooks(hooks);
        game.FillNativeMissionFortConnectedServerHooks(session, hooks);
        game.InstallNativeMissionFortLoginClockSync(session);
        game.FillNativeMissionFortConnectedCommanderHooks(session, hooks);
        game.FillNativeMissionFortConnectedFortHooks(session, hooks);
        session.BindTemplateSave(_ => { });
        game.FillNativeMissionFortConnectedTouchHooks(session, hooks);
        game.FillNativeMissionFortConnectedInputHooks(hooks);
        game.FillNativeMissionFortConnectedTimerHooks(session, hooks);

        // 제품 묶음의 13 실행이 14까지 간다
        Assert.True(session.RunMissionFortConnectedState(hooks));
        Assert.Equal(14u, session.LocalConnectionPhase);
        Assert.False(game.NativeMissionLoadingOpen());
        game.ReleaseNativeMissionFortLoginTimer(session);
        Assert.False(session.HasMissionFortLoginTimer);
    }

    /// <summary>제품 부모의 완료 설치 게이트가 Ready 전에는 소비자를 붙이지 않는다.</summary>
    /// <remarks>
    /// 사용법은 실제 메뉴 Begin 뒤 3프레임 설치와 같은 장치를 쓴다. 원문
    /// `UberGump::FinishMissionWorldLoad`의 앞부분 관문(`LocalConnectionReady` 뒤에만 완료 설치)을 잇는다.
    /// 2026-12-10 1.958에서 R6 SL-9d2c용으로 추가했다.
    /// </remarks>
    [Fact]
    public void RealMissionFinishWaitsUntilReady()
    {
        if (!OperatingSystem.IsWindows())
            return;
        using var scene = new TransitionScene();
        var game = scene.Game;
        // 게임 객체의 비공개 필드를 이름으로 읽어 돌려준다.
        object? Raw(string field) => typeof(ClientHostGame).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game);
        Assert.True(MissionGuideInput.QueueControlAction("missionbegin", "BC1Menu", scene.Input, scene.Strings));
        Assert.False(scene.MenuInput.Dispatch(scene.Input.Pop(false)));
        scene.Frame();
        scene.Frame();
        scene.Frame();
        var session = Assert.IsType<HostSession>(Raw("_missionSession"));

        // 설치 직후(단계 8·미완료 적재)는 Ready 전이므로 부착 없이 거짓으로 돌아간다
        Assert.Equal(8u, session.LocalConnectionPhase);
        Assert.False(session.LocalConnectionReady());
        Assert.False(game.TryFinishOwnedNativeMissionWorldLoad());
        Assert.Equal(8u, session.LocalConnectionPhase);
        Assert.False(session.LocalConnectionReady());
    }

    /// <summary>제품 부모의 완료 설치 게이트가 Ready 뒤에는 완료 설치를 수행한다.</summary>
    /// <remarks>
    /// 사용법은 위 설치와 같은 장치를 쓴다. 단계 점프·알려진 owner·플래그·적재 표시는 검사 전용 합성이며
    /// 자연 경로(9단계 적재·수신 10→13 전이)는 여기서 검사하지 않는다.
    /// 2026-12-10 1.958에서 R6 SL-9d2c용으로 추가했다.
    /// </remarks>
    [Fact]
    public void RealMissionFinishAttachesAfterReady()
    {
        if (!OperatingSystem.IsWindows())
            return;
        using var scene = new TransitionScene();
        var game = scene.Game;
        // 게임 객체의 비공개 필드를 이름으로 읽어 돌려준다.
        object? Raw(string field) => typeof(ClientHostGame).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game);
        Assert.True(MissionGuideInput.QueueControlAction("missionbegin", "BC1Menu", scene.Input, scene.Strings));
        Assert.False(scene.MenuInput.Dispatch(scene.Input.Pop(false)));
        scene.Frame();
        scene.Frame();
        scene.Frame();
        var session = Assert.IsType<HostSession>(Raw("_missionSession"));
        Assert.False(game.TryFinishOwnedNativeMissionWorldLoad());

        // 검사 전용 합성으로 Ready 조건을 모은다(자연 경로는 R6·SL-9d3)
        session.ConnectMissionFortLogin(new byte[20], 6799u);
        SetMissionFortPhase(session, 13u);
        HostSessionMissionFortConnectedHooks hooks = session.BuildMissionFortConnectedHooks(9.5, 0x07);
        session.BindTemplateSave(_ => { });
        game.FillNativeMissionFortConnectedUiHooks(hooks);
        game.FillNativeMissionFortConnectedServerHooks(session, hooks);
        game.InstallNativeMissionFortLoginClockSync(session);
        game.FillNativeMissionFortConnectedCommanderHooks(session, hooks);
        game.FillNativeMissionFortConnectedFortHooks(session, hooks);
        game.FillNativeMissionFortConnectedTouchHooks(session, hooks);
        game.FillNativeMissionFortConnectedInputHooks(hooks);
        game.FillNativeMissionFortConnectedTimerHooks(session, hooks);
        Assert.True(session.RunMissionFortConnectedState(hooks));
        Assert.Equal(14u, session.LocalConnectionPhase);
        if (session.MissionPlayer.PlayerKnown == 0u)
            session.MissionPlayer.PlayerKnown = 1u;
        uint owner = session.MissionPlayer.BattleOwner;
        Assert.True(owner < 9u);
        session.PlayerRecords[unchecked((int)owner) * 180 + 0x50] |= 1;
        typeof(HostSession).GetField("_nativeLoaded", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(session, true);
        Assert.True(session.LocalConnectionReady());

        // Ready 뒤에는 완료 설치를 수행한다
        Assert.True(game.TryFinishOwnedNativeMissionWorldLoad());
        Assert.Equal(14u, session.LocalConnectionPhase);
        Assert.True(session.LocalConnectionReady());
        game.ReleaseNativeMissionFortLoginTimer(session);
        Assert.False(session.HasMissionFortLoginTimer);
    }

    /// <summary>완료 설치 뒤 생산 루트 Idle이 자동 재개된다.</summary>
    /// <remarks>2026-12-16 R6-G6에서 추가했다. 원문 Construct와 같은 자리이며 예산 Idle과 구별한다.</remarks>
    [Fact]
    public void RealMissionFinishReenablesProductionIdleAfterReady()
    {
        if (!OperatingSystem.IsWindows())
            return;
        using var scene = new TransitionScene();
        var game = scene.Game;
        // 게임 객체의 비공개 필드를 이름으로 읽어 돌려준다.
        object? Raw(string field) => typeof(ClientHostGame).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game);
        Assert.True(MissionGuideInput.QueueControlAction("missionbegin", "BC1Menu", scene.Input, scene.Strings));
        Assert.False(scene.MenuInput.Dispatch(scene.Input.Pop(false)));
        scene.Frame();
        scene.Frame();
        scene.Frame();
        var session = Assert.IsType<HostSession>(Raw("_missionSession"));
        session.ConnectMissionFortLogin(new byte[20], 6799u);
        SetMissionFortPhase(session, 13u);
        HostSessionMissionFortConnectedHooks hooks = session.BuildMissionFortConnectedHooks(9.5, 0x07);
        session.BindTemplateSave(_ => { });
        game.FillNativeMissionFortConnectedUiHooks(hooks);
        game.FillNativeMissionFortConnectedServerHooks(session, hooks);
        game.InstallNativeMissionFortLoginClockSync(session);
        game.FillNativeMissionFortConnectedCommanderHooks(session, hooks);
        game.FillNativeMissionFortConnectedFortHooks(session, hooks);
        game.FillNativeMissionFortConnectedTouchHooks(session, hooks);
        game.FillNativeMissionFortConnectedInputHooks(hooks);
        game.FillNativeMissionFortConnectedTimerHooks(session, hooks);
        Assert.True(session.RunMissionFortConnectedState(hooks));
        if (session.MissionPlayer.PlayerKnown == 0u)
            session.MissionPlayer.PlayerKnown = 1u;
        uint owner = session.MissionPlayer.BattleOwner;
        session.PlayerRecords[unchecked((int)owner) * 180 + 0x50] |= 1;
        typeof(HostSession).GetField("_nativeLoaded", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(session, true);
        Assert.True(session.LocalConnectionReady());
        Assert.True(game.TryFinishOwnedNativeMissionWorldLoad());
        // 생산 패널 루트 Idle이 켜져 SP 표시 갱신이 돈다.
        var panel = (HostProductionWindows)Raw("_missionProduction")!;
        var menu = (HostMainMenu)Raw("_mainMenu")!;
        Assert.NotEqual(0u, panel.RootToken);
        Assert.Contains(menu.Tree.LifeState.Idle, value => value == panel.RootToken);
    }

    /// <summary>제품 미션 세션의 회수·이동 수신은 실제 환불·경로 본체로 라우팅된다.</summary>
    /// <remarks>2026-12-16 R6 나머지 조각의 회수·이동 제품 결선용으로 추가했다. 이동은 비운반체 조기 복귀까지만 고정한다. 송신은 호출 시점에 조회하므로 값 복사를 하지 않는다.</remarks>
    [Fact]
    public void ProductMissionSalvageRoutesToActualBody()
    {
        if (!OperatingSystem.IsWindows())
            return;
        using var scene = new TransitionScene();
        var game = scene.Game;
        // 게임 객체의 비공개 필드를 이름으로 읽어 돌려준다.
        object? Raw(string field) => typeof(ClientHostGame).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game);
        Assert.True(MissionGuideInput.QueueControlAction("missionbegin", "BC1Menu", scene.Input, scene.Strings));
        Assert.False(scene.MenuInput.Dispatch(scene.Input.Pop(false)));
        scene.Frame();
        scene.Frame();
        scene.Frame();
        var session = Assert.IsType<HostSession>(Raw("_missionSession"));
        session.Gameplay.Authority.Boss = true;
        // 제품 세션에 적재된 실제 요새 객체 중 회수 가능한 것을 골라 실제 수신한다.
        int sid = 0;
        // 세션 풀을 훑어 회수할 수 있는 첫 객체(타입 70 이상)를 고른다.
        for (int i = 1; i < session.Pool.Capacity; i++)
        {
            System.ReadOnlySpan<byte> raw = session.Pool.Slot(i);
            if ((raw[11] & 3) != 0 || raw[10] < 70) continue;
            sid = i; break;
        }
        Assert.NotEqual(0, sid);
        uint owner = session.Pool.Slot(sid)[34];
        byte[] packet = [1, 0x54, 8, 0, 0, 0, 0x20, 0];
        BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(4, 2), (ushort)sid);
        session.ReceiveWorldSalvage(owner, packet);
        Assert.NotEqual(0, session.Pool.Slot(sid)[11] & Netstorm.Core.Original.RawSidPool.FreeBit);
        // 같은 제품 세션의 이동 수신도 실제 본체에 이어져 비운반체는 조용히 돌아온다.
        int fresh = session.Pool.Allocate(Netstorm.Core.Simulation.SidAllocation.Client);
        byte[] move = new byte[18];
        move[0] = 1; move[1] = 0x40;
        System.Buffers.Binary.BinaryPrimitives.WriteUInt16LittleEndian(move.AsSpan(2, 2), 18);
        System.Buffers.Binary.BinaryPrimitives.WriteUInt16LittleEndian(move.AsSpan(4, 2), (ushort)fresh);
        var before = Assert.IsType<HostSession>(Raw("_missionSession"));
        before.ReceiveWorldCarrierMove(1, move);
    }

    /// <summary>제품 미션 세션의 운반체 집기·투하 수신은 실제 내용물·배치 본체로 라우팅된다.</summary>
    /// <remarks>2026-12-17 2.215에서 R6 나머지 조각의 포획(0x4f)·수확·내려놓기(0x50) 수신 제품 결선용으로 추가했다. 빈 슬롯과 현재 권한으로 실제 수신 관문을 통과해 미설치 예외가 아님을 고정한다.</remarks>
    [Fact]
    public void ProductMissionCarrierPickupAndDropRouteToActualBody()
    {
        if (!OperatingSystem.IsWindows())
            return;
        using var scene = new TransitionScene();
        var game = scene.Game;
        // 게임 객체의 비공개 필드를 이름으로 읽어 돌려준다.
        object? Raw(string field) => typeof(ClientHostGame).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game);
        Assert.True(MissionGuideInput.QueueControlAction("missionbegin", "BC1Menu", scene.Input, scene.Strings));
        Assert.False(scene.MenuInput.Dispatch(scene.Input.Pop(false)));
        scene.Frame();
        scene.Frame();
        scene.Frame();
        var session = Assert.IsType<HostSession>(Raw("_missionSession"));
        // 실제 제품 세션에 집기·공통 명령·Drop 좌표·투하 본체가 모두 설치되어 있다.
        Assert.Same(session.Pool, session.WorldCarrierPickup.Pool);
        Assert.Same(session.Pool, session.WorldObjectCommand.Pool);
        Assert.Same(session.Pool, session.WorldCarrierDropPoint.Pool);
        Assert.Same(session.Pool, session.WorldCarrierDrop.Pool);
        // 풀에서 FREE/VOID 비트가 선 빈 슬롯을 골라 수신 본체의 조기 복귀 조건을 만든다.
        int free = 1;
        // FREE나 VOID 비트가 선 첫 빈 슬롯 번호를 찾는다.
        while (free < session.Pool.Capacity && (session.Pool.Slot(free)[11] & 3) == 0)
            free++;
        Assert.True(free < session.Pool.Capacity);
        // 0x4f 집기 패킷은 부모와 대상을 같은 빈 슬롯으로 둔다.
        byte[] pickup = [1, 0x4f, 9, 0, 0, 0, 0, 0, 0];
        BinaryPrimitives.WriteUInt16LittleEndian(pickup.AsSpan(4, 2), (ushort)free);
        BinaryPrimitives.WriteUInt16LittleEndian(pickup.AsSpan(6, 2), (ushort)free);
        // boss 권한이 없으면 원문 Carrier.cpp 진단이 나와야 실제 집기 본체에 닿은 것이다.
        session.Gameplay.Authority.Boss = false;
        InvalidOperationException denied = Assert.Throws<InvalidOperationException>(() => session.ReceiveWorldCarrierPickup(0, 0, pickup));
        Assert.Contains("Carrier.cpp", denied.Message);
        session.Gameplay.Authority.Boss = true;
        session.ReceiveWorldCarrierPickup(0, 0, pickup);
        // 0x50 투하 패킷은 서버 권한과 빈 부모로 실제 투하 수신 본체의 조기 복귀까지 통과한다.
        byte[] drop = [1, 0x50, 9, 0, 0, 0, 0, 0, 0];
        BinaryPrimitives.WriteUInt16LittleEndian(drop.AsSpan(4, 2), (ushort)free);
        session.Gameplay.Authority.Server = true;
        session.ReceiveWorldCarrierDrop(1, drop);
    }

    /// <summary>제품 미션 세션의 사제 기도 수신은 실제 기도 본체로 라우팅된다.</summary>
    /// <remarks>2026-12-17 2.216에서 R6 나머지 조각의 사제 기도(0x6d) 제품 결선용으로 추가했다. 빈 부모 슬롯으로 실제 수신을 통과해 원문 42번 현재 기도값 쓰기와 조기 복귀를 고정한다.</remarks>
    [Fact]
    public void ProductMissionPriestPrayerRoutesToActualBody()
    {
        if (!OperatingSystem.IsWindows())
            return;
        using var scene = new TransitionScene();
        var game = scene.Game;
        // 게임 객체의 비공개 필드를 이름으로 읽어 돌려준다.
        object? Raw(string field) => typeof(ClientHostGame).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game);
        Assert.True(MissionGuideInput.QueueControlAction("missionbegin", "BC1Menu", scene.Input, scene.Strings));
        Assert.False(scene.MenuInput.Dispatch(scene.Input.Pop(false)));
        scene.Frame();
        scene.Frame();
        scene.Frame();
        var session = Assert.IsType<HostSession>(Raw("_missionSession"));
        // 풀에서 FREE/VOID 비트가 선 빈 부모 슬롯을 고른다.
        int free = 1;
        // FREE나 VOID 비트가 선 첫 빈 슬롯 번호를 찾는다.
        while (free < session.Pool.Capacity && (session.Pool.Slot(free)[11] & 3) == 0)
            free++;
        Assert.True(free < session.Pool.Capacity);
        // 0x6d 기도 패킷은 빈 부모와 기도 종류 5를 담아 실제 본체의 현재 값 쓰기와 조기 복귀를 통과한다.
        byte[] packet = [1, 0x6d, 8, 0, 0, 0, 5, 0];
        BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(4, 2), (ushort)free);
        session.ReceiveWorldPriestPrayer(packet);
        Assert.Equal(5u, BinaryPrimitives.ReadUInt32LittleEndian(session.Pool.Slot(free)[42..]));
    }

    /// <summary>제품 미션 세션의 Dais 지연 소리 사슬이 실제 Sound47 프로세스와 벽시계로 동작한다.</summary>
    /// <remarks>2026-12-17 2.219에서 R4-4 남음 2b Dais 지연 소리 종단용으로 추가했다. 예약·조회·부착·시작 시각·벽시계를 실제 미션 Session 공개 진입점으로 실행한다.</remarks>
    [Fact]
    public void ProductMissionDaisDelayedSoundChainUsesActualProcess()
    {
        if (!OperatingSystem.IsWindows())
            return;
        using var scene = new TransitionScene();
        var game = scene.Game;
        // 게임 객체의 비공개 필드를 이름으로 읽어 돌려준다.
        object? Raw(string field) => typeof(ClientHostGame).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game);
        Assert.True(MissionGuideInput.QueueControlAction("missionbegin", "BC1Menu", scene.Input, scene.Strings));
        Assert.False(scene.MenuInput.Dispatch(scene.Input.Pop(false)));
        scene.Frame();
        scene.Frame();
        scene.Frame();
        var session = Assert.IsType<HostSession>(Raw("_missionSession"));
        // 실제 미션 음향이 결합된 세션에서 지연 소리 예약과 이름 조회를 실행한다.
        Assert.True(session.ReserveDaisSound());
        uint sound = session.LoadDaisSound("dissolve.wav", 0, 0xc);
        Assert.NotEqual(0u, sound);
        // 부착할 살아 있는 실제 부모 슬롯을 고른다.
        int parent = 1;
        // 살아 있고 타입이 70 이상인 첫 슬롯을 부모로 찾는다.
        while (parent < session.Pool.Capacity && ((session.Pool.Slot(parent)[11] & 3) != 0 || session.Pool.Slot(parent)[10] < 70))
            parent++;
        Assert.True(parent < session.Pool.Capacity);
        ulong process = session.AttachDaisSound(parent, sound, 0, 0xc);
        Assert.NotEqual(0UL, process);
        // 실제 벽시계와 부착한 Sound47의 시작 시각을 같은 값으로 설정한다.
        double wall = session.ReadDaisWallSeconds();
        session.SetDaisSoundStart(process, wall + 0.5);
        SoundProcess soundProcess = Assert.IsType<SoundProcess>(session.PlayerProcesses.FromForm((int)process));
        Assert.Equal(wall + 0.5, soundProcess.StartTime());
        // 같은 세션에서 예약 없이 다시 부착하면 명시 거부된다.
        Assert.Throws<InvalidOperationException>(() => session.AttachDaisSound(parent, sound, 0, 0xc));
    }

    /// <summary>제품 미션 세션의 Dais 의식 뒤 갱신·로컬 기술 획득·비로컬 SP/타입 콜백이 실제 장치로 동작한다.</summary>
    /// <remarks>2026-12-17 2.220에서 R4-4 남음 2b Dais 기술/SP/갱신 종단용으로 추가했다. 실제 Fort Template가 있는 제품 미션 세션에서 원문 공통 규칙을 실행한다.</remarks>
    [Fact]
    public void ProductMissionDaisTechnologyAndRefreshUseActualDevices()
    {
        if (!OperatingSystem.IsWindows())
            return;
        using var scene = new TransitionScene();
        var game = scene.Game;
        // 게임 객체의 비공개 필드를 이름으로 읽어 돌려준다.
        object? Raw(string field) => typeof(ClientHostGame).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game);
        Assert.True(MissionGuideInput.QueueControlAction("missionbegin", "BC1Menu", scene.Input, scene.Strings));
        Assert.False(scene.MenuInput.Dispatch(scene.Input.Pop(false)));
        scene.Frame();
        scene.Frame();
        scene.Frame();
        var session = Assert.IsType<HostSession>(Raw("_missionSession"));
        // 메뉴 경로 미션도 실제 Fort 적재가 끝난 상태를 만든다(State13 로그인은 별도 결선).
        typeof(HostSession).GetField("_nativeLoaded", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(session, true);
        Assert.True(session.NativeLoaded);
        // 의식 뒤 로컬 Core·CoreData·전체 snapshot 갱신이 실제 Fort Template로 끝까지 돈다.
        session.RefreshDaisLocal();
        // 비로컬 SP 변환은 실제 분산 저장소에 5000을 더한다.
        session.Sp.Set(2, BitConverter.SingleToUInt32Bits(250f));
        session.NormalizeDaisForeignSp(2);
        Assert.Equal(5250f, BitConverter.UInt32BitsToSingle(session.Sp.Get(2)));
        // 비로컬 타입은 현재 Core 기록의 해당 기술 비트를 켠다.
        var gameplay = (ClientGameplayGlobals)Raw("_gameplay")!;
        var surface = (ClientSurfaceGlobals)Raw("_surfaceGlobals")!;
        uint type = 70;
        // 기술 비트가 유효한 첫 타입을 찾는다.
        while (type < (uint)surface.Storage.Types.Count && surface.Storage.Types[(int)type].TechBitIndex is < 0 or >= 32) type++;
        Assert.True(type < (uint)surface.Storage.Types.Count);
        int bit = surface.Storage.Types[(int)type].TechBitIndex;
        session.GrantDaisForeignType(2, type);
        Assert.NotEqual(0u, BinaryPrimitives.ReadUInt32LittleEndian(gameplay.CoreData.Records().AsSpan((2 * 16 + 10)..)) & (1u << bit));
        // 로컬 기술 획득은 실제 기술 부모 아래 내용물 추가·snapshot·설정·Tell을 실행한다.
        session.LearnDaisLocalType(75);
        var startup = (HostStartupScene)Raw("_startup")!;
        Assert.False(string.IsNullOrEmpty(startup.Configuration.Configuration.Get("global.newTechName")));
        Assert.False(string.IsNullOrEmpty(startup.Configuration.Configuration.Get("global.newTechPic")));
    }

    /// <summary>제품 미션 세션의 동맹·커서·간헐천·다리 사건·Kernel 장치가 실제 본체로 설치된다.</summary>
    /// <remarks>2026-12-17 2.217에서 R6 나머지 조각의 미션 제품 장치 결선용으로 추가했다. 공개 본체와 Kernel 등록을 확인하고 동맹 0x6f 협상 수신을 실제 본문으로 통과시킨다.</remarks>
    [Fact]
    public void ProductMissionWorldDevicesAreInstalled()
    {
        if (!OperatingSystem.IsWindows())
            return;
        using var scene = new TransitionScene();
        var game = scene.Game;
        // 게임 객체의 비공개 필드를 이름으로 읽어 돌려준다.
        object? Raw(string field) => typeof(ClientHostGame).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game);
        Assert.True(MissionGuideInput.QueueControlAction("missionbegin", "BC1Menu", scene.Input, scene.Strings));
        Assert.False(scene.MenuInput.Dispatch(scene.Input.Pop(false)));
        scene.Frame();
        scene.Frame();
        scene.Frame();
        var session = Assert.IsType<HostSession>(Raw("_missionSession"));
        // 동맹·커서·간헐천·Kernel 장치가 모두 실제 제품 세션에 준비됐다.
        Assert.NotNull(session.WorldCursorMana);
        Assert.NotNull(session.WorldCursorRange);
        Assert.NotNull(session.WorldLocalGeyser);
        Assert.True(session.NativeKernelRegistered);
        // 0x6f 동맹 요청은 상대가 로컬이 아니고 boss=false라 조기 복귀하지만 실제 동맹 본체를 거쳐야 한다.
        session.Gameplay.Authority.Boss = false;
        byte[] alliance = [1, 0x6f, 6, 0, 2, 2];
        session.ReceiveFixedCarrierPacket(0x0048f7f0, 0, alliance);
        // 다리 사건 장치는 중복 설치가 거부되어 이미 제품 세션에 설치됐음을 확인한다.
        Assert.Throws<InvalidOperationException>(() => session.BuildBridgeEventWorldDevices());
    }

    /// <summary>제품 미션 세션의 Devastation 주문·효과 장치가 실제 본체로 설치된다.</summary>
    /// <remarks>2026-12-17 2.218에서 R6 나머지 조각의 Devastation 주문 수신 제품 결선용으로 추가했다. 공개 장치를 확인해 고정 주문 수신 본체가 모두 준비됐음을 고정한다.</remarks>
    [Fact]
    public void ProductMissionDevastationWorldIsInstalled()
    {
        if (!OperatingSystem.IsWindows())
            return;
        using var scene = new TransitionScene();
        var game = scene.Game;
        // 게임 객체의 비공개 필드를 이름으로 읽어 돌려준다.
        object? Raw(string field) => typeof(ClientHostGame).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game);
        Assert.True(MissionGuideInput.QueueControlAction("missionbegin", "BC1Menu", scene.Input, scene.Strings));
        Assert.False(scene.MenuInput.Dispatch(scene.Input.Pop(false)));
        scene.Frame();
        scene.Frame();
        scene.Frame();
        var session = Assert.IsType<HostSession>(Raw("_missionSession"));
        // 상태·소환·직접 피해·검색·활성화·정기·효과·Meltdown 장치가 모두 실제 제품 세션에 준비됐다.
        Assert.NotNull(session.WorldBombTargets);
        Assert.NotNull(session.WorldBombActivation);
        Assert.NotNull(session.WorldBombRegular);
        Assert.NotNull(session.WorldBombEffect);
        Assert.NotNull(session.WorldMeltdown);
        Assert.NotNull(session.WorldWindSpell);
        Assert.NotNull(session.WorldManoSpell);
    }

    /// <summary>제품 미션 세션에 Dissolve18과 0x61 애시드 포획 수신이 실제 장치로 설치된다.</summary>
    /// <remarks>2026-12-17 2.221에서 AcidZap 분해 입자 제품 결선을 확인하기 위해 추가했다. 같은 수신 장치 중복 설치가 거부되는지와 실제 Dissolve 조회기를 함께 확인한다.</remarks>
    [Fact]
    public void ProductMissionAcidZapWorldIsInstalled()
    {
        if (!OperatingSystem.IsWindows())
            return;
        using var scene = new TransitionScene();
        var game = scene.Game;
        // 게임 객체의 비공개 필드를 이름으로 읽어 돌려준다.
        object? Raw(string field) => typeof(ClientHostGame).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game);
        Assert.True(MissionGuideInput.QueueControlAction("missionbegin", "BC1Menu", scene.Input, scene.Strings));
        Assert.False(scene.MenuInput.Dispatch(scene.Input.Pop(false)));
        scene.Frame();
        scene.Frame();
        scene.Frame();
        var session = Assert.IsType<HostSession>(Raw("_missionSession"));
        // Burning 장치가 설치한 실제 Dissolve 시스템과 0x61 수신 본체가 모두 준비됐다.
        Assert.NotNull(session.WorldDissolve);
        var surface = (ClientSurfaceGlobals)Raw("_surfaceGlobals")!;
        Assert.Contains("중복 연결", Assert.Throws<InvalidOperationException>(() => session.BuildAcidZapWorldDevices(
            surface.Storage.Types, new AcidZapState(), new FormPacketHeader(0x61, 1, 11), new AcidZapHooks
            {
                Sound = (_, _, _, _) => { }, Dissolve = (_, _, _, _) => { }, Destroy = (_, _) => { },
            })).Message);
    }

    /// <summary>제품 미션 세션의 실제 저장소에 아크 스파이어 본체와 고정 동맹 표가 설치된다.</summary>
    /// <remarks>2026-12-17 2.222에서 아크 스파이어 정기·빔 제품 결선을 확인하기 위해 추가했다. 실제 미션 Surface 장치에서 본체 조회와 동맹 표 중복 설치 거부를 확인한다.</remarks>
    [Fact]
    public void ProductMissionArcSpireWorldIsInstalled()
    {
        if (!OperatingSystem.IsWindows())
            return;
        using var scene = new TransitionScene();
        var game = scene.Game;
        // 게임 객체의 비공개 필드를 이름으로 읽어 돌려준다.
        object? Raw(string field) => typeof(ClientHostGame).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game);
        Assert.True(MissionGuideInput.QueueControlAction("missionbegin", "BC1Menu", scene.Input, scene.Strings));
        Assert.False(scene.MenuInput.Dispatch(scene.Input.Pop(false)));
        scene.Frame();
        scene.Frame();
        scene.Frame();
        var surface = (ClientSurfaceGlobals)Raw("_surfaceGlobals")!;
        // 아크 스파이어 본체가 실제 TYPE/동맹/지면/공격 후단을 빌려 준비된다.
        Assert.NotNull(surface.Storage.ArcSpire());
        Assert.Throws<ArgumentException>(() => surface.Storage.BindArcSpireAlliances(new uint[81]));
    }

    /// <summary>실제 Vicious 요새와 제품 세션의 정기 피해로 세 적 건물을 자연 파괴한다.</summary>
    /// <remarks>각 조합은 독립 세션에서 원본과 같은 배치와 25ms 커널 프레임을 사용한다. HP와 파괴 결과는 주입하지 않는다.</remarks>
    [Theory]
    [InlineData(86, 86)]
    [InlineData(87, 88)]
    [InlineData(88, 86)]
    public void ViciousArcSpireNaturallyDestroysFactories(int firstType, int secondType)
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new TransitionScene();
        var session = (HostSession)typeof(ClientHostGame).GetMethod("StartMission", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(scene.Game, ["vicious", "Player", null])!;
        var burning = (HostMissionBurning)typeof(ClientHostGame).GetField("_missionBurning", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(scene.Game)!;
        burning.BindCurrentView(new(80, 30, 1024, 672));
        var world = session.BuildPlayerWorldHooks();

        // 실제 생성자·소유자·Pop 후처리를 거쳐 원본 회귀와 같은 좌표에 배치한다.
        int Place(uint type, uint owner, float x)
        {
            int sid = world.Create!(type, 2);
            world.SetOwner!(sid, owner);
            world.Pop!(sid, x, 240, 0);
            Assert.Equal(0, session.Pool.Slot(sid)[11] & 7);
            return sid;
        }

        int source = Place(149, 1, 180), other = Place(149, 1, 224);
        int[] victims = [Place((uint)firstType, 2, 194), Place((uint)secondType, 2, 208), Place(75, 2, 216)];
        Assert.NotNull(session.PlayerProcesses.FindEvent(source, 0));
        var surface = (ClientSurfaceGlobals)typeof(ClientHostGame).GetField("_surfaceGlobals", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(scene.Game)!;
        var candidates = new Sid[20]; uint count = 0;
        Assert.True(surface.Storage.ArcSpire().Collect(new Sid((ushort)source), candidates, ref count, 224, 240, 149),
            $"이웃 조회 실패 source={source} other={other} extra={session.Pool.Slot(other)[40]} spot={surface.Storage.Spots[240 * 256 + 224]}");
        Assert.Equal(0, surface.Storage.Types[70].FootX);
        Assert.Equal(0, surface.Storage.Types[70].FootY);
        var attack = (RawSurfaceAttackBindings)typeof(ClientSurfaceGlobals).GetField("_nativeAttackBindings", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(surface)!;
        Action<int, int> beam = attack.Beam!;
        int beams = 0, dudeBeams = 0;
        bool factoryDestroyed = false;
        // 원래 제품 빔을 그대로 호출하면서 워크샾 파괴 뒤 TYPE70에 향한 요청만 관찰한다.
        attack.Beam = (from, to) =>
        {
            beams++;
            if (factoryDestroyed && session.Pool.Slot(to)[10] == 70) dudeBeams++;
            beam(from, to);
        };
        try
        {
            // 제품 세션의 실제 Kernel과 시각만 전진하며 시각에 따른 표시 장치도 함께 갱신한다.
            for (uint frame = 1; frame <= 6000; frame++)
            {
                burning.PrepareFrame(frame * .025, frame);
                session.AdvanceMissionFrame(.025);
                factoryDestroyed |= (session.Pool.Slot(victims[0])[11] & RawSidPool.FreeBit) != 0 ||
                    (session.Pool.Slot(victims[1])[11] & RawSidPool.FreeBit) != 0;
            }
        }
        finally { attack.Beam = beam; }
        string details = $"시각={session.ProcessTime.Value} 정기={session.PlayerProcesses.FindEvent(source, 0)?.Count()} 동맹={session.Alliances[10]}/{session.Alliances[11]} " +
            $"spot={surface.Storage.Spots[240 * 256 + 224]} range={surface.Storage.Types[149].Range} dmg={surface.Storage.Types[149].DamagePerSecond} " +
            $"소유={session.Pool.Slot(source)[34]}/{session.Pool.Slot(other)[34]} 빔={beams} TYPE70빔={dudeBeams} " +
            string.Join(" ", victims.Select(sid => $"sid={sid} type={session.Pool.Slot(sid)[10]} state={session.Pool.Slot(sid)[11]} hp={BinaryPrimitives.ReadInt32LittleEndian(session.Pool.Slot(sid)[26..])}"));
        Assert.True(victims.All(sid => (session.Pool.Slot(sid)[11] & RawSidPool.FreeBit) != 0), details);
        Assert.True(beams > 100 && dudeBeams > 0, details);
        Assert.Equal(0, session.Pool.Slot(source)[11] & 7);
        Assert.Equal(0, session.Pool.Slot(other)[11] & 7);
        Assert.True(Assert.IsType<RegularProcess>(session.PlayerProcesses.FindEvent(source, 0)).Count() > 100);
        Assert.NotNull(session.PlayerProcesses.FindEvent(other, 0));
        Assert.Equal(0u, session.PlayerProcesses.Destroy().PreDepth);
        Assert.Equal(0u, session.PlayerProcesses.Destroy().PostDepth);
        Assert.Equal(0u, session.PostPopDepth);
    }

    /// <summary>최초 Pop 전용 몸체가 아직 없는 다이스의 명시 상태에서 현재 의식 권한을 확인한다.</summary>
    [Fact]
    public void MissionRitualUsesCurrentBossForRuneCreation()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new TransitionScene();
        var session = (HostSession)typeof(ClientHostGame).GetMethod("StartMission", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(scene.Game, ["thewarbegins", "Player", null])!;
        var state = (TempleRitualState)typeof(RawTempleRitual).GetField("_state", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(session.TempleRitual)!;
        Assert.Same(session.Gameplay.Authority, state.SharedAuthority);
        Assert.Same(session.GameAux.PriestTypeBox, state.SharedPriestType);
        uint originalPriestType = session.GameAux.PriestTypeBox.Value;
        session.GameAux.PriestTypeBox.Value = 159;
        Assert.Equal(159u, state.PriestTypeCurrent());
        session.GameAux.PriestTypeBox.Value = originalPriestType;
        var world = session.BuildPlayerWorldHooks();
        int dais = world.Create!(165, 2);
        // C++ 명시 상태 회귀처럼 최초 Pop이 아닌 좌표·프레임 입력만 준비한다.
        Span<byte> daisRaw = session.Pool.AllocatedBytes(dais);
        daisRaw[11] &= 0xfb; daisRaw[34] = 1;
        BinaryPrimitives.WriteSingleLittleEndian(daisRaw[14..], 100);
        BinaryPrimitives.WriteSingleLittleEndian(daisRaw[18..], 110);
        BinaryPrimitives.WriteInt32LittleEndian(daisRaw[36..], 3);
        TempleRitualPoint point = session.TempleRitual.StagePoint(dais, 0);
        int priest = world.Create!(158, 2);
        Span<byte> priestRaw = session.Pool.AllocatedBytes(priest);
        priestRaw[11] &= 0xfb; priestRaw[34] = 1;
        BinaryPrimitives.WriteSingleLittleEndian(priestRaw[14..], point.X);
        BinaryPrimitives.WriteSingleLittleEndian(priestRaw[18..], point.Y);
        Assert.False(session.TempleRitual.HasAbstractRune(dais));
        session.Gameplay.Authority.Boss = false;
        session.TempleRitual.Ritual(dais, priest, 1);
        Assert.False(session.TempleRitual.HasAbstractRune(dais));
        session.Gameplay.Authority.Boss = true;
        session.TempleRitual.Ritual(dais, priest, 1);
        Assert.True(session.TempleRitual.HasAbstractRune(dais));
    }

    /// <summary>제품 미션의 실제 다이스 최초 Pop이 같은 Player에 등록되고 제단의 로컬 21을 예약한다.</summary>
    [Fact]
    public void MissionDaisFirstPopCreatesRealAltarAndPlayerSlots()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new TransitionScene();
        var session = (HostSession)typeof(ClientHostGame).GetMethod("StartMission", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(scene.Game, ["thewarbegins", "Player", null])!;
        var state = (DaisRegularState)typeof(HostSession).GetField("_daisState", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(session)!;
        Assert.Same(session.PlayerRecords, state.PlayerRecords);
        Assert.Same(session.GameAux.DaisTypeBox, state.Rune.SharedDaisType);
        Assert.Same(session.GameAux.AltarTypeBox, state.Rune.SharedAltarType);
        Assert.Same(session.GameAux.RuneTypeBox, state.Rune.SharedRuneType);
        var ritualState = (TempleRitualState)typeof(RawTempleRitual).GetField("_state", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(session.TempleRitual)!;
        Assert.Same(session.GameAux.RuneTypeBox, ritualState.SharedRuneType);
        uint originalRuneType = session.GameAux.RuneTypeBox.Value;
        session.GameAux.RuneTypeBox.Value = 169;
        Assert.Equal(169u, state.Rune.CurrentRuneType());
        Assert.Equal(169u, ritualState.RuneTypeCurrent());
        session.GameAux.RuneTypeBox.Value = originalRuneType;
        bool originalMissionPost = session.WorldGlobals.MissionPost;
        session.WorldGlobals.MissionPost = !originalMissionPost;
        Assert.Equal(!originalMissionPost, state.Rune.CurrentSuppressDuration());
        session.WorldGlobals.MissionPost = originalMissionPost;
        uint originalLocalOwner = session.MissionPlayer.BattleOwner;
        session.MissionPlayer.BattleOwner = originalLocalOwner == 1 ? 2u : 1u;
        Assert.Equal(session.MissionPlayer.BattleOwner, state.LocalOwner);
        session.MissionPlayer.BattleOwner = originalLocalOwner;
        Assert.True(session.Gameplay.Authority.Boss);
        var world = session.BuildPlayerWorldHooks();
        // 기존 제단과 새 제단을 SID로 구별하며 원래 풀을 변경하지 않는다.
        var before = Enumerable.Range(5, session.Pool.Capacity - 5)
            .Where(sid => session.Pool.Slot(sid)[10] == 164 && (session.Pool.Slot(sid)[11] & RawSidPool.FreeBit) == 0).ToHashSet();
        int dais = world.Create!(165, 2);
        world.SetOwner!(dais, 2);
        var terrain = (RawPostPop)typeof(HostSession).GetField("_terrainPostPop", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(session)!;
        var live = (RawPostPop)typeof(HostSession).GetField("_livePostPop", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(session)!;
        Assert.True(terrain.HandlesDais(dais));
        Assert.True(live.HandlesDais(dais));
        world.Pop!(dais, 240, 240, 0);
        Assert.Equal(0, session.Pool.Slot(dais)[11] & 7);
        int[] created = Enumerable.Range(5, session.Pool.Capacity - 5)
            .Where(sid => !before.Contains(sid) && session.Pool.Slot(sid)[10] == 164 && (session.Pool.Slot(sid)[11] & 7) == 0).ToArray();
        int altar = Assert.Single(created);
        Assert.Equal(2, session.Pool.Slot(altar)[34]);
        var daisRegular = (RawDaisRegular)typeof(HostSession).GetField("_daisRegular", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(session)!;
        Assert.Equal(dais, daisRegular.FindDaisAt(altar));
        var struggle = Assert.IsType<RegularProcess>(session.PlayerProcesses.FindEvent(altar, 21));
        Assert.Equal((uint)dais, BinaryPrimitives.ReadUInt32LittleEndian(session.PlayerRecords.AsSpan(2 * 0xb4 + 0x8c)));
        Assert.Equal((uint)dais, BinaryPrimitives.ReadUInt32LittleEndian(session.PlayerRecords.AsSpan(2 * 0xb4 + 0x90)));
        Assert.Equal(0u, session.PostPopDepth);
        // 제단을 저항 프레임으로 준비한 뒤 실제 Kernel의 21과 공유 20/22 예약을 실행한다.
        var frame = (SquidFrame)typeof(HostSession).GetField("_terrainFrames", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(session)!;
        frame.Set(altar, session.WorldFrames[164].Run((byte)'O').First, 0);
        session.AdvanceMissionFrame(.025);
        Assert.True(struggle.Count() > 0);
        Assert.InRange(struggle.Payload(), 3.0f, 5.0f);
        RegularProcess follow = session.PlayerProcesses.FindEvent(altar, 20) ?? session.PlayerProcesses.FindEvent(altar, 22)!;
        Assert.NotNull(follow);
        Assert.True(follow.Shared());
        Assert.Equal(.08f, follow.Payload());
        Assert.Equal(0u, session.PostPopDepth);
        // 포획을 만들지 않고 실제 제품 제단 해방 부모의 빈 내용물·공간 복귀를 검사한다.
        Assert.Equal(altar, daisRegular.FindAltarAt(dais));
        Assert.Equal(0, session.PriestWorld.Carrier.FindContained(dais, 0, session.GameAux.PriestTypeBox.Value, 0, false));
        typeof(HostSession).GetMethod("ReleaseAltarPriest", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(session, [altar]);
        Assert.Equal(session.WorldFrames[164].Run((byte)'P').First, BinaryPrimitives.ReadInt32LittleEndian(session.Pool.Slot(altar)[36..]));
        Assert.Equal(dais, daisRegular.FindDaisAt(altar));
        Assert.Equal(0u, session.PostPopDepth);
        // 제거 통지는 실제 부모 가상 분배를 거치되 내용물과 제단을 변경하지 않는다.
        byte[] beforeNotice = session.Pool.Slot(altar).ToArray();
        typeof(HostSession).GetMethod("NotifyProductionParentContent", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(session, [dais, 65535, 2u]);
        Assert.Equal(beforeNotice, session.Pool.Slot(altar).ToArray());
        // 사제가 아닌 내용물의 실제 Form 부착은 통지 분배만 통과하고 제단을 바꾸지 않는다.
        Assert.NotEqual(71u, session.GameAux.PriestTypeBox.Value);
        int ordinary = session.WorldContentCreate.Create(dais, 71, 0, 16, 16, 0);
        Assert.NotEqual(0, ordinary);
        Assert.Equal(beforeNotice, session.Pool.Slot(altar).ToArray());
    }

    /// <summary>창 없는 제품 미션에서 포획 없는 임시 아군 다이스·제단의 실제 가상 삭제와 Player 정리를 검사한다.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void MissionEmptyDaisDeletionUsesActualLifecycle(bool altarFirst)
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new TransitionScene();
        var session = (HostSession)typeof(ClientHostGame).GetMethod("StartMission", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(scene.Game, ["thewarbegins", "Player", null])!;
        var world = session.BuildPlayerWorldHooks();
        int dais = world.Create!(165, 2); world.SetOwner!(dais, 1); world.Pop!(dais, 240, 240, 0);
        var regular = (RawDaisRegular)typeof(HostSession).GetField("_daisRegular", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(session)!;
        int altar = regular.FindAltarAt(dais); Assert.NotEqual(0, altar);
        Assert.Equal(0, session.PriestWorld.Carrier.FindContained(dais, 0, session.GameAux.PriestTypeBox.Value, 0, false));
        Assert.Equal((uint)dais, BinaryPrimitives.ReadUInt32LittleEndian(session.PlayerRecords.AsSpan(0xb4 + 0x8c)));
        session.DestroyWorldObject(altarFirst ? altar : dais, 0);
        Assert.NotEqual((uint)dais, BinaryPrimitives.ReadUInt32LittleEndian(session.PlayerRecords.AsSpan(0xb4 + 0x8c)));
        Assert.NotEqual(0, session.Pool.Slot(dais)[11] & RawSidPool.FreeBit);
        Assert.NotEqual(0, session.Pool.Slot(altar)[11] & RawSidPool.FreeBit);
    }

    /// <summary>창 없는 1-1 제품 세션의 아군 사제 의식에서 604·307과 추상 룬 생성을 검사한다.</summary>
    [Fact]
    public void MissionFriendlyRitualUsesActual307AndRune()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new TransitionScene();
        var session = (HostSession)typeof(ClientHostGame).GetMethod("StartMission", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(scene.Game, ["thewarbegins", "Player", null])!;
        // 직접 미션 세션에는 실제 화면 프레임이 없으므로 기존 지도 뷰를 표시 장치에 묶는다.
        var menu = (HostMainMenu)typeof(ClientHostGame).GetField("_mainMenu", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(scene.Game)!;
        var burning = (HostMissionBurning)typeof(ClientHostGame).GetField("_missionBurning", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(scene.Game)!;
        var view = menu.CurrentMapView;
        burning.BindCurrentView(new(view.Left, view.Top, view.Right, view.Bottom));
        Assert.NotNull(session.PriestWorld.RitualTick);
        Assert.Contains("중복", Assert.Throws<InvalidOperationException>(session.ConnectPriestRitualFrame).Message);
        var world = session.BuildPlayerWorldHooks();
        int dais = world.Create!(165, 2); world.SetOwner!(dais, 1); world.Pop!(dais, 240, 240, 0);
        int priest = world.Create!(158, 2); world.SetOwner!(priest, 1);
        uint initialStage = session.TempleRitual.Stage(dais);
        Assert.Equal(0u, initialStage);
        TempleRitualPoint point = session.TempleRitual.StagePoint(dais, session.TempleRitual.Stage(dais));
        world.Pop!(priest, point.X, point.Y, 0);
        session.TempleRitual.Ritual(dais, priest, 0);
        RegularProcess ritual = Assert.IsType<RegularProcess>(session.PlayerProcesses.FindEvent(dais, 0x307));
        Assert.True(ritual.Shared());
        Assert.Null(session.PlayerProcesses.FindEvent(priest, 604));
        session.AdvanceMissionFrame(.025);
        Assert.True(ritual.Count() > 0);
        // 이 의식이 생성한 룬만 구별하고 기존 미션 객체는 그대로 둔다.
        var existingRunes = Enumerable.Range(5, session.Pool.Capacity - 5)
            .Where(sid => session.Pool.Slot(sid)[10] == session.GameAux.RuneTypeBox.Value &&
                (session.Pool.Slot(sid)[11] & RawSidPool.FreeBit) == 0).ToHashSet();
        session.AdvanceMissionFrame(2.5);
        Assert.True(session.TempleRitual.HasAbstractRune(dais));
        Assert.Null(session.PlayerProcesses.FindEvent(dais, 0x307));
        RegularProcess animation = Assert.IsType<RegularProcess>(session.PlayerProcesses.FindEvent(priest, 604));
        Assert.True(animation.Shared());
        session.AdvanceMissionFrame(.025);
        Assert.True(animation.Count() > 0);
        int rune = Assert.Single(Enumerable.Range(5, session.Pool.Capacity - 5)
            .Where(sid => !existingRunes.Contains(sid) && session.Pool.Slot(sid)[10] == session.GameAux.RuneTypeBox.Value &&
                (session.Pool.Slot(sid)[11] & RawSidPool.FreeBit) == 0));
        Assert.NotEqual(0, session.Pool.Slot(rune)[40] & 1);
        int form = new RawContainedLookup(session.Pool, session.DestroyWorldObject)
            .Find(rune, session.GameAux.ConstructionProcessTypeBox.Value);
        Assert.IsType<ConstructionProcess>(session.PlayerProcesses.FromForm(form));
        int observed = 0;
        RegularHandler original = session.PlayerProcesses.Regular()!;
        session.PlayerProcesses.SetRegularHandler((sid, ev, count, payload) =>
        {
            if (sid == rune && ev == 0x304) observed++;
            return original(sid, ev, count, payload);
        });
        try
        {
            // 건설과 룬 완료를 실제 시계·Kernel에 맡기고 삭제되면 즉시 중단한다.
            for (uint tick = 1; tick <= 1300 && (session.Pool.Slot(rune)[11] & RawSidPool.FreeBit) == 0; tick++)
            {
                burning.PrepareFrame(session.ProcessTime.Value + .025, tick);
                session.AdvanceMissionFrame(.025);
            }
        }
        finally { session.PlayerProcesses.SetRegularHandler(original); }
        Assert.Equal(1, observed);
        Assert.NotEqual(0, session.Pool.Slot(rune)[11] & RawSidPool.FreeBit);
        Assert.False(session.TempleRitual.HasAbstractRune(dais));
        Assert.Null(session.PlayerProcesses.FindEvent(priest, 604));
        // 룬 완료가 예약한 305를 합성하지 않고 실제 Kernel에서 다음 단계까지 진행한다.
        RegularProcess collapse = Assert.IsType<RegularProcess>(session.PlayerProcesses.FindEvent(dais, 0x305));
        Assert.True(collapse.Shared());
        // 실제 정기가 끝나거나 제한 시간에 도달할 때까지 같은 미션 시계를 전진한다.
        for (uint tick = 1301; tick <= 1500 && session.PlayerProcesses.FindEvent(dais, 0x305) is not null; tick++)
        {
            burning.PrepareFrame(session.ProcessTime.Value + .025, tick);
            session.AdvanceMissionFrame(.025);
        }
        Assert.Null(session.PlayerProcesses.FindEvent(dais, 0x305));
        Assert.Equal(initialStage + 1, session.TempleRitual.Stage(dais));
    }

}
