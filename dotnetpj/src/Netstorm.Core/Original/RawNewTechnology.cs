// 현재 기술 부모의 중복 조회·추가와 획득 뒤 snapshot·이름/그림·안내를 같은 원문 순서로 실행한다.
namespace Netstorm.Core.Original; // 기술 획득 공통 원문 본체.

/// <summary>기술 획득 원문이 현재 Session/Client 장치를 조회하는 선택 경계다.</summary>
/// <remarks>근거: cpppj/src/o/RawNewTechnology.h. 2026-12-17 2.220에서 R4-4 남음 2b Dais 로컬 기술 획득 종단용으로 포트했다.</remarks>
public sealed class NewTechnologyHooks
{
    /// <summary>현재 로컬 기술 부모 SID를 조회하는 실제 getter다.</summary>
    public Func<uint>? TechnologyParent { get; set; }
    /// <summary>부모 아래 기술 종류 WORD를 찾는 실제 내용물 조회다.</summary>
    public Func<uint, uint, uint, uint, uint>? Find { get; set; }
    /// <summary>없는 기술 종류를 부모 아래에 생성하는 실제 내용물 생성이다.</summary>
    public Action<uint, uint, uint, uint, uint, uint>? Create { get; set; }
    /// <summary>기술 추가 뒤 실제 Battle/Fort snapshot을 갱신하는 장치다.</summary>
    public Action? Snapshot { get; set; }
    /// <summary>현재 TYPE 물리 범위를 검증하고 TYPE 번호를 돌려주는 장치다.</summary>
    public Func<uint, uint>? Type { get; set; }
    /// <summary>TYPE 번호의 현재 언어 설명 이름을 돌려주는 장치다.</summary>
    public Func<uint, string>? Name { get; set; }
    /// <summary>현재 설정 값을 쓰는 실제 설정 장치다.</summary>
    public Action<string, string>? Configure { get; set; }
    /// <summary>56BYTE 지문 그림 형식에 signed TYPE 번호를 넣는 실제 format 장치다.</summary>
    public Func<string, int, string>? Format { get; set; }
    /// <summary>획득 완료 Tell 키를 실제 안내 창에 전달하는 장치다.</summary>
    public Action<string>? Tell { get; set; }
}

/// <summary>원문 00492a30 기술 획득 본체를 옮긴 공통 규칙이다.</summary>
/// <remarks>근거: cpppj/src/o/RawNewTechnology.cpp. 2026-12-17 2.220에서 포트했다.</remarks>
public static class RawNewTechnology
{
    /// <summary>원문 지문 그림 형식이다(56BYTE 버퍼 안의 고정 그림 형식).</summary>
    private const string Picture = "<!`\"%d.*`\">";

    /// <summary>선택된 원문 경계가 없으면 먼저 부분 효과를 남기지 않고 명시 실패한다.</summary>
    /// <typeparam name="T">필수 콜백 종류다.</typeparam>
    /// <param name="callback">호출자가 공급한 실제 장치다.</param>
    /// <param name="name">실패 문구에 남길 장치 이름이다.</param>
    /// <returns>검증된 실제 장치다.</returns>
    private static T Need<T>(T? callback, string name) where T : Delegate =>
        callback ?? throw new InvalidOperationException("기술 획득의 실제 선택 장치 미연결: " + name);

    /// <summary>현재 기술 부모 아래 기술을 추가하고 snapshot 뒤 이름/그림 설정과 Tell 안내를 실행한다.</summary>
    /// <param name="edition">실제 10.78 판본이어야 한다.</param>
    /// <param name="type">획득할 현재 TYPE 번호다.</param>
    /// <param name="hooks">현재 Session/Client 장치를 제공하는 실제 경계다.</param>
    /// <remarks>근거: cpppj/src/o/RawNewTechnology.cpp AcquireNewTechnology. 2026-12-17 2.220에서 포트했다.</remarks>
    public static void Acquire(OriginalEdition edition, uint type, NewTechnologyHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(hooks);
        // 원문은 10.78 경계만 허용한다.
        if (edition != OriginalEdition.Patch1078) throw new ArgumentException("기술 획득 부모는 실제 10.78 경계가 필요하다", nameof(edition));
        // 첫 조회 결과는 버리고 두 번째 조회로 실제 부모를 읽는다(원문 getter 호출 순서 보존).
        _ = Need(hooks.TechnologyParent, nameof(hooks.TechnologyParent))();
        uint parent = Need(hooks.TechnologyParent, nameof(hooks.TechnologyParent))();
        // 부모 아래 같은 기술 종류가 없을 때만 현재 부모를 다시 읽어 실제 기술 내용물을 만든다.
        if (Need(hooks.Find, nameof(hooks.Find))(parent, 4, type, 0) == 0)
            Need(hooks.Create, nameof(hooks.Create))(Need(hooks.TechnologyParent, nameof(hooks.TechnologyParent))(), type, 0, 4, 0x10, 0);
        Need(hooks.Snapshot, nameof(hooks.Snapshot))();
        uint record = Need(hooks.Type, nameof(hooks.Type))(type);
        string name = Need(hooks.Name, nameof(hooks.Name))(record);
        // C 문자열처럼 첫 NUL 앞까지만 설정 값으로 쓴다.
        Need(hooks.Configure, nameof(hooks.Configure))("global.newTechName", Text(name));
        string picture = Need(hooks.Format, nameof(hooks.Format))(Picture, unchecked((int)type));
        Need(hooks.Configure, nameof(hooks.Configure))("global.newTechPic", Text(picture));
        Need(hooks.Tell, nameof(hooks.Tell))("NewTech");
    }

    /// <summary>원문 C 문자열처럼 첫 NUL 앞까지만 보존한다.</summary>
    /// <param name="value">잘라 읽을 문자열이다.</param>
    /// <returns>첫 NUL 이전 문자열이다.</returns>
    private static string Text(string value)
    {
        int nul = value.IndexOf('\0');
        return nul < 0 ? value : value[..nul];
    }
}
