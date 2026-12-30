using Netstorm.Client.Display;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 RawRendererPreludeTests, Scene 형식이 있다.
namespace Netstorm.Client.Tests;

// 화면 flags/override/구름 행 스캔과 전체 dirty 준비 순서를 대조한다.
// 2026-11-26 1.067에서 R5-2d2용으로 추가했다.
public sealed class RawRendererPreludeTests
{
    /// <summary>HUD 배치 시험에 필요한 Gump 트리, 메뉴 상태, 도크 전역을 담는 장면이다.</summary>
    private sealed class Scene
    {
        /// <summary>1024x768 화면과 카메라 값을 담은 렌더러 준비 장면을 만든다.</summary>
        public Scene()
        {
            WidthBox = [1024]; HeightBox = [768]; InitialBox = [768]; CameraYBox = [100];
            LeftBox = [0]; TopBox = [0]; RightBox = [64]; BottomBox = [64];
            Globals = new RendererPreludeGlobals
            {
                Width = new(WidthBox, 0), Height = new(HeightBox, 0), InitialHeight = new(InitialBox, 0),
                CameraY = new(CameraYBox, 0),
                Left = new(LeftBox, 0), Top = new(TopBox, 0), Right = new(RightBox, 0), Bottom = new(BottomBox, 0),
            };
        }

        /// <summary>화면 너비를 담는 참조용 1칸 배열이다.</summary>
        public int[] WidthBox { get; }
        /// <summary>화면 높이를 담는 참조용 1칸 배열이다.</summary>
        public int[] HeightBox { get; }
        /// <summary>초기 높이를 담는 참조용 1칸 배열이다.</summary>
        public int[] InitialBox { get; }
        /// <summary>카메라 Y 위치를 담는 참조용 1칸 배열이다.</summary>
        public int[] CameraYBox { get; }
        /// <summary>보이는 영역의 왼쪽 경계를 담는 1칸 배열이다.</summary>
        public int[] LeftBox { get; }
        /// <summary>보이는 영역의 위쪽 경계를 담는 1칸 배열이다.</summary>
        public int[] TopBox { get; }
        /// <summary>보이는 영역의 오른쪽 경계를 담는 1칸 배열이다.</summary>
        public int[] RightBox { get; }
        /// <summary>보이는 영역의 아래쪽 경계를 담는 1칸 배열이다.</summary>
        public int[] BottomBox { get; }
        /// <summary>위 배열들을 묶어 렌더러에 넘기는 전역 상태다.</summary>
        public RendererPreludeGlobals Globals { get; }
    }

    /// <summary>모드가 바뀌면 구름 dirty를 표시하고 이전 모드를 갱신한다.</summary>
    [Fact]
    public void ModeChangeQueuesFull()
    {
        var scene = new Scene();
        var calls = new List<string>();
        var state = new RendererPreludeState(new uint[19]);
        var hooks = new RendererPreludeHooks
        {
            MarkCloudDirty = () => calls.Add("M"),
            QueueCloudDirty = rect => calls.Add($"Q{rect.Left},{rect.Top},{rect.Right},{rect.Bottom}"),
            OverrideActive = () => 1,
        };
        scene.Globals.Mode = 1;
        RawRendererPrelude.PrepareRendererFrame(state, scene.Globals, hooks);
        Assert.Equal(["M", "Q0,0,1024,768"], calls);
        Assert.Equal(1u, state.Scan[18]);
        Assert.Equal(0u, state.DrawCounter);
    }

    /// <summary>세계 요청은 전체를 표시하고 마지막에 전체 dirty를 추가한다.</summary>
    [Fact]
    public void ForceRedrawInvalidatesFull()
    {
        var scene = new Scene();
        var calls = new List<string>();
        var state = new RendererPreludeState(new uint[19]);
        var hooks = new RendererPreludeHooks
        {
            MarkCloudDirty = () => calls.Add("M"),
            QueueCloudDirty = rect => calls.Add($"Q{rect.Right}"),
            OverrideActive = () => 1,
            ClearDirty = () => calls.Add("C"),
            Invalidate = (rect, flags) => calls.Add($"I{rect.Right},{flags}"),
        };
        scene.Globals.Mode = 0;
        scene.Globals.Force = 2;
        state.DirtyCount = 9;
        RawRendererPrelude.PrepareRendererFrame(state, scene.Globals, hooks);
        Assert.Equal(["M", "Q1024", "C", "I1024,0"], calls);
        Assert.Equal(0u, state.DirtyCount);
        Assert.Equal(0u, state.DrawCounter);
    }

    /// <summary>구름 행 스캔은 현재 30행 구간의 첫 dirty에서 멈춘다.</summary>
    [Fact]
    public void CloudRowScanInvalidatesFirstDirty()
    {
        var scene = new Scene();
        var calls = new List<string>();
        var scan = new uint[19];
        scan[17] = 1;
        scan[18] = 40;
        scan[0] = 0;
        scan[1] = 100;
        var state = new RendererPreludeState(scan);
        var hooks = new RendererPreludeHooks
        {
            MarkCloudDirty = () => calls.Add("M"),
            QueueCloudDirty = rect => calls.Add("Q"),
            OverrideActive = () => 0,
            UpdateClouds = () => calls.Add("U"),
            RowDirty = (row, cameraY) => { calls.Add($"R{row},{cameraY}"); return (uint)(row == 100 ? 1 : 0); },
            Invalidate = (rect, flags) => calls.Add($"I{rect.Top},{rect.Bottom}"),
        };
        scene.Globals.Mode = 40;
        RawRendererPrelude.PrepareRendererFrame(state, scene.Globals, hooks);
        Assert.Equal(["U", "R100,100", "I64,64", "M"], calls);
        Assert.Equal(1u, scan[0]);
        Assert.Equal(0u, state.DrawCounter);
    }

    /// <summary>비DIB 전체화면 시차는 별도 배경 dirty를 처리한다.</summary>
    [Fact]
    public void ParallaxFullscreenRefreshesBackground()
    {
        var scene = new Scene();
        var calls = new List<string>();
        var state = new RendererPreludeState(new uint[19]);
        state.Scan[18] = 25;
        var hooks = new RendererPreludeHooks
        {
            MarkCloudDirty = () => calls.Add("M"),
            QueueCloudDirty = rect => calls.Add("Q"),
            OverrideActive = () => 0,
            InvalidateBackground = () => calls.Add("B"),
        };
        scene.Globals.Mode = 25;
        RawRendererPrelude.PrepareRendererFrame(state, scene.Globals, hooks);
        Assert.Equal(["M", "B"], calls);
        Assert.Equal(1u, state.BackgroundRedraw);
    }

    /// <summary>override가 있으면 구름 블록을 건너뛴다.</summary>
    [Fact]
    public void OverrideSkipsCloudBlock()
    {
        var scene = new Scene();
        var state = new RendererPreludeState(new uint[19]);
        state.Scan[18] = 40;
        var hooks = new RendererPreludeHooks { OverrideActive = () => 3 };
        scene.Globals.Mode = 40;
        RawRendererPrelude.PrepareRendererFrame(state, scene.Globals, hooks);
        Assert.Equal(0u, state.DrawCounter);
        Assert.Equal(0u, state.BackgroundRedraw);
    }
}
