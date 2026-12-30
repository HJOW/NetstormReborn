using System.Buffers.Binary;
using Netstorm.Core.Original;

// 전투 자원 프레임(원본 00486bc0)의 세 기한과 배치 선택을 cpppj 소스 계약으로 검사한다. 2026-12-25 2.470
namespace Netstorm.Core.Tests;

/// <summary>마법 결정·주기 수입·간헐천 보충의 관문, 기한, 호출 순서와 수량을 확인한다.</summary>
public sealed class RawBattleResourceFrameTests
{
    /// <summary>모든 장치를 갖춘 한 벌의 입력이다. 기한은 모두 아직 지나지 않은 값으로 시작한다.</summary>
    private sealed class Scene
    {
        /// <summary>실제 장기 전역이다.</summary>
        public RawGameAuxState Aux { get; } = new() { GeyserDeadline = 1e9, SecondaryGeyserDeadline = 1e9 };
        /// <summary>87바이트 옵션이다.</summary>
        public byte[] Options { get; } = new byte[87];
        /// <summary>플레이어 9행이다.</summary>
        public byte[] Players { get; } = new byte[9 * 180];
        /// <summary>효과의 호출 순서다.</summary>
        public List<string> Trace { get; } = [];
        /// <summary>마지막 배치의 지역 난수 상태와 허용 조건이다.</summary>
        public (uint State, GeyserPlacementOptions Flags) Populated { get; private set; }
        /// <summary>로그인 기한이다.</summary>
        public double LoginEnd { get; set; }
        /// <summary>게임 시각이다.</summary>
        public double Now { get; set; } = 100;
        /// <summary>방장인지다.</summary>
        public bool Boss { get; set; } = true;
        /// <summary>전투인지다.</summary>
        public bool Battle { get; set; } = true;
        /// <summary>단일 미션인지다.</summary>
        public bool Single { get; set; }
        /// <summary>편집기인지다.</summary>
        public uint Editor { get; set; }
        /// <summary>로컬 플레이어다.</summary>
        public uint Owner { get; set; } = 1;
        /// <summary>고정 난수 설정인지다.</summary>
        public bool Predictable { get; set; } = true;
        /// <summary>예산이다.</summary>
        public int Budget { get; set; } = 100;
        /// <summary>전체 간헐천 수다.</summary>
        public uint GeyserCount { get; set; }
        /// <summary>한 개 비용이다.</summary>
        public float Cost { get; set; } = 5;
        /// <summary>구역별 현재 수다.</summary>
        public uint[] Counts { get; set; } = new uint[10];
        /// <summary>난수가 고를 후보 번호다.</summary>
        public uint Choice { get; set; }

        /// <summary>지정한 플레이어 자리를 채우고 로그인 상태 비트를 쓴다.</summary>
        public Scene Login(params int[] owners)
        {
            // 지정 소유자들의 플레이어 기록을 접속 상태로 만든다.
            foreach (int owner in owners)
            {
                BinaryPrimitives.WriteUInt32LittleEndian(Players.AsSpan(owner * 180 + 0x2c), 0x1000u + (uint)owner);
                Players[owner * 180 + 0x50] = 2;
            }

            return this;
        }

        /// <summary>한 프레임을 실행한다.</summary>
        public Scene Run()
        {
            RawBattleResourceFrame.Run(new()
            {
                Aux = Aux, LoginEnd = () => LoginEnd, Now = () => Now, Boss = () => Boss, Battle = () => Battle, Single = () => Single,
                Editor = () => Editor, Owner = () => Owner, Options = Options, Players = () => Players,
            }, new()
            {
                Replenish = () => Trace.Add("replenish"),
                Income = (target, source, amount) => Trace.Add($"income,{target},{source},{amount}"),
                Predictable = () => Predictable, WallSeconds = () => 777.5,
                Budget = () => { Trace.Add("budget"); return Budget; },
                Density = () => { Trace.Add("density"); return 2; },
                Spacing = () => { Trace.Add("spacing"); return 6; },
                Whole = () => new(0, 0, 1, 1), Partition = cell => new(cell, cell, cell + 1, cell + 1),
                Count = area => Counts[(int)area.Left], GeyserCount = () => GeyserCount, TypeCost = () => Cost,
                Choose = count => { Trace.Add($"choose,{count}"); return Choice; },
                Populate = (quantity, random, area, flags) =>
                {
                    Trace.Add($"populate,{quantity},{area.Left}");
                    Populated = (random.State(), flags);
                },
            });
            return this;
        }
    }

    /// <summary>로그인이 끝나지 않았으면 만료된 일도 하지 않고, 옵션 크기가 다르면 거부한다.</summary>
    [Fact]
    public void LoginPendingLeavesEverythingUntouched()
    {
        var scene = new Scene { LoginEnd = 5 };
        scene.Aux.SpellCount = 2;
        scene.Aux.SpellDeadline = 10;
        scene.Run();
        Assert.Empty(scene.Trace);
        Assert.Equal(2u, scene.Aux.SpellCount);
    }

    /// <summary>마법 결정은 방장만 보충하지만 횟수는 누구나 줄이고, 새 기한은 20초 뒤다.</summary>
    [Theory]
    [InlineData(true, 3u, 100.0, true)]
    [InlineData(false, 3u, 99.5, true)]
    [InlineData(true, 0u, 50.0, false)]
    [InlineData(true, 0xffffffffu, 50.0, false)]
    [InlineData(true, 3u, 0.0, false)]
    [InlineData(true, 3u, 100.001, false)]
    public void SpellDeadlineConsumesOneCount(bool boss, uint count, double deadline, bool fires)
    {
        var scene = new Scene { Boss = boss };
        scene.Aux.SpellCount = count;
        scene.Aux.SpellDeadline = deadline;
        scene.Run();
        Assert.Equal(fires && boss ? ["replenish"] : [], scene.Trace);
        Assert.Equal(fires ? count - 1 : count, scene.Aux.SpellCount);
        Assert.Equal(fires ? 120.0 : deadline, scene.Aux.SpellDeadline);
    }

    /// <summary>수입의 첫 만료는 준비 표시만 남기고, 다음 만료부터 숨지 않은 참가자에게 옵션의 금액을 보낸다.</summary>
    [Fact]
    public void IncomePrimesFirstThenPaysVisiblePlayers()
    {
        var scene = new Scene { Owner = 3 }.Login(1, 2, 4, 6);
        scene.Aux.OrdinaryGeysers = 1;
        scene.Aux.GeyserDeadline = 90;
        scene.Options[20] = 3;
        scene.Options[21] = 2;
        scene.Options[62 + 2] = 1;
        scene.Run();
        Assert.Empty(scene.Trace);
        Assert.Equal((1u, 220.0), (scene.Aux.IncomePrimed, scene.Aux.GeyserDeadline));
        scene.Now = 220;
        scene.Run();
        Assert.Equal(["income,1,3,2500", "income,4,3,2500", "income,6,3,2500"], scene.Trace);
        Assert.Equal(340.0, scene.Aux.GeyserDeadline);
    }

    /// <summary>방장이 아니거나 간격이 0이거나 로그인하지 않은 참가자가 있으면 수입도 기한 이동도 없다. 전투 밖에서는 준비 표시를 지운다.</summary>
    [Theory]
    [InlineData("boss")]
    [InlineData("period")]
    [InlineData("login")]
    [InlineData("flag")]
    [InlineData("battle")]
    public void IncomeGatesKeepDeadline(string gate)
    {
        var scene = new Scene().Login(1, 2);
        scene.Aux.OrdinaryGeysers = 1;
        scene.Aux.GeyserDeadline = 90;
        scene.Aux.IncomePrimed = 1;
        scene.Options[20] = 1;
        switch (gate)
        {
            case "boss": scene.Boss = false; break;
            case "period": scene.Options[20] = 0; break;
            case "login": scene.Players[2 * 180 + 0x50] = 0; break;
            case "flag": scene.Aux.GeyserFrameFlag = 1; break;
            default: scene.Battle = false; break;
        }

        scene.Run();
        Assert.Empty(scene.Trace);
        Assert.Equal(90.0, scene.Aux.GeyserDeadline);
        Assert.Equal(gate == "battle" ? 0u : 1u, scene.Aux.IncomePrimed);
    }

    /// <summary>보충 조건이 맞지 않아도 만료된 기한은 현재 시각에서 다시 센다. 단일 미션은 옵션과 관계없이 30초다.</summary>
    [Theory]
    [InlineData("boss", 60.0)]
    [InlineData("editor", 60.0)]
    [InlineData("period", 0.0)]
    [InlineData("login", 60.0)]
    [InlineData("single", 30.0)]
    public void GeyserGatesStillMoveDeadline(string gate, double advance)
    {
        var scene = new Scene().Login(1, 2);
        scene.Aux.SecondaryGeyserDeadline = 90;
        scene.Options[19] = 2;
        switch (gate)
        {
            case "boss": scene.Boss = false; break;
            case "editor": scene.Editor = 1; break;
            case "period": scene.Options[19] = 0; break;
            case "login": scene.Players[180 + 0x50] = 0; break;
            default: scene.Single = true; scene.Players[180 + 0x50] = 0; break;
        }

        scene.Run();
        Assert.Empty(scene.Trace);
        Assert.Equal(100.0 + advance, scene.Aux.SecondaryGeyserDeadline);
    }

    /// <summary>전체 한 개 보충은 남은 자원이 비용보다 많거나 전체 수가 예산의 1/3보다 적을 때만 한다.</summary>
    [Theory]
    [InlineData(5f, 10, 99u, 3, true)]
    [InlineData(10f, 10, 29u, 90, true)]
    [InlineData(10f, 10, 30u, 90, false)]
    [InlineData(10f, 10, 29u, 89, false)]
    [InlineData(10f, 10, 0xffffffffu, 90, true)]
    [InlineData(16777216f, 16777217, 99u, 90, false)]
    public void WholeGeyserUsesResourceThenBudget(float cost, int resource, uint count, int budget, bool placed)
    {
        var scene = new Scene { Cost = cost, GeyserCount = count, Budget = budget, Single = true }.Login(1);
        scene.Aux.SecondaryGeyserDeadline = 100;
        scene.Aux.ResourcePool = resource;
        scene.Options[19] = 1;
        scene.Run();
        Assert.Equal(placed, scene.Trace.Contains("populate,1,0"));
        if (placed)
        {
            Assert.Equal((0xbeefu, new GeyserPlacementOptions(0, 1, 1)), scene.Populated);
        }
    }

    /// <summary>고정 난수 설정이 아니면 벽시각으로 지역 난수를 시작한다.</summary>
    [Fact]
    public void WallSecondsSeedLocalRandom()
    {
        var scene = new Scene { Single = true, Predictable = false }.Login(1);
        scene.Aux.SecondaryGeyserDeadline = 100;
        scene.Aux.ResourcePool = 10;
        scene.Options[19] = 1;
        Assert.Equal(RawFortFinishOwner.TimeSeed(777.5), scene.Run().Populated.State);
    }

    /// <summary>구역 방식은 목표보다 적은 구역 하나에 부족한 수의 절반을 만들고, 후보가 둘 이상일 때만 공유 난수를 쓴다.</summary>
    /// <remarks>예산 100, 밀도 2(+0.2), 간격 6(+0.1)의 목표는 모서리 16, 가운데 17, 변 8이다.</remarks>
    [Theory]
    [InlineData(2, 3u, "populate,2,2")]
    [InlineData(5, 16u, "populate,1,5")]
    [InlineData(5, 13u, "populate,2,5")]
    [InlineData(1, 0u, "populate,8,1")]
    [InlineData(4, 0xffffffffu, "populate,4,4")]
    public void PartitionFillsOneShortCell(int cell, uint count, string expected)
    {
        var scene = PartitionScene();
        scene.Counts[cell] = count;
        scene.Run();
        Assert.Equal(["budget", "density", "spacing", expected], scene.Trace);
        Assert.Equal(new GeyserPlacementOptions(1, 1, 1), scene.Populated.Flags);
    }

    /// <summary>후보가 여럿이면 구역 번호 순서의 목록에서 난수로 고르고, 후보가 없으면 만들지 않는다.</summary>
    [Fact]
    public void PartitionChoosesInCellOrder()
    {
        var scene = PartitionScene();
        scene.Counts[2] = scene.Counts[7] = scene.Counts[9] = 0;
        scene.Choice = 1;
        scene.Run();
        Assert.Equal(["budget", "density", "spacing", "choose,3", "populate,8,7"], scene.Trace);
        var full = PartitionScene();
        full.Run();
        Assert.DoesNotContain(full.Trace, entry => entry.StartsWith("populate", StringComparison.Ordinal));
    }

    /// <summary>모든 구역이 목표를 채운 구역 방식 입력을 만든다.</summary>
    private static Scene PartitionScene()
    {
        var scene = new Scene { Counts = [0, 16, 8, 16, 8, 17, 8, 16, 8, 16] }.Login(1, 2);
        scene.Aux.SecondaryGeyserDeadline = 100;
        scene.Options[18] = 2;
        scene.Options[19] = 1;
        return scene;
    }

    /// <summary>전투에서 방식이 0이나 3이면 새 간헐천을 만들지 않는다.</summary>
    [Theory]
    [InlineData(0, true, false)]
    [InlineData(1, true, true)]
    [InlineData(3, true, false)]
    [InlineData(3, false, true)]
    public void BattleModeSelectsWholePlacement(byte mode, bool battle, bool placed)
    {
        var scene = new Scene { Battle = battle }.Login(1);
        scene.Aux.SecondaryGeyserDeadline = 100;
        scene.Aux.ResourcePool = 10;
        scene.Options[18] = mode;
        scene.Options[19] = 1;
        Assert.Equal(placed, scene.Run().Trace.Contains("populate,1,0"));
    }
}
