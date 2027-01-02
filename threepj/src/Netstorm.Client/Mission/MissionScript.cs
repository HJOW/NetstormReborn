using Netstorm.Core.Original;

// 캠페인 미션을 준비하고 진행하는 네임스페이스다. 이 파일에는 MissionScript 형식이 있다.
namespace Netstorm.Client.Mission;

/// <summary>
/// 미션 시작(FUN_00482fb0 ↔ CD 00481020) 가운데 미션 스크립트를 읽고 새 파일 이름·돕는 부분을 만든다.
/// UberGump가 원본 브리핑 본문을 표시한다. 미션 종류는 실제 객체·게임 명령에 속한다.
/// 근거: cpppj/src/client/Mission.h/.cpp (00482fb0·0594fa0·00483210·00483260). (R3k-12, 2026-10-31)
/// Guide 생성·반납은 별도의 수명 함수에서 같은 설정 객체에 연결한다.
/// </summary>
public sealed class MissionScript : IDisposable
{
    /// <summary>원본이 조회하는 말의 접두부. 설정 객체 이름 "mission"과 구분하는 '.'이 붙은 것이다.</summary>
    private const string MissionPrefix = "mission.";

    /// <summary>현재 언어와 실행 설정을 조회하는 인터페이스. 수명은 호출자가 관리한다.</summary>
    private readonly ConfigInterface _configuration;

    /// <summary>이름으로 조회·표시할 때 쓰는 문자열.</summary>
    private readonly string _name;

    /// <summary>스크립트 경로. `missionSpec`을 이름으로 푼 값이며 바뀐 뒤에는 다시 읽지 않는다.</summary>
    private readonly string _scriptPath;

    /// <summary>호출자가 직접 고른 읽기 경계. 없으면 전역 Config reader를 그대로 쓴다.</summary>
    private readonly Func<string, byte[]?>? _source;

    /// <summary>명시 source가 있으면 참. Guide 교체·세션 로그에 같은 읽기를 보존한다.</summary>
    private readonly bool _explicitSource;

    /// <summary>안내·명령·섹션을 조회하는 미션 스크립트.</summary>
    private readonly Config _script;

    /// <summary>
    /// `mission` 이름의 설정 객체를 만들고 추가 설정 글(원본 끝의 두 번째 인자)을 `missionSpec` 경로의 스크립트로 읽는다.
    /// 이 객체가 살아 있는 동안 다른 설정에서 `{mission.??}`는 스크립트 값을 읽는다.
    /// 명시 source가 없으면 추가 설정·파일·이어 script/Fort를 같은 이름으로 쓰고 전역 Config reader를 바꾸지 않는다.
    /// 버리면 등록을 푼다(원본 소멸자와 같다).
    /// </summary>
    /// <param name="configuration">현재 언어와 실행 설정을 조회하는 인터페이스.</param>
    /// <param name="name">미션 이름.</param>
    /// <param name="extraSettings">추가 설정 글. 세미콜론으로 나눈 `키=값` 목록이다.</param>
    /// <param name="source">명시 읽기 경계. 없으면 전역 Config reader를 쓴다.</param>
    public MissionScript(ConfigInterface configuration, string name, string extraSettings = "", Func<string, byte[]?>? source = null)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(extraSettings);
        _configuration = configuration;
        _name = name;
        _explicitSource = source != null;
        _source = source ?? configuration.Reader;
        _script = new Config(configuration.Registry, "mission");
        try
        {
            _script.AppendArguments(extraSettings, _source);
            _scriptPath = _configuration.PathSpec("missionSpec", _name);
            if (_source != null)
            {
                byte[]? bytes = _source(_scriptPath);
                if (bytes != null) _script.LoadBytes(bytes);
            }
            if (_script.IsValid()) _script.Set("fileName", _name);
        }
        catch
        {
            // 생성 실패 시 C++ 멤버 소멸과 같이 이미 등록한 Config를 반납한다.
            _script.Dispose();
            throw;
        }
    }

    /// <summary>원본처럼 `mission.??`로 조회한다. 스크립트를 찾지 못했으면 찾지 못한다. 표시 제목만 현재 언어를 읽는다.</summary>
    /// <param name="key">찾을 키.</param>
    /// <remarks>2026-11-11 0.349에서 cpppj HEAD(K1 표시 분리)를 반영했다. 인공지능·SP 등 실행 키는 기존 객체를 유지한다.</remarks>
    public string? Get(string key)
    {
        // 표시 제목만 현재 언어를 읽고 실행 키는 기존 객체를 유지한다
        if (key == "title")
        {
            using Config? display = LocalizedDisplayScript();
            string? title = display?.Get("title");
            if (title != null) return title;
        }
        return _script.Get(MissionPrefix + key);
    }

    /// <summary>미션 이름(스크립트 파일 이름).</summary>
    public string Name => _name;

    /// <summary>스크립트 파일의 경로(`missionSpec`).</summary>
    public string ScriptPath => _scriptPath;

    /// <summary>버퍼가 만들어졌는지. 스크립트를 찾지 못했으면 거짓이다.</summary>
    public bool Loaded => _script.IsValid();

    /// <summary>값을 비우거나 찾지 못하면 미션 이름이다(원본은 출력 버퍼 첫 글자로 판단한다).</summary>
    public string FortName()
    {
        string fort = Get("loadFort") ?? "";
        return fort.Length == 0 ? _name : fort;
    }

    /// <summary>새 파일의 경로(`fortSpec`, 원본 FUN_00460650).</summary>
    public string FortPath() => _configuration.PathSpec("fortSpec", FortName());

    /// <summary>선택한 이름을 현재 fortSpec에 적용해 같은 읽기 경계에서 원문을 읽는다.</summary>
    /// <param name="selectedFort">이미 선택한 논리 요새 이름. loadFort를 다시 조회하지 않는다.</param>
    public byte[] ReadFortImage(string selectedFort) => ReadFortSource(_configuration, _source, selectedFort);

    /// <summary>미션 객체 반납 뒤에도 현재 설정과 선택된 읽기 경계를 사용하는 요새 reader를 만든다.</summary>
    public Func<string, byte[]> FortReader()
    {
        ConfigInterface configuration = _configuration;
        Func<string, byte[]?>? source = _source;
        return selectedFort => ReadFortSource(configuration, source, selectedFort);
    }

    /// <summary>선택한 경로의 바이트를 읽고 부재를 명시적으로 알린다.</summary>
    /// <param name="source">미션이 선택한 파일 읽기 경계.</param>
    /// <param name="path">이미 결정된 파일 경로.</param>
    private static byte[] ReadFortPath(Func<string, byte[]?>? source, string path) =>
        source?.Invoke(path) ?? throw new InvalidOperationException("게임 파일을 찾을 수 없다: " + path);

    /// <summary>현재 설정에서 요새 경로를 한 번 결정해 같은 경계로 읽는다.</summary>
    /// <param name="configuration">현재 경로 설정.</param>
    /// <param name="source">미션이 선택한 파일 읽기 경계.</param>
    /// <param name="selectedFort">읽을 논리 요새 이름.</param>
    private static byte[] ReadFortSource(ConfigInterface configuration, Func<string, byte[]?>? source, string selectedFort) =>
        ReadFortPath(source, configuration.PathSpec("fortSpec", selectedFort));

    /// <summary>현재 경로와 manager 이름을 먼저 선택하고, 파일 읽기는 반환한 함수가 호출될 때 수행한다.</summary>
    /// <param name="fileName">실제 manager 이름 매퍼. 없으면 선택한 경로를 쓴다.</param>
    public MissionFortFileSelector FortFileSelector(Func<string, string>? fileName = null)
    {
        ConfigInterface configuration = _configuration;
        Func<string, byte[]?>? source = _source;
        return selectedFort =>
        {
            string path = configuration.PathSpec("fortSpec", selectedFort);
            string mapped = fileName != null ? fileName(path) : path;
            return new MissionFortFileSelection { FileName = mapped, Read = () => ReadFortPath(source, path) };
        };
    }

    /// <summary>같은 경로와 manager 이름을 선택한 직후 읽어 이미지와 이름을 함께 반환한다.</summary>
    /// <param name="fileName">경로 매퍼. 없으면 읽은 경로를 그대로 쓴다.</param>
    public MissionFortFileReader FortFileReader(Func<string, string>? fileName = null)
    {
        MissionFortFileSelector select = FortFileSelector(fileName);
        return selectedFort =>
        {
            MissionFortFileSelection selection = select(selectedFort);
            return new MissionFortSourceImage { Image = selection.Read(), FileName = selection.FileName };
        };
    }

    /// <summary>같은 source를 공유 복사한 Guide 교체용 읽기 경계. 기본 파일 reader를 같은 이름으로 둔다.</summary>
    public Func<string, byte[]?>? FileSource() => _explicitSource ? _source : null;

    /// <summary>`mission.missionType`: 원본은 빈 문자열로 등록한 미션 종류를 찾아 객체를 만든다.</summary>
    public string MissionType() => Get("missionType") ?? "";

    /// <summary>미션 파일의 원본 브리핑 본문을 설정 치환 없이 찾는다. 명시 CustomMaps reader도 그대로 사용하고 부재는 기존 본문으로 돌아간다.</summary>
    /// <param name="name">섹션 이름.</param>
    /// <remarks>2026-11-11 0.349에서 cpppj HEAD(K1 표시 분리)를 반영했다. 2026-12-05 1.784에서 사제 훈련 성공 기록 보완(CP1433)을 반영했다.</remarks>
    public string? Section(string name)
    {
        using Config? display = LocalizedDisplayScript();
        string? body = display?.Section(name);
        if (body != null) return PriestTrainingProgressBody(_name, name, body);
        string? current = _script.Section(name);
        return current is null ? null : PriestTrainingProgressBody(_name, name, current);
    }

    /// <summary>
    /// 사제 훈련 첫 두 단계의 성공 안내에 공식 목록이 읽는 완료 명령을 앞에 붙인다.
    /// </summary>
    /// <param name="missionName">현재 미션 이름이며 대소문자를 구별하지 않는다.</param>
    /// <param name="sectionName">가공하지 않은 원문 사건 이름이다.</param>
    /// <param name="body">현재 언어의 실제 성공 본문이다.</param>
    /// <returns>해당 성공 사건이면 <c>&lt;$Config,Done...=1&gt;</c> 접두가 붙은 같은 본문, 아니면 원문 본문이다.</returns>
    /// <remarks>
    /// 사용법: <see cref="Section"/>이 표시/실행 본문을 찾은 직후 호출한다. 조회 자체는 설정을 쓰지 않으며,
    /// 실제 Tell의 기존 Config 명령 경로가 값을 기록·저장한다. 브리핑·실패·시간 초과·다른 미션은 바꾸지 않는다.
    /// 2026-12-05 1.784에서 cpppj Mission.cpp의 PriestTrainingProgressBody(11.01 결함 수정1433)를 DN에 옮겼다.
    /// 태그를 본문 앞에 붙여 태그 제거 뒤 원래 줄바꿈과 버튼 배치를 유지한다.
    /// </remarks>
    private static string PriestTrainingProgressBody(string missionName, string sectionName, string body)
    {
        string mission = missionName.ToLowerInvariant(), section = sectionName.ToLowerInvariant(), key;
        if ((mission is "bc1menu76" or "bc1menu") && section.Length == 17 && section.StartsWith("ai", StringComparison.Ordinal)
            && section[2] is >= '2' and <= '7' && section[3..] == "priestcaptured") key = "Donebc1menu76";
        else if ((mission is "bc2bridging76" or "bc2bridging") && section is "ai2priestcaptured" or "succeeded") key = "Donebc2bridging76";
        else return body;
        return "<$Config," + key + "=1>" + body;
    }

    /// <summary>표시 언어가 바뀌어도 현재 월드의 실행 대본을 교체하지 않는다. 언어 파일 경로가 바뀐 경우만 동일 source로 익명 임시 Config를 읽는다. 실행 인공지능·SP·상태와 원문 키는 수정하지 않는다.</summary>
    /// <returns>표시용 임시 스크립트. 같은 파일이면 null이다.</returns>
    /// <remarks>2026-11-11 0.349에서 cpppj HEAD(`LocalizedDisplayScript`)를 반영했다. 익명 객체라 현재 mission의 등록 이름·우선권을 덮지 않는다.</remarks>
    private Config? LocalizedDisplayScript()
    {
        string path = _configuration.PathSpec("missionSpec", _name);
        // 같은 파일은 기존 캐시·원문 조회만 사용한다
        if (path.Length == 0 || path == _scriptPath) return null;
        var display = new Config(_configuration.Registry);
        if (_explicitSource)
        {
            byte[]? bytes = _source?.Invoke(path);
            if (bytes != null) display.LoadBytes(bytes);
        }
        else
        {
            // 명시 작업 source의 부재를 공식 번들로 우회하지 않는다
            byte[]? bytes = _configuration.Reader?.Invoke(path);
            if (bytes != null) display.LoadBytes(bytes);
        }
        if (!display.IsValid())
        {
            display.Dispose();
            return null;
        }
        return display;
    }

    /// <summary>현재 미션 Config에 00440640(접두부)으로 실행한다. Start의 tellAtList 작성과 같은 객체를 쓴다.</summary>
    /// <param name="prefix">섹션 이름 접두부.</param>
    public string SectionNames(string prefix) => _script.SectionNames(prefix);

    /// <summary>객체 접두부를 붙이지 않고 현재 미션 Config에 직접 기록한다. 전역 설정이 아닌 현재 mission 객체에 값을 기록한다.</summary>
    /// <param name="key">쓸 키.</param>
    /// <param name="value">쓸 값.</param>
    public bool Set(string key, string value) => _script.Set(key, value);

    /// <summary>버리면 등록을 푼다(원본 소멸자와 같다). 등록 해제를 잊은 미션 객체가 전역 조회를 오염시키지 않게 한다.</summary>
    public void Dispose()
    {
        _script.Dispose();
        GC.SuppressFinalize(this);
    }
}
