using Netstorm.Client.Display;
using Netstorm.Client.Input;
using Netstorm.Tests;

// 원문 두 이름의 명령값과 분류를 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>cpppj/src/client/PresentationCommandInput.cpp의 이름·분류를 검사한다.</summary>
public sealed class PresentationCommandInputTests
{
    /// <summary>두 원문 이름의 실제 명령값만 조회한다.</summary>
    /// <param name="name">조회할 이름이다.</param>
    /// <param name="expected">같은 명령 ID다.</param>
    [Theory]
    [InlineData("changefontface", 0x0200001bu)]
    [InlineData("ChangeFontFace", 0x0200001bu)]
    [InlineData("changesoundquality", 0x020000ddu)]
    [InlineData("ChangeSoundQuality", 0x020000ddu)]
    [InlineData("changefontface\0extra", 0x0200001bu)]
    [InlineData("change", 0xffffffffu)]
    [InlineData("unknown", 0xffffffffu)]
    public void ScriptCodeResolves(string name, uint expected)
    {
        Assert.Equal(expected, PresentationCommandInput.PresentationCommandScriptCode(name));
    }

    /// <summary>정확한 일반 명령 DWORD 두 개를 구별한다.</summary>
    /// <param name="code">검사할 명령값이다.</param>
    /// <param name="expected">분류 결과다.</param>
    [Theory]
    [InlineData(0x0200001bu, true)]
    [InlineData(0x020000ddu, true)]
    [InlineData(0x0200001bu | 0x20000000u, false)]
    [InlineData(0x1bu, false)]
    [InlineData(0x02000029u, false)]
    public void ClassificationIsExact(uint code, bool expected)
    {
        Assert.Equal(expected, PresentationCommandInput.IsPresentationCommand(code));
    }

    /// <summary>같은 장기 글꼴·음질 장치 묶음이다.</summary>
    private sealed class Scene
    {
        /// <summary>실제 호출 기록이다.</summary>
        public readonly List<string> Calls = [];

        /// <summary>조회할 글꼴 얼굴이다.</summary>
        public string? Face = "Arial";

        /// <summary>현재 화면 크기다.</summary>
        public int Width = 1024, Height = 768;

        /// <summary>현재 글꼴 이름이다.</summary>
        public string Current = "Arial";

        /// <summary>실제 갈고리 묶음을 만든다.</summary>
        public PresentationCommandHooks Hooks() => new()
        {
            FontFace = index => { Calls.Add($"face:{index}"); return Face; },
            RebuildFonts = face => Calls.Add($"rebuild:{face}"),
            Height = () => { Calls.Add("height"); return Height; },
            Width = () => { Calls.Add("width"); return Width; },
            Invalidate = (x, y, w, h, flags) => Calls.Add($"invalidate:{x},{y},{w},{h},{flags}"),
            CurrentFontFace = () => { Calls.Add("current"); return Current; },
            Set = (key, value) => Calls.Add($"set:{key},{value}"),
            CloseSound = () => Calls.Add("close"),
            Config = text => Calls.Add($"config:{text}"),
            Sound = (name, a, b, c, d, e) => Calls.Add($"sound:{name},{a},{b},{c},{d},{e}"),
        };
    }

    /// <summary>다른 명령은 장치를 읽지 않고 거짓이다.</summary>
    [Fact]
    public void OtherCommandIsNotConsumed()
    {
        var scene = new Scene();
        Assert.False(PresentationCommandInput.DispatchPresentationCommandInput(new InputEvent(0x02000029u, 0, 5), scene.Hooks()));
        Assert.Empty(scene.Calls);
    }

    /// <summary>뗌은 소비만 하고 장치를 읽지 않는다.</summary>
    [Fact]
    public void ReleaseIsConsumedWithoutReadingHooks()
    {
        var scene = new Scene();
        Assert.True(PresentationCommandInput.DispatchPresentationCommandInput(new InputEvent(0x0200001bu | InputCode.Release, 0, 5), scene.Hooks()));
        Assert.True(PresentationCommandInput.DispatchPresentationCommandInput(new InputEvent(0x020000ddu | InputCode.Release, 0, 5), scene.Hooks()));
        Assert.Empty(scene.Calls);
    }

    /// <summary>글꼴 분기는 조회·재생성·H/W·무효화·현재·설정 순서다.</summary>
    [Fact]
    public void FontFaceFollowsOriginalOrder()
    {
        var scene = new Scene { Face = "Galmuri", Width = 800, Height = 600, Current = "Galmuri" };
        Assert.True(PresentationCommandInput.DispatchPresentationCommandInput(new InputEvent(0x0200001bu, 0, 3), scene.Hooks()));
        Assert.Equal(["face:3", "rebuild:Galmuri", "height", "width", "invalidate:0,0,800,600,0", "current", "set:fontFaceName,Galmuri"], scene.Calls);
    }

    /// <summary>음질 분기는 종료·설정·음향 순서다.</summary>
    /// <param name="level">입력 Y 값이다.</param>
    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    [InlineData(-1)]
    public void SoundQualityFollowsOriginalOrder(int level)
    {
        var scene = new Scene();
        Assert.True(PresentationCommandInput.DispatchPresentationCommandInput(new InputEvent(0x020000ddu, 0, level), scene.Hooks()));
        Assert.Equal(["close", $"config:soundQuality={level}", "sound:priestmove.wav,0,0,0,0,0"], scene.Calls);
    }

    /// <summary>미연결 경계는 도달한 분기에서 거부한다.</summary>
    [Fact]
    public void MissingHookThrows()
    {
        Assert.Throws<InvalidOperationException>(() => PresentationCommandInput.DispatchPresentationCommandInput(new InputEvent(0x0200001bu, 0, 0), new PresentationCommandHooks()));
        Assert.Throws<InvalidOperationException>(() => PresentationCommandInput.DispatchPresentationCommandInput(new InputEvent(0x020000ddu, 0, 0), new PresentationCommandHooks()));
    }

    /// <summary>표시 캐시를 먼저 비우고 같은 저장소를 새 얼굴로 다시 읽는다.</summary>
    [Fact]
    public void RebuildClearsRendererAndFonts()
    {
        BitmapFont font = GumpFontFixture.PixelFont();
        var fonts = new FontStore(_ => null, "Old", (_, _, _, _) => font);
        var renderer = new Renderer(640, 480);
        PresentationCommandInput.RebuildPresentationFonts(fonts, renderer, "Galmuri");
        Assert.Equal("Galmuri", fonts.CurrentFace);
        Assert.Equal("d/!Galmuri.normal.14.700.chfnt", fonts.CachePath(0));
    }

    /// <summary>미연결 저장소·표시기는 요구 시점에 거부한다.</summary>
    [Fact]
    public void MissingRebuildTargetThrows()
    {
        BitmapFont font = GumpFontFixture.PixelFont();
        var fonts = new FontStore(_ => null, "Old", (_, _, _, _) => font);
        var renderer = new Renderer(640, 480);
        Assert.Throws<ArgumentNullException>(() => PresentationCommandInput.RebuildPresentationFonts(null!, renderer, "X"));
        Assert.Throws<ArgumentNullException>(() => PresentationCommandInput.RebuildPresentationFonts(fonts, null!, "X"));
    }
}
