using System.Text;
using Netstorm.Core.Original;

// 편집 작업본의 시나리오 경로와 기본 English 파일을 같은 장부에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>현재 언어와 English의 실제 설정 경로다.</summary>
/// <param name="Requested">현재 언어의 시나리오 경로다.</param>
/// <param name="English">English 시나리오 경로다.</param>
public readonly record struct EditorScenarioPaths(string Requested, string English);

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

    /// <summary>설정 등록 순서와 현재 값을 독립 복제하여 현재 언어와 English 경로를 계산한다.</summary>
    /// <remarks>실제 언어·설정·등록부에는 쓰지 않는다. `missionSpec`의 간접 참조와 local.1은 같은 Config 문법으로 해석한다.</remarks>
    public EditorScenarioPaths ResolvePaths(string map)
    {
        CheckMap(map);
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
            Config target = selected ?? throw new InvalidOperationException("시나리오 경로의 실제 설정 사본 누락");
            using var local = new Config(snapshot, "local");
            local.Assign("1=\"" + map + "\"\r\n");
            string requested = target.Get("missionSpec") ?? "";
            target.Set("currentLanguage", "english");
            string english = target.Get("missionSpec") ?? "";
            if (requested.Length == 0 || english.Length == 0) throw new InvalidOperationException("시나리오 missionSpec 경로가 비었습니다");
            return new(requested, english);
        }
        finally
        {
            // 복제된 설정 객체만 등록부에서 반납하며 원래 설정에는 영향을 주지 않는다.
            foreach (Config copy in copies) copy.Dispose();
        }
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
