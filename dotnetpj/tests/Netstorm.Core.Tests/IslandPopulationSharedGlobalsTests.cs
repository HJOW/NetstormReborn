using System.Buffers.Binary;
using Netstorm.Core.Original;

// 실제 원문 참조가 callback 뒤 바뀐 현재 권한/TYPE를 재조회하는지 검사한다.
namespace Netstorm.Core.Tests;

/// <summary>기존118관측의 독립 배치 몸체에 장기 전역 참조를 연결해 선택 순서를 대조한다.</summary>
public sealed partial class IslandPopulationTests
{
    /// <summary>권한 보고 뒤 실제 boss와 현재 거주 구역 역할을 다시 읽으며 독립 값 필드는 덮지 않는다.</summary>
    [Fact]
    public void PopulationReadsSharedAuthorityAndResidenceAfterDiagnostic()
    {
        string[] row = ["Populate", "0", "7", "1", "1", "0", "71", "133", "1", "1", "0", "639"];
        var scene = new PopulationScene(row); var authority = new RawAuthorityState { Boss = false }; var modes = new FortFinishOwnerState(); var roles = new RawGameAuxState();
        var globals = new IslandPopulationGlobals(authority, modes, roles) { Boss = true, Residence = 71 };
        int diagnostics = 0;
        var actual = new RawIslandPopulation(scene.Pool, scene.Map, scene.Map, scene.Islands, scene.Placement, globals, new()
        {
            Assertion = reason => { Assert.Equal(IslandPopulationAssertion.ResidenceAuthority, reason); diagnostics++; authority.Boss = true; modes.ResidenceType = 90; },
        });
        actual.Residence(3);
        Assert.Equal(1, diagnostics); Assert.Contains(scene.Events, text => text.StartsWith("P:90:"));
        Assert.Equal(71u, globals.Residence); Assert.True(globals.Boss);
    }

    /// <summary>시각 조회 뒤 기본 후보와 삭제 뒤 생성 역할을 각각 현재 전역에서 읽고 같은 실제 슬롯의HP/owner/Pop 순서를 유지한다.</summary>
    [Fact]
    public void PopulationReadsCurrentCandidateAfterTimeAndReplacementAfterDestroy()
    {
        string[] row = ["Populate", "0", "7", "1", "1", "0", "71", "133", "1", "1", "0", "639"];
        var scene = new PopulationScene(row); var authority = new RawAuthorityState { Boss = true }; var modes = new FortFinishOwnerState { Fort = true }; var roles = new RawGameAuxState();
        var globals = new IslandPopulationGlobals(authority, modes, roles); List<string> order = [];
        int created = 0;
        var actual = new RawIslandPopulation(scene.Pool, scene.Map, scene.Map, scene.Islands, scene.Placement, globals, new()
        {
            WallSeconds = () => { order.Add("time"); roles.SunArcherTypeBox.Value = 77; return 2.5; },
            Assertion = reason => throw new IOException($"예상 밖 population 진단:{reason}"),
            Position = sid => { order.Add("position"); Assert.Equal(15001, sid); return (55.25f, 66.5f); },
            Destroy = (sid, flags) => { order.Add("destroy"); Assert.Equal(15001, sid); Assert.Equal(0u, flags); roles.PriestTypeBox.Value = 160; },
            Create = (type, flags) => { order.Add("create"); Assert.Equal(160u, type); Assert.Equal(0u, flags); created = scene.Pool.Allocate(); scene.Pool.AllocatedBytes(created).Clear(); scene.Pool.AllocatedBytes(created)[10] = (byte)type; return created; },
            DefaultFrame = type => { Assert.Equal(160u, type); return 123; }, HasHitPoints = _ => true,
            TypeHitPoints = type => { Assert.Equal(160u, type); return 91; },
            SetOwner = (sid, owner) => { order.Add("owner"); Assert.Equal(created, sid); Assert.Equal(3u, owner); },
            Pop = (sid, x, y, flags) => { order.Add("pop"); Assert.Equal(created, sid); Assert.Equal((55.25f, 66.5f, 0u), (x, y, flags)); },
        });
        actual.ReplaceInitial(new(16, 32, 48, 64), 3);
        Assert.Equal(new[] { "time", "position", "destroy", "create", "owner", "pop" }, order);
        Assert.Contains(scene.Events, text => text.StartsWith("P:77:"));
        Assert.Equal(123, BinaryPrimitives.ReadInt32LittleEndian(scene.Pool.Slot(created).Slice(36, 4)));
        Assert.Equal(91, BinaryPrimitives.ReadInt32LittleEndian(scene.Pool.Slot(created).Slice(26, 4)));
    }
}
