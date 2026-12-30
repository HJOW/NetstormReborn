using Netstorm.Client.Host;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 SessionJournalTests 형식이 있다.
namespace Netstorm.Client.Tests;

/// <summary>처리기를 거치지 못한 종료의 기록이 다음 실행에서 로그로 옮겨지는지 검사한다.</summary>
/// <remarks>2026-12-25 DN 2.463에서 추가했다. 실제 네이티브 종료는 tools/smoke-crash-log.ps1이 본다.</remarks>
public sealed class SessionJournalTests : IDisposable
{
    /// <summary>검사마다 새로 쓰는 폴더다.</summary>
    private readonly string _root = Directory.CreateTempSubdirectory("netstorm-journal-").FullName;

    /// <summary>임시 파일 폴더다.</summary>
    private string Cache => Path.Combine(_root, "Cache");

    /// <summary>로그 폴더다.</summary>
    private string Logs => Path.Combine(_root, "logs");

    /// <summary>폴더를 지운다.</summary>
    public void Dispose() => Directory.Delete(_root, true);

    /// <summary>실행 중인 기록은 옮기지 않고, 정상 종료는 아무것도 남기지 않는다.</summary>
    [Fact]
    public void LiveJournalIsLeftAloneAndCleanExitLeavesNothing()
    {
        SessionJournal journal = SessionJournal.Start(Cache, "머리말");
        journal.Append("활동 한 줄");
        Assert.Empty(SessionJournal.Recover(Cache, Logs));
        Assert.Single(Directory.GetFiles(Cache));
        journal.Discard(); journal.Discard(); journal.Append("늦은 줄");
        Assert.Empty(Directory.GetFiles(Cache));
        Assert.Empty(SessionJournal.Recover(Cache, Logs));
        Assert.False(Directory.Exists(Logs));
    }

    /// <summary>남은 기록은 마지막 시각의 로그 이름으로 옮기고, 같은 이름이 있으면 덧붙인다.</summary>
    [Fact]
    public void LeftoverBecomesLogNamedByLastWrite()
    {
        Directory.CreateDirectory(Cache);
        string left = Path.Combine(Cache, "dotnet-session-123.tmp"), other = Path.Combine(Cache, "elecpj.tmp");
        var ended = new DateTime(2026, 11, 10, 14, 15, 2, DateTimeKind.Local);
        File.WriteAllText(other, "다른 판본");
        // 두 번 끊긴 실행이 같은 초에 끝난 경우까지 본다.
        for (int turn = 1; turn <= 2; turn++)
        {
            File.WriteAllText(left, "머리말\n마지막 활동 " + turn + "\n"); File.SetLastWriteTime(left, ended);
            string moved = Assert.Single(SessionJournal.Recover(Cache, Logs));
            Assert.Equal("20261110141502.log", Path.GetFileName(moved));
        }

        string text = File.ReadAllText(Path.Combine(Logs, "20261110141502.log"));
        Assert.Contains("마지막 활동 1", text); Assert.Contains("마지막 활동 2", text); Assert.Contains("[2026-11-10 14:15:02.000] [FATAL] [crash]", text);
        Assert.Equal(other, Assert.Single(Directory.GetFiles(Cache)));
    }
}
