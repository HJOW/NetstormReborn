using System.Text;
using Netstorm.Client.Host;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 HostErrorLogTests 형식이 있다.
namespace Netstorm.Client.Tests;

/// <summary>
/// 호스트 시작의 로그 구성과 최상위 실패 기록을 검사한다
/// (cpppj <c>app/main.cpp</c>의 시작·종료 처리를 직접 작성했다).
/// </summary>
/// <remarks>2026-11-11 0.361에서 시작 배선 이식과 함께 추가했다. 게임 실행 없이 검사한다.</remarks>
[Collection("ErrorLogSerial")]
public sealed class HostErrorLogTests
{
    /// <summary>환경 변수를 잠시 바꾸고 반드시 되돌린다.</summary>
    /// <param name="name">변수 이름이다.</param><param name="value">임시 값이다.</param><param name="body">실행할 검사다.</param>
    private static void WithEnvironment(string name, string? value, Action body)
    {
        string? saved = Environment.GetEnvironmentVariable(name);
        Environment.SetEnvironmentVariable(name, value);
        try
        {
            body();
        }
        finally
        {
            Environment.SetEnvironmentVariable(name, saved);
        }
    }

    /// <summary>시작 구성은 로그 폴더를 정하고 시작 기록을 남긴다.</summary>
    [Fact]
    public void SetupConfiguresLogsAndNotesStart()
    {
        string temp = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        try
        {
            WithEnvironment(UserDataRoot.OverrideVariable, temp, HostErrorLog.Setup);
            Assert.True(ErrorLog.Configured());
            // 시작 기록만으로는 파일을 만들지 않는다
            Assert.Equal("", ErrorLog.CurrentFile());
            Assert.True(ErrorLog.BufferedLineCount() >= 1);
        }
        finally
        {
            ErrorLog.ResetForTesting();
            if (Directory.Exists(temp)) Directory.Delete(temp, true);
        }
    }

    /// <summary>최상위 실패는 치명 기록과 로그 경로 안내를 돌려준다.</summary>
    [Fact]
    public void TopLevelFailureRecordsFatalWithPath()
    {
        string temp = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        try
        {
            WithEnvironment(UserDataRoot.OverrideVariable, temp, HostErrorLog.Setup);
            string message = HostErrorLog.RecordTopLevelFailure(new InvalidOperationException("boom"));
            Assert.Contains("boom", message);
            Assert.Contains("상세: 로그", message);
            Assert.Contains(ErrorLog.CurrentFile(), message);
            string file = ErrorLog.CurrentFile();
            Assert.NotEqual("", file);
            using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var reader = new StreamReader(stream, Encoding.UTF8);
            string text = reader.ReadToEnd();
            Assert.Contains("FATAL", text);
            Assert.Contains("boom", text);
            string unknown = HostErrorLog.RecordUnknownFailure();
            Assert.Contains("알 수 없는 형식", unknown);
            Assert.Contains("상세: 로그", unknown);
        }
        finally
        {
            ErrorLog.ResetForTesting();
            if (Directory.Exists(temp)) Directory.Delete(temp, true);
        }
    }

    /// <summary>
    /// 표시 진단 상세가 원문 assertion보다 먼저 같은 오류 파일에 남고 빈 상세는 줄을 만들지 않는지 검사한다.
    /// 2026-12-05 1.779에서 cpppj ClientDiagnostics.cpp의 LogClientDisplayAssertion 결선을 DN에 반영하며 추가했다.
    /// </summary>
    [Fact]
    public void DisplayAssertionWritesDetailBeforeAssertion()
    {
        string temp = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        try
        {
            WithEnvironment(UserDataRoot.OverrideVariable, temp, HostErrorLog.Setup);
            ErrorLog.RecordDisplayAssertion("SID12 TYPE70 frame3", "!alive", @"\Ns\O\Squid.cpp", 0x123);
            string file = ErrorLog.CurrentFile(); Assert.NotEqual("", file);
            string text = ReadLog(file);
            int detail = text.IndexOf("[assertion-detail] SID12 TYPE70 frame3", StringComparison.Ordinal);
            int assertion = text.IndexOf(@"[assertion] \Ns\O\Squid.cpp:291 !alive", StringComparison.Ordinal);
            Assert.True(detail >= 0, text); Assert.True(assertion > detail, text);
            Assert.Equal(1, CountOf(text, "[assertion-detail]"));
            // 상세가 비어 있으면 상세 줄을 새로 만들지 않고 assertion 한 줄만 남긴다.
            ErrorLog.RecordDisplayAssertion(null, "!empty", @"\Ns\O\Other.cpp", 9);
            text = ReadLog(file);
            Assert.Equal(1, CountOf(text, "[assertion-detail]"));
            Assert.Contains(@"[assertion] \Ns\O\Other.cpp:9 !empty", text);
        }
        finally
        {
            ErrorLog.ResetForTesting();
            if (Directory.Exists(temp)) Directory.Delete(temp, true);
        }
    }

    /// <summary>같은 로그 파일을 공유 읽기로 끝까지 읽는다.</summary>
    private static string ReadLog(string path)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return reader.ReadToEnd();
    }

    /// <summary>문자열 안의 부분 문자열 출현 횟수를 센다.</summary>
    private static int CountOf(string text, string token)
    {
        int count = 0;
        // 같은 토큰의 모든 출현을 순서대로 센다.
        for (int index = text.IndexOf(token, StringComparison.Ordinal); index >= 0; index = text.IndexOf(token, index + token.Length, StringComparison.Ordinal)) count++;
        return count;
    }
}
