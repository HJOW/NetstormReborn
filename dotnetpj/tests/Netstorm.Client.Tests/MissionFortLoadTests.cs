using Netstorm.Assets;
using Netstorm.Client.Display;
using Netstorm.Client.Host;
using Netstorm.Client.Mission;
using Netstorm.Core.Original;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 MissionFortLoadTests 형식이 있다.
namespace Netstorm.Client.Tests;

/// <summary>호스트 미션 요새 적재가 실제 자료를 이식된 판독기로 푸는지 검사한다.
/// 기대값은 cpppj `--inspect-fort`의 thewarbegins 출력과 같다(0.390 베이스라인).</summary>
public sealed class MissionFortLoadTests
{
    /// <summary>현재 대본의 수정된 Fort 선택과 Config 등록이 요새 판독 뒤에도 같은 수명으로 남는다.</summary>
    [Fact]
    public void BorrowedMissionKeepsItsCurrentFortSelectionAndRegistration()
    {
        string? data = GameDataLocator.FindDataDirectory(); Assert.NotNull(data);
        var startup = new HostStartupScene(data);
        using var script = new Netstorm.Client.Mission.MissionScript(startup.Configuration, "thewarbegins");
        script.Set("loadFort", "surrounded");
        int registrations = startup.Configuration.Registry.Objects.Count;
        var types = MissionFortLoad.LoadTypeTable(startup.Files);
        MissionFortLoadResult loaded = MissionFortLoad.Load(startup, script, types);
        Assert.Equal("thewarbegins", loaded.Mission);
        Assert.Equal("surrounded", loaded.FortName);
        Assert.Equal("surrounded", script.Get("loadFort"));
        Assert.Equal("surrounded", startup.Configuration.Configuration.Get("mission.loadFort"));
        Assert.Equal(registrations, startup.Configuration.Registry.Objects.Count);
        Assert.True(script.Loaded);
        Assert.Equal(startup.Files.ReadAllBytes(loaded.FortPath), loaded.SourceImage!.Image);
    }

    /// <summary>타입 번호별 빈 칸 제외 개수를 센다.</summary>
    private static Dictionary<string, int> CountByType(FortChunkSection section, RiftTypeTable types)
    {
        var counts = new Dictionary<string, int>(StringComparer.Ordinal);
        // 모든 청크의 칸을 순서대로 세며 빈 레코드(타입 0)는 제외한다.
        foreach (Netstorm.Core.Original.FortChunk chunk in section.Chunks)
        {
            // 청크의 객체 기록을 돌며 타입 이름별 개수를 센다.
            foreach (Netstorm.Core.Original.FortObject record in chunk.Objects)
            {
                if (record.Type == 0) continue;
                string name = types.Types[record.Type].Name;
                counts.TryGetValue(name, out int count);
                counts[name] = count + 1;
            }
        }
        return counts;
    }

    /// <summary>thewarbegins 요새가 cpppj inspect-fort와 같은 목록을 내놓는지 확인한다.</summary>
    [Fact]
    public void LoadsTheWarBeginsFortLikeInspectFort()
    {
        string? data = GameDataLocator.FindDataDirectory(); Assert.NotNull(data);
        var startup = new HostStartupScene(data);
        MissionFortLoadResult source = MissionFortLoad.Load(startup, "thewarbegins");
        Assert.NotNull(source.SourceImage); Assert.Equal(source.FortPath, source.SourceImage.FileName);
        Assert.Equal(startup.Files.ReadAllBytes(source.FortPath), source.SourceImage.Image);
        MissionFortLoadResult loaded = MissionFortLoad.Load(startup, "thewarbegins");
        Assert.Equal("thewarbegins", loaded.Mission);
        Assert.Equal("thewarbegins", loaded.FortName);
        Assert.EndsWith("thewarbegins.fort", loaded.FortPath.Replace('\\', '/'), StringComparison.OrdinalIgnoreCase);
        Assert.Equal("Tutorial", loaded.MissionType);
        FortTemplate fort = loaded.Fort;
        Assert.Equal(35, fort.Sections.Count);
        Assert.Equal(0, fort.Flag);
        Assert.Equal(56, fort.TrailingBytes);
        Assert.NotNull(fort.Subscriber);
        Assert.Equal(66888756U, fort.Subscriber.Id);
        Assert.Equal("Player", fort.Subscriber.Name);
        Assert.Equal(100000f, fort.Money);
        Assert.Equal(171, fort.TypeHashes.Count);
        Assert.Equal(26, fort.Technology.Items.Count);
        Assert.Equal(38, fort.Deck.Count);
        RiftTypeTable types = MissionFortLoad.LoadTypeTable(startup.Files);
        Assert.Equal(188, types.Types.Count);
        Assert.Equal(2, fort.Chaff.Version);
        Dictionary<string, int> chaff = CountByType(fort.Chaff, types);
        Assert.Equal(145, chaff.Values.Sum());
        Assert.Equal(15, chaff["bridge"]);
        Assert.Equal(13, chaff["geyser"]);
        Assert.Equal(117, chaff["noIsland"]);
        Dictionary<string, int> terr00 = CountByType(fort.Territories[0], types);
        Assert.Equal(new Dictionary<string, int>(StringComparer.Ordinal)
        { ["geyser"] = 1, ["priest"] = 1, ["rainVortex"] = 1, ["residence"] = 1 }, terr00);
        Dictionary<string, int> terr01 = CountByType(fort.Territories[1], types);
        Assert.Equal(new Dictionary<string, int>(StringComparer.Ordinal)
        { ["priest"] = 1, ["residence"] = 1, ["sunArcher"] = 9, ["sunBlocker"] = 8, ["windBattery"] = 3, ["windVortex"] = 1 }, terr01);
    }

    /// <summary>없는 미션은 명시 오류로 알린다.</summary>
    [Fact]
    public void MissingMissionThrows()
    {
        string? data = GameDataLocator.FindDataDirectory(); Assert.NotNull(data);
        var startup = new HostStartupScene(data);
        Assert.Throws<InvalidDataException>(() => MissionFortLoad.Load(startup, "no-such-mission-xyz"));
    }
}
