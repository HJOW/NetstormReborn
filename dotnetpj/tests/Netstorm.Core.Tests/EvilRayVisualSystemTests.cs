using System.Buffers.Binary;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// 같은 실제 표시 목록과 Host의 EvilRay 부착·출력·반납을 확인한다.
namespace Netstorm.Core.Tests;

/// <summary>원문 수명과 프레임을 실제 Host/Kernel에 결합한다.</summary>
public sealed class EvilRayVisualSystemTests
{
    /// <summary>같은 풀·프로세스와 명시된 시청각 장치다.</summary>
    private sealed class Scene : IDisposable
    {
        /// <summary>부모와 Form의 실제 물리 풀이다.</summary>
        public readonly RawSidPool Pool = new(32768, true);
        /// <summary>실제 프로세스 소유자다.</summary>
        public readonly Kernel Kernel = new();
        /// <summary>같은 Form 부착과 삭제 Host다.</summary>
        public readonly SquidProcessHost Host;
        /// <summary>다른 시각 효과와 공유하는 표시 목록이다.</summary>
        public readonly RenderProcessSystem Rendering;
        /// <summary>현재 게임 시각·카메라다.</summary>
        public readonly FieryTailFrameState Frame = new() { Now = 2 };
        /// <summary>현재 TYPE와 원천을 실제 주소로 제공한다.</summary>
        public readonly UIntBox Type = new() { Value = 10 }, Source = new();
        /// <summary>현재 세 색의 메모리다.</summary>
        public readonly FieryTailFramePalette Palette = new() { Count = 3, Readable = new uint[] { 17, 18, 19 } };
        /// <summary>실제 화면 갱신과 타원 요청이다.</summary>
        public readonly List<FieryTailDirtyRect> Dirty = [];
        /// <summary>실제 타원 요청이다.</summary>
        public readonly List<EvilRayCircle> Circles = [];
        /// <summary>현재 위치 음향 요청이다.</summary>
        public readonly List<uint> Sounds = [];
        /// <summary>실제 입자와 객체 반납 순서다.</summary>
        public readonly List<EvilRayRelease> Releases = [];
        /// <summary>같은 물리 풀의 실제 부모다.</summary>
        public readonly int Parent;
        /// <summary>같은 실제 Host와 목록의 EvilRay 관리자다.</summary>
        public readonly EvilRayVisualSystem System;
        /// <summary>입자 확보 실패를 요청한다.</summary>
        public bool FailParticles;
        /// <summary>원본 TYPE과 실제 부모·공통 목록을 준비한다.</summary>
        public Scene()
        {
            OriginalTypeRecord[] types = Enumerable.Range(0, 188).Select(i => new OriginalTypeRecord { ConstructorAddress = OriginalConstructors.Address(i) }).ToArray(); types[100].Flags1 = 0x10; types[100].MaxHitPoints = 100; types[100].FootX = types[100].FootY = 1;
            var destroy = new RawSquidDestroy(Pool, new RawUnpop(Pool, new RawSquidHash(), new byte[65536]), types);
            Host = new(Pool, types, Kernel, destroy, new SquidProcessState(), asset: new() { Selected = () => 0, Emit = effect => { if (effect.Effect == SquidDestroyEffect.PreDestroy) destroy.CompletePreDestroy(); else if (effect.Effect == SquidDestroyEffect.PostDestroy) destroy.CompletePostDestroy(); } });
            Rendering = new(Pool, Host, new(), new() { Reserve = _ => true, ReleaseArray = () => { } }); Parent = Pool.Allocate(SidAllocation.Server); Span<byte> raw = Pool.AllocatedBytes(Parent); raw.Clear(); BinaryPrimitives.WriteUInt32LittleEndian(raw, 0x501dd0); raw[10] = 100; raw[34] = 1; raw[35] = 255; raw[40] = 1;
            BinaryPrimitives.WriteSingleLittleEndian(raw[14..], 20.5f); BinaryPrimitives.WriteSingleLittleEndian(raw[18..], 21.25f); BinaryPrimitives.WriteUInt32LittleEndian(raw[26..], 50); Source.Value = (uint)Parent;
            System = new(Rendering, new() { Palette = 1, SharedProcessType = Type, SharedSource = Source }, Frame, Palette, new()
            {
                Lifetime = new() { Reserve = bytes => bytes == 1200 && !FailParticles, Assertion = (_, _, _) => { } },
                Frame = new() { ShapeWidth = _ => 32, SoundId = (_, end) => end ? 43u : 42u, Sound = (_, _, id) => Sounds.Add(id), Invalidate = Dirty.Add, Clip = (_, _, _, _) => { }, Circle = Circles.Add }, Release = Releases.Add,
            });
        }
        /// <summary>공통 Host가 살아 있을 때 표시를 먼저 반납한다.</summary>
        public void Dispose() { System.Dispose(); Kernel.Clear(); }
    }
    /// <summary>실제 Host 부착·프레임·출력·중단 뒤 자기 삭제를 실행한다.</summary>
    [Fact]
    public void ActualHostFrameDrawNotifyAndSelfDeletion()
    {
        using var scene = new Scene(); EvilRayVisualProcess effect = scene.System.Add(scene.Parent); int form = effect.Form(); Assert.Same(effect, scene.Host.FromForm(form)); Assert.Equal(10, scene.Pool.Slot(form)[10]); Assert.Equal(1, scene.Kernel.Size()); Assert.Equal(1, scene.Rendering.Size); Assert.Equal((uint)scene.Parent, effect.Fields.Source);
        scene.Kernel.RunFrame(); Assert.Equal(1, effect.Fields.Total); Assert.Equal(new uint[] { 42 }, scene.Sounds); scene.Rendering.Draw(); Assert.Equal(3, scene.Circles.Count); Assert.Equal(new uint[] { 19, 18, 17 }, scene.Circles.Select(c => c.Color).ToArray());
        effect.Notify(3, 0, 0); scene.Frame.Now = 4; scene.Kernel.RunFrame(); Assert.Equal(new uint[] { 42, 43 }, scene.Sounds); scene.Kernel.RunFrame(); Assert.Equal(0, scene.Kernel.Size()); Assert.Equal(0, scene.Rendering.Size); Assert.Equal(0, scene.System.Size); Assert.Equal(new[] { EvilRayRelease.Particles, EvilRayRelease.Object }, scene.Releases); Assert.NotEmpty(scene.Dirty);
    }
    /// <summary>부모0은 Kernel 없이 실제 표시를 유지하며 반납 시 같은 목록을 정리한다.</summary>
    [Fact]
    public void ZeroParentKeepsUnattachedDisplayAndReleasesIt()
    {
        using var scene = new Scene(); scene.Source.Value = uint.MaxValue; EvilRayVisualProcess effect = scene.System.Add(0); Assert.Equal(0, effect.Form()); Assert.Equal(0, effect.Parent()); Assert.Equal(uint.MaxValue, effect.Fields.Source); Assert.Equal(0, scene.Kernel.Size()); Assert.Equal(1, scene.Rendering.Size); Assert.Equal(50, effect.Fields.Particles.Length);
        scene.Rendering.Draw(); Assert.Empty(scene.Circles); scene.System.Dispose(); Assert.Equal(0, scene.Rendering.Size); Assert.Equal(0, scene.System.Size); Assert.Equal(new[] { EvilRayRelease.Particles, EvilRayRelease.Object }, scene.Releases);
    }
    /// <summary>확보 실패와 현재 TYPE 변경은 다른 등록을 남기지 않는다.</summary>
    [Fact]
    public void AllocationFailureCleansActualHostAndNextCreationReadsCurrentType()
    {
        using var scene = new Scene(); scene.FailParticles = true; Assert.Throws<OutOfMemoryException>(() => scene.System.Add(scene.Parent)); Assert.Equal(0, scene.System.Size); Assert.Equal(0, scene.Rendering.Size); Assert.Equal(0, scene.Kernel.Size());
        scene.FailParticles = false; scene.Type.Value = 12; EvilRayVisualProcess effect = scene.System.Add(scene.Parent); Assert.Equal(12, scene.Pool.Slot(effect.Form())[10]); Assert.Equal(1, scene.Kernel.Size()); scene.Host.Kill(effect, 0x10); Assert.Equal(0, scene.System.Size);
    }
}
