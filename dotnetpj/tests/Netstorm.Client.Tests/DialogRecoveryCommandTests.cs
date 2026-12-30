using Netstorm.Client.Scripting;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 DialogRecoveryCommandTests 형식이 있다.
namespace Netstorm.Client.Tests;

/// <summary>재접속 안내 버튼의 명령 이름이 번호로 바뀌는지 고정한다. 2026-12-20 2.353에서 추가했다.</summary>
public sealed class DialogRecoveryCommandTests
{
    /// <summary>cpp GameMenuCommands와 같은 번호를 돌려준다. 빠지면 Yes/No 버튼이 아무 일도 하지 않는다.</summary>
    [Theory]
    [InlineData("StateReconnect", 0x020000abu)]
    [InlineData("DelStateFile", 0x020000acu)]
    [InlineData("ForceServerDeath", 0x020000a9u)]
    [InlineData("ConfirmAlliance", 0x0200007eu)] // 동맹 요청 창의 Yes다. 2026-12-23 DN 2.394에서 더했다.
    [InlineData("GoMultiplayer", 0x020000c4u)] // 전투 결과 창의 Continue다. 2026-12-23 DN 2.393에서 더했다.
    public void RecoveryButtonNamesMapToCommands(string name, uint command) => Assert.Equal(command, DialogScriptCommands.Lookup(name));
}
