using System.Globalization;
using System.Text;

// 검사 자동화가 쓰는 관측 도구의 네임스페이스다.
namespace Netstorm.Client.Automation;

/// <summary>프레임 시계·커서·선택·소리 요청을 탭 구분 줄로 남기는 검사 전용 기록기다.</summary>
/// <remarks>사용법: 환경 변수 NETSTORM_EXP_TRACE에 파일 경로를 주고 실행한다. 없으면 모든 호출이 바로 돌아가 게임에 영향을 주지 않는다.
/// 줄 형식은 FRM(프레임, 밀리초), CUR(프레임, 커서 번호), MUS(프레임, 곡, 재생 여부), SEL(프레임, 강조 모드, 선택 SID, 커서 잠금),
/// SND(프레임, 이름, 우선순위, 음량, 좌우, 반복, 결과, 재생 수),
/// TIM(프레임, 구간 이름, 마이크로초, DN만)이다. cpppj는 dotnetpj/tools/exp-trace-cpppj.patch를 붙인 검사용 빌드가 같은 형식을 쓴다.
/// 2026-12-27 DN 2.482에서 DN-EXP-T-02~T-04의 두 판본 비교용으로 추가했다.</remarks>
public static class ExperienceTrace
{
    /// <summary>기록 파일이다. 환경 변수가 없거나 열 수 없으면 null이다.</summary>
    private static readonly StreamWriter? Writer = Open();
    /// <summary>마지막으로 기록한 프레임 번호다. 프레임을 모르는 층의 줄에 붙인다.</summary>
    private static ulong _frame;
    /// <summary>마지막으로 기록한 커서 번호다. 바뀔 때만 줄을 남긴다.</summary>
    private static int _cursor = -1;
    /// <summary>마지막으로 기록한 선택 상태다. 바뀔 때만 줄을 남긴다.</summary>
    private static (uint Mode, uint Selected, uint Lock)? _selection;

    /// <summary>기록이 켜져 있는지 반환한다. 문자열을 만들기 전에 확인한다.</summary>
    public static bool Enabled => Writer is not null;

    /// <summary>환경 변수가 가리키는 파일을 새로 만든다. 실패는 검사 기능이므로 게임을 멈추지 않는다.</summary>
    private static StreamWriter? Open()
    {
        string? path = Environment.GetEnvironmentVariable("NETSTORM_EXP_TRACE");
        if (string.IsNullOrEmpty(path)) return null;
        try { return new StreamWriter(path, false, new UTF8Encoding(false)) { AutoFlush = true, NewLine = "\n" }; }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException) { return null; }
    }

    /// <summary>현재 프레임 번호와 게임 밀리초를 남긴다. 프레임마다 시계를 잡은 직후 한 번 부른다.</summary>
    public static void Frame(ulong number, uint milliseconds)
    {
        if (Writer is null) return;
        _frame = number; Line("FRM", milliseconds);
    }

    /// <summary>커서 번호가 바뀌었을 때만 남긴다.</summary>
    public static void Cursor(int kind)
    {
        if (Writer is null || _cursor == kind) return;
        _cursor = kind; Line("CUR", kind);
    }

    /// <summary>강조 모드·선택 SID·커서 잠금이 바뀌었을 때만 남긴다.</summary>
    public static void Selection(uint mode, uint selected, uint lockDepth)
    {
        if (Writer is null || _selection == (mode, selected, lockDepth)) return;
        _selection = (mode, selected, lockDepth); Line("SEL", mode, selected, lockDepth);
    }

    /// <summary>소리 재생 요청 하나와 그 결과(재생한 항목이 있으면 1)를 남긴다.</summary>
    public static void Sound(string name, uint priority, int volume, int pan, uint loop, bool played, int playing)
    {
        if (Writer is null) return;
        Line("SND", name, priority, volume, pan, loop, played ? 1 : 0, playing);
    }

    /// <summary>바뀐 음악 이름을 남긴다. 음악 옵션이 꺼져 있으면 재생 여부가 0이다.</summary>
    /// <param name="name">새로 고른 곡 파일 이름이다.</param>
    /// <param name="enabled">음악 옵션이다.</param>
    /// <remarks>사용법은 곡 선택기가 현재 곡을 바꾼 직후 부른다. 2026-12-27 2.486(DN-EXP-S-10)에서 추가했다.</remarks>
    public static void Music(string name, int enabled)
    {
        if (Writer is null) return;
        Line("MUS", name, enabled != 0 ? 1 : 0);
    }

    /// <summary>프레임 구간 시간을 재는 시계다. 기록이 켜져 있을 때만 쓴다.</summary>
    private static readonly System.Diagnostics.Stopwatch PhaseClock = System.Diagnostics.Stopwatch.StartNew();

    /// <summary>앞 표식부터 지금까지 걸린 마이크로초를 구간 이름으로 남긴다. 프레임 안의 느린 곳을 찾는 데 쓴다.</summary>
    /// <param name="name">방금 끝난 구간 이름이다.</param>
    public static void Phase(string name)
    {
        if (Writer is null) return;
        Line("TIM", name, (long)PhaseClock.Elapsed.TotalMicroseconds); PhaseClock.Restart();
    }

    /// <summary>종류와 현재 프레임 뒤에 값들을 탭으로 이어 한 줄로 쓴다.</summary>
    private static void Line(string kind, params object[] values)
    {
        var line = new StringBuilder(kind).Append('\t').Append(_frame);
        // 값마다 문화권과 무관한 글자로 이어 붙인다.
        foreach (object value in values) line.Append('\t').Append(Convert.ToString(value, CultureInfo.InvariantCulture));
        Writer!.WriteLine(line.ToString());
    }
}
