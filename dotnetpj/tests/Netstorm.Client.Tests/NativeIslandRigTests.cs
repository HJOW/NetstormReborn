using System.Buffers.Binary;
using Netstorm.Client;
using Netstorm.Client.Display;
using Netstorm.Client.Host;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// 실제 Pool·Form·Kernel을 이용해 Rig 수명을 확인한다.
namespace Netstorm.Client.Tests;

/// <summary>섬 애니메이터의 실제 프로세스와 이미지 복사 검사다.</summary>
public sealed class NativeIslandRigTests
{
    /// <summary>원본 DWORD를 같은 비정렬 위치에 기록한다.</summary>
    private static void Put(Span<byte> raw, int offset, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(raw.Slice(offset, 4), value);
    /// <summary>원본 DWORD를 같은 비정렬 위치에서 읽는다.</summary>
    private static uint Read(ReadOnlySpan<byte> raw, int offset) => BinaryPrimitives.ReadUInt32LittleEndian(raw.Slice(offset, 4));

    /// <summary>실제 Pool과 프로세스 Host 및 선택한 가상 효과를 소유한다.</summary>
    private sealed class Scene
    {
        /// <summary>실제 화면 출력과 같은 월드 저장소다.</summary>
        public readonly RawSurfaceStorage Storage = new();
        /// <summary>같은 실제 client SID 풀이다.</summary>
        public RawSidPool Pool => Storage.Pool;
        /// <summary>같은 프로세스 커널이다.</summary>
        public readonly Kernel Kernel = new();
        /// <summary>같은 실제 프로세스 호스트다.</summary>
        public readonly SquidProcessHost Host;
        /// <summary>실제 CS 이미지 소유자다.</summary>
        public readonly ClientChallengeGlobals Challenge = new();
        /// <summary>현재 게임 시간이다.</summary>
        public double Now;
        /// <summary>선택된 실제 효과 순서다.</summary>
        public readonly List<string> Events = [];
        /// <summary>현재 Rig가 사용하는 전역과 장치다.</summary>
        public readonly NativeIslandRigGlobals Globals;
        /// <summary>현재 Rig의 객체 장치다.</summary>
        public readonly NativeIslandRigHooks Hooks;

        /// <summary>실제 부모와 기본 Form factory 및 CS 기록을 준비한다.</summary>
        public Scene()
        {
            // 원본 Pool이 직접 소유한 첫 부모까지 client SID를 확보한다.
            for (int sid = 5; sid <= 50; sid++) Assert.Equal(sid, Pool.Allocate(SidAllocation.Client));
            var types = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray(); types[2].ConstructorAddress = OriginalConstructors.Address(2);
            var factory = new RawSquidFactory(Pool, types); var unpop = new RawUnpop(Pool, new RawSquidHash(), new byte[65536]);
            Host = new SquidProcessHost(Pool, types, Kernel, new RawSquidDestroy(Pool, unpop, types), new SquidProcessState()); Host.BindFormFactory(factory);
            Assert.True(Challenge.Prepare()); Span<byte> parent = Pool.AllocatedBytes(50); parent.Clear(); parent[10] = (byte)Challenge.ParticipantType;
            BinaryPrimitives.WriteSingleLittleEndian(parent[14..], 2); BinaryPrimitives.WriteSingleLittleEndian(parent[18..], 3);
            var renderer = new RawCameraViewState(); RawCameraView.Initialize(renderer);
            Globals = new() { Challenge = Challenge, Projection = Challenge.Projection, View = new(renderer, new(0, 0, 640, 480), 1024, 768), Capacity = (uint)Pool.Capacity, Now = () => Now, Fast = () => 0 };
            var gumps = new NativeIslandRigGumpHooks
            {
                Raw = id => Pool.PhysicalMemory.Slice(checked((int)id * Pool.SlotStride), Pool.SlotStride), Checking = () => false,
                Metamap = () => true, Boss = () => false, ExcludedType = () => 0xff, ProcessTypeEnd = () => 70,
                FindGump = _ => null, KillGump = _ => throw new InvalidOperationException(),
                Assertion = (expression, _, line) => throw new InvalidOperationException($"{expression}:{line}"),
            };
            Hooks = new()
            {
                Gumps = gumps, Unpop = (sid, _) => Events.Add($"U:{sid}"),
                SetKind = (sid, kind) => { Events.Add($"K:{sid}:{kind}"); BinaryPrimitives.WriteUInt16LittleEndian(Pool.AllocatedBytes((int)sid)[12..], (ushort)kind); },
                Destroy = (sid, _) => Events.Add($"D:{sid}"), Move = (sid, _, _, _) => Events.Add($"M:{sid}"),
            };
        }
    }

    /// <summary>실제 부착에서 현재 참가 이미지의 독립 복사와 같은 부모 검색을 확인한다.</summary>
    [Fact]
    public void RealHostAttachesCopiesAndFindsRig()
    {
        var scene = new Scene(); Memory<byte> image = scene.Challenge.Participant(0).Slice(0xbc, 20);
        uint shape = scene.Challenge.AllocateArray(4); scene.Challenge.ArrayBytes(shape).Span.Fill(0x5a);
        Put(image.Span, 4, shape); Put(image.Span, 16, 4);
        var rig = Assert.IsType<NativeIslandRig>(NativeIslandRigFactory.FindOrCreate(scene.Host, scene.Kernel, 50, 12, 0, () => scene.Globals, scene.Hooks));
        uint copy = Read(rig.Image.Span, 4); Assert.NotEqual(shape, copy); Assert.Equal(scene.Challenge.ArrayBytes(shape).ToArray(), scene.Challenge.ArrayBytes(copy).ToArray());
        Assert.Equal(50, rig.Parent()); Assert.NotEqual(0, rig.Form()); Assert.Equal(new[] { "U:50", "M:50" }, scene.Events);
        Assert.Same(rig, NativeIslandRigFactory.FindOrCreate(scene.Host, scene.Kernel, 50, 12, 0, () => scene.Globals, scene.Hooks));
        Assert.Equal(1, scene.Kernel.Size()); scene.Host.Kill(rig, 0x10); Assert.Equal(0, scene.Kernel.Size());
        Assert.Throws<InvalidOperationException>(() => scene.Challenge.ArrayBytes(copy)); Assert.Equal(4, scene.Challenge.ArrayBytes(shape).Length);
    }

    /// <summary>kill 전환은 한 번이며 완료 프레임은 객체 삭제를 선택한다.</summary>
    [Fact]
    public void KillTransitionIsIrreversibleAndCompletionDestroys()
    {
        var scene = new Scene(); var rig = Assert.IsType<NativeIslandRig>(NativeIslandRigFactory.FindOrCreate(scene.Host, scene.Kernel, 50, 12, 0, () => scene.Globals, scene.Hooks));
        scene.Events.Clear(); rig.SetKill(1); Assert.Equal(new[] { $"K:50:{rig.Form()}" }, scene.Events);
        rig.SetKill(0); Assert.Equal(1u, Read(rig.Fields.Span, 0x74) & 1); rig.RunFrame(); Assert.Contains("D:50", scene.Events);
        scene.Host.Kill(rig, 0x10);
    }

    /// <summary>한 Spring 호출에서 현재 UI 묶음은 한 번 얻고 시계·고속값은 같은 실시간 주소를 쓴다.</summary>
    [Fact]
    public void SpringBorrowsCurrentGlobalsOncePerCall()
    {
        var scene = new Scene(); int reads = 0;
        // 현재 전역 상태를 빌려주면서 조회 횟수를 센다.
        NativeIslandRigGlobals Current() { reads++; return scene.Globals; }
        var rig = Assert.IsType<NativeIslandRig>(NativeIslandRigFactory.FindOrCreate(scene.Host, scene.Kernel, 50, 12, 0, Current, scene.Hooks));
        reads = 0; rig.Target(0, 0, 0, 8); Assert.Equal(1, reads); scene.Host.Kill(rig, 0x10);
    }

    /// <summary>이번 프레임의 도착 뒤 다음 프레임에서만 실제 Form을 반납한다.</summary>
    [Fact]
    public void ArrivalWaitsUntilNextFrameBeforeReleasingHost()
    {
        var scene = new Scene(); var rig = Assert.IsType<NativeIslandRig>(NativeIslandRigFactory.FindOrCreate(scene.Host, scene.Kernel, 50, 12, 0, () => scene.Globals, scene.Hooks));
        NativeIslandRigFactory.EnterParticipant(rig, false, 23); scene.Events.Clear(); scene.Now = 10;
        rig.RunFrame(); Assert.Equal(1, scene.Kernel.Size()); Assert.Equal(0x60000000u, Read(rig.Fields.Span, 0x28) & 0x60000000u);
        Assert.Equal(new[] { "U:50", "M:50" }, scene.Events);
        scene.Events.Clear(); rig.RunFrame(); Assert.Equal(0, scene.Kernel.Size());
        Assert.Equal(23, scene.Pool.Slot(50)[0x23]); Assert.Equal(0, scene.Pool.Slot(50)[0x28] & 8);
        Assert.Equal(new[] { "U:50", "M:50" }, scene.Events);
    }

    /// <summary>실제 Rig Form으로 원본 이미지 해제 뒤에도 같은 픽셀 표면에 그린다.</summary>
    [Fact]
    public void DrawResolvesLiveRigFromActualProcessForm()
    {
        var scene = new Scene(); byte[] shape = new byte[46];
        Put(shape, 0, 0x30312e31); Put(shape, 4, 1); Put(shape, 8, 16); Put(shape, 32, 1); Put(shape, 36, 1);
        new byte[] { 4, 100, 0, 4, 100, 0 }.CopyTo(shape, 40);
        uint token = scene.Challenge.AllocateArray(shape.Length); shape.CopyTo(scene.Challenge.ArrayBytes(token));
        Memory<byte> source = scene.Challenge.Participant(0).Slice(0xbc, 20); Put(source.Span, 4, token); Put(source.Span, 16, (uint)shape.Length);
        var rig = Assert.IsType<NativeIslandRig>(NativeIslandRigFactory.FindOrCreate(scene.Host, scene.Kernel, 50, -.7f, 0, () => scene.Globals, scene.Hooks));
        rig.SetKill(1); rig.Target(0, 0, 0, 8); rig.RunFrame(); scene.Challenge.ClearArray(source);
        byte[] pixels = new byte[64 * 64]; Array.Fill(pixels, (byte)255);
        ClientMetaSpriteDraw.Draw(scene.Storage, scene.Challenge, WorldFrameTables.Create([]), new ShapeDatabase(shape),
            () => throw new InvalidOperationException(), key => key, 50, new(30, 30), pixels, 64, 64,
            new(0, 0, 64, 64), 7, 5, 0, form => ClientMetaSpriteDraw.RigImage(scene.Host, form));
        Assert.Contains((byte)100, pixels); Assert.Throws<InvalidOperationException>(() => scene.Challenge.ArrayBytes(token));
        scene.Host.Kill(rig, 0x10);
    }
}
