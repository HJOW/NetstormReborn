using System.Buffers.Binary;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// 실제 Form/Kernel/감시/표시 목록에서 원본 Dissolve 입자/소유권을 검사한다.
namespace Netstorm.Core.Tests;

/// <summary>캡처/표시 장치 명령이며 수명/프레임 공통을 실제 모양을 사용한다.</summary>
public sealed class DissolveVisualSystemTests
{
    /// <summary>같은 실제 소유 표시 장면이며 각 장치의 반납은 별도로 추적한다.</summary>
    private sealed class Scene : IDisposable
    {
        /// <summary>전체 Form/등록이 공유하는 실제 PATCH 풀이다.</summary>
        public readonly RawSidPool Pool = new(32768, true);
        /// <summary>원본 생성자 주소 명시 전원 TYPE 표다.</summary>
        public readonly OriginalTypeRecord[] Types = Enumerable.Range(0, 188).Select(index => new OriginalTypeRecord { ConstructorAddress = OriginalConstructors.Address(index) }).ToArray();
        /// <summary>실제 효과 라이프 소유자다.</summary>
        public readonly Kernel Kernel = new();
        /// <summary>실제 공통 삭제 본체다.</summary>
        public readonly RawSquidDestroy Destroy;
        /// <summary>같은 실제 생성자 팩토리다.</summary>
        public readonly RawSquidFactory Factory;
        /// <summary>실제 종속 Form과 자식 분배기다.</summary>
        public readonly RawSquidFormDispatch Dispatch;
        /// <summary>실제 공통 Form/Kernel 소유자의 실제 Host다.</summary>
        public readonly SquidProcessHost Host;
        /// <summary>실제 상호 감시 Form이다.</summary>
        public readonly RawDependFormHost Depends;
        /// <summary>모든 효과가 공유하는 현재 표시 배율이다.</summary>
        public readonly ConstructionVisualState Visual = new();
        /// <summary>같은 등록/수집 목록이다.</summary>
        public readonly RenderProcessSystem Rendering;
        /// <summary>같은 게임 난수다.</summary>
        public readonly GameRandom Game = new(0x12345678);
        /// <summary>현재 Kernel 시각/카메라다.</summary>
        public readonly ShrapnelFrameState Frame = new() { Now = 1 };
        /// <summary>반납의 실제 순서다.</summary>
        public readonly List<ShrapnelRelease> Releases = [];
        /// <summary>현재 색 출력 요청이다.</summary>
        public readonly List<ShrapnelPixel> Pixels = [];
        /// <summary>프레임 dirty 영역이다.</summary>
        public readonly List<FieryTailDirtyRect> Dirty = [];
        /// <summary>캡처 원천 SID다.</summary>
        public readonly int Source;
        /// <summary>분해 기준 첫 점 SID다.</summary>
        public readonly int First;
        /// <summary>분해 기준 둘째 점 SID다.</summary>
        public readonly int Second;
        /// <summary>마지막 실제 생성 더미다.</summary>
        public int Dummy;
        /// <summary>전체 투명 캡처 출력이다.</summary>
        public bool Transparent;
        /// <summary>wrapper 정보 확보 실패 입력이다.</summary>
        public bool FailObject;
        /// <summary>실제 Pop 예외 입력이다.</summary>
        public bool FailPop;
        /// <summary>부착 뒤 캡처 예외 입력이다.</summary>
        public bool FailCapture;
        /// <summary>입자 확보 실패 바이트다. null이면 어떤 요청도 허용한다.</summary>
        public uint? FailBytes;
        /// <summary>캡처 중 실제 재진입 검사다.</summary>
        public Action? Capturing;
        /// <summary>실제 검사 장면이며 Host보다 먼저 정리된다.</summary>
        public readonly DissolveVisualSystem System;

        /// <summary>실제 분배/감시/표시를 묶고 합성 원천 하나를 생성한다.</summary>
        public Scene()
        {
            RawUnpop unpop = new(Pool, new RawSquidHash(), new byte[65536]); Destroy = new(Pool, unpop, Types); Factory = new(Pool, Types, false, unpop);
            SquidDestroyHooks assets = new() { Selected = () => 0, Emit = effect => { if (effect.Effect == SquidDestroyEffect.PreDestroy) Destroy.CompletePreDestroy(); else if (effect.Effect == SquidDestroyEffect.PostDestroy) Destroy.CompletePostDestroy(); } };
            Dispatch = new(Pool, Destroy, assets, (sid, flags, hooks) => { Destroy.Destroy(sid, flags, hooks); return true; });
            Host = new(Pool, Types, Kernel, Destroy, new SquidProcessState(), asset: Dispatch.Hooks());
            Depends = new(Pool, Destroy, (watcher, watched, form) => { if (Pool.Slot(watcher)[10] == 110) Dispatch.Destroy(watcher, 0); else Host.NotifyDependency(watcher, watched, form); }, Dispatch.Hooks());
            Dispatch.Bind(Host); Dispatch.Bind(Depends);
            Rendering = new(Pool, Host, Visual, new() { Reserve = _ => true, ReleaseArray = () => { } });
            Source = Factory.Create(133, SidAllocation.Client); Put(Source, 14, 2.125f); Put(Source, 18, 3.25f);
            First = Factory.Create(133, SidAllocation.Client); Put(First, 14, 2.125f); Put(First, 18, 3.25f);
            Second = Factory.Create(133, SidAllocation.Client); Put(Second, 14, 8.0f); Put(Second, 18, 3.25f);
            System = new(Rendering, Game, Frame, new()
            {
                Lifetime = new()
                {
                    Reserve = bytes => { Assert.Equal(120u, bytes); return !FailObject; },
                    Create = (type, flags) => { Assert.Equal(110u, type); Assert.Equal(2u, flags); return Dummy = Factory.Create(type, (SidAllocation)flags); },
                    Pop = (sid, x, y, flags) => { Assert.Equal(Dummy, sid); Assert.Equal(16u, flags); if (FailPop) throw new InvalidOperationException("명시 Pop 실패"); Put(sid, 14, x); Put(sid, 18, y); },
                    Depend = (form, dummy) => { _ = Depends.Create(form, dummy); },
                    Capture = sid =>
                    {
                        Assert.Equal(Source, sid); Assert.Equal(1, Kernel.Size()); Assert.Equal(1, Rendering.Size);
                        if (FailCapture) throw new InvalidOperationException("명시 캡처 실패"); Capturing?.Invoke();
                        byte[] pixels = Transparent ? Enumerable.Repeat((byte)255, 12).ToArray() : Enumerable.Repeat((byte)71, 12).ToArray();
                        return new() { Width = 3, Height = 4, HotspotX = 1, HotspotY = 3, Pixels = pixels };
                    },
                },
                Frame = new() { Reserve = bytes => bytes != FailBytes, Release = _ => { }, Invalidate = Dirty.Add, Pixel = Pixels.Add },
                Release = Releases.Add, DestroyUnpaired = sid => { Dispatch.Destroy(sid, 16); },
            });
        }

        /// <summary>원본 좌표 출력을 float 비트로 기록한다.</summary>
        private void Put(int sid, int offset, float value) => BinaryPrimitives.WriteSingleLittleEndian(Pool.AllocatedBytes(sid).Slice(offset, 4), value);
        /// <summary>Host가 남아 있을 때 효과와 실제 Form을 먼저 정리한다.</summary>
        public void Dispose() { System.Dispose(); Kernel.Clear(); }
    }

    /// <summary>실제 Kernel이 원천 삭제를 견디고 소진 뒤 쌍 dummy와 함께 반납한다.</summary>
    [Fact]
    public void ActualKernelSurvivesSourceAndExpiresWithPairedDummy()
    {
        using Scene s = new(); DissolveVisualProcess process = Assert.IsType<DissolveVisualProcess>(s.System.Add(new Sid((ushort)s.Source), new Sid((ushort)s.First), new Sid((ushort)s.Second), 1));
        int form = process.Form(), dummy = s.Dummy; uint token = process.Fields.Common.Registration.Token;
        Assert.Equal(18, s.Pool.Slot(form)[10]); Assert.Equal(110, s.Pool.Slot(dummy)[10]); Assert.Equal(dummy, process.Parent()); Assert.True(s.Depends.Has(form, dummy)); Assert.Same(process, s.Host.FromForm(form));
        Assert.Equal(12, process.Fields.OpaqueCount); Assert.Equal(12, process.Fields.Common.Total); Assert.True(process.Fields.ParticlesAllocated);
        Assert.True(s.Dispatch.Destroy(s.Source, 16)); s.Kernel.RunFrame(); s.Rendering.Draw(); Assert.Equal(12, s.Pixels.Count); Assert.Equal(2, s.Dirty.Count);
        s.Frame.Now = 100; s.Kernel.RunFrame(); Assert.Equal(1, s.System.Size); s.Frame.Now = 101; s.Kernel.RunFrame();
        Assert.Equal(0, s.System.Size); Assert.Equal(0, s.Kernel.Size()); Assert.Null(s.Rendering.Lookup(token)); Assert.Equal(0u, s.Rendering.Slots[0]);
        Assert.Equal(3, s.Pool.Slot(form)[11] & 3); Assert.Equal(3, s.Pool.Slot(dummy)[11] & 3);
        Assert.Equal(new[] { ShrapnelRelease.Source, ShrapnelRelease.Particles, ShrapnelRelease.Object }, s.Releases);
        Assert.Equal(0u, s.Destroy.PreDepth); Assert.Equal(0u, s.Destroy.PostDepth);
    }

    /// <summary>전체 투명 캡처 출력은 최소 입자 0개를 소유하고 첫 프레임에 모든 꼬리를 정리한다.</summary>
    [Fact]
    public void TransparentImageExpiresOnFirstFrame()
    {
        using Scene s = new(); s.Transparent = true; DissolveVisualProcess process = s.System.Add(new Sid((ushort)s.Source), new Sid((ushort)s.First), new Sid((ushort)s.Second), 0)!;
        Assert.Empty(process.Fields.Common.Particles); Assert.Equal(0, process.Fields.Common.Total); s.Kernel.RunFrame(); Assert.Equal(0, s.System.Size); Assert.Equal(0, s.Kernel.Size());
        Assert.Empty(s.Pixels); Assert.Equal(3, s.Releases.Count);
    }

    /// <summary>120바이트 확보 실패는 등록/더미/반납/난수 소비 없이 null로 돌아간다.</summary>
    [Fact]
    public void WrapperAllocationFailureLeavesNoLifetime()
    {
        using Scene s = new(); s.FailObject = true; uint game = s.Game.State(); Assert.Null(s.System.Add(new Sid((ushort)s.Source), new Sid((ushort)s.First), new Sid((ushort)s.Second), 1));
        Assert.Equal(0, s.Dummy); Assert.Equal(0, s.Kernel.Size()); Assert.Equal(0, s.Rendering.Size); Assert.Empty(s.Releases); Assert.Equal(game, s.Game.State());
    }

    /// <summary>Pop 실패는 부착 전 dummy만 정리하고 같은 빈 등록 칸에서 재시도한다.</summary>
    [Fact]
    public void PopFailureDestroysUnpairedDummyAndAllowsRetry()
    {
        using Scene s = new(); s.FailPop = true;
        Assert.Throws<InvalidOperationException>(() => s.System.Add(new Sid((ushort)s.Source), new Sid((ushort)s.First), new Sid((ushort)s.Second), 1));
        Assert.Equal(0, s.Kernel.Size()); Assert.Equal(0, s.Rendering.Size); Assert.Equal(0, s.System.Size); Assert.Equal(3, s.Pool.Slot(s.Dummy)[11] & 3);
        Assert.Equal(new[] { ShrapnelRelease.Object }, s.Releases);
        s.FailPop = false; Assert.Equal(0, s.System.Add(new Sid((ushort)s.Source), new Sid((ushort)s.First), new Sid((ushort)s.Second), 1)!.Fields.Common.Registration.Slot);
    }

    /// <summary>부착 뒤 캡처 실패는 실제 Form/더미/감시 쌍을 정리하고 다시 등록한다.</summary>
    [Fact]
    public void CaptureFailureDestroysAttachedLifetimeAndAllowsRetry()
    {
        using Scene s = new(); s.FailCapture = true;
        Assert.Throws<InvalidOperationException>(() => s.System.Add(new Sid((ushort)s.Source), new Sid((ushort)s.First), new Sid((ushort)s.Second), 1));
        Assert.Equal(0, s.Kernel.Size()); Assert.Equal(0, s.Rendering.Size); Assert.Equal(0, s.System.Size); Assert.Equal(3, s.Pool.Slot(s.Dummy)[11] & 3);
        s.FailCapture = false; Assert.Equal(0, s.System.Add(new Sid((ushort)s.Source), new Sid((ushort)s.First), new Sid((ushort)s.Second), 1)!.Fields.Common.Registration.Slot);
    }

    /// <summary>입자 전용 확보 실패는 이미 얻은 원천 bitmap과 객체 반납만 수행한다.</summary>
    [Fact]
    public void PrepareAllocationFailureReleasesOnlyAcquiredStorage()
    {
        using Scene s = new(); s.FailBytes = 288;
        Assert.Throws<OutOfMemoryException>(() => s.System.Add(new Sid((ushort)s.Source), new Sid((ushort)s.First), new Sid((ushort)s.Second), 1));
        Assert.Equal(0, s.Kernel.Size()); Assert.Equal(0, s.Rendering.Size); Assert.Equal(0, s.System.Size);
        Assert.Equal(3, s.Pool.Slot(s.Dummy)[11] & 3); Assert.Equal(2, s.Releases.Count);
    }

    /// <summary>준비 중에는 실제 Kernel/수집/Draw가 부분 버퍼를 공개하지 않고 중첩 생성도 거부한다.</summary>
    [Fact]
    public void CreationReentryDoesNotExposeIncompleteBuffers()
    {
        using Scene s = new(); s.Capturing = () =>
        {
            s.Kernel.RunFrame(); s.Rendering.Draw(); Assert.Empty(s.Pixels); Assert.Empty(s.Dirty);
            Assert.Equal(0, s.Rendering.Collect(new(-1000, -1000, 1000, 1000), new RenderCollectionEntry[1], 1));
            Assert.Throws<ArgumentException>(() => s.System.Add(new Sid((ushort)s.Source), new Sid((ushort)s.First), new Sid((ushort)s.Second), 1));
        };
        Assert.NotNull(s.System.Add(new Sid((ushort)s.Source), new Sid((ushort)s.First), new Sid((ushort)s.Second), 1)); s.Kernel.RunFrame(); Assert.Equal(2, s.Dirty.Count);
    }

    /// <summary>공통 표시 배율과 다른 값은 최초 등록과 후 출력 전에 거부한다.</summary>
    [Fact]
    public void CurrentScaleMismatchIsRejectedBeforeCreationAndDraw()
    {
        using Scene s = new(); s.Frame.PixelScaleX = 8;
        Assert.Throws<InvalidOperationException>(() => s.System.Add(new Sid((ushort)s.Source), new Sid((ushort)s.First), new Sid((ushort)s.Second), 1));
        Assert.Equal(0, s.Rendering.Size);
        s.Frame.PixelScaleX = 16; _ = s.System.Add(new Sid((ushort)s.Source), new Sid((ushort)s.First), new Sid((ushort)s.Second), 1);
        s.Frame.PixelScaleY = 3; Assert.Throws<InvalidOperationException>(s.Rendering.Draw); s.Frame.PixelScaleY = 11;
    }

    /// <summary>색 주소 토큰이 캡처 픽셀 범위를 넘으면 출력 직전에 거부한다.</summary>
    [Fact]
    public void DrawRejectsOutOfRangePixelToken()
    {
        using Scene s = new(); DissolveVisualProcess process = s.System.Add(new Sid((ushort)s.Source), new Sid((ushort)s.First), new Sid((ushort)s.Second), 1)!;
        process.Fields.Common.Particles[0].Pixel = 13;
        Assert.Throws<ArgumentOutOfRangeException>(() => s.Rendering.Draw());
    }
}
