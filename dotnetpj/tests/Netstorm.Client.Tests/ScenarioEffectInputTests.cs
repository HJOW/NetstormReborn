using Netstorm.Client.Input;

// 원문 네 이름의 명령값과 분류를 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>cpppj/src/client/ScenarioEffectInput.cpp의 이름·분류를 검사한다.</summary>
public sealed class ScenarioEffectInputTests
{
    /// <summary>원문 등록 철자 네 개를 조회한다.</summary>
    /// <param name="name">조회할 이름이다.</param>
    /// <param name="expected">같은 명령 ID다.</param>
    [Theory]
    [InlineData("startsmoke", 0x02000035u)]
    [InlineData("StartSmoke", 0x02000035u)]
    [InlineData("lightning", 0x020000b6u)]
    [InlineData("LIGHTNING", 0x020000b6u)]
    [InlineData("createrandomguns", 0x020000f6u)]
    [InlineData("dumpsquids", 0x0200011bu)]
    [InlineData("DumpSquids", 0x0200011bu)]
    [InlineData("smoke", 0xffffffffu)]
    [InlineData("unknown", 0xffffffffu)]
    public void ScriptCodeResolves(string name, uint expected)
    {
        Assert.Equal(expected, ScenarioEffectInput.ScenarioEffectScriptCode(name));
    }

    /// <summary>플래그를 제외하고 네 코드를 분류한다.</summary>
    /// <param name="command">검사할 명령값이다.</param>
    /// <param name="expected">분류 결과다.</param>
    [Theory]
    [InlineData(0x02000035u, true)]
    [InlineData(0x020000b6u, true)]
    [InlineData(0x020000f6u, true)]
    [InlineData(0x0200011bu, true)]
    [InlineData(0x02000035u | 0x20000000u, true)]
    [InlineData(0x35u, false)]
    [InlineData(0x02000049u, false)]
    public void ClassificationMasksFlags(uint command, bool expected)
    {
        Assert.Equal(expected, ScenarioEffectInput.IsScenarioEffectCommand(command));
    }

    /// <summary>같은 장기 표시 장치 묶음이다.</summary>
    private sealed class Scene
    {
        /// <summary>실제 호출 기록이다.</summary>
        public readonly List<string> Calls = [];

        /// <summary>현재 화면 폭이다.</summary>
        public int Width = 1024;

        /// <summary>현재 기술 부모다.</summary>
        public uint Technology = 7;

        /// <summary>실제 갈고리 묶음을 만든다.</summary>
        public ScenarioEffectInputHooks Hooks() => new()
        {
            Smoke = (parent, dx, dy) => Calls.Add($"smoke:{parent},{dx},{dy}"),
            Width = () => { Calls.Add("width"); return Width; },
            Technology = () => { Calls.Add("tech"); return Technology; },
            Lightning = (parent, start, end, life) => Calls.Add($"lightning:{parent},{start[0]},{start[1]},{end[0]},{end[1]},{life}"),
        };
    }

    /// <summary>다른 명령은 장치를 읽지 않고 거짓이다.</summary>
    [Fact]
    public void OtherCommandIsNotConsumed()
    {
        var scene = new Scene();
        Assert.False(ScenarioEffectInput.DispatchScenarioEffectInput(new InputEvent(0x02000049u, 0, 9), scene.Hooks()));
        Assert.Empty(scene.Calls);
    }

    /// <summary>뗌·제외 이름은 소비만 하고 장치를 읽지 않는다.</summary>
    /// <param name="code">입력 사건 코드다.</param>
    [Theory]
    [InlineData(0x02000035u | InputCode.Release)]
    [InlineData(0x020000b6u | InputCode.Release)]
    [InlineData(0x020000f6u)]
    [InlineData(0x0200011bu)]
    public void ReleaseOrExcludedIsConsumedWithoutHooks(uint code)
    {
        var scene = new Scene();
        Assert.True(ScenarioEffectInput.DispatchScenarioEffectInput(new InputEvent(code, 0, 9), scene.Hooks()));
        Assert.Empty(scene.Calls);
    }

    /// <summary>연기는 전체 DWORD를 그대로 전달한다.</summary>
    [Fact]
    public void SmokePassesFullDword()
    {
        var scene = new Scene();
        Assert.True(ScenarioEffectInput.DispatchScenarioEffectInput(new InputEvent(0x02000035u, 0, 70000), scene.Hooks()));
        Assert.Equal(["smoke:70000,0,0"], scene.Calls);
    }

    /// <summary>번개는 폭·기술 순서와 고정 좌표·수명을 보존한다.</summary>
    [Fact]
    public void LightningKeepsOrderAndGeometry()
    {
        var scene = new Scene { Width = 800, Technology = 5 };
        Assert.True(ScenarioEffectInput.DispatchScenarioEffectInput(new InputEvent(0x020000b6u, 0, 9), scene.Hooks()));
        Assert.Equal(["width", "tech", "lightning:5,0,60,800,60,20"], scene.Calls);
    }

    /// <summary>미연결 경계는 도달한 분기에서 거부한다.</summary>
    [Fact]
    public void MissingHookThrows()
    {
        Assert.Throws<InvalidOperationException>(() => ScenarioEffectInput.DispatchScenarioEffectInput(new InputEvent(0x02000035u, 0, 1), new ScenarioEffectInputHooks()));
        Assert.Throws<InvalidOperationException>(() => ScenarioEffectInput.DispatchScenarioEffectInput(new InputEvent(0x020000b6u, 0, 1), new ScenarioEffectInputHooks()));
    }
}
