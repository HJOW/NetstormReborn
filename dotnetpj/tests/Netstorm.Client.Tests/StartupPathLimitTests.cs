using Netstorm.Client.Host;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 StartupPathLimitTests 형식이 있다.
namespace Netstorm.Client.Tests;

/// <summary>시작 경로 길이 확인의 경계와 한글 바이트 계산을 검사한다. 2026-12-25 DN 2.465에서 추가했다.</summary>
public sealed class StartupPathLimitTests
{
    /// <summary>평범한 경로와 경계값은 통과하고, 한 바이트라도 넘으면 어느 폴더인지 알린다.</summary>
    [Fact]
    public void ReportsOnlyPathsThatDoNotFit()
    {
        Assert.Null(StartupPathLimit.Describe(null, null));
        Assert.Null(StartupPathLimit.Describe(@"C:\게임\game-data", @"C:\Users\홍길동\Saved Games\Netstorm"));
        Assert.Null(StartupPathLimit.Describe(new string('a', 215), new string('b', 200)));
        Assert.Contains("game folder", StartupPathLimit.Describe(new string('a', 216), null));
        Assert.Contains("save folder", StartupPathLimit.Describe(null, new string('b', 201)));
        Assert.Contains("게임 폴더", StartupPathLimit.Describe(new string('가', 72), null)); // 72자는 216바이트다.
    }
}
