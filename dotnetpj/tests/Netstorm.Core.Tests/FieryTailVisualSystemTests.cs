using System.Buffers.Binary;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// 실제 Kernel과 공통 목록에서 불꽃·Streak의 생성과 출력 및 삭제를 확인한다.
namespace Netstorm.Core.Tests;

/// <summary>CPP 통합 계약을 같은 현재 Host와 원문 수명 몸체로 검사한다.</summary>
public sealed class FieryTailVisualSystemTests
{
    /// <summary>실제 공유 풀·Host·Kernel과 명시적인 출력 경계를 가진 장면이다.</summary>
    private sealed class Scene : IDisposable
    {
        /// <summary>부모와 Form이 함께 사용하는 물리 풀이다.</summary>
        public readonly RawSidPool Pool = new(32768, true);
        /// <summary>실제 프로세스 소유자다.</summary>
        public readonly Kernel Kernel = new();
        /// <summary>실제 종속 Form 삭제 본체다.</summary>
        public readonly RawSquidDestroy Destroy;
        /// <summary>같은 Form 부착과 삭제 호스트다.</summary>
        public readonly SquidProcessHost Host;
        /// <summary>프레임이 사용하는 게임 난수다.</summary>
        public readonly GameRandom Random = new(0x12345678);
        /// <summary>두 효과가 공유하는 표시 등록 목록이다.</summary>
        public readonly RenderProcessSystem Rendering;
        /// <summary>현재 게임 시각과 카메라다.</summary>
        public readonly FieryTailFrameState Frame = new() { Now = 2 };
        /// <summary>이미 존재하는 빔 공유 색 토큰이다.</summary>
        public readonly LightningLifetimeState Shared = new() { Palette = 88 };
        /// <summary>최대 수명의 인접 DWORD도 명시한 시험용 색이다.</summary>
        public readonly FieryTailFramePalette Palette = new() { Count = 11, Readable = Enumerable.Range(0, 11).Select(x => (uint)x).Append(0xabcdef01).ToArray() };
        /// <summary>실제 프레임과 삭제의 영역 요청이다.</summary>
        public readonly List<FieryTailDirtyRect> Dirty = [];
        /// <summary>현재 부모 끝점까지의 실제 선 요청이다.</summary>
        public readonly List<FieryTailLine> Lines = [];
        /// <summary>실제 입자와 객체의 반납 순서다.</summary>
        public readonly List<FieryTailRelease> Releases = [];
        /// <summary>같은 물리 풀의 실제 부모다.</summary>
        public readonly int Parent;
        /// <summary>기본 불꽃 표시 관리자다.</summary>
        public readonly FieryTailVisualSystem Fiery;
        /// <summary>입자 확보 실패를 요청하는 입력이다.</summary>
        public bool FailParticles;
        /// <summary>생성 중 Kernel·출력 재진입 검사를 요청한다.</summary>
        public bool Probe;
        /// <summary>실제 확보 경계 재진입 횟수다.</summary>
        public int Probes;
        /// <summary>원본 Form TYPE과 실제 부모·공통 목록을 준비한다.</summary>
        public Scene()
        {
            OriginalTypeRecord[] types = Enumerable.Range(0, 188).Select(index => new OriginalTypeRecord { ConstructorAddress = OriginalConstructors.Address(index) }).ToArray(); types[100].Flags1 = 0x10; types[100].MaxHitPoints = 100; types[100].FootX = types[100].FootY = 1;
            Destroy = new(Pool, new RawUnpop(Pool, new RawSquidHash(), new byte[65536]), types);
            Host = new(Pool, types, Kernel, Destroy, new SquidProcessState(), asset: new() { Selected = () => 0, Emit = effect => { if (effect.Effect == SquidDestroyEffect.PreDestroy) Destroy.CompletePreDestroy(); else if (effect.Effect == SquidDestroyEffect.PostDestroy) Destroy.CompletePostDestroy(); } });
            Rendering = new(Pool, Host, new(), new() { Reserve = _ => true, ReleaseArray = () => { } }); Parent = Pool.Allocate(SidAllocation.Server); Span<byte> raw = Pool.AllocatedBytes(Parent); raw.Clear(); BinaryPrimitives.WriteUInt32LittleEndian(raw, 0x501dd0); raw[10] = 100; raw[34] = 1; raw[35] = 255; raw[40] = 1;
            BinaryPrimitives.WriteSingleLittleEndian(raw[14..], 20.5f); BinaryPrimitives.WriteSingleLittleEndian(raw[18..], 21.25f); BinaryPrimitives.WriteUInt32LittleEndian(raw[26..], 50); Fiery = CreateSystem(FieryTailVariant.Fiery);
        }
        /// <summary>동일 목록과 난수에 불꽃 또는 빔 공유 Streak를 연결한다.</summary>
        public FieryTailVisualSystem CreateSystem(FieryTailVariant variant) => new(Rendering, Random, new() { Palette = 77, SharedPalette = variant == FieryTailVariant.Streak ? Shared : null }, Frame, Palette, new()
        {
            Lifetime = new() { Reserve = bytes =>
            {
                Assert.Equal(2880u, bytes);
                if (Probe)
                {
                    Probes++; uint before = Random.State(); Kernel.RunFrame(); Rendering.Draw(); var work = new RenderCollectionEntry[2]; Assert.Equal(before, Random.State()); Assert.Equal(0, Rendering.Collect(new(0, 0, 256, 256), work, 2)); Assert.Empty(Lines); Assert.Throws<ArgumentException>(() => Fiery.Add(Parent));
                }
                return !FailParticles;
            } },
            Frame = new() { Invalidate = Dirty.Add, Line = Lines.Add }, Endpoint = sid => { Assert.Equal(Parent, sid); return (326, 230); }, Release = Releases.Add,
        }, variant);
        /// <summary>공통 Host보다 먼저 남은 효과를 반납한다.</summary>
        public void Dispose() { Fiery.Dispose(); Kernel.Clear(); }
    }

    /// <summary>두 변형이 같은 실제 Host와 목록에서 서로 다른 TYPE·깊이·끝점을 보존한다.</summary>
    [Fact]
    public void SharedKernelRegistryAndActualDrawPreserveVariant()
    {
        using var scene = new Scene(); using FieryTailVisualSystem streak = scene.CreateSystem(FieryTailVariant.Streak); FieryTailVisualProcess first = scene.Fiery.Add(scene.Parent), second = streak.Add(scene.Parent);
        Assert.Equal(2, scene.Kernel.Size()); Assert.Equal(2, scene.Rendering.Size); Assert.Equal(11, scene.Pool.Slot(first.Form())[10]); Assert.Equal(12, scene.Pool.Slot(second.Form())[10]); Assert.Same(first, scene.Host.FromForm(first.Form())); Assert.Equal(77u, first.Fields.Palette); Assert.Equal(88u, second.Fields.Palette); Assert.Equal(-25, first.Fields.Registration.ZOrder); Assert.Equal(-20, second.Fields.Registration.ZOrder);
        scene.Kernel.RunFrame(); Assert.Equal(10, first.Fields.Total); Assert.Equal(10, second.Fields.Total); scene.Rendering.Draw(); Assert.Equal(20, scene.Lines.Count); Assert.All(scene.Lines, line => Assert.Equal(0xabcdef01u, line.Color)); Assert.Equal(10, scene.Lines.Count(line => line.X2 == 326 && line.Y2 == 230)); Assert.Equal(10, scene.Lines.Count(line => line.X2 == 318 && line.Y2 == 222));
        scene.Frame.Now = 2.1; scene.Kernel.RunFrame(); Assert.True(first.Fields.Total > 10); Assert.True(second.Fields.Total > 10); Assert.NotEmpty(scene.Dirty); streak.Dispose(); scene.Fiery.Dispose(); Assert.Equal(0, scene.Kernel.Size()); Assert.Equal(0, scene.Rendering.Size); Assert.Equal(88u, scene.Shared.Palette); Assert.Equal(new[] { FieryTailRelease.Particles, FieryTailRelease.Object, FieryTailRelease.Particles, FieryTailRelease.Object }, scene.Releases);
    }

    /// <summary>확보 실패와 생성 중 재진입은 실제 Form·목록·Kernel 잔재를 남기지 않는다.</summary>
    [Fact]
    public void AllocationFailureAndCreationReentryCleanActualHost()
    {
        using var scene = new Scene(); scene.Probe = scene.FailParticles = true; Assert.Throws<OutOfMemoryException>(() => scene.Fiery.Add(scene.Parent)); Assert.Equal(1, scene.Probes); Assert.Equal(0, scene.Kernel.Size()); Assert.Equal(0, scene.Rendering.Size); Assert.Equal(0, scene.Fiery.Size);
        scene.FailParticles = false; FieryTailVisualProcess effect = scene.Fiery.Add(scene.Parent); Assert.Equal(2, scene.Probes); Assert.Equal(0, effect.Fields.Registration.Slot); scene.Probe = false; scene.Host.Kill(effect, 0x10); scene.Pool.AllocatedBytes(scene.Parent)[11] |= 2; Assert.ThrowsAny<Exception>(() => scene.Fiery.Add(scene.Parent)); Assert.Equal(0, scene.Kernel.Size()); Assert.Equal(0, scene.Rendering.Size);
    }

    /// <summary>부모 삭제는 종속 Form과 현재 영역을 정리하고 이전 토큰은 새 객체를 그리지 않는다.</summary>
    [Fact]
    public void ParentDeletionAndStaleTokenRemoveActualRegistration()
    {
        using var scene = new Scene(); FieryTailVisualProcess first = scene.Fiery.Add(scene.Parent); scene.Kernel.RunFrame(); uint token = first.Fields.Registration.Token; scene.Host.Kill(first, 0x10); FieryTailVisualProcess second = scene.Fiery.Add(scene.Parent); scene.Lines.Clear(); scene.Rendering.DrawToken(token); Assert.Empty(scene.Lines);
        scene.Kernel.RunFrame(); scene.Frame.CameraX = .25f; scene.Frame.CameraY = -.5f; int[] expected = RenderProcessSystem.RemovalBounds(second.Fields.Registration, scene.Frame.CameraX, scene.Frame.CameraY); int form = second.Form(); scene.Dirty.Clear(); scene.Pool.AllocatedBytes(scene.Parent)[11] |= 4; scene.Destroy.Destroy(scene.Parent, 0, scene.Host.Hooks());
        Assert.Equal(0, scene.Kernel.Size()); Assert.Equal(0, scene.Rendering.Size); Assert.Equal(0, scene.Fiery.Size); Assert.Equal(1, scene.Pool.Slot(form)[11] & 1); FieryTailDirtyRect rect = Assert.Single(scene.Dirty); Assert.Equal(expected, new[] { rect.Left, rect.Top, rect.Right, rect.Bottom });
    }

    /// <summary>배율 불일치와 반납 뒤 재사용은 난수나 실제 풀을 건드리지 않는다.</summary>
    [Fact]
    public void MismatchedScaleAndDisposedManagerDoNotMutateWorld()
    {
        using var scene = new Scene(); uint random = scene.Random.State(), free = scene.Pool.FreeCount; scene.Frame.PixelScaleX = 17; Assert.Throws<InvalidOperationException>(() => scene.Fiery.Add(scene.Parent)); Assert.Equal(random, scene.Random.State()); Assert.Equal(free, scene.Pool.FreeCount);
        scene.Frame.PixelScaleX = 16; scene.Fiery.Dispose(); Assert.Throws<ObjectDisposedException>(() => scene.Fiery.Add(scene.Parent)); Assert.Equal(random, scene.Random.State()); Assert.Equal(free, scene.Pool.FreeCount);
    }
}
