using System.Globalization;

// AGENTS 12차 스커미시의 설정 화면 연결이다. 근거: cpppj UberGump.cpp의 스커미시 Tell 처리.
namespace Netstorm.Client.Host;

/// <summary>Campaign ▸ Skirmish의 설정 화면을 열고 선택을 options.cfg에 저장하는 실제 Game 부분이다.</summary>
/// <remarks>2026-12-19 2.319에서 추가했다.</remarks>
public sealed partial class ClientHostGame
{
    /// <summary>스커미시 Tell 대상이면 처리한다. 미션 중에는 아무것도 열지 않는다.</summary>
    /// <param name="target">Tell 대상이다.</param>
    /// <returns>스커미시 대상이면 참이다.</returns>
    private bool DispatchSkirmishTell(string target)
    {
        SkirmishTarget parsed = SkirmishSetup.Parse(target);
        if (parsed.Kind == SkirmishScreen.None) return false;
        var config = (_startup ?? throw new InvalidOperationException("스커미시의 실제 설정 없음")).Configuration.Configuration;
        var menu = _menuInput ?? throw new InvalidOperationException("스커미시의 실제 메뉴 입력 없음");
        if (_missionSession is not null) return true;
        SkirmishSettings settings = SkirmishSetup.Load(config.Get);
        if (parsed.Kind == SkirmishScreen.Set)
        {
            string next = SkirmishSetup.Apply(settings, parsed.Args);
            SkirmishSetup.Save((key, value) => config.Set(key, value), settings);
            parsed = SkirmishSetup.Parse(next);
        }
        if (parsed.Kind == SkirmishScreen.Start)
        {
            StartSkirmish(settings);
            return true;
        }
        uint language = ClientSurfaceGlobals.RootLanguageNumber(config.Get("currentLanguage"));
        menu.ShowGenerated(SkirmishSetup.Build(parsed, settings, language, TranslateOuter));
        return true;
    }

    /// <summary>스커미시를 시작한다. 월드 생성 결선 전까지는 원문 미구현 안내를 연다.</summary>
    private void StartSkirmish(SkirmishSettings settings)
    {
        _ = settings;
        _menuInput?.ShowTell("NotImplemented");
    }
}
