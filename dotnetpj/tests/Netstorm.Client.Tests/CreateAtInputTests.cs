using Netstorm.Client.Input;

// 일반 CreateAt 이름표를 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>cpppj/src/client/CreateAtInput.cpp의 이름표를 검사한다.</summary>
public sealed class CreateAtInputTests
{
    /// <summary>원문 이름표의 ASCII 대소문자 비교다.</summary>
    /// <param name="name">조회할 이름이다.</param>
    /// <param name="expected">같은 명령 ID다.</param>
    [Theory]
    [InlineData("createat", 0x020000e0u)]
    [InlineData("CreateAt", 0x020000e0u)]
    [InlineData("CREATEAT", 0x020000e0u)]
    [InlineData("createat\0extra", 0x020000e0u)]
    [InlineData("create", 0xffffffffu)]
    [InlineData("unknown", 0xffffffffu)]
    public void ScriptCodeResolves(string name, uint expected)
    {
        Assert.Equal(expected, CreateAtInput.CreateAtScriptCode(name));
    }

    /// <summary>다른 명령은 false로 돌린다.</summary>
    [Fact]
    public void OtherCommandIsNotConsumed()
    {
        Assert.False(CreateAtInput.DispatchCreateAtInput(new InputEvent(0x020000b7u, 0, 9), true, false, _ => Assert.Fail("호출 금지")));
    }

    /// <summary>뗌·무모드는 소비만 하고 생성 부모를 요구하지 않는다.</summary>
    /// <param name="release">뗌 비트 여부다.</param>
    /// <param name="editor">편집 모드다.</param>
    /// <param name="mission">미션 모드다.</param>
    [Theory]
    [InlineData(true, true, false)]
    [InlineData(false, false, false)]
    public void ReleaseOrNoModeConsumesWithoutEffect(bool release, bool editor, bool mission)
    {
        uint code = 0x020000e0u | (release ? InputCode.Release : 0u);
        Assert.True(CreateAtInput.DispatchCreateAtInput(new InputEvent(code, 0, 9), editor, mission, null));
    }

    /// <summary>Editor OR mission이면 전체 DWORD를 그대로 전달한다.</summary>
    /// <param name="editor">편집 모드다.</param>
    /// <param name="mission">미션 모드다.</param>
    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void ModePassesFullDword(bool editor, bool mission)
    {
        var seen = new List<uint>();
        Assert.True(CreateAtInput.DispatchCreateAtInput(new InputEvent(0x020000e0u, 0, 70000), editor, mission, seen.Add));
        Assert.Equal([70000u], seen);
    }

    /// <summary>미연결 생성 부모는 요구 시점에 거부한다.</summary>
    [Fact]
    public void MissingCreateThrows()
    {
        Assert.Throws<InvalidOperationException>(() => CreateAtInput.DispatchCreateAtInput(new InputEvent(0x020000e0u, 0, 9), true, false, null));
    }
}
