using System.Buffers.Binary;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// 실제 커널과 Form으로 카메라 Rig의 검색·재사용·반납 순서를 확인한다.
namespace Netstorm.Client.Tests;

/// <summary>현재 부모의 카메라 Rig 공장을 검증한다.</summary>
public sealed class NativeCameraRigFactoryTests
{
    /// <summary>같은 실제 Pool·커널·프로세스 호스트와 현재 카메라다.</summary>
    private sealed class Scene
    {
        /// <summary>같은 실제 Surface와 SID 풀이다.</summary>
        public readonly RawSurfaceStorage Storage = new();
        /// <summary>같은 실제 커널이다.</summary>
        public readonly Kernel Kernel = new();
        /// <summary>같은 실제 프로세스 호스트다.</summary>
        public readonly SquidProcessHost Host;
        /// <summary>같은 현재 투영 카메라다.</summary>
        public readonly MetaProjectionCamera Camera = new();
        /// <summary>현재 부모의 조회 횟수다.</summary>
        public int Reads;
        /// <summary>실제 Rig의 공유 전역이다.</summary>
        public NativeCameraRigGlobals Globals => new() { Camera = Camera, Now = () => 0, Fast = () => 0, Refresh = new(), Rebuild = new() };
        /// <summary>원본 공통 효과 장치다.</summary>
        public NativeCameraRigHooks RigHooks => new() { Denominator = _ => { }, Assertion = (_, _, _) => throw new InvalidOperationException("예상 밖 Rig 진단") };

        /// <summary>활성 부모와 실제 Form 공장을 준비한다.</summary>
        public Scene()
        {
            // 지정한 부모까지 Client SID를 확보한다.
            for (int sid = 5; sid <= 50; sid++) Assert.Equal(sid, Storage.Pool.Allocate(SidAllocation.Client));
            Storage.Pool.AllocatedBytes(50).Clear();
            var types = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray(); types[2].ConstructorAddress = OriginalConstructors.Address(2);
            var unpop = new RawUnpop(Storage.Pool, new RawSquidHash(), new byte[65536]);
            Host = new SquidProcessHost(Storage.Pool, types, Kernel, new RawSquidDestroy(Storage.Pool, unpop, types), new SquidProcessState());
            Host.BindFormFactory(new RawSquidFactory(Storage.Pool, types));
        }

        /// <summary>현재 부모 getter와 같은 실제 커널·Form 장치를 제공한다.</summary>
        public NativeCameraRigFactoryHooks Hooks(Func<uint>? owner = null) => new()
        {
            CurrentObject = () => { Reads++; return owner?.Invoke() ?? 50u; }, Kernel = () => Kernel, Host = () => Host, Type = () => 53,
            Raw = sid => Storage.Pool.PhysicalMemory.Slice(checked((int)sid * Storage.Pool.SlotStride), Storage.Pool.SlotStride),
            Assertion = (_, _, _) => throw new InvalidOperationException("예상 밖 공장 진단"),
        };
    }

    /// <summary>부모가 없으면 커널·호스트 조회나 애니메이터 생성을 하지 않는다.</summary>
    [Fact]
    public void MissingOwnerReturnsBeforeOtherDevices()
    {
        var camera = new MetaProjectionCamera(); var globals = new NativeCameraRigGlobals { Camera = camera, Now = () => 0, Fast = () => 0, Refresh = new(), Rebuild = new() };
        NativeCameraRigFactory.Retarget(-12, 0, globals, new(), new() { CurrentObject = () => 0 });
        Assert.Equal(0u, camera.Animating);
    }

    /// <summary>실제 Form을 부착한 뒤 같은 부모의 첫 Rig를 재사용해 목표만 바꾼다.</summary>
    [Fact]
    public void AttachesThenReusesActualRig()
    {
        var scene = new Scene(); NativeCameraRigGlobals globals = scene.Globals;
        NativeCameraRigFactory.Retarget(-12, 0, globals, scene.RigHooks, scene.Hooks());
        var rig = Assert.IsType<NativeCameraRig>(scene.Kernel.Get(1)); Assert.Equal(2, scene.Reads); Assert.Equal(1u, scene.Camera.Animating);
        Assert.Equal(-12f, BinaryPrimitives.ReadSingleLittleEndian(rig.Fields.Span[0x24..]));
        NativeCameraRigFactory.Retarget(99, 5, globals, scene.RigHooks, scene.Hooks());
        Assert.Same(rig, scene.Kernel.Get(1)); Assert.Equal(3, scene.Reads); Assert.Equal(1, scene.Kernel.Size());
        Assert.Equal(-12f, BinaryPrimitives.ReadSingleLittleEndian(rig.Fields.Span[0x24..]));
        Assert.Equal(5f, BinaryPrimitives.ReadSingleLittleEndian(rig.Fields.Span[0x18..]));
        scene.Host.Kill(rig, 0x10); Assert.Equal(0u, scene.Camera.Animating);
    }

    /// <summary>생성 뒤 두 번째 부모가 사라지거나 범위를 넘으면 새 Rig 수를 원복한다.</summary>
    [Fact]
    public void ChangedOwnerReleasesUnattachedRig()
    {
        var scene = new Scene(); NativeCameraRigGlobals globals = scene.Globals; int calls = 0;
        NativeCameraRigFactory.Retarget(-12, 0, globals, scene.RigHooks, scene.Hooks(() => ++calls == 1 ? 50u : 0u));
        Assert.Equal(2, calls); Assert.Equal(0u, scene.Camera.Animating); Assert.Equal(0, scene.Kernel.Size());
        calls = 0;
        Assert.Throws<ArgumentOutOfRangeException>(() => NativeCameraRigFactory.Retarget(-12, 0, globals, scene.RigHooks, scene.Hooks(() => ++calls == 1 ? 50u : uint.MaxValue)));
        Assert.Equal(2, calls); Assert.Equal(0u, scene.Camera.Animating); Assert.Equal(0, scene.Kernel.Size());
    }
}
