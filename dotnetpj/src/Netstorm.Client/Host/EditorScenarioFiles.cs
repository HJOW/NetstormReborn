using System.Text;
using Netstorm.Core.Original;

// 편집 작업본의 시나리오 경로와 기본 English 파일을 같은 장부에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>현재 언어와 English의 실제 설정 경로다.</summary>
/// <param name="Requested">현재 언어의 시나리오 경로다.</param>
/// <param name="English">English 시나리오 경로다.</param>
public readonly record struct EditorScenarioPaths(string Requested, string English);

/// <summary>편집 중인 시나리오 파일의 저장 대상과 최초 내용이다.</summary>
/// <remarks>2026-12-19 2.323에서 추가했다.</remarks>
public sealed class EditorScenarioOpened
{
    /// <summary>연 문서와 저장 대상을 묶는다.</summary>
    public EditorScenarioOpened(string map, string path, ScenarioDocument document, byte[]? baseline, bool deleted)
    {
        Map = map; Path = path; Document = document; Baseline = baseline; Deleted = deleted;
    }

    /// <summary>맵 이름이다.</summary>
    public string Map { get; }

    /// <summary>저장 대상 경로다.</summary>
    public string Path { get; }

    /// <summary>마지막으로 읽거나 저장한 문서다.</summary>
    public ScenarioDocument Document { get; private set; }

    /// <summary>동시 수정을 감지할 기준 바이트다. 파일이 없었으면 null이다.</summary>
    public byte[]? Baseline { get; private set; }

    /// <summary>삭제한 English를 다시 쓰려는 문서인지다.</summary>
    public bool Deleted { get; private set; }

    /// <summary>저장에 성공한 내용을 새 기준으로 잡는다.</summary>
    internal void Saved(byte[] bytes)
    {
        Baseline = bytes; Document = ScenarioDocument.FromBytes(bytes); Deleted = false;
    }
}

/// <summary>원본 파일을 덮지 않고 편집 작업본에 기본 시나리오를 준비한다.</summary>
public sealed class EditorScenarioFiles
{
    /// <summary>같은 편집 작업본과 이관 장부다.</summary>
    private readonly EditorCatalogWorkspace _workspace;
    /// <summary>현재 설정과 등록부다. 경로 계산은 이 객체를 변경하지 않는다.</summary>
    private readonly ConfigInterface _configuration;

    /// <summary>현재 편집 작업본과 설정을 빌린다. 생성 시 파일을 읽거나 쓰지 않는다.</summary>
    public EditorScenarioFiles(EditorCatalogWorkspace workspace, ConfigInterface configuration)
    {
        _workspace = workspace ?? throw new ArgumentNullException(nameof(workspace));
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
    }

    /// <summary>시나리오 파일 이름이 원문 ASCII 영숫자·밑줄·공백 정책에 맞는지 검사한다.</summary>
    private static void CheckMap(string map)
    {
        ArgumentNullException.ThrowIfNull(map);
        if (map.Length == 0) throw new ArgumentException("시나리오의 현재 맵 이름이 비었습니다", nameof(map));
        // 경로 구분자와 Config 치환 문자를 포함해 허용하지 않은 문자는 파일 접근 전에 거부한다.
        foreach (char value in map)
            if (!(value is >= 'A' and <= 'Z' or >= 'a' and <= 'z' or >= '0' and <= '9' or '_' or ' '))
                throw new ArgumentException("시나리오 파일명은 ASCII 영숫자·밑줄·공백만 허용합니다", nameof(map));
    }

    /// <summary>현재 언어와 English의 시나리오 경로를 설정 사본에서 계산한다.</summary>
    /// <param name="map">맵 이름이다.</param>
    /// <returns>요청 언어 경로와 English 경로다.</returns>
    public EditorScenarioPaths ResolvePaths(string map)
    {
        CheckMap(map);
        return WithSnapshot((snapshot, target) =>
        {
            using var local = new Config(snapshot, "local");
            local.Assign("1=\"" + map + "\"\r\n");
            string requested = target.Get("missionSpec") ?? "";
            target.Set("currentLanguage", "english");
            string english = target.Get("missionSpec") ?? "";
            if (requested.Length == 0 || english.Length == 0) throw new InvalidOperationException("시나리오 missionSpec 경로가 비었습니다");
            return new EditorScenarioPaths(requested, english);
        });
    }

    /// <summary>편집 중인 문서를 mission 설정으로 놓고 한 키의 치환값을 계산한다.</summary>
    /// <param name="document">편집 문서다.</param>
    /// <param name="key">키다.</param>
    /// <returns>치환한 값이며 없으면 빈 문자열이다.</returns>
    /// <remarks>2026-12-19 2.323에서 cpppj ResolveEditorScenarioField를 옮겼다.</remarks>
    public string ResolveField(ScenarioDocument document, string key)
    {
        ArgumentNullException.ThrowIfNull(document);
        return WithSnapshot((snapshot, _) =>
        {
            using var mission = new Config(snapshot, "mission");
            mission.Assign(document.Text);
            return mission.Get("mission." + key) ?? "";
        });
    }

    /// <summary>등록 순서와 이름을 보존한 설정 사본에서 계산한다. 원래 설정은 바꾸지 않는다.</summary>
    private T WithSnapshot<T>(Func<ConfigRegistry, Config, T> body)
    {
        var original = _configuration.Registry;
        var snapshot = new ConfigRegistry { Environment = original.Environment, RegistryValue = original.RegistryValue };
        var copies = new List<Config>();
        try
        {
            Config? selected = null;
            // 등록 순서와 이름 없는 객체를 보존해 실제 설정의 조회 우선순위를 유지한다.
            foreach (Config source in original.Objects)
            {
                string prefix = source.Prefix;
                var copy = new Config(snapshot, prefix.Length == 0 ? null : prefix[..^1]) { EnvironmentEnabled = source.EnvironmentEnabled };
                copies.Add(copy);
                if (source.IsValid()) copy.Assign(source.Text);
                if (ReferenceEquals(source, _configuration.Configuration)) selected = copy;
            }

            return body(snapshot, selected ?? throw new InvalidOperationException("시나리오 경로의 실제 설정 사본 누락"));
        }
        finally
        {
            // 복제한 설정 객체만 반납한다.
            foreach (Config copy in copies) copy.Dispose();
        }
    }

    /// <summary>편집할 문서를 연다. 요청 언어 → English → 새 기본 문서 순서다. 손상된 파일을 기본값으로 덮지 않는다.</summary>
    /// <param name="map">맵 이름이다.</param>
    /// <returns>문서와 저장 대상이다.</returns>
    public EditorScenarioOpened Open(string map)
    {
        EditorScenarioPaths paths = ResolvePaths(map);
        if (ReadExisting(paths.Requested) is byte[] requested) return new(map, paths.Requested, ScenarioDocument.FromBytes(requested), requested, false);
        if (!SamePath(paths.Requested, paths.English) && ReadExisting(paths.English) is byte[] english)
            return new(map, paths.English, ScenarioDocument.FromBytes(english), english, false);
        return new(map, paths.English, ScenarioDocument.CreateDefault(map), null, _workspace.Deleted(paths.English));
    }

    /// <summary>편집 중 파일이 바뀌지 않았으면 원자적으로 저장한다.</summary>
    /// <param name="opened">연 문서의 저장 대상이다. 성공하면 기준 바이트를 새로 잡는다.</param>
    /// <param name="document">저장할 문서다.</param>
    /// <param name="explicitSave">사용자가 Save를 눌렀는지다. 삭제한 파일은 명시 저장만 다시 만든다.</param>
    public void Save(EditorScenarioOpened opened, ScenarioDocument document, bool explicitSave)
    {
        ArgumentNullException.ThrowIfNull(opened);
        ArgumentNullException.ThrowIfNull(document);
        if (opened.Deleted && !explicitSave) throw new InvalidOperationException("삭제한 시나리오는 Scenario의 Save로 다시 작성해야 합니다");
        byte[]? current = ReadExisting(opened.Path);
        if (!(current is null ? opened.Baseline is null : opened.Baseline is not null && current.AsSpan().SequenceEqual(opened.Baseline)))
            throw new IOException("시나리오 파일이 편집 중 다른 곳에서 바뀌었거나 삭제되었습니다");
        byte[] bytes = document.Serialize();
        if (current is not null && current.AsSpan().SequenceEqual(bytes)) return;
        _workspace.Files.WriteAtomic(_workspace.Resolve(opened.Path), bytes);
        opened.Saved(bytes);
    }

    /// <summary>파일이 없으면 null이고, 있는데 읽지 못하면 예외다.</summary>
    private byte[]? ReadExisting(string path)
    {
        byte[]? bytes = _workspace.Read(path);
        if (bytes is null && File.Exists(_workspace.Resolve(path))) throw new IOException("기존 시나리오 파일 읽기 실패");
        return bytes;
    }

    /// <summary>대소문자와 구분자만 다른 경로는 같은 파일이다.</summary>
    private static bool SamePath(string first, string second) =>
        string.Equals(first.Replace('\\', '/'), second.Replace('\\', '/'), StringComparison.OrdinalIgnoreCase);

    /// <summary>Save as의 새 이름으로 English와 현재 언어 시나리오 파일을 복사한다.</summary>
    /// <param name="previous">지금 맵 이름이다.</param>
    /// <param name="next">새 맵 이름이다. 대소문자만 다르면 아무것도 하지 않는다.</param>
    /// <remarks>
    /// 대상에 내용이 다른 파일이 있으면 아무것도 쓰기 전에 거부한다. 근거: cpppj src/client/EditorScenarioFiles.cpp::CopyAs다.
    /// 2026-12-20 2.327에서 추가했다(그전에는 편집 Save as가 게임을 종료했다).
    /// </remarks>
    public void CopyAs(string previous, string next)
    {
        CheckMap(previous); CheckMap(next);
        if (string.Equals(previous, next, StringComparison.OrdinalIgnoreCase)) return;
        EditorScenarioPaths old = ResolvePaths(previous), target = ResolvePaths(next);
        var copies = new List<(string Path, byte[] Bytes)>();
        // English와 현재 언어만 복사하며 둘이 같은 경로면 한 번만 쓴다.
        foreach (var (from, to) in new[] { (old.English, target.English), (old.Requested, target.Requested) })
        {
            if (copies.Any(item => SamePath(item.Path, to)) || ReadExisting(from) is not byte[] bytes) continue;
            if (ReadExisting(to) is byte[] existing && !existing.AsSpan().SequenceEqual(bytes))
                throw new IOException("Save as 대상 시나리오가 이미 있고 내용이 다릅니다: " + to);
            copies.Add((to, bytes));
        }

        // 모두 확인한 뒤에 쓴다.
        foreach (var (path, bytes) in copies) _workspace.Files.WriteAtomic(_workspace.Resolve(path), bytes);
    }

    /// <summary>허용된 맵 이름으로 CPP 기본 Tutorial 문서의 UTF-8 BOM과 CRLF 바이트를 만든다.</summary>
    public static byte[] CreateDefaultEnglish(string map)
    {
        CheckMap(map);
        string text = "[Header]\r\nmissionType=\"Tutorial\"\r\nmissionNumber=1\r\ntutorialNumber=0\r\ntitle=\"" + map +
            "\"\r\nmyStartMoney=5000\r\nmyTech=\"all\"\r\nmoreGeysers=0\r\n\r\n[Options]\r\n\r\n[A.]\r\n<h2>" + map +
            "</h2>\r\n$Button=Go!,DoNothing,0\r\n\r\n[END]\r\n";
        byte[] content = Encoding.UTF8.GetBytes(text);
        byte[] result = new byte[content.Length + 3];
        result[0] = 0xef; result[1] = 0xbb; result[2] = 0xbf; content.CopyTo(result, 3);
        return result;
    }

    /// <summary>기존 파일과 삭제 표식을 보존하고 실제 부재인 English만 작업본에 원자적으로 생성한다.</summary>
    /// <returns>파일이 이미 있거나 생성되면 참, 사용자가 삭제한 항목이면 거짓이다.</returns>
    public bool EnsureEnglish(string map)
    {
        EditorScenarioPaths paths = ResolvePaths(map);
        if (_workspace.Read(paths.English) is not null) return true;
        string destination = _workspace.Resolve(paths.English);
        if (File.Exists(destination) || Directory.Exists(destination)) throw new IOException("기존 시나리오 파일 읽기 실패");
        if (_workspace.Deleted(paths.English)) return false;
        _workspace.Files.WriteAtomic(destination, CreateDefaultEnglish(map));
        return true;
    }
}
