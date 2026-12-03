using System.Buffers.Binary;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// 카메라 Spring의 현재 높이와 실제 프로세스 수명을 검증한다.
namespace Netstorm.Client.Tests;

/// <summary>메타 카메라 애니메이터의 현재 전역과 프레임 순서 검사다.</summary>
public sealed class NativeCameraRigTests
{
    /// <summary>실제 Form·Kernel에서 기존 높이의 분모를 먼저 쓰고 도착 후 다음 프레임에 반납한다.</summary>
    [Fact]
    public void RealHostUsesPreviousHeightAndReleasesAfterArrival()
    {
        var storage = new RawSurfaceStorage(); var pool = storage.Pool;
        // 실제 부모 SID까지 같은 Client 풀에서 확보한다.
        for (int sid = 5; sid <= 50; sid++) Assert.Equal(sid, pool.Allocate(SidAllocation.Client));
        var types = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray(); types[2].ConstructorAddress = OriginalConstructors.Address(2);
        var kernel = new Kernel(); var unpop = new RawUnpop(pool, new RawSquidHash(), new byte[65536]);
        var host = new SquidProcessHost(pool, types, kernel, new RawSquidDestroy(pool, unpop, types), new SquidProcessState());
        host.BindFormFactory(new RawSquidFactory(pool, types));
        double now = 0; var camera = new MetaProjectionCamera { Height = 3 }; var refresh = new UIntBox(); var rebuild = new UIntBox();
        var denominators = new List<int>(); var hooks = new NativeCameraRigHooks { Denominator = value => denominators.Add(value), Assertion = (_, _, _) => throw new InvalidOperationException("예상 밖 진단") };
        var rig = new NativeCameraRig(-12, 0, new() { Camera = camera, Now = () => now, Fast = () => 0, Refresh = refresh, Rebuild = rebuild }, hooks);
        Assert.Equal(1u, camera.Animating); Assert.Same(rig, host.Attach(rig, 53, 50, 0x10));
        Assert.Equal((uint)rig.Form(), BinaryPrimitives.ReadUInt32LittleEndian(rig.Fields.Span[4..]));
        int oldDenominator = NativeMetaProjection.Denominator(camera); rig.RunFrame();
        Assert.Equal(oldDenominator, Assert.Single(denominators)); Assert.Equal(-12f, camera.Height); Assert.Equal(0u, rebuild.Value);
        int previous = NativeMetaProjection.Denominator(camera); now = 100; rig.RunFrame();
        Assert.Equal(previous, denominators[^1]); Assert.Equal(0f, camera.Height); Assert.Equal(1u, rebuild.Value); Assert.Equal(1, kernel.Size());
        rig.RunFrame(); Assert.Equal(1u, refresh.Value); Assert.Equal(0u, camera.Animating); Assert.Equal(0, kernel.Size());
    }

    /// <summary>카운터의 증가·감소 감김은 원본 줄과 현재 값을 그대로 진단한다.</summary>
    [Fact]
    public void AnimatorCounterWrapUsesOriginalDiagnostics()
    {
        var camera = new MetaProjectionCamera { Animating = uint.MaxValue }; var calls = new List<(string, string, uint)>();
        var rig = new NativeCameraRig(-12, 0, new() { Camera = camera, Now = () => 0, Fast = () => 0, Refresh = new(), Rebuild = new() },
            new() { Assertion = (expression, file, line) => calls.Add((expression, file, line)) });
        Assert.Equal(0u, camera.Animating); rig.Dispose();
        Assert.Equal(uint.MaxValue, camera.Animating);
        Assert.Equal(new[] { ("animating != 0", ".\\Animator3d.cpp", 0x17fu), ("animating != 0xFFFFFFFF", ".\\Animator3d.cpp", 0x185u) }, calls);
    }

    /// <summary>선택하지 않은 진단과 분모는 부착 전 생성과 목표 변경에서 요구하지 않는다.</summary>
    [Fact]
    public void UnselectedDevicesAreLazy()
    {
        var camera = new MetaProjectionCamera(); var rig = new NativeCameraRig(-12, 0,
            new() { Camera = camera, Now = () => 0, Fast = () => 0, Refresh = new(), Rebuild = new() }, new());
        rig.Target(1); Assert.Throws<InvalidOperationException>(() => rig.RunFrame()); Assert.Equal(0f, camera.Height);
        rig.Dispose(); Assert.Equal(0u, camera.Animating);
    }
}
