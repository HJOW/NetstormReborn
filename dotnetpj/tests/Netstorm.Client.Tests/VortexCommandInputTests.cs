using Netstorm.Client.Input;

// 보호 PE 이름표 네 개를 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>cpppj/src/client/VortexCommandInput.cpp의 이름표를 검사한다.</summary>
public sealed class VortexCommandInputTests
{
    /// <summary>원문 네 이름 이외에는 공통 조회를 계속한다.</summary>
    /// <param name="name">조회할 이름이다.</param>
    /// <param name="expected">같은 명령 ID다.</param>
    [Theory]
    [InlineData("wipeout", 0x0300006fu)]
    [InlineData("WipeOut", 0x0300006fu)]
    [InlineData("ascend", 0x0300007cu)]
    [InlineData("ASCEND", 0x0300007cu)]
    [InlineData("descend", 0x030000a7u)]
    [InlineData("viewmeta", 0x02000013u)]
    [InlineData("ViewMeta", 0x02000013u)]
    [InlineData("wipeout\0extra", 0x0300006fu)]
    [InlineData("wipe", 0xffffffffu)]
    [InlineData("unknown", 0xffffffffu)]
    public void ScriptCodeResolves(string name, uint expected)
    {
        Assert.Equal(expected, VortexCommandInput.VortexCommandScriptCode(name));
    }

    /// <summary>같은 장기 신전·하강 장치 묶음이다.</summary>
    private sealed class Scene
    {
        /// <summary>실제 호출 기록이다.</summary>
        public readonly List<string> Calls = [];

        /// <summary>현재 시작 서버 행 개수다.</summary>
        public int Servers = 3;

        /// <summary>실제 갈고리 묶음을 만든다.</summary>
        public ViewMetaInputHooks Hooks() => new()
        {
            ServerCount = () => { Calls.Add("count"); return Servers; },
            InvalidServer = () => Calls.Add("invalid"),
            Descend = region => Calls.Add($"descend:{region}"),
        };
    }

    /// <summary>신전 세 명령이 아니면 거짓이다.</summary>
    [Fact]
    public void OtherCommandIsNotConsumed()
    {
        Assert.False(VortexCommandInput.DispatchVortexCommandInput(new InputEvent(0x02000013u, 0, 9), (_, _, _) => Assert.Fail("호출 금지")));
        Assert.False(VortexCommandInput.DispatchVortexCommandInput(new InputEvent(0x02000049u, 0, 9), (_, _, _) => Assert.Fail("호출 금지")));
    }

    /// <summary>뗌은 소비만 하고 장치를 읽지 않는다.</summary>
    [Fact]
    public void ReleaseIsConsumedWithoutCommand()
    {
        Assert.True(VortexCommandInput.DispatchVortexCommandInput(new InputEvent(0x0300006fu | InputCode.Release, 0, 9), (_, _, _) => Assert.Fail("호출 금지")));
    }

    /// <summary>y 낮은 WORD SID·높은 WORD 인자와 전체 사건 코드를 전달한다.</summary>
    [Fact]
    public void PressForwardsWordsAndFullCode()
    {
        var seen = new List<(ushort Sid, uint Code, ushort Extra)>();
        uint code = 0x0300007cu | InputCode.Shift;
        int y = unchecked((int)0x00120034u);
        Assert.True(VortexCommandInput.DispatchVortexCommandInput(new InputEvent(code, 0, y), (sid, full, extra) => seen.Add((sid.Value, full, extra))));
        Assert.Equal([(0x34, code, 0x12)], seen);
    }

    /// <summary>SID 0이면 장치를 호출하지 않는다.</summary>
    [Fact]
    public void ZeroTargetSkipsCommand()
    {
        Assert.True(VortexCommandInput.DispatchVortexCommandInput(new InputEvent(0x0300006fu, 0, 0), (_, _, _) => Assert.Fail("호출 금지")));
    }

    /// <summary>미연결 장치는 요구 시점에 거부한다.</summary>
    [Fact]
    public void MissingCommandThrows()
    {
        Assert.Throws<InvalidOperationException>(() => VortexCommandInput.DispatchVortexCommandInput(new InputEvent(0x0300006fu, 0, 9), null));
    }

    /// <summary>ViewMeta가 아니면 거짓이다.</summary>
    [Fact]
    public void ViewMetaOtherCommandIsNotConsumed()
    {
        var scene = new Scene();
        Assert.False(VortexCommandInput.DispatchViewMetaInput(new InputEvent(0x02000049u, 0, 0), 0x02000013u, scene.Hooks()));
        Assert.Empty(scene.Calls);
    }

    /// <summary>뗌은 소비만 하고 개수를 읽지 않는다.</summary>
    [Fact]
    public void ViewMetaReleaseIsConsumed()
    {
        var scene = new Scene();
        Assert.True(VortexCommandInput.DispatchViewMetaInput(new InputEvent(0x02000013u | InputCode.Release, 0, 0), 0x02000013u, scene.Hooks()));
        Assert.Empty(scene.Calls);
    }

    /// <summary>서버 -1·범위 안이면 낮은 WORD 지역으로 하강한다.</summary>
    /// <param name="serverWord">부호 있는 서버 WORD 값이다.</param>
    /// <param name="y">사건 y 값이다.</param>
    [Theory]
    [InlineData(-1, -0x10000 + 0x34)]
    [InlineData(0, 0x34)]
    [InlineData(2, 0x20034)]
    public void ViewMetaDescendsInRange(int serverWord, int y)
    {
        var scene = new Scene { Servers = 3 };
        Assert.True(VortexCommandInput.DispatchViewMetaInput(new InputEvent(0x02000013u, 0, y), 0x02000013u, scene.Hooks()));
        Assert.Equal(["count", "descend:52"], scene.Calls);
    }

    /// <summary>서버 -1 미만이면 개수 조회 없이 무효 서버를 기록한다.</summary>
    [Fact]
    public void ViewMetaBelowRangeSkipsCount()
    {
        var scene = new Scene { Servers = 3 };
        Assert.True(VortexCommandInput.DispatchViewMetaInput(new InputEvent(0x02000013u, 0, -0x20000), 0x02000013u, scene.Hooks()));
        Assert.Equal(["invalid"], scene.Calls);
    }

    /// <summary>서버 목록 이상·빈 목록이면 개수 조회 뒤 무효 서버를 기록한다.</summary>
    /// <param name="servers">현재 시작 서버 행 개수다.</param>
    /// <param name="y">사건 y 값이다.</param>
    [Theory]
    [InlineData(3, 0x30000)]
    [InlineData(0, 0)]
    public void ViewMetaRejectsOutOfRange(int servers, int y)
    {
        var scene = new Scene { Servers = servers };
        Assert.True(VortexCommandInput.DispatchViewMetaInput(new InputEvent(0x02000013u, 0, y), 0x02000013u, scene.Hooks()));
        Assert.Equal(["count", "invalid"], scene.Calls);
    }

    /// <summary>미연결 갈고리는 요구 시점에 거부한다.</summary>
    [Fact]
    public void ViewMetaMissingHookThrows()
    {
        Assert.Throws<InvalidOperationException>(() => VortexCommandInput.DispatchViewMetaInput(new InputEvent(0x02000013u, 0, 0), 0x02000013u, new ViewMetaInputHooks()));
    }
}
