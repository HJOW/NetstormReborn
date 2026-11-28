using Netstorm.Client;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Core.Original;

// 실제 공통 트리의 GIF 입력/출력/등록과 다른 파생의 수명 보존을 검증한다.
namespace Netstorm.Tests;

/// <summary>실제 노드·원시 이미지·가상 입력·일시 픽셀 문맥의 결합을 확인한다.</summary>
public sealed class HostBackgroundGifsTests
{
    /// <summary>실제 공통 UI와 명시 파일 경계만 구성하는 검사 소유자다.</summary>
    private sealed class Scene : IDisposable
    {
        /// <summary>원문 공통 노드/등록/입력/수명이다.</summary>
        public GumpButtonTree Tree { get; }
        /// <summary>같은 파생 GIF 소유자다.</summary>
        public HostBackgroundGifs Gifs { get; }
        /// <summary>원시 입력 고리다.</summary>
        public InputQueue Input { get; } = new();
        /// <summary>실제 선택된 파일 로드 순서다.</summary>
        public List<string> Loads { get; } = [];
        /// <summary>명시 decoder 실패 경계다.</summary>
        public bool Fail { get; set; }
        /// <summary>원시 큐 예약 뒤 실행할 재진입 관측이다.</summary>
        public Action? OnDispatch { get; set; }
        /// <summary>같은 실제 공장/설정과 두 픽셀의 명시 이미지를 만든다.</summary>
        public Scene()
        {
            var fixture = new GumpFontFixture("gumptext");
            Tree = new(640, 480, GumpBackgroundTestAssets.Assets(), 82, 0, new(9, 243, 57), fixture.Fonts,
                new() { Now = () => 1, Poll = _ => new(InputCode.Release, 0, 0), Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0 });
            var config = new ConfigInterface(_ => null); config.Set("BackgroundGifSpec", "d/{local.1}.gif");
            Gifs = new(Tree, config, path => !path.Contains("missing", StringComparison.Ordinal),
                (string path, ref int width, ref int height) => { Loads.Add(path); width = 2; height = 1; if (Fail) throw new InvalidDataException("명시 Decode 실패"); return new() { Width = 2, Height = 1, Indices = [0, 37], Opacity = [0, 0] }; },
                (_, _, _, _) => 0, (code, first, second) => { Input.Push(code, unchecked((int)first), unchecked((int)second)); OnDispatch?.Invoke(); });
        }
        /// <summary>현재 GIF만 먼저 반납하고 다른 파생을 유지한다.</summary>
        public void Dispose() => Gifs.Dispose();
    }
    /// <summary>실제 파생 주소·등록/치수·파일 부재의 기존 bitmap 반납과 새 소유권을 확인한다.</summary>
    [Fact]
    public void SameNodeOwnsRefreshAndMissingFileReleasesOnlyItsBitmap()
    {
        using var scene = new Scene(); uint token = scene.Gifs.Create("one"); var node = scene.Gifs.Node(token)!;
        Assert.Same(node, scene.Tree.Node(token)); Assert.Equal(2, node.BaseWidth); Assert.Equal(1, node.BaseHeight); Assert.Equal(1, scene.Gifs.ImageCount); Assert.Equal(new byte[] { 0, 37 }, scene.Gifs.Bitmap(node.Bitmap).Indices); uint old = node.Bitmap;
        scene.Gifs.Backend.Refresh(token, "missing"); Assert.Equal(0u, node.Bitmap); Assert.Equal(0, node.BaseWidth); Assert.Equal(0, scene.Gifs.ImageCount); Assert.Single(scene.Loads);
        scene.Gifs.Backend.Refresh(token, "two"); Assert.Equal(1, scene.Gifs.ImageCount); Assert.NotEqual(old, node.Bitmap); Assert.Equal(2, scene.Loads.Count);
    }
    /// <summary>원시 Draw는 투명도/배율을 적용하지 않고 현재 clip·행 guard와 실제 base 치수를 쓴다.</summary>
    [Fact]
    public void ExternalDrawUsesRawIndicesAndCurrentClipWithoutScaling()
    {
        using var scene = new Scene(); uint token = scene.Gifs.Create("one"); var node = scene.Gifs.Node(token)!; node.Scale = 2; node.Width = 4; scene.Tree.Tree.Attach(token, 2, 1, scene.Tree.Create.Entries[0], 0);
        byte[] pixels = Enumerable.Repeat((byte)0x5a, 8 * 3).ToArray(); var clip = new GumpDrawState(); GumpDraw.SetGumpDrawClip(clip, new(0, 0, 6, 3)); var target = new GumpPixelTarget(pixels, 8, 3, clip);
        Assert.True(scene.Tree.ExternalDrawing.TryDraw(token, target, new(), null!)); Assert.Equal(0, pixels[10]); Assert.Equal(37, pixels[11]); Assert.Equal(0x5a, pixels[12]); Assert.All(pixels[..10], value => Assert.Equal(0x5a, value)); Assert.All(pixels[12..], value => Assert.Equal(0x5a, value));
        GumpDraw.SetGumpDrawClip(clip, new(3, 1, 4, 2)); pixels.AsSpan().Fill(0x5a); scene.Tree.ExternalDrawing.TryDraw(token, target, new(), null!); Assert.Equal(0x5a, pixels[10]); Assert.Equal(37, pixels[11]);
        Assert.Throws<InvalidOperationException>(() => scene.Gifs.Backend.Draw(token));
    }
    /// <summary>현재 가상 입력이 정규화 없는 세 DWORD를 고리에 넣고 동기 삭제 뒤 노드를 다시 읽지 않는다.</summary>
    [Fact]
    public void ActualVirtualInputQueuesRawArgumentsBeforeReentrantDestruction()
    {
        using var scene = new Scene(); uint token = scene.Gifs.Create("one"); scene.Gifs.Backend.SetEvent(token, 0x810000c4, 0x89abcdef, 0xfedcba98);
        scene.OnDispatch = () => { scene.Tree.Lifetime.Kill(token); scene.Tree.Lifetime.Cleanup(); };
        Assert.Equal(1u, scene.Tree.InputHooks.Handle!(token, 27, 0, 0)); Assert.Null(scene.Tree.Node(token)); Assert.Equal(0, scene.Gifs.ImageCount);
        Assert.Equal(new InputEvent(0x810000c4, unchecked((int)0x89abcdef), unchecked((int)0xfedcba98)), scene.Input.Pop(false));
    }
    /// <summary>생성 전 할당과 미부착 등록 창도 반납하고 다른 실제 파생/출력 등록은 유지한다.</summary>
    [Fact]
    public void CloseReleasesItsRegisteredAndUnconstructedNodesOnly()
    {
        using var scene = new Scene(); uint other = scene.Tree.AllocateNode(new GumpCreateNode()); scene.Tree.Factory.Construct(other, 9, 1, 1, 1);
        uint unbuilt = scene.Gifs.Allocate(), made = scene.Gifs.Create("one"); scene.Gifs.Close();
        Assert.Null(scene.Tree.Node(unbuilt)); Assert.Null(scene.Tree.Node(made)); Assert.NotNull(scene.Tree.Node(other)); Assert.Equal(0, scene.Gifs.ImageCount);
        scene.Gifs.Close(); Assert.NotNull(scene.Tree.Node(other));
    }
    /// <summary>현재 load 실패는 이전 bitmap 반납을 되돌리지 않고 앞선 geometry를 보존한다.</summary>
    [Fact]
    public void FailedRefreshPreservesPrefixWithoutRestoringOldImage()
    {
        using var scene = new Scene(); uint token = scene.Gifs.Create("one"); var node = scene.Gifs.Node(token)!; scene.Fail = true;
        Assert.Throws<InvalidDataException>(() => scene.Gifs.Backend.Refresh(token, "two")); Assert.Equal(0u, node.Bitmap); Assert.Equal(0, scene.Gifs.ImageCount); Assert.Equal(2, node.BaseWidth); Assert.Equal(1, node.BaseHeight);
    }
}
