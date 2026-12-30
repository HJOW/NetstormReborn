// 게임을 시작할 때와 --quickjs-selftest에서 엔진이 실제로 동작하는지 확인하고 알린다.
using System.Diagnostics;
using System.Globalization;
using System.Text;

// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 ScriptSelfCheck 형식이 있다.
namespace Netstorm.Client.Host.Modding;

/// <summary>엔진 자체 검사의 실행과 표시를 맡는다. 엔진이 없거나 실패해도 게임은 모드 없이 계속 시작한다.</summary>
/// <remarks>2026-12-25 MOD-2a(2.454)에서 추가했다. cpppj <c>RecordStartupScriptSelfCheck</c>에 대응한다.</remarks>
public static class ScriptSelfCheck
{
    /// <summary>시작 자체 검사를 한 번 하고 7차 기록에 남긴다. 통과는 메모리 기록, 실패는 경고다.</summary>
    /// <returns>모두 통과했는지다.</returns>
    public static bool RecordStartup()
    {
        bool passed = Run(out string report, out string summary);
        if (passed) ErrorLog.Note(summary);
        else ErrorLog.Record(LogLevel.Warning, "QuickJS", report);
        return passed;
    }

    /// <summary>자체 검사를 하고 사람이 읽는 보고서를 만든다.</summary>
    /// <param name="report">항목별 여러 줄 보고서다. 마지막 줄은 PASS 또는 FAIL이다.</param><param name="summary">한 줄 요약이다.</param>
    /// <returns>모두 통과했는지다.</returns>
    public static bool Run(out string report, out string summary)
    {
        var text = new StringBuilder();
        var elapsed = Stopwatch.StartNew();
        bool passed;
        int count = 0;
        string version = "QuickJS";
        try
        {
            version = ScriptEngine.EngineVersion;
            IReadOnlyList<ScriptSelfCheckItem> items = ScriptEngine.SelfCheck();
            count = items.Count;
            passed = items.All(item => item.Passed);
            text.AppendLine(version);
            // 실패 항목에는 기대와 실제를 함께 적는다.
            foreach (ScriptSelfCheckItem item in items) text.AppendLine(item.Passed ? $"  [ok] {item.Name}: {item.Actual}" : $"  [fail] {item.Name}: expected {item.Expected}, actual {item.Actual}");
        }
        catch (Exception error) when (error is InvalidOperationException or DllNotFoundException or BadImageFormatException or EntryPointNotFoundException)
        {
            passed = false;
            text.AppendLine(version).Append("  [fail] engine: ").AppendLine(error.Message);
        }
        string milliseconds = elapsed.Elapsed.TotalMilliseconds.ToString("F2", CultureInfo.InvariantCulture);
        summary = $"{version} 자체 검사 {(passed ? "통과" : "실패")} ({count}항목, {milliseconds} ms)";
        report = text.Append(passed ? "PASS" : "FAIL").Append(" (").Append(milliseconds).AppendLine(" ms)").ToString();
        return passed;
    }
}
