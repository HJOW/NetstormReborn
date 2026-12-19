using Netstorm.Assets;
using Netstorm.Client.Display;
using Netstorm.Client.Host;

// 실제 Screen/FILE 이미지의 반납·부분 실패와 CPP의 큰 화면 front 경계를 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>타이틀의 독립 이미지 owner와 실제 논리 표면의 접합 회귀다.</summary>
public sealed class HostTitleBitmapsTests
{
    /// <summary>작은 서로 다른 명시 입력의 실제 GIF FILE을 소유한다.</summary>
    private sealed class Scene : IDisposable
    {
        /// <summary>검사마다 다른 사용자 임시 루트다.</summary>
        private readonly string _root = Path.Combine(Path.GetTempPath(), "Netstorm-title-host-1250-" + Guid.NewGuid().ToString("N"));
        /// <summary>실제 현재 화면이며 작은 그림보다 크다.</summary>
        public Screen Screen { get; } = new(8, 6);
        /// <summary>실제 설치 선택 파일 장치다.</summary>
        public GameFileSystem Files { get; }
        /// <summary>입력은 현재 대기 위치에서만 소비한다.</summary>
        public uint Input;
        /// <summary>명시 검사 시각이며 제품 고정 시각을 바꾸지 않는다.</summary>
        private double _wall;
        /// <summary>원문 game 쓰기를 관측한다.</summary>
        public double Game;
        /// <summary>실제 화면 출력 callback 관측이다.</summary>
        public int Displays;
        /// <summary>현재 pump에서만 실행하는 검사 callback이다.</summary>
        public Action? Pump;
        /// <summary>선택된 마지막 적재의 부분 실패다.</summary>
        public bool FailLast;
        /// <summary>실제 팔레트 경로/clear를 관측한다.</summary>
        public List<string> Palettes { get; } = [];
        /// <summary>같은 실제 이미지·Screen owner다.</summary>
        public HostTitleBitmaps Title { get; }
        /// <summary>세 실제 FILE을 만든 뒤 원문의 장치 경계를 조립한다.</summary>
        public Scene()
        {
            Directory.CreateDirectory(Path.Combine(_root, "d"));
            // 명시 두 픽셀은 원시 출력 및 중앙 여백의 기대값이다.
            foreach (string literal in new[] { "title0.gif", "title6.gif", "title7.gif" }) File.WriteAllBytes(Path.Combine(_root, "d", literal), GifFileReadTests.Input(2, 1, literal == "title0.gif" ? (byte)1 : literal == "title6.gif" ? (byte)2 : (byte)3));
            Files = GameFileSystem.Open(_root); Assert.True(Screen.SetMode(0));
            Title = new(Screen, Files.FileNameOwner, Load, (path, clear) => { Assert.Equal(1u, clear); Palettes.Add(path); }, new()
            {
                Pump = () => Pump?.Invoke(), Input = () => Input, Game = () => 123.5,
                Wall = () => { double value = _wall; _wall += 1.25; return value; }, SetGameSeconds = value => Game = value, Display = () => ++Displays,
            });
        }
        /// <summary>같은 실제 FILE 장치로 읽고 선택된 세 번째 적재에서만 실패한다.</summary>
        private Netstorm.Client.Display.IndexedImage Load(string path, ref int width, ref int height)
        {
            if (FailLast && path.EndsWith("title7.gif", StringComparison.Ordinal)) throw new IOException("선택된 title7 중단");
            return GifFileRead.ReadImage(Files, path, ref width, ref height, () => new WindowsBaseFileDevice());
        }
        /// <summary>같은 이미지부터 반납하고 이 검사의 명시 임시 루트만 제거한다.</summary>
        public void Dispose() { Title.Dispose(); Directory.Delete(_root, true); }
    }
    /// <summary>정상 완료의 실제 이미지0/깊이0과 stale 표/팔레트/게임 쓰기를 확인한다.</summary>
    [Fact]
    public void NormalLifetimeReleasesImagesButPreservesSlots()
    {
        using var scene = new Scene(); scene.Title.Run(); Assert.False(scene.Title.Active); Assert.Equal(0, scene.Title.ImageCount); Assert.Equal(7, scene.Title.Current);
        Assert.Equal(123.5, scene.Game); Assert.Equal(4, scene.Displays); Assert.Equal(new[] { ".\\d\\title00.col", ".\\d\\title06.col" }, scene.Palettes);
        Assert.Equal(new uint[] { 0x73000000, 0, 0, 0, 0, 0, 0x73000001, 0x73000002 }, scene.Title.Bitmaps.ToArray()); Assert.All(scene.Screen.Pixels.ToArray(), pixel => Assert.Equal(0, pixel));
    }
    /// <summary>그림보다 큰 실제 화면의 paint는 완성된 중앙 그림/여백을 그대로 재출력한다.</summary>
    [Fact]
    public void LargeFrontRedrawPreservesActualCenteredPixels()
    {
        using var scene = new Scene(); bool painted = false;
        scene.Pump = () =>
        {
            if (painted || scene.Title.Current != 6) return; painted = true; byte[] before = scene.Screen.Pixels.ToArray();
            Assert.Equal(2, before[3 * scene.Screen.Pitch + 3]); Assert.Equal(2, before[3 * scene.Screen.Pitch + 4]); Assert.Equal(0, before[0]);
            scene.Title.Redraw(); Assert.Equal(before, scene.Screen.Pixels.ToArray());
        };
        scene.Title.Run(); Assert.True(painted); Assert.Equal(1u, scene.Title.Redraws); Assert.Equal(5, scene.Displays); Assert.Equal(0, scene.Title.ImageCount);
    }
    /// <summary>마지막 적재 실패는 이전 두 이미지/번호/깊이를 남기며 Dispose만 실제 할당을 회수한다.</summary>
    [Fact]
    public void LoadFailureRetainsPrefixUntilHostDisposal()
    {
        using var scene = new Scene(); scene.FailLast = true; Assert.Throws<IOException>(scene.Title.Run); Assert.True(scene.Title.Active); Assert.Equal(2, scene.Title.ImageCount); Assert.Equal(0, scene.Title.Current);
        Assert.Equal(0u, scene.Title.Bitmaps.Span[7]); Assert.Equal(1, scene.Displays); scene.Title.Dispose(); Assert.Equal(0, scene.Title.ImageCount); Assert.True(scene.Title.Active); Assert.Throws<ObjectDisposedException>(scene.Title.Run);
    }
    /// <summary>표시 중인 타이틀의 대기에서 입력이 오면 다음 그림을 건너뛰고 이미지를 모두 반납한 뒤 정상 복귀한다.</summary>
    /// <remarks>2026-12-19 2.295에서 DN-CLOCK-1a의 입력 중단 갈래로 추가했다. 그림 0·6·7 각각의 대기에서 확인한다.</remarks>
    [Theory]
    [InlineData(0, 2)]
    [InlineData(6, 3)]
    [InlineData(7, 4)]
    public void InputDuringWaitStopsAndReleasesImages(int current, int displays)
    {
        using var scene = new Scene();
        scene.Pump = () => { if (scene.Title.Current == current) scene.Input = 65; };
        scene.Title.Run();
        Assert.False(scene.Title.Active);
        Assert.Equal(0, scene.Title.ImageCount);
        Assert.Equal(current, scene.Title.Current);
        // 지금까지의 그림 출력 뒤 마지막 검정 출력 한 번이다.
        Assert.Equal(displays, scene.Displays);
        Assert.All(scene.Screen.Pixels.ToArray(), pixel => Assert.Equal(0, pixel));
    }
    /// <summary>최초 입력 중단은 파일/시계/그림을 앞당기지 않고 실제 검정 출력만 수행한다.</summary>
    [Fact]
    public void InitialInputSkipsFileAllocationAndGameWrite()
    {
        using var scene = new Scene(); scene.Input = 65; scene.Title.Run(); Assert.False(scene.Title.Active); Assert.Equal(0, scene.Title.ImageCount); Assert.Equal(-1, scene.Title.Current);
        Assert.Equal(0, scene.Game); Assert.Empty(scene.Palettes); Assert.Equal(1, scene.Displays); Assert.All(scene.Title.Bitmaps.ToArray(), token => Assert.Equal(0u, token));
    }
}
