using System.Globalization;
using System.Text;
using Netstorm.Assets;
using Netstorm.Client.Mission;
using Netstorm.Core.Original;

namespace Netstorm.Client.Gump; // 실제 Config 등록부와 HTML 창 사이의 Tell 경계다.

/// <summary>Tell의 마지막 원본 이름을 NUL 포함 256바이트에 보관한다.</summary>
public sealed class TellSectionState
{
    /// <summary>현재 이름과 NUL 뒤 잔여 바이트를 같은 수명에 보관한다.</summary>
    public byte[] Current { get; } = new byte[256];
}

/// <summary>Tell 조회 시 실제 선택된 설정과 이전 이름 경계다.</summary>
public sealed class TellSectionHooks
{
    /// <summary>현재 이름이 달라지기 직전 이전 이름을 기록한다.</summary>
    public Action<string>? Prior { get; init; }
    /// <summary>첫 점 앞의 등록 객체에서 뒷부분 섹션을 찾는다.</summary>
    public Func<string, string, string?>? Named { get; init; }
    /// <summary>현재 미션의 전체 이름을 조회한다.</summary>
    public Func<string, string?>? Mission { get; init; }
    /// <summary>매번 새 Tell 설정을 적재해 전체 이름을 조회한다.</summary>
    public Func<string, string?>? Fallback { get; init; }
}

/// <summary>Tell 대상의 매개변수를 순차 치환하고 같은 param 객체에 붙인다.</summary>
public static class TellParameters
{
    /// <summary>첫 NUL 앞까지의 원본 BYTE 표현을 반환한다.</summary>
    private static string CString(string text) { int end = text.IndexOf('\0'); return end < 0 ? text : text[..end]; }

    /// <summary>원본 1024BYTE 지역 복사와 80BYTE 토큰 helper로 이름 및 인자를 읽는다.</summary>
    /// <param name="source">Latin1으로 보존한 원본 BYTE 문자열.</param>
    /// <param name="substitute">현재 param을 볼 수 있는 치환기.</param>
    /// <param name="append">같은 param에 서식이 완성된 항목을 붙이는 함수.</param>
    public static string Parse(string source, Func<string, string>? substitute, Action<string>? append)
    {
        ArgumentNullException.ThrowIfNull(source);
        source = CString(source);
        if (source.Length >= 1024) throw new ArgumentException("Tell 원본 1024BYTE 지역 입력 범위 초과");
        RawTextTokenResult name = RawTextToken.Read(source, 0, "("); int offset = name.Next; uint index = 1;
        // 마지막 빈 토큰에서 끝내며 앞 인자의 설정 변경을 다음 치환이 관측한다.
        while (true)
        {
            RawTextTokenResult token = RawTextToken.Read(source, offset, ",)"); offset = token.Next;
            if (token.Text.Length == 0) break;
            if (substitute is null || append is null) throw new InvalidOperationException("Tell 매개변수 치환/Append 미연결");
            string value = CString(substitute(token.Text));
            append(index.ToString(CultureInfo.InvariantCulture) + "=\"" + value + "\""); index++;
        }
        return name.Text;
    }
}

/// <summary>Tell 이름 이력과 등록 객체·미션·새 tell 파일의 조회 순서를 구현한다.</summary>
public static class TellSection
{
    /// <summary>선택된 경계만 요구한다.</summary>
    private static T Need<T>(T? value) where T : Delegate => value ?? throw new InvalidOperationException("Tell 선택 경계 미연결");
    /// <summary>원본 문자열 첫 NUL 이전만 읽는다.</summary>
    private static string CString(string text) { int end = text.IndexOf('\0'); return end < 0 ? text : text[..end]; }
    /// <summary>ASCII 문자만 소문자로 바꿔 원본 이력 이름을 비교한다.</summary>
    private static string Lower(string text) => string.Concat(text.Select(c => c is >= 'A' and <= 'Z' ? (char)(c + 32) : c));
    /// <summary>원본 BYTE 표현을 설정의 유니코드 경계로 변환한다.</summary>
    /// <remarks>2026-12-13 2.046에서 cpppj `DecodeDisplayText`와 같게 고쳤다. 한글 등 확장 시퀀스를 한 문자로 읽는다.</remarks>
    private static string Decode(string raw) => ExtendedText.DecodeDisplayText(Encoding.Latin1.GetBytes(raw));
    /// <summary>설정의 치환 결과를 원본 BYTE 표현으로 변환한다.</summary>
    /// <remarks>2026-12-13 2.046에서 cpppj `EncodeDisplayText`와 같게 고쳤다. 한글 등 확장 대상은 4바이트 시퀀스로 만든다.</remarks>
    private static string Encode(string value) => Encoding.Latin1.GetString(ExtendedText.EncodeDisplayText(value));

    /// <summary>이름을 먼저 저장하고 등록된 접두·미션·fallback 순으로 본문을 선택한다.</summary>
    public static string? Find(TellSectionState state, string name, TellSectionHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(name); ArgumentNullException.ThrowIfNull(hooks);
        string local = CString(name);
        if (local.Length >= state.Current.Length) throw new ArgumentException("Tell 이름 256BYTE 범위 초과");
        int end = Array.IndexOf(state.Current, (byte)0);
        if (end < 0) throw new InvalidOperationException("Tell 현재 이름 NUL 없음");
        string previous = Encoding.Latin1.GetString(state.Current, 0, end);
        if (Lower(previous) != Lower(local)) Need(hooks.Prior)(previous);
        Encoding.Latin1.GetBytes(local, state.Current); state.Current[local.Length] = 0;
        int dot = local.IndexOf('.');
        if (dot >= 0 && Need(hooks.Named)(local[..dot], local[(dot + 1)..]) is { } named) return named;
        if (Need(hooks.Mission)(local) is { } mission) return mission;
        return Need(hooks.Fallback)(local);
    }

    /// <summary>동일 Config 등록부와 파일 reader로 섹션을 찾는다. 빈 본문과 누락은 구분한다.</summary>
    /// <remarks>2026-12-13 2.046에서 임시 tell 적재를 `ConfigInterface.LoadFile`과 같은 공개 입구로 바꿨다. `Reader` 직접 호출과 같은 바이트를 읽는다.</remarks>
    public static string? FindInConfig(TellSectionState state, string name, ConfigInterface config, Func<string, string?>? mission)
    {
        ArgumentNullException.ThrowIfNull(config);
        string? body = Find(state, name, new TellSectionHooks
        {
            Prior = previous => config.Set("global.priorTell", Decode(previous)),
            Named = (prefix, section) => config.Registry.FindByName(Decode(prefix))?.Section(Decode(section)),
            Mission = target => mission?.Invoke(Decode(target)),
            Fallback = target =>
            {
                using var temporary = new Config(config.Registry, "tell");
                string path = config.PathSpec("missionSpec", "tell");
                config.LoadFile(temporary, path);
                return temporary.Section(Decode(target));
            }
        });
        // 현재 설정의 언어를 제품 Tell 확장에도 전달해 버전 창과 추가 항목을 같은 언어로 표시한다.
        if (body is null) return null;
        string shown = ProductPresentation.TellBody(name, body, ClientSurfaceGlobals.RootLanguageNumber(config.Configuration.Get("currentLanguage")));
        return string.Equals(CString(name), KeepIslandStages.ListName + ".overview", StringComparison.OrdinalIgnoreCase) ? WithEndless(shown, config) : shown;
    }

    /// <summary>21차 캠페인의 스테이지 목록에 무한 모드 행을 더한다. 1스테이지를 깨야 고를 수 있다.</summary>
    /// <param name="body">목록 대본의 본문이다.</param>
    /// <param name="config">문구를 담은 목록 대본과 진행 값을 읽을 같은 설정이다.</param>
    /// <remarks>2027-01-01 DN 2.524(DN-KYIS-19)에서 추가했다.</remarks>
    private static string WithEndless(string body, ConfigInterface config)
    {
        using var list = new Config(config.Registry, "keepIslandTexts"); config.LoadFile(list, config.PathSpec("missionSpec", KeepIslandStages.ListName));
        return KeepIslandText.AddEndless(body, key => list.GetRaw(key) ?? "", config.GetInt("DoneKeepIsland1") != 0, config.GetInt("Done" + KeepIslandStages.EndlessName));
    }

    /// <summary>실제 param을 창 생성 전체 동안 등록하고 본문 발견 여부와 생성 serial을 반환한다.</summary>
    public static (bool Found, uint Serial) ShowInConfig(TellSectionState state, string target, uint suppress,
        ConfigInterface config, Func<string, string?>? mission, Func<string, uint, uint, uint, uint>? show)
    {
        ArgumentNullException.ThrowIfNull(config);
        using var parameters = new Config(config.Registry, "param");
        string name = TellParameters.Parse(target, value => Encode(config.SubstituteLocal(Decode(value))), line => parameters.Append(Decode(line)));
        string? body = FindInConfig(state, name, config, mission);
        return body is null ? (false, 0) : (true, Need(show)(body, suppress, 0, 0));
    }
}
