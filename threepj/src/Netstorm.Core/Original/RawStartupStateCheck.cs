// 실제 저장 상태 reader와 벽시각·번역·서식·Tell을 원문004b5ba0 순서로 연결한다.
namespace Netstorm.Core.Original;

/// <summary>현재 Client가 소유하는 재접속 질문의 선택 장치다.</summary>
public sealed class StartupStateCheckHooks
{
    /// <summary>startupStateCheck의 현재 정수이며0일 때만 다른 장치를 생략한다.</summary>
    public Func<string, int>? ConfigInt { get; init; }
    /// <summary>실제 복구 슬롯/Player/Core 부분 효과와 signed 저장시각을 반환한다.</summary>
    public Func<int>? ReadSavedState { get; init; }
    /// <summary>reader 반환0에서도 호출하는 현재 벽시각이다.</summary>
    public Func<double>? WallSeconds { get; init; }
    /// <summary>Yes/No/질문 순서로 현재 번역을 조회한다.</summary>
    public Func<string, string>? Translate { get; init; }
    /// <summary>원문 format/Yes/No로 지역256BYTE 버튼 문자열을 만든다.</summary>
    public Func<string, string, string, string>? FormatButtons { get; init; }
    /// <summary>번역 질문/float32분의 double 승격/현재 버튼을 서식화한다.</summary>
    public Func<string, double, string, string>? FormatWarning { get; init; }
    /// <summary>004cf550의 실제 HTML Tell이며 width/height는 각각0이다.</summary>
    public Action<string, uint, uint>? Tell { get; init; }
}

/// <summary>RawStartupStateCheck.cpp의 옵션·시간 관문과 선택된 질문 순서다.</summary>
public static class RawStartupStateCheck
{
    /// <summary>0050c130의 double이며 계산 뒤에만 float32로 저장한다.</summary>
    private const double SecondsToMinutes = 1.0 / 60.0;
    /// <summary>앞 재접속/뒤 삭제 명령의 원문 버튼 서식이다.</summary>
    private const string Buttons = "$Button=%s,StateReconnect,0 $Button=%s,DelStateFile,0 ";
    /// <summary>버튼 서식 뒤에 번역하는 원문 질문 키다.</summary>
    private const string Question = "A battle was started %2.1f minutes ago, but was not cleanly exited.  Attempt to reconnect?%s";
    /// <summary>선택한 실제 장치 누락은 도달 위치에서 실패하며 앞선 효과를 되돌리지 않는다.</summary>
    private static T Need<T>(T? value) where T : Delegate => value ?? throw new InvalidOperationException("startupStateCheck 실제 선택 장치 미연결");
    /// <summary>옵션/엄격한0~45분 관문을 통과해 실제 Tell까지 실행한 경우만1이다.</summary>
    public static uint CheckStartupState(StartupStateCheckHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(hooks); if (Need(hooks.ConfigInt)("startupStateCheck") == 0) return 0;
        int saved = Need(hooks.ReadSavedState)(); double elapsed = Need(hooks.WallSeconds)() - (double)saved;
        float minutes = (float)(elapsed * SecondsToMinutes);
        if (saved == 0 || !(minutes > 0.0f && minutes < 45.0f)) return 0;
        string yes = Need(hooks.Translate)("Yes"), no = Need(hooks.Translate)("No");
        string buttons = Need(hooks.FormatButtons)(Buttons, yes, no);
        string question = Need(hooks.Translate)(Question);
        string text = Need(hooks.FormatWarning)(question, (double)minutes, buttons);
        Need(hooks.Tell)(text, 0, 0); return 1;
    }
}
