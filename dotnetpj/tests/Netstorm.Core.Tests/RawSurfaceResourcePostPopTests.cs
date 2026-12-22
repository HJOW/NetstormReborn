using System.Buffers.Binary;
using Netstorm.Core.Original;

// 첫 기본 장치 전달과 같은 Native Host·목록·공통 깊이의 실제 자원 분배를 확인한다.
namespace Netstorm.Core.Tests;

/// <summary>단기 파생 대여 없이 선택되는 Native 자원 후처리 계약이다.</summary>
public sealed class RawSurfaceResourcePostPopTests
{
    /// <summary>원문 생성자와 같은 실제 장기 로딩/난수·첫 Client 장치를 준비한다.</summary>
    private static RawSurfaceStorage Storage(GameRandom random)
    {
        var types = Enumerable.Range(0, 188).Select(i => new OriginalTypeRecord { ConstructorAddress = OriginalConstructors.Address(i), FootX = 1, FootY = 1 }).ToArray();
        var frames = Enumerable.Range(0, 188).Select(_ => new RiftTypeFrames([])).ToArray(); var shapes = Enumerable.Range(0, 188).Select(_ => new SquidDisplayShape()).ToArray();
        var storage = new RawSurfaceStorage(OriginalEdition.Patch1078, types, frames, shapes);
        storage.BindSerializationGlobals(new()); storage.LoadingDepth = 1;
        storage.BindTransmissionDevices(new() { Broadcast = _ => { }, Connected = _ => false, Send = (_, _) => { } });
        storage.BindPostPopDevices(new() { AiNotice = (_, _, _) => throw new IOException("억제된 AI"), LocalOwner = () => 0, RecheckSelection = () => throw new IOException("억제된 선택") });
        storage.OwnerMode.Challenge = true;
        storage.BindResourceDevices(new() { Random = () => random, CarrierCheck = _ => throw new IOException("미선택 운반체"), DamageableRegular = (_, _, _, _) => throw new IOException("미선택 정기"), StartConstruction = _ => throw new IOException("미선택 건설"), Destroy = (_, _) => throw new IOException("미선택 삭제"), GeyserRegistration = (_, _) => throw new IOException("미선택 등록") });
        return storage;
    }
    /// <summary>최초 장치 설치 뒤 지연 생성해도 보호막/주문/buried의 실제 두 예약과 단일 깊이를 보존한다.</summary>
    [Theory]
    [InlineData(0x507770u, 1u, 2)]
    [InlineData(0x50a748u, 0u, 2)]
    [InlineData(0x502c38u, 1u, 1)]
    public void FirstDevicesReachLazyExecutorAndCurrentHost(uint table, uint firstEvent, int count)
    {
        var storage = Storage(new(55)); int sid = storage.FactoryExecutor().Create(174); BinaryPrimitives.WriteUInt32LittleEndian(storage.Pool.RawSlot(sid), table); var common = storage.PostPopExecutor();
        try
        {
            storage.PostPopState.Depth = 1; common.PostPopVirtual(sid, 1); Assert.Equal(0u, storage.PostPopState.Depth); Assert.Equal(count, storage.Processes().Kernel().Size()); Assert.NotNull(storage.Processes().Host().FindEvent(sid, firstEvent));
            common.ReleaseRuntimeBindings(); storage.PostPopState.Depth = 1; common.PostPopVirtual(sid, 0); Assert.Equal(0u, storage.PostPopState.Depth); Assert.Equal(count, storage.Processes().Kernel().Size());
        }
        finally { storage.Processes().Kernel().DrainOwnedForShutdown(); }
    }
    /// <summary>장기 본체는 같은 owner를 유지하고 buried의 실제 보상 선택은 도달한 경우만 필요하다.</summary>
    [Fact]
    public void LongBodiesAndSelectedBuriedChooserUseActualOwners()
    {
        var random = new GameRandom(55); var storage = Storage(random); storage.BindFactoryPostPopLevel(_ => throw new IOException("미선택 가상80"));
        var factory = storage.FactoryPostPop(); var dude = storage.DudePostPop(); var force = storage.ForcefieldPostPop();
        Assert.Same(factory, storage.FactoryPostPop()); Assert.Same(dude, storage.DudePostPop()); Assert.Same(force, storage.ForcefieldPostPop()); Assert.Throws<ArgumentException>(() => storage.BindFactoryPostPopLevel(_ => 0));
        Assert.Throws<InvalidOperationException>(() => storage.BindBuriedResource(new(55), _ => 187)); int chosen = 0; storage.BindBuriedResource(random, tier => { chosen++; Assert.Equal(5u, tier); return 0x12345678; });
        var buried = storage.BuriedPostPop(); Assert.Same(buried, storage.BuriedPostPop()); Assert.Throws<InvalidOperationException>(() => storage.BindBuriedResource(random, _ => 187));
        int sid = storage.FactoryExecutor().Create(174); BinaryPrimitives.WriteUInt32LittleEndian(storage.Pool.RawSlot(sid), 0x50a748); storage.LoadingDepth = 0;
        try
        {
            storage.PostPopState.Depth = 1; storage.PostPopExecutor().PostPopVirtual(sid, 1); Assert.Equal(1, chosen); Assert.Equal(0x5678, BinaryPrimitives.ReadUInt16LittleEndian(storage.Pool.Slot(sid)[12..])); Assert.Equal(0u, storage.PostPopState.Depth); Assert.Equal(55u, random.State());
            using (storage.AcquirePrepared()) { Assert.Same(factory, storage.FactoryPostPop()); Assert.Same(dude, storage.DudePostPop()); Assert.Same(force, storage.ForcefieldPostPop()); Assert.Same(buried, storage.BuriedPostPop()); }
        }
        finally { storage.Processes().Kernel().DrainOwnedForShutdown(); }
    }
    /// <summary>보상 미연결은 비로딩 권한 분기에서 QA/예약을 만들기 전에 명시 실패한다.</summary>
    [Fact]
    public void MissingBuriedRewardFailsOnlyAtSelectedBranch()
    {
        var storage = Storage(new(55)); int sid = storage.FactoryExecutor().Create(174); BinaryPrimitives.WriteUInt32LittleEndian(storage.Pool.RawSlot(sid), 0x50a748); storage.LoadingDepth = 0; byte[] before = storage.Pool.Slot(sid).ToArray(); storage.PostPopState.Depth = 1;
        Assert.Throws<InvalidOperationException>(() => storage.PostPopExecutor().PostPopVirtual(sid, 1)); Assert.Equal(before, storage.Pool.Slot(sid).ToArray()); Assert.Equal(1u, storage.PostPopState.Depth); Assert.Equal(0, storage.Processes().Kernel().Size());
        storage.PostPopExecutor().PostPopVirtual(sid, 0); Assert.Equal(0u, storage.PostPopState.Depth);
    }
    /// <summary>세션 자산 몸체를 설치하면 저장소 분배가 바리케이드 가상표를 처리하고, 자기 몸체를 반납해야만 빠진다.</summary>
    /// <remarks>2026-12-23 2.391에서 추가했다. 데모 임무의 성장형 레인 바리케이드가 저장소 Pop에서 종료되던 것을 확인한다.</remarks>
    [Theory]
    [InlineData(0x50e940u)]
    [InlineData(0x50ea08u)]
    [InlineData(0x50ead0u)]
    public void SessionAssetBodyHandlesBlockerInStorageDispatch(uint table)
    {
        var storage = Storage(new(55)); int sid = storage.FactoryExecutor().Create(174); BinaryPrimitives.WriteUInt32LittleEndian(storage.Pool.RawSlot(sid), table);
        var common = storage.PostPopExecutor(); storage.PostPopState.Depth = 1;
        Assert.Throws<InvalidOperationException>(() => common.PostPopVirtual(sid, 0));
        var body = storage.ResourceAssetPostPop(); var other = Storage(new(55)).ResourceAssetPostPop();
        storage.BindSessionAssetPostPop(body);
        common.PostPopVirtual(sid, 0); Assert.Equal(0u, storage.PostPopState.Depth);
        // 다른 세션의 반납은 현재 설치를 지우지 않는다
        storage.ReleaseSessionAssetPostPop(other); storage.PostPopState.Depth = 1;
        common.PostPopVirtual(sid, 0); Assert.Equal(0u, storage.PostPopState.Depth);
        storage.ReleaseSessionAssetPostPop(body); storage.PostPopState.Depth = 1;
        Assert.Throws<InvalidOperationException>(() => common.PostPopVirtual(sid, 0));
    }
}
