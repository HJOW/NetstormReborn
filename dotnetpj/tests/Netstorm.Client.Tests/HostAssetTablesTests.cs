using Netstorm.Assets;
using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 메뉴 전 자산 준비와 후속 Session의 동일 물리 표 대여를 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>게임 창 없이 실제 TYPE/SHP 입력과 장기 저장소의 수명 경계를 검증한다.</summary>
public sealed class HostAssetTablesTests
{
    /// <summary>실제 파일 정의가 Native 주문 두 숫자 배열의 최초 owner이며 이후 현재 변경을 유지한다.</summary>
    [Fact]
    public void ActualDefinitionsFeedSameNativeSpellArraysWithoutReloading()
    {
        var storage = new RawSurfaceStorage(); var assets = new HostAssetTables(Startup(), storage);
        storage.BindTransmissionDevices(new() { Broadcast = _ => throw new InvalidOperationException("숫자 조회의 뜻밖 송신"), Connected = _ => throw new InvalidOperationException("숫자 조회의 뜻밖 접속 조회"), Send = (_, _) => throw new InvalidOperationException("숫자 조회의 뜻밖 송신") });
        var source = Assert.IsAssignableFrom<IRawSurfaceSpellAssetSource>(storage.Source()); Assert.Same(assets.Definitions, source.Definitions); byte[] pool = storage.Pool.Bytes.ToArray();
        int[] spawns = storage.BombSpawns(), times = storage.BombCastTimes(); Assert.Equal(188, spawns.Length); Assert.Equal(188, times.Length);
        // 실제 로딩 순서의 모든 파일을 Native block+70 매핑과 대조한다.
        for (int block = 0; block < assets.Definitions.Count; block++)
        {
            Assert.Equal((int)(assets.Definitions[block].Number("spawns") ?? 0), spawns[70 + block]); Assert.Equal((int)(assets.Definitions[block].Number("casttime") ?? 0), times[70 + block]);
        }
        Assert.Equal(new[] { 2, 4, 6 }, new[] { spawns[assets.TypeTable.Find("bombTwister")], spawns[assets.TypeTable.Find("bombIITwister")], spawns[assets.TypeTable.Find("bombIIITwister")] }); Assert.Equal(pool, storage.Pool.Bytes.ToArray());
        spawns[171] = 7; times[171] = -9; using (storage.AcquirePrepared()) { Assert.Same(spawns, storage.BombSpawns()); Assert.Same(times, storage.BombCastTimes()); } Assert.Equal(7, storage.BombSpawns()[171]); Assert.Equal(-9, storage.BombCastTimes()[171]);
    }
    /// <summary>특정 유닛 생산 비용이 일반 TYPE 자원에서 읽히는지 확인한다.</summary>
    /// <remarks>DN-COST-1. Sun Disc Thrower 200 SP, Stone Tower 300 SP. 2026-12-22.</remarks>
    [Fact]
    public void UnitProductionCostsUseLooseTypeResources()
    {
        HostStartupScene startup = Startup();
        var assets = new HostAssetTables(startup, new RawSurfaceStorage());
        var session = new HostSession(new Kernel(), new GameRandom(1), new CrtRandom());
        var reward = new RawSquidReward(session.Pool, assets.LoadedTypes, new RawPostPopState(), new SquidRewardState(), session.Sp);
        reward.BindLoadedCosts(assets.LoadedTypes);
        (string Name, int Cost)[] expected = [("sunArcher", 200), ("sunBlocker", 300)];
        // 유닛마다 적재된 타입의 생산 비용이 기대값과 같은지 확인한다.
        foreach (var (name, cost) in expected)
        {
            int runtime = assets.TypeTable.Find(name);
            Assert.True(runtime >= RiftTypeTable.FirstAssetTypeNumber);
            int block = runtime - RiftTypeTable.FirstAssetTypeNumber;
            Assert.Equal((float)cost, assets.TypeTable.Types[runtime].Cost);
            Assert.Equal((float)cost, assets.LoadedTypes[runtime].Cost);
            Assert.Equal(cost, (int)(assets.Definitions[block].Number("cost") ?? 0));
            Assert.Equal(cost, reward.TypeCostUnits((uint)runtime));
            // 일반 파일이 아카이브보다 먼저 선택되어야 한다.
            byte[]? loose = startup.Files.TryReadAllBytes("d/" + name + ".type");
            Assert.NotNull(loose);
            Assert.Contains(cost.ToString(System.Globalization.CultureInfo.InvariantCulture), OriginalText.Decode(loose!));
        }
    }

    /// <summary>두 변경 유닛 외 모든 TYPE 비용이 원본 아카이브 값과 같음을 확인한다.</summary>
    /// <remarks>2026-12-22 2.365 DN-COST-1에서 다른 유닛 가격 보존을 실제 아카이브 정의와 대조해 고정했다.</remarks>
    [Fact]
    public void OtherUnitCostsMatchArchiveResources()
    {
        HostStartupScene startup = Startup();
        var assets = new HostAssetTables(startup, new RawSurfaceStorage());
        IReadOnlyList<string> order = RiftTypeLoadOrder.Get(OriginalEdition.Patch1078);
        var sources = new RiftTypeSource[order.Count];
        // 아카이브 원문만 읽어 느슨한 파일 덮어쓰기 없는 기준 타입 표를 만든다.
        for (int index = 0; index < order.Count; index++)
        {
            byte[] archive = startup.Files.TryReadArchiveOnly("d/" + order[index] + ".type") ?? throw new InvalidOperationException("아카이브 TYPE가 없다: " + order[index]);
            sources[index] = new RiftTypeSource(order[index], RiftTypeDefinition.Parse(OriginalText.Decode(archive)));
        }
        var original = new RiftTypeTable(OriginalEdition.Patch1078, sources);
        int changed = 0;
        // 로딩 순서의 모든 TYPE에 대해 아카이브 기준 비용과 실제 적재 비용을 비교한다.
        for (int index = 0; index < order.Count; index++)
        {
            string name = order[index];
            int runtime = RiftTypeTable.FirstAssetTypeNumber + index;
            float expected = original.Types[runtime].Cost;
            if (name is "sunArcher" or "sunBlocker")
            {
                changed++;
                Assert.NotEqual(expected, assets.TypeTable.Types[runtime].Cost);
            }
            else
            {
                Assert.Equal(expected, assets.TypeTable.Types[runtime].Cost);
            }
        }
        Assert.Equal(2, changed);
    }

    /// <summary>실제 자산 설치가 안내 대본에 쓰는 크로스보우 가격을 global 등록부에 공개한다.</summary>
    [Fact]
    public void TutorialCrossbowPriceUsesActualLoadedCost()
    {
        HostStartupScene startup = Startup(); // 미션 대본도 같은 등록부의 global을 읽는다.
        var assets = new HostAssetTables(startup, new RawSurfaceStorage()); // 실제 TYPE 비용을 설치하는 게임 시작 경계다.
        int type = assets.TypeTable.Find("windArcher"); // 화면 이름 Crossbow의 원본 자산 번호다.
        string price = ((int)assets.LoadedTypes[type].Cost).ToString(System.Globalization.CultureInfo.InvariantCulture); // 건설 메뉴와 같은 정수 가격이다.
        Assert.Equal(price, startup.Configuration.SubstituteLocal("{GLOBAL.CROSSBOWCOST}"));
        Assert.Equal("Crossbow " + price, startup.Configuration.SubstituteLocal("Crossbow {global.crossbowCost}"));
    }
    /// <summary>랭크 아이콘은 적재 인덱스가 아닌 실제 TYPE 번호와 현재 공유 프레임 변경을 사용한다.</summary>
    [Fact]
    public void RankIconsUseRuntimeTypeAndCurrentFrameStorage()
    {
        var storage = new RawSurfaceStorage();
        var assets = new HostAssetTables(Startup(), storage);
        int icon = assets.TypeTable.Find("icon");
        Assert.True(icon >= RiftTypeTable.FirstAssetTypeNumber);
        int loaded = icon - RiftTypeTable.FirstAssetTypeNumber;
        Assert.Equal(assets.Definitions[loaded].Clusters.Count(frame => frame.Code.Side == (byte)'B'), assets.IconFrameCount((byte)'B'));
        Assert.Equal(assets.Definitions[loaded].Clusters.Count(frame => frame.Code.Side == (byte)'C'), assets.IconFrameCount((byte)'C'));
        Assert.True(assets.IconFrameCount((byte)'B') > 0);
        Assert.True(assets.IconFrameCount((byte)'C') > 0);
        storage.Frames[icon] = new RiftTypeFrames([new((byte)'B', (byte)'A', 0, 0), new((byte)'B', (byte)'A', 1, 0), new((byte)'C', (byte)'A', 0, 0)]);
        Assert.Equal(2, assets.IconFrameCount((byte)'B'));
        Assert.Equal(1, assets.IconFrameCount((byte)'C'));
    }
    /// <summary>읽기 전용 실제 자료와 시작 설정을 준비한다. 옵션 저장은 호출하지 않는다.</summary>
    private static HostStartupScene Startup()
    {
        string? data = GameDataLocator.FindDataDirectory(); Assert.NotNull(data);
        return new HostStartupScene(data);
    }

    /// <summary>미션/Player 없이 최초 표와 코드 사본·실패 좌표를 준비하며 풀 슬롯은 보존한다.</summary>
    [Fact]
    public void PreparesActualTablesBeforeAnySession()
    {
        var storage = new RawSurfaceStorage(); byte[] pool = storage.Pool.Bytes.ToArray();
        var assets = new HostAssetTables(Startup(), storage);
        Assert.Same(assets, storage.Source()); Assert.Same(assets.TypeTable.Types, assets.LoadedTypes);
        Assert.Equal(188, storage.Types.Count); Assert.Equal(188, storage.Frames.Count); Assert.Equal(188, storage.Shapes.Count); Assert.Equal(188, storage.Codes.Count);
        Assert.Same(storage.Frames.PhysicalArray, assets.Frames); Assert.Same(storage.Shapes, assets.Shapes);
        Assert.Equal(pool, storage.Pool.Bytes.ToArray()); Assert.Equal(-10000f, storage.BoardTargetState.Invalid.X); Assert.Equal(-10000f, storage.BoardTargetState.Invalid.Y);
        // 모든 실제 자산 프레임은 파일 선언 순서와 같고 현재 TYPE는 최초 TYPE의 독립 값이다.
        for (int index = 0; index < assets.Definitions.Count; index++)
        {
            int type = RiftTypeTable.FirstAssetTypeNumber + index;
            Assert.NotSame(assets.LoadedTypes[type], storage.Types[type]);
            Assert.Equal(assets.Definitions[index].Clusters.Select(cluster => cluster.Code), assets.Frames[type].Codes);
            Assert.Equal(assets.Frames[type].Codes, storage.Codes[type]);
        }
        float cost = assets.LoadedTypes[70].Cost; storage.Types[70].Cost = cost + 37; Assert.Equal(cost, assets.LoadedTypes[70].Cost);
        Assert.Throws<InvalidOperationException>(() => new HostAssetTables(Startup(), storage)); Assert.Equal(cost + 37, storage.Types[70].Cost);
    }

    /// <summary>연속 Session이 같은 배열과 변경된 슬롯을 빌리며 세션 재적재로 장기 표를 덮지 않는다.</summary>
    [Fact]
    public void SequentialSessionsBorrowSameCurrentArray()
    {
        var storage = new RawSurfaceStorage(); var assets = new HostAssetTables(Startup(), storage);
        var first = new HostSession(new Kernel(), new GameRandom(1), new CrtRandom(), sharedWorldFrames: assets.Frames);
        Assert.Same(assets.Frames, first.WorldFrames);
        var replacement = new RiftTypeFrames([new RiftFrameCode((byte)'X', (byte)'Z', 3, 4)]);
        storage.Frames[70] = replacement; Assert.Same(replacement, first.WorldFrames[70]);
        Assert.Throws<InvalidOperationException>(() => first.FillWorldFrames(assets.Definitions)); Assert.Same(replacement, storage.Frames[70]);
        first.ReleasePlayerRecordViews();
        var next = new HostSession(new Kernel(), new GameRandom(2), new CrtRandom(), sharedWorldFrames: assets.Frames);
        Assert.Same(first.WorldFrames, next.WorldFrames); Assert.Same(replacement, next.WorldFrames[70]); next.ReleasePlayerRecordViews();
    }

    /// <summary>잘못된 장기 표 폭/누락은 세션의 Player 초기화보다 먼저 거부한다.</summary>
    [Theory]
    [InlineData(187)]
    [InlineData(188)]
    [InlineData(189)]
    public void RejectsInvalidBorrowedTables(int count)
    {
        var frames = count == 188 ? new RiftTypeFrames[count] : WorldFrameTables.Create([], count);
        Assert.Throws<ArgumentException>(() => new HostSession(new Kernel(), new GameRandom(1), new CrtRandom(), sharedWorldFrames: frames));
    }

    /// <summary>빈 입력도 최초 설치 완료로 구분하고 두 번째 설치를 거부한다.</summary>
    [Fact]
    public void EmptyInitializationCannotBeRepeated()
    {
        var storage = new RawSurfaceStorage(); storage.InitializeAssetTables([], [], []);
        Assert.Throws<InvalidOperationException>(() => storage.InitializeAssetTables([], [], [])); Assert.Null(storage.Source());
    }

    /// <summary>크기 불일치로 실패한 입력은 현재 자산/실패 좌표를 바꾸지 않는다.</summary>
    [Fact]
    public void MismatchFailsBeforeAssetMutation()
    {
        var storage = new RawSurfaceStorage(); RawPathPoint invalid = storage.BoardTargetState.Invalid;
        Assert.Throws<ArgumentException>(() => storage.InitializeAssetTables([new OriginalTypeRecord()], [], []));
        Assert.Empty(storage.Types); Assert.Empty(storage.Frames); Assert.Empty(storage.Shapes); Assert.Empty(storage.Codes); Assert.Null(storage.Source());
        Assert.Equal(invalid.X, storage.BoardTargetState.Invalid.X); Assert.Equal(invalid.Y, storage.BoardTargetState.Invalid.Y);
        storage.InitializeAssetTables([], [], []);
    }

    /// <summary>같은 최초 TYPE 표로 미션을 풀어 기존 판독 결과와 최초 이미지가 유지되는지 확인한다.</summary>
    [Fact]
    public void MissionReaderUsesPreparedOriginalTypeTable()
    {
        HostStartupScene startup = Startup(); var assets = new HostAssetTables(startup, new RawSurfaceStorage());
        MissionFortLoadResult shared = MissionFortLoad.Load(startup, "thewarbegins", assets.TypeTable);
        MissionFortLoadResult independent = MissionFortLoad.Load(startup, "thewarbegins");
        Assert.Equal(independent.FortName, shared.FortName); Assert.Equal(independent.FortPath, shared.FortPath); Assert.Equal(independent.MissionType, shared.MissionType);
        Assert.NotNull(shared.SourceImage); Assert.NotNull(independent.SourceImage); Assert.Equal(independent.SourceImage.Image, shared.SourceImage.Image);
        Assert.Equal(independent.Fort.Flag, shared.Fort.Flag); Assert.Equal(independent.Fort.TrailingBytes, shared.Fort.TrailingBytes);
        Assert.Equal(independent.Fort.TypeHashes, shared.Fort.TypeHashes);
    }
}
