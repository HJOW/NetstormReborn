using Netstorm.Client.Input;

// 원본 일반 키 부모의 정지 관문과 Home/사제/다음 유닛 명령 경로를 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>cpppj/src/client/SelectionKeyInput.cpp의 키 분배를 검사한다.</summary>
public sealed class SelectionKeyInputTests
{
    /// <summary>같은 명령 조회와 큐·다음·사제 호출 기록이다.</summary>
    private sealed class Scene
    {
        /// <summary>실제 장치 호출 기록이다.</summary>
        public readonly List<string> Calls = [];

        /// <summary>정지 여부다.</summary>
        public bool PausedValue;

        /// <summary>실제 갈고리 묶음을 만든다.</summary>
        public SelectionKeyInputHooks Hooks() => new()
        {
            Paused = () => PausedValue,
            Command = address => { Calls.Add($"command:{address:x}"); return address switch
            {
                0x005429acu => 0x02000121u,
                0x005429d4u => 0x02000122u,
                0x00542974u => 0x02000017u,
                _ => throw new InvalidOperationException("등록되지 않은 명령 주소"),
            }; },
            LocalOwner = () => { Calls.Add("owner"); return 7; },
            Queue = (command, first, second) => Calls.Add($"queue:{command:x},{first},{second}"),
            Next = add => Calls.Add($"next:{add}"),
            Priest = () => Calls.Add("priest"),
        };
    }

    /// <summary>H 키는 Home 보기 명령을 큐에 넣는다.</summary>
    [Fact]
    public void HomeKeyQueuesHomeView()
    {
        var scene = new Scene();
        Assert.True(SelectionKeyInput.DispatchSelectionKeyInput(new InputEvent((uint)'H', 0, 0), scene.Hooks()));
        Assert.Equal(["command:5429ac", "queue:2000121,0,0"], scene.Calls);
    }

    /// <summary>N 키는 Shift 비트 전체를 다음 유닛 몸체에 전달한다.</summary>
    [Theory]
    [InlineData(0u, "next:0")]
    [InlineData(InputCode.Shift, "next:536870912")]
    public void NextKeyForwardsShiftBits(uint shift, string expected)
    {
        var scene = new Scene();
        Assert.True(SelectionKeyInput.DispatchSelectionKeyInput(new InputEvent((uint)'n' | shift, 0, 0), scene.Hooks()));
        Assert.Equal([expected], scene.Calls);
    }

    /// <summary>P와 R 키는 사제 몸체로 전달한다.</summary>
    /// <param name="letter">입력 글자다.</param>
    [Theory]
    [InlineData('P')]
    [InlineData('r')]
    public void PriestKeysDispatchToPriest(char letter)
    {
        var scene = new Scene();
        Assert.True(SelectionKeyInput.DispatchSelectionKeyInput(new InputEvent(letter, 0, 0), scene.Hooks()));
        Assert.Equal(["priest"], scene.Calls);
    }

    /// <summary>F6은 수정키 없이 지식 명령을 큐에 넣고 수정키와 함께면 소비만 한다.</summary>
    [Fact]
    public void FunctionSixQueuesOrConsumes()
    {
        var scene = new Scene();
        Assert.True(SelectionKeyInput.DispatchSelectionKeyInput(new InputEvent(0x750000, 0, 0), scene.Hooks()));
        Assert.Equal(["command:542974", "queue:2000017,0,0"], scene.Calls);
        scene.Calls.Clear();
        Assert.True(SelectionKeyInput.DispatchSelectionKeyInput(new InputEvent(0x750000 | InputCode.Shift, 0, 0), scene.Hooks()));
        Assert.Empty(scene.Calls);
    }

    /// <summary>Ctrl 없는 F5는 사제 보기 명령을, Ctrl+F5는 다음 유닛을 부른다.</summary>
    [Fact]
    public void FunctionFiveBranchesOnControl()
    {
        var scene = new Scene();
        Assert.True(SelectionKeyInput.DispatchSelectionKeyInput(new InputEvent(0x740000, 0, 0), scene.Hooks()));
        Assert.Equal(["owner", "command:5429d4", "queue:2000122,7,7"], scene.Calls);
        scene.Calls.Clear();
        Assert.True(SelectionKeyInput.DispatchSelectionKeyInput(new InputEvent(0x740000 | InputCode.Control, 0, 0), scene.Hooks()));
        Assert.Equal(["next:0"], scene.Calls);
    }

    /// <summary>F4는 Home과 같이 동작하고 수정키와 함께면 소비만 한다.</summary>
    [Fact]
    public void FunctionFourBehavesLikeHome()
    {
        var scene = new Scene();
        Assert.True(SelectionKeyInput.DispatchSelectionKeyInput(new InputEvent(0x730000, 0, 0), scene.Hooks()));
        Assert.Equal(["command:5429ac", "queue:2000121,0,0"], scene.Calls);
        scene.Calls.Clear();
        Assert.True(SelectionKeyInput.DispatchSelectionKeyInput(new InputEvent(0x730000 | InputCode.Control, 0, 0), scene.Hooks()));
        Assert.Empty(scene.Calls);
    }

    /// <summary>정지 중에는 키 종류와 무관하게 소비만 한다.</summary>
    [Fact]
    public void PausedConsumesWithoutDevices()
    {
        var scene = new Scene { PausedValue = true };
        Assert.True(SelectionKeyInput.DispatchSelectionKeyInput(new InputEvent((uint)'H', 0, 0), scene.Hooks()));
        Assert.Empty(scene.Calls);
    }

    /// <summary>뗌·마우스·모르는 키는 거짓이다.</summary>
    /// <param name="code">입력 코드다.</param>
    [Theory]
    [InlineData((uint)'H' | InputCode.Release)]
    [InlineData((uint)'z')]
    [InlineData(InputCode.LeftButton)]
    [InlineData(0x0200006bu)]
    public void ReleaseMouseAndUnknownAreNotConsumed(uint code)
    {
        var scene = new Scene();
        Assert.False(SelectionKeyInput.DispatchSelectionKeyInput(new InputEvent(code, 0, 0), scene.Hooks()));
        Assert.Empty(scene.Calls);
    }

    /// <summary>필수 장치 누락은 해당 위치에서 실패한다.</summary>
    [Fact]
    public void MissingPausedHookThrows()
    {
        var scene = new Scene();
        Assert.Throws<InvalidOperationException>(() => SelectionKeyInput.DispatchSelectionKeyInput(new InputEvent((uint)'H', 0, 0), new SelectionKeyInputHooks()));
    }
}
