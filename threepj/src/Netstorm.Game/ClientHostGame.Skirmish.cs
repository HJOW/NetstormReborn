using System.Globalization;

// AGENTS 12차 스커미시의 설정 화면 연결이다. 근거: cpppj UberGump.cpp의 스커미시 Tell 처리.
namespace Netstorm.Client.Host;

/// <summary>Campaign ▸ Skirmish의 설정 화면을 열고 선택을 options.cfg에 저장하는 실제 Game 부분이다.</summary>
/// <remarks>2026-12-19 2.319에서 추가했다.</remarks>
public sealed partial class ClientHostGame
{
    /// <summary>이번 스커미시의 월드 계획이다. 다시 시작할 때도 같은 계획을 쓴다.</summary>
    private SkirmishWorldPlan? _skirmishPlan;
    /// <summary>이번 스커미시를 시작할 때의 설정이다. AI별 난이도에 쓴다.</summary>
    private SkirmishSettings? _skirmishSettings;

    /// <summary>현재 대본이 생성 스커미시면 그 월드 계획을 돌려준다.</summary>
    private SkirmishWorldPlan? SkirmishPlanFor(Netstorm.Client.Mission.MissionScript script) =>
        string.Equals(script.Name, SkirmishSetup.MissionName, StringComparison.OrdinalIgnoreCase) ? _skirmishPlan : null;

    /// <summary>스커미시의 AI는 옵션 난이도 대신 AI별 설정을 쓴다.</summary>
    private Netstorm.Core.Original.AiDifficultyLevel? SkirmishDifficulty(Netstorm.Client.Mission.MissionScript script, uint owner) =>
        SkirmishPlanFor(script) is not null && _skirmishSettings is { } settings && owner is >= 2 and <= 8
            ? settings.Ai[(int)owner - 2].Difficulty : null;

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

    /// <summary>설정으로 대본과 월드 계획을 만들어 일반 미션처럼 시작한다. 파일을 쓰지 않고 가상 대본·빈 fort를 공급한다.</summary>
    /// <remarks>근거: cpppj UberGump.cpp의 StartSkirmish다. 시작 섬 fort를 읽지 못하면 기록만 남기고 화면을 둔다.</remarks>
    private void StartSkirmish(SkirmishSettings settings)
    {
        var startup = _startup ?? throw new InvalidOperationException("스커미시의 실제 설정 없음");
        var owner = _nativeGuideOwner ?? throw new InvalidOperationException("스커미시의 실제 Guide owner 없음");
        var config = startup.Configuration;
        uint language = ClientSurfaceGlobals.RootLanguageNumber(config.Configuration.Get("currentLanguage")); // 실제 선택 언어를 시작 브리핑에도 넘긴다(2026-12-24 2.408, DN-CP1554-1).
        SkirmishLaunch launch = SkirmishSetup.BuildLaunch(settings, Random.Shared.Next(), language);
        var islands = new List<SkirmishIslandSource>();
        // 참가자별 시작 섬의 원본 fort를 먼저 읽는다.
        foreach (var (fort, territory) in launch.Islands)
        {
            byte[]? bytes = startup.Files.TryReadAllBytes(config.PathSpec("fortSpec", fort));
            if (bytes is null) { ErrorLog.Note("Skirmish: cannot read fort " + fort); return; }
            islands.Add(new(fort, territory, bytes));
        }
        byte[] empty = SkirmishSetup.MakeEmptyWorldFort(islands[0].Bytes);
        if (empty.Length == 0) { ErrorLog.Note("Skirmish: cannot build the empty world from " + islands[0].Fort); return; }
        _skirmishPlan = new(islands, launch.Central, launch.MapSize);
        _skirmishSettings = settings;
        string scriptPath = config.PathSpec("missionSpec", SkirmishSetup.MissionName), fortPath = config.PathSpec("fortSpec", SkirmishSetup.MissionName);
        byte[] script = SkirmishSetup.EncodeScript(launch.Script, language);
        // 스커미시 대본과 빈 요새 경로는 메모리 내용을, 나머지는 실제 파일을 돌려준다.
        byte[]? Read(string path) => string.Equals(path, scriptPath, StringComparison.OrdinalIgnoreCase) ? script
            : string.Equals(path, fortPath, StringComparison.OrdinalIgnoreCase) ? empty : startup.Files.TryReadAllBytes(path);
        _menuInput?.ShowTell("Blank");
        owner.Begin(SkirmishSetup.MissionName, demo: 0, mode: 0, source: Read);
        _menuDirty = true;
    }
}
