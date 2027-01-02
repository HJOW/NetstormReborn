using System.Text;
using Netstorm.Core.Original;

// 새 맵의 기본 시나리오를 만들고, 편집 중인 설정값을 현재 게임 설정으로 풀어 보인다. 맵 파일은 EditorMapStore가 맡는다.
namespace Netstorm.Client.Host;

/// <summary>편집 화면이 쓰는 시나리오 도우미다. 파일과 실제 전역 설정은 바꾸지 않는다.</summary>
/// <remarks>2026-12-31 2.518에서 언어별 파일을 열고 저장하던 정책을 없앴다. 맵은 nsmap 파일 하나에 저장한다.</remarks>
public sealed class EditorScenarioFiles
{
    /// <summary>현재 설정과 등록부다. 계산은 이 객체를 변경하지 않는다.</summary>
    private readonly ConfigInterface _configuration;

    /// <summary>현재 설정을 빌린다.</summary>
    /// <param name="configuration">실제 게임 설정이다.</param>
    public EditorScenarioFiles(ConfigInterface configuration) => _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));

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
}
