using Netstorm.Client;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Client.Host;
using Netstorm.Core.Original;
using Netstorm.Tests;

// 실제 decoder와 공통 Gump 표를 사용하며 이 검사만 화면/음향 장치를 명시 관측으로 둔다.
namespace Netstorm.Client.Tests;

/// <summary>원래 노드/dialog/override/idle/표면/지연 scalar와 독립 PCM 수명을 검사한다.</summary>
public sealed class HostMovieControlsTests
{
    /// <summary>저장소에 담은 CD 영상은 읽기만 하며 부재를 다른 파일로 대체하지 않는다.</summary>
    private static string Media()
    {
        // 실제 검사 출력의 조상에서 cpppj 에셋 경로를 찾는다.
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            string file = Path.Combine(directory.FullName, "cpppj/assets/MOVIE/englishintro2x.smk"); if (File.Exists(file)) return file;
        }
        throw new FileNotFoundException("실제 CD 영어 영상 필요");
    }
    /// <summary>같은 공통 트리와 현재 시계·정지·팔레트 장치 관측이다.</summary>
    private sealed class Scene : IDisposable
    {
        /// <summary>현재 실제 생성/입력/수명/그림 표다.</summary>
        public readonly GumpButtonTree Tree;
        /// <summary>현재 실제 영상 소유자다.</summary>
        public readonly HostMovieControls Movies;
        /// <summary>SDK의 명시 밀리초다.</summary>
        public uint Milliseconds;
        /// <summary>실제 선택된 각 정지/음소거·출력·무효화 수다.</summary>
        public int Updates, Pauses, Mutes, Applied, Invalidated;
        /// <summary>현재 커서와 음향 종료 관측이다.</summary>
        public bool Visible = true, SoundClosed;
        /// <summary>원문 입력/등록 장치와 실제 압축 해제만 생성한다. 이 장면은 OS 창/PCM을 열지 않는다.</summary>
        public Scene()
        {
            var fonts = new GumpFontFixture("gumptext"); Tree = new(1024, 768, GumpBackgroundTestAssets.Assets(), 82, 0, new(9, 243, 57), fonts.Fonts, new() { Now = () => Milliseconds / 1000.0, Poll = _ => default, Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0 });
            Movies = new(Tree, new()
            {
                Now = () => Milliseconds / 1000.0, Milliseconds = () => Milliseconds, Audio = false, Changed = () => { }, ClearAndPresent = () => { }, Invalidate = (_, flags) => { Assert.Equal(4u, flags); Invalidated++; },
                Devices = new()
                {
                    CapturePalette = palette => Array.Fill(palette, new ScreenColor(1, 2, 3, 4)), ApplyPalette = palette => { Applied++; palette[0] = default; palette[255] = new(255, 255, 255, 0); },
                    ShutdownSound = () => SoundClosed = true, MuteSound = () => Mutes++, UnmuteSound = () => Mutes--, SoundEnabled = () => true, RestoreSound = quality => { Assert.Equal(3u, quality); SoundClosed = false; },
                    PauseUpdates = pause => Updates += pause ? 1 : -1, PauseGame = pause => Pauses += pause ? 1 : -1, ShowCursor = show => Visible = show, RefreshCursor = () => Visible = true,
                    Redraw = _ => { }, Clear = (_, color) => Assert.Equal(0u, color), Black = () => 0,
                },
            });
        }
        /// <summary>같은 실제 공통 idle만 한 번 진행한다.</summary>
        public void Tick() { Milliseconds += 100; Tree.Frame.Idle(); }
        /// <summary>같은 End/Kill/scalar 순서로 실제 decoder까지 반납한다.</summary>
        public void Dispose() => Movies.Dispose();
    }
    /// <summary>없는 실제 파일은 성공 singleton/dialog/정지 없이 지연 scalar만 남긴다.</summary>
    [Fact]
    public void FailedOpenKeepsOnlyDeferredNodeUntilCleanup()
    {
        using var scene = new Scene(); Assert.False(scene.Movies.Open(Path.Combine(AppContext.BaseDirectory, "missing-1248.smk"))); Assert.False(scene.Movies.Active); Assert.Equal(1, scene.Movies.Snapshot().Nodes); Assert.Equal(0u, scene.Tree.LifeState.DialogCount); Assert.Equal(0, scene.Updates);
        scene.Tree.Lifetime.Cleanup(); Assert.Equal(0, scene.Movies.Snapshot().Nodes); Assert.Equal(1ul, scene.Movies.Snapshot().Closed);
    }
    /// <summary>실제 원시 프레임을 원래 해상도/클립으로 표시하고 입력 종료 뒤만 정지를 반납한다.</summary>
    [Fact]
    public void RealFramesUseSameDialogOverrideAndRawPixels()
    {
        using var scene = new Scene(); Assert.True(scene.Movies.Open(Media())); uint token = scene.Movies.Snapshot().Current;
        Assert.Equal(1, scene.Updates); Assert.Equal(1, scene.Pauses); Assert.Equal(1, scene.Mutes); Assert.False(scene.Visible); Assert.True(scene.SoundClosed);
        Assert.Equal(token, scene.Tree.Create.Collection.OverrideHead); Assert.Equal(token, scene.Tree.LifeState.CurrentDialog); Assert.False(scene.Movies.Open(Media()));
        // SDK가 첫 기한을 준비한 뒤 실제 열 프레임을 공개한다.
        for (int i = 0; i < 11; i++) scene.Tick();
        var before = scene.Movies.Snapshot(); Assert.Equal(10ul, before.Displayed); Assert.Equal(9u, before.BufferFrame); Assert.False(before.PcmReady); Assert.Equal(0ul, before.PcmBytes);
        byte[] pixels = Enumerable.Repeat((byte)0x5a, 1024 * 768).ToArray(); var clip = new GumpDrawState(); GumpDraw.SetGumpDrawClip(clip, new(0, 0, 1024, 768)); var target = new GumpPixelTarget(pixels, 1024, 768, clip);
        Assert.True(scene.Tree.ExternalDrawing.TryDraw(token, target, new(), null!)); ReadOnlySpan<byte> expected = scene.Movies.CurrentPixels.Span;
        // 중앙192/224에서640×320의 모든 원시 색 번호와 바깥 검정을 비교한다.
        for (int y = 0; y < 320; y++) Assert.True(expected.Slice(y * 640, 640).SequenceEqual(pixels.AsSpan((y + 224) * 1024 + 192, 640)));
        Assert.Equal(0, pixels[0]); Assert.Equal(0, pixels[^1]); Assert.Equal(1, scene.Applied);
        Assert.Equal(1u, scene.Tree.Input.Route(0x1b, 0, 0) != 0 ? 1u : 0); Assert.True(scene.Movies.Active); Assert.Equal(0, scene.Updates); Assert.Equal(0, scene.Pauses); Assert.Equal(0, scene.Mutes); Assert.True(scene.Visible); Assert.False(scene.SoundClosed);
        scene.Tree.Lifetime.Cleanup(); Assert.False(scene.Movies.Active); Assert.Equal(0, scene.Movies.Snapshot().Nodes); Assert.Equal(0u, scene.Tree.Create.Collection.OverrideHead); Assert.Equal(0u, scene.Tree.LifeState.CurrentDialog);
    }
    /// <summary>원문 마지막 비교는 마지막 준비 프레임 앞에서 종료하고 scalar 전 singleton을 유지한다.</summary>
    [Fact]
    public void NaturalEndKeepsSingletonUntilScalarAndAllowsReplay()
    {
        using var scene = new Scene(); Assert.True(scene.Movies.Open(Media()));
        // 실제1,890프레임 파일의 한 순회를 원문 SDK 판단으로 진행한다.
        for (int i = 0; i < 1891; i++) scene.Tick();
        var ended = scene.Movies.Snapshot(); Assert.True(scene.Movies.Active); Assert.Equal(1889ul, ended.Displayed); Assert.Equal(1889u, ended.Frame); Assert.Equal(0, scene.Updates); Assert.Equal(0, scene.Pauses);
        Assert.True(scene.Movies.Open(Media())); uint next = scene.Movies.Snapshot().Current; scene.Tree.Lifetime.Cleanup(); Assert.Equal(next, scene.Movies.Snapshot().Current); Assert.True(scene.Movies.Active); Assert.Equal(1, scene.Updates);
        scene.Movies.Close(); Assert.False(scene.Movies.Active); Assert.Equal(0, scene.Updates); Assert.Equal(0, scene.Pauses); Assert.Equal(2ul, scene.Movies.Snapshot().Closed);
    }
    /// <summary>noAudio는 실제 장치/커서를 합성하지 않으며0BYTE/반복 Stop/Dispose를 유지한다.</summary>
    [Fact]
    public void DisabledPcmOwnsNoOsDeviceOrPendingHeader()
    {
        using var pcm = new WindowsMoviePcmOutput(false, true); var formats = Enumerable.Repeat(new SmackerAudioInfo(true, 2, 16, 22050), 7).ToArray(); pcm.Prepare(formats); pcm.Submit(0, formats[0], new byte[128], 1.5);
        Assert.False(pcm.Ready); Assert.Null(pcm.ElapsedSeconds()); Assert.Equal(0ul, pcm.SubmittedBytes); Assert.Equal(0, pcm.PendingBlocks); pcm.Stop(); pcm.Stop();
        Assert.Throws<ArgumentOutOfRangeException>(() => pcm.Submit(7, formats[0], [], 0)); pcm.Dispose(); Assert.Throws<ObjectDisposedException>(() => pcm.Prepare(formats));
    }
}
