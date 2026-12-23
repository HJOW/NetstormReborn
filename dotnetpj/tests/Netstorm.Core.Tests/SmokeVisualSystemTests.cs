using System.Buffers.Binary;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// 실제 Kernel과 공통 목록에서 냉각 연기(process21)의 생성·프레임·출력·자기 삭제·반납을 확인한다(cpppj tests/SmokeVisualSystemTests.cpp 계약).
// (2026-12-24 DN 2.423 R6-01에서 추가)
namespace Netstorm.Core.Tests;

/// <summary>냉각 연기 관리자를 같은 현재 Host와 원문 수명 몸체로 검사한다.</summary>
public sealed class SmokeVisualSystemTests
{
    /// <summary>실제 공유 풀·Host·Kernel과 명시적인 출력 경계를 가진 장면이다.</summary>
    private sealed class Scene : IDisposable
    {
        /// <summary>부모와 Form이 함께 쓰는 물리 풀이다.</summary>
        public readonly RawSidPool Pool = new(32768, true);
        /// <summary>실제 프로세스 소유자다.</summary>
        public readonly Kernel Kernel = new();
        /// <summary>실제 종속 Form 삭제 본체다.</summary>
        public readonly RawSquidDestroy Destroy;
        /// <summary>같은 Form 부착과 삭제 호스트다.</summary>
        public readonly SquidProcessHost Host;
        /// <summary>프레임이 쓰는 게임 난수다.</summary>
        public readonly GameRandom Random = new(0x12345678);
        /// <summary>공통 표시 등록 목록이다.</summary>
        public readonly RenderProcessSystem Rendering;
        /// <summary>현재 게임 시각과 카메라다.</summary>
        public readonly FieryTailFrameState Frame = new() { Now = 2 };
        /// <summary>연기 12색과 인접 DWORD다.</summary>
        public readonly FieryTailFramePalette Palette = new();
        /// <summary>실제 영역 요청이다.</summary>
        public readonly List<FieryTailDirtyRect> Dirty = [];
        /// <summary>실제 2픽셀 선 요청이다.</summary>
        public readonly List<FieryTailLine> Lines = [];
        /// <summary>실제 입자와 객체 반납 순서다.</summary>
        public readonly List<SmokeRelease> Releases = [];
        /// <summary>공유 색 객체 수명이다.</summary>
        public readonly SmokeLifetimeState Lifetime = new();
        /// <summary>실제 부모(아이스 캐논 역할)다.</summary>
        public readonly int Parent;
        /// <summary>냉각 연기 관리자다.</summary>
        public readonly SmokeVisualSystem Smoke;
        /// <summary>확보 요청 크기 기록이다.</summary>
        public readonly List<uint> Reserves = [];
        /// <summary>원본 Form TYPE과 부모·공통 목록을 준비한다.</summary>
        public Scene()
        {
            OriginalTypeRecord[] types = Enumerable.Range(0, 188).Select(index => new OriginalTypeRecord { ConstructorAddress = OriginalConstructors.Address(index) }).ToArray(); types[100].Flags1 = 0x10; types[100].MaxHitPoints = 100; types[100].FootX = types[100].FootY = 1;
            Destroy = new(Pool, new RawUnpop(Pool, new RawSquidHash(), new byte[65536]), types);
            Host = new(Pool, types, Kernel, Destroy, new SquidProcessState(), asset: new() { Selected = () => 0, Emit = effect => { if (effect.Effect == SquidDestroyEffect.PreDestroy) Destroy.CompletePreDestroy(); else if (effect.Effect == SquidDestroyEffect.PostDestroy) Destroy.CompletePostDestroy(); } });
            Rendering = new(Pool, Host, new(), new() { Reserve = _ => true, ReleaseArray = () => { } }); Parent = Pool.Allocate(SidAllocation.Server); Span<byte> raw = Pool.AllocatedBytes(Parent); raw.Clear(); BinaryPrimitives.WriteUInt32LittleEndian(raw, 0x501dd0); raw[10] = 100; raw[34] = 1; raw[35] = 255; raw[40] = 1;
            BinaryPrimitives.WriteSingleLittleEndian(raw[14..], 20.5f); BinaryPrimitives.WriteSingleLittleEndian(raw[18..], 21.25f); BinaryPrimitives.WriteUInt32LittleEndian(raw[26..], 50);
            Smoke = new(Rendering, Random, Lifetime, Frame, Palette, new()
            {
                Lifetime = new() { Reserve = bytes => { Reserves.Add(bytes); return true; }, CreatePalette = () => 3, BuildPalette = token => { Assert.Equal(3u, token); Palette.Count = 12; Palette.Readable = RawSmokeMath.BuildPalette().Append(0xabcdef01u).ToArray(); } },
                Frame = new() { Invalidate = Dirty.Add, Line = Lines.Add }, Release = Releases.Add,
            });
        }
        /// <summary>공통 Host보다 먼저 남은 효과를 반납한다.</summary>
        public void Dispose() { Smoke.Dispose(); Kernel.Clear(); }
    }

    /// <summary>냉각 생성은 TYPE21 Form을 부모에 붙이고 10회 방출·200입자·공유 색을 쓴 뒤 프레임마다 방출하고 선을 그린다.</summary>
    [Fact]
    public void CoolingAttachesEmitsDrawsAndSelfKills()
    {
        using var scene = new Scene(); SmokeVisualProcess cooling = scene.Smoke.AddCooling(scene.Parent, -3, 7);
        Assert.Equal(1, scene.Kernel.Size()); Assert.Equal(1, scene.Rendering.Size); Assert.Equal(21, scene.Pool.Slot(cooling.Form())[10]); Assert.Same(cooling, scene.Host.FromForm(cooling.Form()));
        Assert.Equal(new uint[] { 4800, 8 }, scene.Reserves); Assert.Equal(3u, scene.Lifetime.Palette); Assert.Equal(10, cooling.Fields.Remaining); Assert.Equal(3f, cooling.Fields.Period); Assert.Equal(200, cooling.Fields.Capacity);
        Assert.Equal(-3, cooling.Fields.HotspotX); Assert.Equal(7, cooling.Fields.HotspotY);
        scene.Kernel.RunFrame(); Assert.True(cooling.Fields.First); Assert.Equal(0, cooling.Fields.Total); // 첫 프레임은 시각/영역만 정한다.
        // 열 프레임 동안 한 번씩 방출한다.
        for (int frame = 1; frame <= 10; frame++) { scene.Frame.Now = 2 + frame * 0.05; scene.Kernel.RunFrame(); }
        Assert.Equal(0, cooling.Fields.Remaining); Assert.True(cooling.Fields.Total >= 10); Assert.NotEmpty(scene.Dirty);
        scene.Rendering.Draw(); Assert.NotEmpty(scene.Lines); Assert.All(scene.Lines, line => { Assert.Equal(line.Y1, line.Y2); Assert.Equal(line.X1 + 1, line.X2); Assert.InRange(line.Color, 77u, 88u); });
        // 모든 입자 수명이 다할 때까지 진행하면 스스로 Kill되고 입자→객체 순서로 반납된다.
        for (int frame = 11; frame < 400 && scene.Kernel.Size() != 0; frame++) { scene.Frame.Now = 2 + frame * 0.5; scene.Kernel.RunFrame(); }
        Assert.Equal(0, scene.Kernel.Size()); Assert.Equal(0, scene.Rendering.Size); Assert.Equal(0, scene.Smoke.Size); Assert.Equal(new[] { SmokeRelease.Particles, SmokeRelease.Object }, scene.Releases);
    }

    /// <summary>냉각은 부모 0을 거부하고, 관리자 반납은 남은 연기를 Host에서 모두 지우며 공유 색은 다음 생성에 재사용한다.</summary>
    [Fact]
    public void ParentZeroRejectedAndDisposeKillsRemaining()
    {
        using var scene = new Scene(); Assert.Throws<ArgumentException>(() => scene.Smoke.AddCooling(0, 0, 0));
        SmokeVisualProcess first = scene.Smoke.AddCooling(scene.Parent, 0, 0), second = scene.Smoke.AddCooling(scene.Parent, 1, 1);
        Assert.Equal(new uint[] { 4800, 8, 4800 }, scene.Reserves); Assert.Equal(2, scene.Smoke.Size); Assert.NotEqual(first.Form(), second.Form());
        scene.Smoke.Dispose(); Assert.Equal(0, scene.Kernel.Size()); Assert.Equal(0, scene.Rendering.Size); Assert.Equal(4, scene.Releases.Count);
    }
}
