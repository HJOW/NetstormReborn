using Netstorm.Client.Input;

// 원문 Help 목록 단일 이름을 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>cpppj/src/client/QuickHelpList.cpp의 이름표를 검사한다.</summary>
public sealed class QuickHelpCommandInputTests
{
    /// <summary>원문 543068의 단일 이름 비교다.</summary>
    /// <param name="name">조회할 이름이다.</param>
    /// <param name="expected">같은 명령 ID다.</param>
    [Theory]
    [InlineData("createhelplist", 0x0200009cu)]
    [InlineData("CreateHelpList", 0x0200009cu)]
    [InlineData("CREATEHELPLIST", 0x0200009cu)]
    [InlineData("createhelplist\0extra", 0x0200009cu)]
    [InlineData("createhelp", 0xffffffffu)]
    [InlineData("unknown", 0xffffffffu)]
    public void ScriptCodeResolves(string name, uint expected)
    {
        Assert.Equal(expected, QuickHelpCommandInput.CreateHelpListScriptCode(name));
    }

    /// <summary>다른 명령은 생성 부모를 요구하지 않고 거짓이다.</summary>
    [Fact]
    public void OtherCommandIsNotConsumed()
    {
        Assert.False(QuickHelpCommandInput.DispatchCreateHelpList(new InputEvent(0x0200001bu, 0, 0), () => Assert.Fail("호출 금지")));
    }

    /// <summary>뗌은 소비만 하고 생성하지 않는다.</summary>
    [Fact]
    public void ReleaseIsConsumedWithoutCreating()
    {
        Assert.True(QuickHelpCommandInput.DispatchCreateHelpList(new InputEvent(0x0200009cu | InputCode.Release, 0, 0), () => Assert.Fail("호출 금지")));
    }

    /// <summary>누름이면 생성 부모를 한 번 호출한다.</summary>
    [Fact]
    public void PressCreatesOnce()
    {
        int calls = 0;
        Assert.True(QuickHelpCommandInput.DispatchCreateHelpList(new InputEvent(0x0200009cu, 0, 0), () => calls++));
        Assert.Equal(1, calls);
    }

    /// <summary>미연결 생성 부모는 요구 시점에 거부한다.</summary>
    [Fact]
    public void MissingCreateThrows()
    {
        Assert.Throws<InvalidOperationException>(() => QuickHelpCommandInput.DispatchCreateHelpList(new InputEvent(0x0200009cu, 0, 0), null));
    }

    /// <summary>같은 파일·TYPE·출력 장치 묶음이다.</summary>
    private sealed class Scene
    {
        /// <summary>실제 호출 기록이다.</summary>
        public readonly List<string> Calls = [];

        /// <summary>빈 주제 토큰이다.</summary>
        public uint Help = 9;

        /// <summary>현재 TYPE 개수다.</summary>
        public int Count = 2;

        /// <summary>포함 여부표다.</summary>
        public uint[] Flags = [0, 1];

        /// <summary>TYPE 이름표다.</summary>
        public string[] Names = ["Skip\0x", "Abc\0def"];

        /// <summary>쓰기 실패 여부다.</summary>
        public bool FailWrite;

        /// <summary>실제 문맥 묶음을 만든다.</summary>
        public QuickHelpListContext Context() => new()
        {
            File = new QuickHelpListFileHooks
            {
                Construct = _ => Calls.Add("construct"),
                Open = (_, name, a, b) => Calls.Add($"open:{name},{a},{b}"),
                Write = (_, text, offset) =>
                {
                    Calls.Add($"write:{text},{offset}");
                    if (FailWrite && text == "<p>")
                    {
                        throw new InvalidOperationException("쓰기 실패");
                    }
                },
                Close = _ => Calls.Add("close"),
                Destruct = _ => Calls.Add("destruct"),
            },
            TypeCount = () => { Calls.Add("count"); return Count; },
            Flags2 = type => { Calls.Add($"flags:{type}"); return Flags[(int)type]; },
            TypeName = type => { Calls.Add($"name:{type}"); return Names[(int)type]; },
            Cleanup = () => Calls.Add("cleanup"),
            Tell = section => Calls.Add($"tell:{section}"),
        };

        /// <summary>실제 창 묶음을 만든다.</summary>
        public QuickHelpListWindowHooks Window() => new()
        {
            OpenEmpty = () => { Calls.Add("open"); return Help; },
            AttachStream = (_, _) => Calls.Add("attach"),
            DetachStream = _ => Calls.Add("detach"),
            AbandonStream = _ => Calls.Add("abandon"),
            Show = (help, type, topic) => Calls.Add($"show:{help},{type},{topic}"),
            Kill = help => Calls.Add($"kill:{help}"),
        };
    }

    /// <summary>빈 주제 0이면 파일·TYPE·출력·Tell을 전혀 요구하지 않는다.</summary>
    [Fact]
    public void EmptyHelpReturnsEarly()
    {
        var scene = new Scene { Help = 0 };
        QuickHelpCommandInput.CreateQuickHelpList(scene.Context(), scene.Window());
        Assert.Equal(["open"], scene.Calls);
    }

    /// <summary>제외 TYPE에도 정리를 호출하고 포함 TYPE만 표시한다.</summary>
    [Fact]
    public void ExcludedTypesStillCleanup()
    {
        var scene = new Scene();
        QuickHelpCommandInput.CreateQuickHelpList(scene.Context(), scene.Window());
        Assert.Equal(["open", "construct", "open:NetStormPieceList.html,1,1", "attach", "write:<html>,-1", "count", "flags:0", "cleanup", "count", "flags:1", "name:1", "show:9,1,AbcType", "write:<p>,-1", "cleanup", "count", "write:</html>,-1", "detach", "close", "kill:9", "tell:pieceDump", "destruct"], scene.Calls);
    }

    /// <summary>긴 이름은 256BYTE 서식을 거부하고 반납한다.</summary>
    [Fact]
    public void LongTopicAbandonsAndDestroys()
    {
        var scene = new Scene { Names = ["Skip", new string('a', 252)] };
        Assert.Throws<InvalidOperationException>(() => QuickHelpCommandInput.CreateQuickHelpList(scene.Context(), scene.Window()));
        Assert.Equal(["abandon", "destruct"], scene.Calls[^2..]);
    }

    /// <summary>쓰기 실패는 반납 뒤 다시 던진다.</summary>
    [Fact]
    public void WriteFailureAbandonsAndRethrows()
    {
        var scene = new Scene { FailWrite = true };
        Assert.Throws<InvalidOperationException>(() => QuickHelpCommandInput.CreateQuickHelpList(scene.Context(), scene.Window()));
        Assert.Equal(["abandon", "destruct"], scene.Calls[^2..]);
    }

    /// <summary>0개면 순회 없이 머리·꼬리를 쓴다.</summary>
    [Fact]
    public void ZeroTypesSkipsLoop()
    {
        var scene = new Scene { Count = 0 };
        QuickHelpCommandInput.CreateQuickHelpList(scene.Context(), scene.Window());
        Assert.Equal(["open", "construct", "open:NetStormPieceList.html,1,1", "attach", "write:<html>,-1", "count", "write:</html>,-1", "detach", "close", "kill:9", "tell:pieceDump", "destruct"], scene.Calls);
    }
}
