using System.Buffers.Binary;
using System.Text;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Client.Host;
using Netstorm.Client.Mission;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;
using Netstorm.Tests;

// 21차 캠페인 "Twisted Tide"의 자료·웨이브·월드 처리·표시를 검사한다. 2026-12-29 DN 2.495(DN-KYIS)에서 추가했다.
namespace Netstorm.Client.Tests;

/// <summary>공통 자료와 기록용 장치로 캠페인의 규칙을 확인한다. 실제 세션 결선은 dn_keep_island_run.py가 본다.</summary>
public sealed class KeepIslandTests
{
    /// <summary>저장소의 캠페인 자료 폴더다.</summary>
    private static readonly string Assets = Path.Combine(OriginalInputs.Repository, "assets", "keep-your-island");
    /// <summary>실제 여섯 스테이지의 자료다.</summary>
    private static readonly KeepIslandStages Data = KeepIslandStages.Parse(File.ReadAllBytes(Path.Combine(Assets, "stages.json")));

    /// <summary>한 묶음을 만든다.</summary>
    private static KeepIslandGroup Group(string unit, int count, double gap = 1, double delay = 0, int tier = 0) => new(unit, tier, count, gap, delay, 0);

    /// <summary>1번 스테이지에서 웨이브만 바꾼 스테이지다.</summary>
    private static KeepIslandStage WithWaves(params KeepIslandGroup[][] waves) => Data.Stages[0] with { Waves = waves };

    /// <summary>여섯 스테이지의 웨이브 수·갈래 수·적 수가 AGENTS.md와 계약 문서의 값이다.</summary>
    [Fact]
    public void StagesHaveContractSizes()
    {
        Assert.Equal([10, 20, 40, 30, 20, 40], Data.Stages.Select(stage => stage.Waves.Count));
        Assert.Equal([1, 1, 1, 2, 1, 4], Data.Stages.Select(stage => stage.Paths.Count));
        Assert.Equal([285, 747, 1728, 1290, 501, 2322], Data.Stages.Select(stage => stage.Waves.Sum(wave => wave.Sum(group => group.Count))));
        Assert.Equal([88, 47, 26, 33, 70, 26], Data.Stages.Select(stage => stage.HiddenRows));
        Assert.Equal([3000, 2500, 2000, 1500, 1000], Data.Rules.DifficultyMoney); Assert.Equal((180.0, 30.0, 25), (Data.Rules.FirstCountdown, Data.Rules.NextCountdown, Data.Rules.KillRewardPercent));
        Assert.Equal(["rainFence", "rainWalker", "sunAviary", "sunBlocker", "windBlocker", "thunderBlocker", "rainBlocker", "sunFence"], Data.Rules.Forbidden); // 앞의 둘이 AGENTS.md의 금지 유닛이고 나머지는 계약 문서가 더한 것이다.
        // 모든 묶음이 자료에 있는 유닛·단계·갈래를 가리킨다.
        Assert.All(Data.Stages, stage => Assert.All(stage.Waves.SelectMany(wave => wave), group =>
        {
            Assert.True(Data.Units.ContainsKey(group.Unit)); Assert.InRange(group.Tier, 0, Data.Tiers.Count - 1); Assert.InRange(group.Path, 0, stage.Paths.Count - 1);
        }));
        Assert.Equal([KeyValuePair.Create("sunFactory", 3)], Data.Rules.WorkshopLevels); // 썬 워크샾만 레벨 III으로 시작한다(CM-KYIS-08).
        Assert.Equal([1, 1.06, 1.24, 1.32, 1.64, 2.44, 3.24, 4.04], new[] { 0, 1, 4, 5, 9, 19, 29, 39 }.Select(Data.Rules.WaveHp)); // 다섯째까지 6%씩, 그 뒤로 8%씩 더한다(CM-KYIS-10·16).
        Assert.True(KeepIslandStages.IsMission("keepisland6")); Assert.False(KeepIslandStages.IsMission("KeepIsland7")); Assert.False(KeepIslandStages.IsMission(null));
        Assert.Same(Data.Stages[2], Data.Find("KEEPISLAND3"));
    }

    /// <summary>첫 180초, 다음부터 30초를 기다리고 전멸 뒤에만 넘어가며 마지막 웨이브가 비면 이긴다.</summary>
    [Fact]
    public void WavesAdvanceOnlyAfterEveryEnemyIsGone()
    {
        var spawned = new List<KeepIslandSpawn>();
        var waves = new KeepIslandWaves(WithWaves([Group("sunWalker", 2)], [Group("sunWalker", 2)]), Data.Rules, spawned.Add);
        waves.Advance(179); Assert.Equal((KeepIslandPhase.Countdown, 1.0), (waves.Phase, waves.Countdown));
        waves.Advance(1); Assert.Equal(KeepIslandPhase.Wave, waves.Phase);
        waves.Advance(5); Assert.Equal(2, spawned.Count);
        waves.EnemyKilled(); waves.Advance(0); Assert.Equal(KeepIslandPhase.Wave, waves.Phase);
        waves.EnemyArrived(); waves.Advance(0);
        Assert.Equal((KeepIslandPhase.Countdown, 1, 30.0, 1), (waves.Phase, waves.Wave, waves.Countdown, waves.Kills)); // 닿아 사라진 적은 세지 않는다.
        Assert.True(waves.StartNow()); Assert.False(waves.StartNow());
        waves.Advance(3); waves.EnemyKilled(); waves.EnemyKilled(); waves.Advance(0);
        Assert.Equal((KeepIslandPhase.Won, 188.0, 3), (waves.Phase, waves.Elapsed, waves.Kills));
        waves.TempleLost(); Assert.Equal(KeepIslandPhase.Won, waves.Phase);
        Assert.Equal(["0:00", "0:01", "3:00", "12:35"], new[] { 0, 0.2, 180, 754.9 }.Select(KeepIslandWaves.Clock));
    }

    /// <summary>자료보다 1.5배 천천히, 같은 길은 0.6초 이상 띄우고, 10마리마다 1초를 더 쉰다. 실제 웨이브에서도 수는 그대로다.</summary>
    /// <remarks>2026-12-30 DN 2.509(DN-KYIS-11)에서 추가했다. webpj의 같은 시험과 값이 같다.</remarks>
    [Fact]
    public void EnemiesComeSlowlyWithARestEveryTen()
    {
        // 적 묶음들의 등장 시각(초)을 셋째 자리까지 반올림해 돌려준다.
        double[] Times(params KeepIslandGroup[] groups) => [.. KeepIslandWaves.SpawnList(groups, Data.Rules.Spawn).Select(item => Math.Round(item.At, 3))];
        double[] long21 = Times(Group("bulf", 21)); Assert.Equal([0, 1.5, 13.5, 16, 29.5, 32], new[] { 0, 1, 9, 10, 19, 20 }.Select(index => long21[index]));
        Assert.Equal([0, 0.6], Times(Group("bulf", 1), Group("sunWalker", 1))); Assert.Equal([0, 0], Times(Group("bulf", 1), Group("sunWalker", 1) with { Path = 1 }));
        // 실제 웨이브마다 수, 같은 길의 간격, 10마리마다의 쉼을 본다.
        foreach (IReadOnlyList<KeepIslandGroup> wave in Data.Stages.SelectMany(stage => stage.Waves))
        {
            IReadOnlyList<KeepIslandSpawn> list = KeepIslandWaves.SpawnList(wave, Data.Rules.Spawn); Assert.Equal(wave.Sum(group => group.Count), list.Count);
            Assert.All(list.GroupBy(item => item.Path), path => Assert.All(path.Zip(path.Skip(1)), pair => Assert.True(pair.Second.At - pair.First.At > 0.599)));
            Assert.All(Enumerable.Range(1, list.Count - 1), index => Assert.True(list[index].At - list[index - 1].At >= (index % 10 == 0 ? 0.999 : 0)));
        }
    }

    /// <summary>표시 줄의 두 줄과 승리 창의 값이 여섯 언어의 틀에서 채워진다.</summary>
    [Fact]
    public void EveryLanguageHasStatusAndResultTexts()
    {
        // 언어마다 목록 대본과 여섯 스테이지 대본을 모두 읽는다.
        foreach (string language in new[] { "english", "korean", "japanese", "german", "french", "spanish" })
        {
            var texts = KeepIslandText.Read(File.ReadAllBytes(Path.Combine(Assets, language, "KeepIsland." + language)));
            string wait = KeepIslandText.Status(new(KeepIslandPhase.Countdown, 1, 10, 180, 0), key => texts[key]), fight = KeepIslandText.Status(new(KeepIslandPhase.Wave, 2, 10, 0, 7), key => texts[key]);
            Assert.Matches("1.*10.*\n", wait); Assert.Contains("3:00", wait); Assert.Matches("2.*10.*\n", fight); Assert.EndsWith("7", fight.TrimEnd('.')); Assert.DoesNotContain('%', wait + fight);
            Assert.Equal("", KeepIslandText.Status(new(KeepIslandPhase.Won, 10, 10, 0, 0), key => texts[key]));
            Assert.NotEqual("", texts[KeepIslandText.NextWaveKey]); Assert.False(texts.ContainsKey("$Checked"));
            // 스테이지 1~6의 안내문에 플레이 시간과 처치 수 자리표시가 있는지 확인한다.
            for (int number = 1; number <= 6; number++)
            {
                string body = File.ReadAllText(Path.Combine(Assets, language, $"KeepIsland{number}.{language}"));
                Assert.Contains("%KEEP_TIME%", body); Assert.Contains("%KEEP_KILLS%", body);
            }
        }
        var waves = new KeepIslandWaves(WithWaves([Group("sunWalker", 1)]), Data.Rules, _ => { }); waves.StartNow(); waves.Advance(65); waves.EnemyKilled();
        Assert.Equal("1:05 / 1", KeepIslandText.Result("%KEEP_TIME% / %KEEP_KILLS%", waves)); Assert.Equal("%KEEP_TIME%", KeepIslandText.Result("%KEEP_TIME%", null));
    }

    /// <summary>실제 자산 표에서 금지 유닛만 빠진 기술 목록을 만들고 섬 하나짜리 월드와 대본을 내준다.</summary>
    [Fact]
    public void StartFilesHoldOneIslandAndTheHeader()
    {
        var startup = new HostStartupScene(OriginalInputs.Patch); RiftTypeTable types = MissionFortLoad.LoadTypeTable(startup.Files);
        string[] technology = Data.Technology(types).Split(';');
        Assert.DoesNotContain("rainFence", technology); Assert.DoesNotContain("rainWalker", technology); Assert.Contains("thunderFence", technology); Assert.Contains("bulf", technology);
        KeepIslandStage stage = Data.Stages[0]; byte[] world = KeepIslandStages.WorldFort(startup.Files.TryReadAllBytes("d/FWOS9.fort"), stage);
        // 요새 파일의 앞 6개 구획 길이를 건너뛰어 섬 기록 위치를 구한다.
        int position = 2; for (int section = 0; section < 6; section++) position += world[position] | world[position + 1] << 8;
        Assert.Equal([(byte)(stage.Island.Pattern | stage.Island.Rotation << 6), 1, (byte)(stage.Island.Row - 1 << 4 | stage.Island.Column - 1), (byte)stage.Island.Seed, 0, 0], world.AsSpan(position + 2, 6).ToArray());
        byte[] script = File.ReadAllBytes(Path.Combine(Assets, "korean", "KeepIsland1.korean"));
        AiDifficultyLevel level = AiDifficultyLevel.Normal; var read = Data.FileSource(stage, types, world, @"D\KeepIsland1.fort", path => path.EndsWith("korean", StringComparison.Ordinal) ? script : null, () => level);
        Assert.Same(world, read("d/keepisland1.fort")); Assert.Null(read("d/none.english"));
        string text = Encoding.UTF8.GetString(read(@"d\KeepIsland1.korean")!);
        Assert.StartsWith("\ufeff[Header]\n", text); Assert.Contains("myStartMoney=2000\n", text); Assert.Contains("deny;" + string.Join(';', Data.Rules.Forbidden), text); Assert.Contains("[Succeeded]", text);
        // 다시 읽을 때마다 그때의 난이도에 맞는 시작 자금이 들어간다.
        foreach ((AiDifficultyLevel next, int money) in new[] { (AiDifficultyLevel.VeryEasy, 3000), (AiDifficultyLevel.Easy, 2500), (AiDifficultyLevel.Hard, 1500), (AiDifficultyLevel.VeryHard, 1000) })
        {
            level = next; Assert.Contains($"myStartMoney={money}\n", Encoding.UTF8.GetString(read(@"d\KeepIsland1.korean")!));
        }
        Assert.Equal([0.6, 0.8, 1.0, 1.25, 1.5], new[] { AiDifficultyLevel.VeryEasy, AiDifficultyLevel.Easy, AiDifficultyLevel.Normal, AiDifficultyLevel.Hard, AiDifficultyLevel.VeryHard }.Select(Data.DifficultyHp));
    }

    /// <summary>꺾이는 점을 두 번 넣고 갈래가 겹치는 칸은 한 번만 센다.</summary>
    [Fact]
    public void RoutesTurnInPlaceAndShareCells()
    {
        var (points, directions) = KeepIslandWorld.Route([new(1, 1), new(1, 3), new(4, 3)]);
        Assert.Equal([(1f, 1f), (1f, 3f), (1f, 3f), (4f, 3f)], points.Select(point => (point.X, point.Y))); Assert.Equal([4, 4, 2, 2], directions);
        Assert.Equal(4, KeepIslandWorld.Cells([[new(1, 1), new(1, 3)], [new(0, 3), new(1, 3)]]).Count);
        Assert.Throws<InvalidDataException>(() => KeepIslandWorld.Cells([[new(1, 1), new(2, 3)]]));
    }

    /// <summary>실제 풀에 객체만 만들고 부른 일을 적는 월드 장치다.</summary>
    private sealed class Stand
    {
        /// <summary>객체 풀이다.</summary>
        public readonly RawSidPool Pool = new(24000);
        /// <summary>현재 게임 시각이다.</summary>
        public double Now;
        /// <summary>부른 일의 기록이다.</summary>
        public readonly List<string> Log = [];
        /// <summary>지상·벌룬 이동의 도착 함수다.</summary>
        public readonly Dictionary<int, Action> Arrive = [];
        /// <summary>SID마다 넘어온 HP다.</summary>
        public readonly Dictionary<int, int> HitPoints = [];
        /// <summary>승패 안내를 열 수 있는지다. 거짓이면 다른 창이 열린 것과 같다.</summary>
        public bool Open = true;
        /// <summary>이름마다의 TYPE 번호다.</summary>
        private readonly List<string> _names = [];
        /// <summary>검사할 월드 처리다.</summary>
        public readonly KeepIslandWorld World;

        /// <summary>계획을 배치한 상태로 만든다.</summary>
        public Stand(KeepIslandStage stage, double hitPoints = 1)
        {
            var record = new OriginalTypeRecord { FootX = 1, FootY = 1 };
            World = new(new(Data, stage, hitPoints), new()
            {
                Pool = Pool, Now = () => Now, Type = name => { if (!_names.Contains(name)) _names.Add(name); return 200u + (uint)_names.IndexOf(name); }, Record = _ => record,
                Frames = type => type == 82 ? BridgeFrames : throw new InvalidOperationException("직접 나는 비행체를 쓰지 않는 검사"),
                Create = type => { int sid = Pool.Allocate(SidAllocation.Server); Pool.AllocatedBytes(sid)[10] = (byte)type; return sid; },
                Owner = (_, _) => { }, Level = (sid, level) => Log.Add($"level {_names[Pool.Slot(sid)[10] - 200]} {level}"), Pop = (sid, x, y, _) => { BinaryPrimitives.WriteSingleLittleEndian(Pool.AllocatedBytes(sid)[14..], x); BinaryPrimitives.WriteSingleLittleEndian(Pool.AllocatedBytes(sid)[18..], y); },
                Unpop = (_, _) => { }, Destroy = sid => { World!.Destroying(sid); Log.Add("destroy"); }, HitPoints = (sid, value) => HitPoints[sid] = value,
                Ground = (_, _) => false, RebuildGraph = () => Log.Add("graph"), Support = (x, y) => Log.Add($"support {x},{y}"), Frozen = _ => false,
                Walk = (sid, kind, _, _, _, arrive) => { Arrive[sid] = arrive; Log.Add("walk " + kind); return null; },
                Burn = _ => Log.Add("burn"), Explode = _ => Log.Add("explode"), Damage = (_, amount) => Log.Add("damage " + amount), Reward = amount => Log.Add("reward " + amount),
                Outcome = name => { if (Open) Log.Add(name); return Open; },
            });
            World.Build();
        }
        /// <summary>게임 시각을 옮기고 한 프레임을 처리한다.</summary>
        public void Step(double seconds) { Now += seconds; World.Frame(Now); }
    }

    /// <summary>방향 글자마다 보통 조각 하나와 강화된 조각 하나씩 있는 다리 프레임이다. 짝수 번호가 보통, 홀수 번호가 강화다.</summary>
    private static readonly RiftTypeFrames BridgeFrames = new(Enumerable.Range(0, 32).Select(index => new RiftFrameCode((byte)('A' + index / 2), (byte)'P', (byte)index, (byte)(index % 2 == 0 ? 0 : 0x40))));

    /// <summary>다리 조각마다 그림의 열린 방향이 이웃한 다리의 방향과 정확히 같다. 다르면 이음새에 막힌 테두리가 보인다. 2026-12-30 DN 2.512(DN-KYIS-13)에서 추가했다.</summary>
    [Fact]
    public void BridgePiecesOpenExactlyTowardTheirNeighbours()
    {
        // 여섯 스테이지의 모든 경로와 곁가지 칸을 본다.
        foreach (KeepIslandStage stage in Data.Stages)
        {
            var stand = new Stand(stage); HashSet<(int X, int Y)> cells = [.. KeepIslandWorld.Cells(stage.Paths).Concat(stage.Stubs).Select(cell => (cell.X, cell.Y))];
            // 모든 다리 조각의 연결 방향이 이웃 다리 칸과 일치하는지 확인한다.
            foreach (int sid in stand.World.Bridges)
            {
                ReadOnlySpan<byte> raw = stand.Pool.Slot(sid); int x = (int)BinaryPrimitives.ReadSingleLittleEndian(raw[14..]), y = (int)BinaryPrimitives.ReadSingleLittleEndian(raw[18..]);
                RiftFrameCode code = BridgeFrames.Codes[BinaryPrimitives.ReadInt32LittleEndian(raw[36..])]; int wanted = (cells.Contains((x, y - 1)) ? 1 : 0) | (cells.Contains((x + 1, y)) ? 2 : 0) | (cells.Contains((x, y + 1)) ? 4 : 0) | (cells.Contains((x - 1, y)) ? 8 : 0);
                Assert.Equal((wanted, 0x40), (TerrainBuilder.Connection((char)code.Side), code.Flags));
            }
        }
    }

    /// <summary>공중 적은 가려진 구역의 같은 높이에서 좌우로 흩어져 나온다. 숫자는 네 판본이 같다. 2026-12-30 DN 2.513(DN-KYIS-14)에서 추가했다.</summary>
    [Fact]
    public void AirEnemiesStartSpreadToBothSides()
    {
        int[] wanted = [0, -11, 7, -4, 14, 3, -8, 9, -2, -13, 5, -6]; Assert.Equal(wanted, Enumerable.Range(0, 12).Select(index => KeepIslandWorld.AirOffset(index, 14)));
        int[] all = [.. Enumerable.Range(0, 290).Select(index => KeepIslandWorld.AirOffset(index, 14))]; Assert.Equal((-14, 14, 29), (all.Min(), all.Max(), all.Distinct().Count()));
        KeepIslandStage stage = WithWaves([Group("sunBalloon", 12, 0)]); var stand = new Stand(stage); stand.World.Waves.StartNow(); stand.Step(30);
        Assert.Equal(wanted.Select(offset => ((float)(stage.Paths[0][0].X + offset), (float)(stage.HiddenRows - 8))), stand.World.Enemies.Order().Select(sid => (BinaryPrimitives.ReadSingleLittleEndian(stand.Pool.Slot(sid)[14..]), BinaryPrimitives.ReadSingleLittleEndian(stand.Pool.Slot(sid)[18..]))));
        // 갈래마다 따로 세므로 번갈아 나와도 한 갈래의 순서는 그대로고, 둘째 갈래는 셋째 값에서 시작한다.
        KeepIslandStage forked = Data.Stages[3] with { Waves = [[Group("sunBalloon", 4, 0), Group("sunBalloon", 4, 0) with { Path = 1 }]] }; stand = new Stand(forked); stand.World.Waves.StartNow(); stand.Step(30);
        float[] seen = [.. stand.World.Enemies.Select(sid => BinaryPrimitives.ReadSingleLittleEndian(stand.Pool.Slot(sid)[14..])).Order()];
        Assert.Equal(wanted[..4].Select(offset => (float)(forked.Paths[0][0].X + offset)).Concat(wanted[2..6].Select(offset => (float)(forked.Paths[1][0].X + offset))).Order(), seen);
    }

    /// <summary>강화 다리는 지울 수 없고, 보이는 적은 파괴되면 가치의 25%를 주며, 신전에 닿은 적은 피해만 준다.</summary>
    [Fact]
    public void WorldCountsKillsArrivalsAndRewards()
    {
        KeepIslandStage stage = WithWaves([Group("sunWalker", 2, 0)]); var stand = new Stand(stage, 1.3); KeepIslandWorld world = stand.World;
        Assert.Equal(KeepIslandWorld.Cells(stage.Paths).Count + stage.Stubs.Count, world.Bridges.Count); Assert.Contains("graph", stand.Log);
        Assert.Equal(["level sunFactory 2"], stand.Log.Where(line => line.StartsWith("level", StringComparison.Ordinal))); // 저장값 2가 화면의 레벨 III이다.
        // 섬 밖의 간헐천마다 3×3칸의 왼쪽 위에서 시작하는 받침을 하나씩 청한다(2.499).
        Assert.Equal(stage.Geysers.Select(geyser => $"support {geyser.Cell.X - 2},{geyser.Cell.Y - 2}"), stand.Log.Where(line => line.StartsWith("support", StringComparison.Ordinal)));
        int bridge = world.Bridges.First(); Assert.True(world.Destroying(bridge)); Assert.True(world.Protects(bridge)); Assert.True(world.WithoutRefund(bridge));
        Assert.Same(Data.Rules.BridgeLook, world.Look(bridge)); Assert.True(Data.Rules.BridgeLook.Flat); Assert.Null(world.Look(world.Temple)); // 경로의 다리만 검붉다(CM-KYIS-11).
        world.Waves.StartNow(); stand.Step(0.7); int[] enemies = [.. world.Enemies]; Assert.Equal(2, enemies.Length); // 같은 길의 적은 0.6초씩 벌어져 나온다(CM-KYIS-13).
        KeepIslandUnit unit = Data.Units["sunWalker"]; Assert.Equal((int)Math.Floor(unit.Hp * Data.Tiers[0].Hp * 1.3 + 0.5), stand.HitPoints[enemies[0]]);
        Assert.True(world.Protects(enemies[0])); // 가려진 구역에서 나온다.
        BinaryPrimitives.WriteSingleLittleEndian(stand.Pool.AllocatedBytes(enemies[0])[18..], stage.HiddenRows); Assert.False(world.Protects(enemies[0]));
        Assert.False(world.Destroying(enemies[0])); Assert.Contains("reward " + (int)Math.Floor(unit.Value * Data.Tiers[0].Value) * 25 / 100, stand.Log); Assert.Equal(1, world.Waves.Kills);
        Assert.True(world.WithoutRefund(enemies[0])); // 이어지는 삭제 보상 판정에서도 적으로 남는다.
        stand.Arrive[enemies[1]](); stand.Arrive[enemies[1]](); Assert.Equal(1, stand.Log.Count(line => line.StartsWith("damage", StringComparison.Ordinal))); Assert.Contains("burn", stand.Log); Assert.Single(stand.Log, "explode");
        Assert.True(world.Protects(enemies[1])); stand.Open = false; stand.Step(1); Assert.Contains("destroy", stand.Log);
        Assert.Equal((KeepIslandPhase.Won, 1), (world.Waves.Phase, world.Waves.Kills)); Assert.DoesNotContain("Succeeded", stand.Log);
        stand.Open = true; stand.Step(0.1); stand.Step(0.1); Assert.Equal(1, stand.Log.Count(line => line == "Succeeded")); // 창이 비면 한 번만 연다.
    }

    /// <summary>신전이 무너지면 진다. 일시 정지(시각이 그대로)에는 웨이브가 나아가지 않고, 떠난 뒤에는 아무 판정도 하지 않는다.</summary>
    [Fact]
    public void WorldLosesWithTheTempleAndStopsWhenClosed()
    {
        var stand = new Stand(Data.Stages[0]); KeepIslandWorld world = stand.World;
        stand.Step(10); double left = world.Waves.Countdown; stand.Step(0); Assert.Equal(left, world.Waves.Countdown);
        Assert.True(world.HidesPlacement(new() { Type = 200, X = 10, Y = Data.Stages[0].HiddenRows - 1 })); Assert.False(world.HidesPlacement(new() { Type = 200, X = 10, Y = Data.Stages[0].HiddenRows }));
        Assert.False(world.Destroying(world.Temple)); stand.Step(0.1); stand.Step(0.1); Assert.Equal(1, stand.Log.Count(line => line == "Failed"));
        int bridge = world.Bridges.First(); world.Close(); world.Close(); Assert.False(world.Destroying(bridge)); Assert.False(world.Protects(bridge));
    }

    /// <summary>색조를 섞은 표는 투명 번호를 만들지도 바꾸지도 않고, 비율 0이면 같은 색을 남긴다.</summary>
    [Fact]
    public void TintMapKeepsTheTransparentIndex()
    {
        uint[] gray = [.. Enumerable.Range(0, 256).Select(value => (uint)(value * 0x010101))]; var look = new KeepIslandLook(255, 255, 255, 1, 1, 1, 0);
        byte[] white = KeepIslandDistortion.TintMap(gray, look); Assert.Equal(255, white[255]); Assert.Equal(40, white[40]); // 흰색의 번호가 투명이라 원래 번호를 남긴다.
        Assert.Equal(Enumerable.Range(0, 256).Select(value => (byte)value), KeepIslandDistortion.TintMap(gray, look with { Mix = 0 }));
        Assert.Equal(100, KeepIslandDistortion.TintMap(gray, new(100, 100, 100, 1, 1, 1, 0))[7]);
    }

    /// <summary>캠페인 창의 맨 아래에 구분선과 새 캠페인이 한 번만 들어간다.</summary>
    [Fact]
    public void CampaignListEndsWithTheNewCampaign()
    {
        string body = ProductPresentation.TellBody("UCampaign", "$Menu=a,Tell,b\n$Button=Back,Tell,Blank\n", 7);
        string[] lines = [.. body.Split('\n').Where(line => line.StartsWith('$'))];
        Assert.Equal([@"$Menu=@\D\offical5sep.korean,Tell,{cur.file}.overview", @"$Menu=@\D\KeepIsland.korean,Tell,{cur.file}.overview", "$Button=Back,Tell,Blank"], lines[^3..]);
        Assert.Equal(body, ProductPresentation.TellBody("UCampaign", body, 7)); Assert.Contains(@"KeepIsland.english,", ProductPresentation.TellBody("UCampaign", "", 0));
    }

    /// <summary>Game 메뉴는 이 캠페인에서만 "다음 웨이브" 행을 더하고 카운트다운이 아니면 고를 수 없다.</summary>
    [Fact]
    public void GameMenuShowsNextWaveOnlyInThisCampaign()
    {
        // 다음 웨이브 값을 주고 게임 메뉴를 열어 만들어진 행 목록을 돌려준다.
        List<string> Rows((string, string, bool)? wave)
        {
            var rows = new List<string>();
            _ = new RawGameMenuGame(new() { Vertical = () => { }, Separator = () => rows.Add("-"), Take = () => 1, Global = address => address == 0x59507c ? 1u : 0u, Translate = text => text,
                Item = (label, _, parameter, _, enabled) => rows.Add($"{label}|{parameter.Text}|{enabled}"), NextWave = wave }).Open();
            return rows;
        }
        Assert.Equal(["-", "Quit Game||1"], Rows(null));
        Assert.Equal(["-", "Next|" + KeepIslandText.NextWaveTarget + "|0", "-", "Quit Game||1"], Rows(("Next", KeepIslandText.NextWaveTarget, false)));
    }
}
