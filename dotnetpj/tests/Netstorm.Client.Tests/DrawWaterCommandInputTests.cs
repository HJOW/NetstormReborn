using System.Buffers.Binary;
using Netstorm.Client.Display;
using Netstorm.Client.Input;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// DrawWater 일반 명령의 원문 이름표를 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>cpppj/src/client/DrawWater.cpp의 이름표를 검사한다.</summary>
public sealed class DrawWaterCommandInputTests
{
    /// <summary>실제 원문 이름표의 ASCII 비교다.</summary>
    /// <param name="name">조회할 이름이다.</param>
    /// <param name="expected">같은 명령 ID다.</param>
    [Theory]
    [InlineData("drawwater", 0x0200001au)]
    [InlineData("DrawWater", 0x0200001au)]
    [InlineData("DRAWWATER", 0x0200001au)]
    [InlineData("drawwater\0extra", 0x0200001au)]
    [InlineData("draw", 0xffffffffu)]
    [InlineData("unknown", 0xffffffffu)]
    public void ScriptCodeResolves(string name, uint expected)
    {
        Assert.Equal(expected, DrawWaterCommandInput.DrawWaterScriptCode(name));
    }

    /// <summary>다른 명령은 false로 돌린다.</summary>
    [Fact]
    public void OtherCommandIsNotConsumed()
    {
        uint enabled = 3, redraw = 5;
        Assert.False(DrawWaterCommandInput.DispatchDrawWater(new InputEvent(0x020000b7u, 0, 0), ref enabled, ref redraw));
        Assert.Equal(3u, enabled);
        Assert.Equal(5u, redraw);
    }

    /// <summary>뗌은 소비만 하고 뒤집지 않는다.</summary>
    [Fact]
    public void ReleaseIsConsumedWithoutToggling()
    {
        uint enabled = 0, redraw = 0;
        Assert.True(DrawWaterCommandInput.DispatchDrawWater(new InputEvent(0x0200001au | InputCode.Release, 0, 0), ref enabled, ref redraw));
        Assert.Equal(0u, enabled);
        Assert.Equal(0u, redraw);
    }

    /// <summary>현재 비영 전체 DWORD를 0으로 만들고 redraw를 먼저 쓴다.</summary>
    /// <param name="initial">시작 flag 값이다.</param>
    /// <param name="expected">뒤집힌 flag 값이다.</param>
    [Theory]
    [InlineData(0u, 1u)]
    [InlineData(1u, 0u)]
    [InlineData(7u, 0u)]
    public void PressTogglesAndMarksRedraw(uint initial, uint expected)
    {
        uint enabled = initial, redraw = 0;
        Assert.True(DrawWaterCommandInput.DispatchDrawWater(new InputEvent(0x0200001au, 0, 0), ref enabled, ref redraw));
        Assert.Equal(expected, enabled);
        Assert.Equal(1u, redraw);
    }

    /// <summary>같은 Renderer view·화면 크기로 가시영역을 계산한다.</summary>
    private static RawCameraViewState View(float x, float y, int cellX, int cellY)
    {
        var view = new RawCameraViewState();
        view.WorldBits[0] = BitConverter.SingleToUInt32Bits(x);
        view.WorldBits[1] = BitConverter.SingleToUInt32Bits(y);
        view.CellPixels[0] = cellX;
        view.CellPixels[1] = cellY;
        return view;
    }

    /// <summary>ftol 원점과 signed 나눗셈 몫을 더한다.</summary>
    [Fact]
    public void VisibleAreaAddsQuotients()
    {
        ScreenRect area = DrawWaterCommandInput.DrawWaterVisibleArea(View(10, 20, 16, 11), 640, 480);
        Assert.Equal(new ScreenRect(10, 20, 50, 63), area);
    }

    /// <summary>원문 IDIV 0 분모·최소값/-1을 거부한다.</summary>
    [Fact]
    public void VisibleAreaRejectsBadDivisor()
    {
        Assert.Throws<DivideByZeroException>(() => DrawWaterCommandInput.DrawWaterVisibleArea(View(0, 0, 0, 11), 640, 480));
        Assert.Throws<DivideByZeroException>(() => DrawWaterCommandInput.DrawWaterVisibleArea(View(0, 0, 16, -1), 640, int.MinValue));
    }

    /// <summary>네 변을 같은 절삭 규칙으로 바꾼다.</summary>
    [Fact]
    public void FinderAreaSnapsFourSides()
    {
        SquidSearchArea area = DrawWaterCommandInput.DrawWaterFinderArea(new ScreenRect(10, 20, 50, 63));
        Assert.Equal(new SquidSearchArea(10, 20, 50, 63), area);
    }

    /// <summary>먼저 줄이고 기록하는 세 겹 반복이다.</summary>
    [Fact]
    public void MarkerRectanglesShrinkThrice()
    {
        ScreenRect[] rectangles = DrawWaterCommandInput.PathMarkerRectangles((100, 200), (16, 11));
        Assert.Equal([new ScreenRect(85, 190, 99, 199), new ScreenRect(86, 191, 98, 198), new ScreenRect(87, 192, 97, 197)], rectangles);
    }

    /// <summary>감김은 부호 없는 DWORD 연산으로 보존한다.</summary>
    [Fact]
    public void MarkerRectanglesWrapBelowZero()
    {
        ScreenRect[] rectangles = DrawWaterCommandInput.PathMarkerRectangles((0, 0), (16, 11));
        Assert.Equal(new ScreenRect(-15, -10, -1, -1), rectangles[0]);
    }

    /// <summary>네 변을 같은 색 하위 바이트로 그린다.</summary>
    [Fact]
    public void RectangleDrawsFourSides()
    {
        var pixels = new byte[64];
        DrawWaterCommandInput.DrawWaterRectangle(pixels, 8, 8, new ScreenRect(0, 0, 8, 8), new ScreenRect(2, 2, 4, 4), 0x12345678u);
        Assert.Equal(0x78, pixels[2 + 2 * 8]);
        Assert.Equal(0x78, pixels[3 + 2 * 8]);
        Assert.Equal(0x78, pixels[2 + 3 * 8]);
        Assert.Equal(0x78, pixels[3 + 3 * 8]);
        Assert.Equal(0, pixels[0]);
        Assert.Equal(0, pixels[4 + 4 * 8]);
    }

    /// <summary>같은 장기 풀·해시·TYPE와 표시 장치 묶음이다.</summary>
    private sealed class DrawScene
    {
        /// <summary>같은 실제 10.78 풀이다.</summary>
        public readonly RawSidPool Pool = new(24000, false);

        /// <summary>같은 장기 해시다.</summary>
        public readonly RawSquidHash Hash = new();

        /// <summary>현재 TYPE 표다.</summary>
        public readonly List<OriginalTypeRecord> Types = [];

        /// <summary>실제 호출 기록이다.</summary>
        public readonly List<string> Calls = [];

        /// <summary>현재 Renderer view다.</summary>
        public readonly RawCameraViewState Renderer = new();

        /// <summary>현재 snapshot이다.</summary>
        public readonly RawCameraViewState Snapshot = new();

        /// <summary>256개 타입 등 물 그리기 시험에 필요한 장면을 만든다.</summary>
        public DrawScene()
        {
            // 타입 256개를 빈 레코드로 채운다.
            for (int index = 0; index < 256; index++)
            {
                Types.Add(new OriginalTypeRecord());
            }

            Renderer.WorldBits[0] = BitConverter.SingleToUInt32Bits(0);
            Renderer.WorldBits[1] = BitConverter.SingleToUInt32Bits(0);
            Renderer.CellPixels[0] = 16;
            Renderer.CellPixels[1] = 11;
            Snapshot.Pixels[0] = 0;
            Snapshot.Pixels[1] = 0;
            Snapshot.CellPixels[0] = 16;
            Snapshot.CellPixels[1] = 11;
        }

        /// <summary>같은 풀 슬롯에 객체를 두고 해시 체인에 연결한다.</summary>
        public void Put(int sid, float x, float y)
        {
            Assert.Equal(sid, Pool.Allocate(SidAllocation.Client));
            Span<byte> raw = Pool.AllocatedBytes(sid);
            raw.Clear();
            raw[10] = 0;
            BitConverter.GetBytes(x).CopyTo(raw[14..]);
            BitConverter.GetBytes(y).CopyTo(raw[18..]);
            ref ushort head = ref Hash.Bucket(0, x, y);
            BinaryPrimitives.WriteUInt16LittleEndian(raw[4..], head);
            head = unchecked((ushort)sid);
        }

        /// <summary>실제 표시 몸체를 만든다.</summary>
        public RawDrawWater Body() => new(Pool, Hash, Types);

        /// <summary>실제 갈고리 묶음을 만든다.</summary>
        public DrawWaterHooks Hooks() => new()
        {
            Clip = rectangle => Calls.Add($"clip:{rectangle.Left},{rectangle.Top},{rectangle.Right},{rectangle.Bottom}"),
            Rectangle = (rectangle, color) => Calls.Add($"rect:{rectangle.Left},{rectangle.Top},{rectangle.Right},{rectangle.Bottom},{color}"),
            Present = () => Calls.Add("present"),
        };
    }

    /// <summary>꺼져 있으면 finder·장치를 전혀 요구하지 않는다.</summary>
    [Fact]
    public void DisabledDrawSkipsAll()
    {
        var scene = new DrawScene();
        scene.Put(5, 10, 10);
        scene.Body().Draw(scene.Renderer, scene.Snapshot, 640, 480, 0, 7, scene.Hooks());
        Assert.Empty(scene.Calls);
    }

    /// <summary>후보가 없어도 전체 viewport 출력은 한 번 실행한다.</summary>
    [Fact]
    public void EmptyAreaPresentsOnce()
    {
        var scene = new DrawScene();
        scene.Body().Draw(scene.Renderer, scene.Snapshot, 640, 480, 1, 7, scene.Hooks());
        Assert.Equal(["present"], scene.Calls);
    }

    /// <summary>후보마다 clip·세 사각형·present 순서다.</summary>
    [Fact]
    public void CandidateDrawsThreeRectangles()
    {
        var scene = new DrawScene();
        scene.Put(5, 10, 10);
        scene.Body().Draw(scene.Renderer, scene.Snapshot, 640, 480, 1, 7, scene.Hooks());
        Assert.Equal(["clip:152,105,152,152", "rect:152,105,152,152,7", "rect:151,104,153,153,7", "rect:150,103,154,154,7", "present"], scene.Calls);
    }

    /// <summary>미연결 장치는 도달한 분기에서 거부한다.</summary>
    [Fact]
    public void MissingHookThrows()
    {
        var scene = new DrawScene();
        Assert.Throws<InvalidOperationException>(() => scene.Body().Draw(scene.Renderer, scene.Snapshot, 640, 480, 1, 7, new DrawWaterHooks()));
    }
}
