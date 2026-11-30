using System.Buffers.Binary;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// 실제 Kernel/Form/공통 목록에서 원문 빔의 생성·출력·소진·실패/부모 삭제를 검사한다.
namespace Netstorm.Core.Tests;

/// <summary>CPP 통합 계약을 동일한 현재 원문 수명 모듈에 연결한다.</summary>
public sealed class LightningVisualSystemTests
{
    /// <summary>현재 실제 Host/Kernel과 공통 표시 목록을 소유하는 명시 장면이다.</summary>
    private sealed class Scene : IDisposable
    {
        /// <summary>부모/표적/Form의 동일한 물리 풀이다.</summary>
        public readonly RawSidPool Pool = new(32768, true);
        /// <summary>실제 프로세스 소유자다.</summary>
        public readonly Kernel Kernel = new();
        /// <summary>Form/부모의 실제 공통 삭제 본체다.</summary>
        public readonly RawSquidDestroy Destroy;
        /// <summary>같은 Form 생성/부착/삭제 호스트다.</summary>
        public readonly SquidProcessHost Host;
        /// <summary>다른 게임 계산도 공유하는 실제 난수다.</summary>
        public readonly GameRandom Random = new(0x12345678);
        /// <summary>두 표시 관리자가 공유하는 실제 목록이다.</summary>
        public readonly RenderProcessSystem Rendering;
        /// <summary>현재 게임 시각과 카메라다.</summary>
        public readonly LightningFrameState Frame = new() { Now = 2 };
        /// <summary>이미 생성된 월드 공유 색 객체다.</summary>
        public readonly LightningLifetimeState Lifetime = new() { Palette = 88 };
        /// <summary>원문 선의 실제 색 번호 기록이다.</summary>
        public readonly List<uint> Lines = [];
        /// <summary>최초 파일명 위치 음향의 기록이다.</summary>
        public readonly List<string> Sounds = [];
        /// <summary>프레임/삭제의 실제 무효화 영역이다.</summary>
        public readonly List<int[]> Dirty = [];
        /// <summary>버퍼/객체의 실제 반납 순서다.</summary>
        public readonly List<LightningRelease> Releases = [];
        /// <summary>실제 같은 풀의 부모다.</summary>
        public readonly int Parent;
        /// <summary>경로 생성 시 중심을 읽는 같은 표적이다.</summary>
        public readonly int Target;
        /// <summary>기본 빔 표시 관리자다.</summary>
        public readonly LightningVisualSystem Beam;
        /// <summary>명시 확보 실패 요청 크기며0이면 정상이다.</summary>
        public uint FailBytes;
        /// <summary>생성 중 실제 Kernel/수집 재진입을 검사할지 정한다.</summary>
        public bool Probe;
        /// <summary>발생한 실제 확보 경계 재진입 수다.</summary>
        public int Probes;
        /// <summary>원문 주소의 Form TYPE를 준비하고 같은 실제 Host에 두 자산을 둔다.</summary>
        public Scene()
        {
            OriginalTypeRecord[] types = Enumerable.Range(0, 188).Select(index => new OriginalTypeRecord { ConstructorAddress = OriginalConstructors.Address(index) }).ToArray(); types[100].Flags1 = 0x10; types[100].MaxHitPoints = 100; types[100].FootX = types[100].FootY = 1;
            Destroy = new(Pool, new RawUnpop(Pool, new RawSquidHash(), new byte[65536]), types);
            Host = new(Pool, types, Kernel, Destroy, new SquidProcessState(), asset: new()
            {
                Selected = () => 0, Emit = effect => { if (effect.Effect == SquidDestroyEffect.PreDestroy) Destroy.CompletePreDestroy(); else if (effect.Effect == SquidDestroyEffect.PostDestroy) Destroy.CompletePostDestroy(); },
            });
            Rendering = new(Pool, Host, new(), new() { Reserve = _ => true, ReleaseArray = () => { } }); Parent = Asset(20.5f, 21.25f); Target = Asset(40.125f, 35.375f); Beam = CreateSystem();
        }
        /// <summary>통합 경계 입력으로 현재 raw 자산 하나를 만든다.</summary>
        private int Asset(float x, float y)
        {
            int sid = Pool.Allocate(SidAllocation.Server); Span<byte> raw = Pool.AllocatedBytes(sid); raw.Clear(); BinaryPrimitives.WriteUInt32LittleEndian(raw, 0x501dd0); raw[10] = 100; raw[34] = 1; raw[35] = 255; raw[40] = 1;
            BinaryPrimitives.WriteSingleLittleEndian(raw[14..], x); BinaryPrimitives.WriteSingleLittleEndian(raw[18..], y); BinaryPrimitives.WriteUInt32LittleEndian(raw[26..], 50); return sid;
        }
        /// <summary>같은 실제 목록/Host를 빌리고 출력 요청만 관측한다.</summary>
        public LightningVisualSystem CreateSystem() => new(Rendering, Random, Lifetime, Frame, new()
        {
            Lifetime = new()
            {
                Reserve = bytes =>
                {
                    Assert.True(bytes is 2880 or 64);
                    if (Probe)
                    {
                        Probes++; uint before = Random.State(); Kernel.RunFrame(); Rendering.Draw(); var work = new RenderCollectionEntry[2];
                        Assert.Equal(before, Random.State()); Assert.Equal(0, Rendering.Collect(new(0, 0, 256, 256), work, 2)); Assert.Empty(Lines); Assert.Throws<ArgumentException>(() => Beam.Add(Parent, Target, null));
                    }
                    return bytes != FailBytes;
                },
            },
            Frame = new() { Invalidate = (left, top, right, bottom) => Dirty.Add([left, top, right, bottom]), Line = (_, _, _, _, color) => Lines.Add(color), Sound = (x, y, name) => { Assert.Equal(20.5f, x); Assert.Equal(21.25f, y); Sounds.Add(name); } },
            Center = sid => { ReadOnlySpan<byte> raw = Pool.Slot(sid); return ((float)((double)BinaryPrimitives.ReadSingleLittleEndian(raw[14..]) - .5), (float)((double)BinaryPrimitives.ReadSingleLittleEndian(raw[18..]) - .5)); },
            Release = Releases.Add,
        });
        /// <summary>Host/공통 목록보다 먼저 같은 실제 빔을 반납한다.</summary>
        public void Dispose() { Beam.Dispose(); Kernel.Clear(); }
    }
    /// <summary>최초 Seed/음향·현재 선 출력과 자기 소진 삭제가 같은 Kernel에서 실행된다.</summary>
    [Fact]
    public void NaturalLifetimeSoundAndDrawUseActualHostAndRegistry()
    {
        using var scene = new Scene(); LightningVisualProcess beam = scene.Beam.Add(scene.Parent, scene.Target, "shortZap.wav"); int form = beam.Form(); uint token = beam.Fields.Registration.Token;
        Assert.Equal(1, scene.Kernel.Size()); Assert.Equal(1, scene.Rendering.Size); Assert.Equal(19, scene.Pool.Slot(form)[10]); Assert.Same(beam, scene.Host.FromForm(form)); Assert.Equal(120, beam.Fields.Particles.Values.Length); Assert.Equal(0, beam.Fields.Particles.Total); Assert.True(beam.Fields.PathAllocated); Assert.Equal(88u, beam.Fields.Palette); Assert.Equal(-25, beam.Fields.Registration.ZOrder);
        scene.Kernel.RunFrame(); Assert.True(beam.Fields.First); Assert.Equal(1, beam.Fields.Particles.Total); Assert.Equal(new[] { "shortZap.wav" }, scene.Sounds); scene.Rendering.Draw(); Assert.Empty(scene.Lines);
        scene.Frame.Now = 2.025; scene.Kernel.RunFrame(); scene.Rendering.Draw(); Assert.NotEmpty(scene.Lines); Assert.All(scene.Lines, color => Assert.True(color is 195 or 85));
        scene.Frame.Now = 2.6; scene.Kernel.RunFrame(); Assert.Equal(0, scene.Kernel.Size()); Assert.Equal(0, scene.Rendering.Size); Assert.Equal(0, scene.Beam.Size); Assert.Equal(1, scene.Pool.Slot(form)[11] & 1); Assert.Single(scene.Sounds); Assert.Equal(88u, scene.Lifetime.Palette); Assert.NotEmpty(scene.Dirty);
        Assert.Equal(new[] { LightningRelease.Path, LightningRelease.Particles, LightningRelease.Object }, scene.Releases); scene.Lines.Clear(); scene.Rendering.DrawToken(token); Assert.Empty(scene.Lines);
    }
    /// <summary>확보 실패와 생성 중 Frame/Draw/수집 재진입이 실제 Form/Kernel 잔재를 남기지 않는다.</summary>
    [Fact]
    public void AllocationFailuresAndCreationReentryReleaseActualPrefixes()
    {
        using var scene = new Scene(); scene.Probe = true; scene.FailBytes = 2880; Assert.Throws<OutOfMemoryException>(() => scene.Beam.Add(scene.Parent, scene.Target, null)); Assert.Equal(1, scene.Probes); Assert.Equal(0, scene.Kernel.Size()); Assert.Equal(0, scene.Rendering.Size); Assert.Equal(0, scene.Beam.Size);
        scene.FailBytes = 64; scene.Releases.Clear(); Assert.Throws<OutOfMemoryException>(() => scene.Beam.Add(scene.Parent, scene.Target, null)); Assert.Equal(3, scene.Probes); Assert.Equal(0, scene.Kernel.Size()); Assert.Equal(0, scene.Rendering.Size); Assert.Equal(new[] { LightningRelease.Particles, LightningRelease.Object }, scene.Releases);
        scene.FailBytes = 0; LightningVisualProcess beam = scene.Beam.Add(scene.Parent, scene.Target, null); Assert.Equal(5, scene.Probes); Assert.Equal(0, beam.Fields.Registration.Slot); scene.Probe = false; scene.Kernel.RunFrame(); Assert.Empty(scene.Sounds); scene.Host.Kill(beam, 0x10); Assert.Equal(0, scene.Kernel.Size()); Assert.Equal(0, scene.Rendering.Size);
    }
    /// <summary>별개 관리자도 같은 목록/토큰을 사용하며 부모 종속 삭제가 둘의 실제 Form을 반납한다.</summary>
    [Fact]
    public void SharedRegistryAndParentDeletionReleaseBothManagers()
    {
        using var scene = new Scene(); using LightningVisualSystem other = scene.CreateSystem(); LightningVisualProcess first = scene.Beam.Add(scene.Parent, scene.Target, null), second = other.Add(scene.Parent, scene.Target, null);
        Assert.Equal(1u, first.Fields.Registration.Token); Assert.Equal(2u, second.Fields.Registration.Token); Assert.Equal(2, scene.Kernel.Size()); Assert.Equal(2, scene.Rendering.Size); scene.Kernel.RunFrame(); var entries = new RenderCollectionEntry[2]; Assert.Equal(2, scene.Rendering.Collect(new(0, 0, 256, 256), entries, 2));
        int form = second.Form(); scene.Dirty.Clear(); scene.Pool.AllocatedBytes(scene.Parent)[11] |= 4; scene.Destroy.Destroy(scene.Parent, 0, scene.Host.Hooks());
        Assert.Equal(0, scene.Kernel.Size()); Assert.Equal(0, scene.Rendering.Size); Assert.Equal(0, scene.Beam.Size); Assert.Equal(0, other.Size); Assert.Equal(1, scene.Pool.Slot(form)[11] & 1); Assert.Equal(2, scene.Dirty.Count); Assert.Equal(88u, scene.Lifetime.Palette);
    }
    /// <summary>현재 배율 불일치·반납 뒤 재사용을 쓰기/난수 전에 거부하고 직접 경로도 실제 Host에 부착한다.</summary>
    [Fact]
    public void DirectPointsScaleAndRetiredManagerKeepWorldState()
    {
        using var scene = new Scene(); uint random = scene.Random.State(), free = scene.Pool.FreeCount; scene.Frame.PixelScaleX = 32; Assert.Throws<InvalidOperationException>(() => scene.Beam.Add(scene.Parent, scene.Target, null)); Assert.Equal(random, scene.Random.State()); Assert.Equal(free, scene.Pool.FreeCount);
        scene.Frame.PixelScaleX = 16; LightningVisualProcess beam = scene.Beam.AddAtScreen(scene.Parent, (-3, 4), (17, 22), 5, "shortZap.wav"); Assert.Same(beam, scene.Host.FromForm(beam.Form())); Assert.Equal(-3f, beam.Fields.Path.Float(0)); Assert.Equal(22f, beam.Fields.Path.Float(12)); Assert.Equal(5f, beam.Fields.Path.Float(32)); scene.Kernel.RunFrame(); Assert.Single(scene.Sounds);
        scene.Beam.Dispose(); Assert.Equal(0, scene.Kernel.Size()); Assert.Equal(0, scene.Rendering.Size); random = scene.Random.State(); free = scene.Pool.FreeCount; Assert.Throws<ObjectDisposedException>(() => scene.Beam.Add(scene.Parent, scene.Target, null)); Assert.Equal(random, scene.Random.State()); Assert.Equal(free, scene.Pool.FreeCount);
    }
}
