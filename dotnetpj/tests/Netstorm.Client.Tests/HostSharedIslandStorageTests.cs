using System.Buffers.Binary;
using Netstorm.Client.Host;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// 실제 Builder/섬과 State 정리가 같은 지도·목록·해시를 소비하는지 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>장기 섬 물리의 준비 대여·현재 표면 owner·정리 이후 재사용을 확인한다.</summary>
public sealed partial class HostSharedSurfaceStorageTests
{
    /// <summary>Session 생성/반납은 준비된 청크 mode/기록/해시/목록의 주소나 내용을 바꾸지 않는다.</summary>
    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void PreparedIslandBorrowPreservesActualPhysicalState(bool native)
    {
        var (surface, templates) = Owner(native); RawSurfaceStorage storage = surface.Storage;
        storage.Chunks.Mode = 19; storage.Chunks.At(2, 3).Island = 7; storage.Chunks.At(2, 3).Side = 13;
        storage.Islands.Records.AsSpan().Fill(0xa5); storage.Hash.Cell(0, 12, 13) = 123;
        storage.SidLists.Residences.Count = 2; storage.SidLists.Residences.Storage[0] = 37; storage.SidLists.Residences.Storage[1] = 41;
        byte[] records = storage.Islands.Records.ToArray(); var random = new GameRandom(17); var crt = new CrtRandom(23);
        using var use = storage.AcquirePrepared();
        var session = new HostSession(surface.Kernel, random, crt, sharedSurface: surface, sharedTemplates: templates);
        Assert.Same(storage.Chunks, session.World); Assert.Same(storage.Islands.Records, session.IslandRecords);
        Assert.Same(storage.Hash, session.IslandHash); Assert.Same(storage.SidLists.Residences, session.IslandResidences);
        Assert.Equal(19u, session.World.Mode); Assert.Equal(7, session.World.At(2, 3).Island); Assert.Equal(13, session.World.At(2, 3).Side);
        Assert.Equal(records, session.IslandRecords); Assert.Equal(123, session.IslandHash.Cell(0, 12, 13));
        Assert.Equal(new uint[] { 37, 41 }, session.IslandResidences.Items().ToArray()); Assert.Equal(50u, session.IslandResidences.Capacity);
        Assert.Equal(17u, random.State()); Assert.Equal(23u, crt.State()); Assert.False(session.NativeLoaded);
        session.ReleasePlayerRecordViews(); Assert.True(storage.Borrowed());
        Assert.Equal(records, storage.Islands.Records); Assert.Equal(19u, storage.Chunks.Mode); Assert.Equal(2u, storage.SidLists.Residences.Count);
    }

    /// <summary>서로 다른 섬 실행기도 같은 count/기록을 쓰고 Session 교체 뒤 그 결과를 그대로 읽는다.</summary>
    [Fact]
    public void IslandExecutorsAndNextSessionObserveSameRecords()
    {
        var (surface, templates) = Owner(); RawSurfaceStorage storage = surface.Storage;
        var session = new HostSession(surface.Kernel, new(17), new(23), sharedSurface: surface, sharedTemplates: templates);
        var hooks = new IslandRuntimeHooks
        {
            SetResidenceOwner = (_, _) => throw new IOException("목록 추가에서 owner 선택 금지"),
            Assertion = _ => throw new IOException("유효 섬 진단 선택 금지"),
        };
        RawIslandRuntime first = session.BuildIslands(hooks), second = session.BuildIslands(hooks);
        Assert.Equal(0u, first.Add(3, 7)); Assert.Equal(1u, second.Count()); Assert.Equal(3u, second.Owner(0)); Assert.True(second.Matches(0, 3, 7));
        Assert.Equal(1u, BinaryPrimitives.ReadUInt32LittleEndian(storage.Islands.Records));
        session.ReleasePlayerRecordViews();
        var next = new HostSession(surface.Kernel, new(31), new(37), sharedSurface: surface, sharedTemplates: templates);
        RawIslandRuntime current = next.BuildIslands(hooks); Assert.Equal(1u, current.Count()); Assert.Equal(3u, current.Owner(0));
        Assert.Equal(1u, current.Add(5, 9)); Assert.Equal(2u, first.Count()); Assert.True(first.Matches(1, 5, 9)); next.ReleasePlayerRecordViews();
    }

    /// <summary>현재 장기 등록 목록의 두 거주 구역은 매 순회 변경된 같은 Hash0의 표면 owner를 받는다.</summary>
    [Fact]
    public void IslandOwnerPropagationReadsCurrentStorageResidenceListAndHash()
    {
        var (surface, templates) = Owner(true); RawSurfaceStorage storage = surface.Storage;
        var session = new HostSession(surface.Kernel, new(17), new(23), sharedSurface: surface, sharedTemplates: templates);
        int first = storage.Pool.Allocate((SidAllocation)2), second = storage.Pool.Allocate((SidAllocation)2);
        int supportA = storage.Pool.Allocate((SidAllocation)2), supportB = storage.Pool.Allocate((SidAllocation)2);
        // 독립 슬롯 입력은 알려진 거주 타입/좌표와 두 표면 owner만 지정한다.
        foreach (int sid in new[] { first, second })
        {
            Span<byte> raw = storage.Pool.AllocatedBytes(sid); raw[10] = 89;
            BinaryPrimitives.WriteSingleLittleEndian(raw[14..], 12); BinaryPrimitives.WriteSingleLittleEndian(raw[18..], 12);
        }
        storage.Pool.AllocatedBytes(supportA)[34] = 7; storage.Pool.AllocatedBytes(supportB)[34] = 8;
        storage.SidLists.Residences.Append(first); storage.SidLists.Residences.Append(second); storage.Hash.Cell(0, 12, 12) = (ushort)supportA;
        List<(int Sid, uint Owner)> assigned = [];
        RawIslandRuntime islands = session.BuildIslands(new()
        {
            Assertion = _ => throw new IOException("유효 owner 범위의 진단 선택 금지"),
            SetResidenceOwner = (sid, owner) =>
            {
                assigned.Add((sid, owner)); storage.Pool.AllocatedBytes(sid)[34] = (byte)owner;
                storage.Hash.Cell(0, 12, 12) = (ushort)supportB;
            },
        });
        islands.Add(3, 7); islands.Bounds(0, new(10, 10, 20, 20)); islands.Owner(0, 5);
        Assert.Equal(new[] { (first, 7u), (second, 8u) }, assigned); Assert.Equal(7, storage.Pool.AllocatedBytes(first)[34]); Assert.Equal(8, storage.Pool.AllocatedBytes(second)[34]);
        Assert.Equal(5u, BinaryPrimitives.ReadUInt32LittleEndian(storage.Islands.Records.AsSpan(12)));
        session.ReleasePlayerRecordViews();
    }

    /// <summary>실제 State 정리의 섬/청크/해시 초기화가 다음 Session에 보이며 mode와 비활성 목록 꼬리는 유지된다.</summary>
    [Fact]
    public void StateCleanupAndNextSessionShareIslandPhysicalStorage()
    {
        var (surface, templates) = Owner(); RawSurfaceStorage storage = surface.Storage;
        var session = new HostSession(surface.Kernel, new(17), new(23), sharedSurface: surface, sharedTemplates: templates);
        var hooks = new IslandRuntimeHooks { Assertion = _ => throw new IOException("목록 추가 진단 선택 금지"), SetResidenceOwner = (_, _) => throw new IOException("목록 추가 owner 선택 금지") };
        session.BuildIslands(hooks).Add(3, 7); session.World.Mode = 19; session.World.At(2, 3).Island = 7; session.IslandHash.Cell(0, 12, 13) = 123;
        session.IslandResidences.Count = 1; session.IslandResidences.Storage[0] = 37; session.ReleasePlayerRecordViews();
        var cleanup = new ClientStateStorageCleanup(surface, surface.Clock.LocalState, new());
        cleanup.ResetWorldStorage(StateWorldCleanupEffect.Reset568b60); cleanup.ResetWorldStorage(StateWorldCleanupEffect.Reset54c8a0); cleanup.ResetWorldStorage(StateWorldCleanupEffect.Clear4b2b50);
        int multiple = 0; storage.SidLists.ResetCount(0x59a9d4, ref multiple);
        var next = new HostSession(surface.Kernel, new(31), new(37), sharedSurface: surface, sharedTemplates: templates);
        Assert.Equal(0u, next.BuildIslands(hooks).Count()); Assert.Equal(19u, next.World.Mode); Assert.Equal(ChunkMapShape.NoIsland, next.World.At(2, 3).Island);
        Assert.Equal(0, next.IslandHash.Cell(0, 12, 13)); Assert.Equal(0u, next.IslandResidences.Count); Assert.Equal(37u, next.IslandResidences.Storage[0]);
        next.ReleasePlayerRecordViews();
    }
}
