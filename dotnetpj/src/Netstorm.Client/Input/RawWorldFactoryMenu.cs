// 원본 Factory 지식 목록은 생산 포함 여부/허용/테마/슬롯·정렬의 서로 다른 조건을 보존한다.
using System.Buffers.Binary;
using Netstorm.Client.Gump;
using Netstorm.Core.Original;

// 키보드와 마우스 입력을 다루는 네임스페이스다. 이 파일에는 WorldFactoryMenuState, WorldFactoryMenuHooks, WorldFactoryMana 등 형식이 있다.
namespace Netstorm.Client.Input;

/// <summary>실제 명령·제외 TYPE 전역이다. 다른 종류의 생산 금지 목록과 합치지 않는다.</summary>
/// <remarks>근거: cpppj src/client/RawFactoryMenu.h 7~11행이다. 2026-12-14 R6-G5c2b3에서 추가했다.</remarks>
public sealed class WorldFactoryMenuState
{
    /// <summary>원문 전초 타입이다.</summary>
    public uint Outpost { get; set; } = 126;
    /// <summary>원문 마나 타입이다.</summary>
    public uint ManaType { get; set; } = 103;
    /// <summary>원문 도움말 명령이다.</summary>
    public uint HelpCommand { get; set; } = 0x02000017;
    /// <summary>원문 연구 명령이다.</summary>
    public uint ResearchCommand { get; set; } = 0x03000080;
    /// <summary>원문 빈 목록 명령이다.</summary>
    public uint EmptyCommand { get; set; } = 0x02000089;
    /// <summary>원문 업그레이드 명령이다.</summary>
    public uint UpgradeCommand { get; set; } = 0x03000032;
    /// <summary>원문 제외 전역 순서다.</summary>
    public uint[] Excluded { get; set; } = [158, 133, 100, 101, 102, 84, 122, 121, 138, 144, 150, 73, 123, 124, 125, 85, 86, 87, 88, 126];
}

/// <summary>실제 게임 조회는 Session, 문자열과 작성/토큰은 Client의 장기 controlled 메뉴에 연결한다.</summary>
/// <remarks>근거: cpppj src/client/RawFactoryMenu.h 13~30행이다. 2026-12-14 R6-G5c2b3에서 추가했다.</remarks>
public sealed class WorldFactoryMenuHooks
{
    /// <summary>현재 로컬 소유자다.</summary>
    public Func<uint>? LocalOwner { get; init; }
    /// <summary>실제 편집 DWORD의 현재 비영 여부다.</summary>
    public Func<bool>? Editor { get; init; }
    /// <summary>부모·순번의 종류 WORD다.</summary>
    public Func<int, uint, uint>? TechnologyType { get; init; }
    /// <summary>현재 가상 용량이다.</summary>
    public Func<int, int>? Capacity { get; init; }
    /// <summary>현재 가상 개수다.</summary>
    public Func<int, int>? Level { get; init; }
    /// <summary>같은 TotalMade와 현재 Player Deck의 조회다.</summary>
    public Func<uint, bool>? Allowed { get; init; }
    /// <summary>같은 TotalMade와 현재 Player Deck의 조회다.</summary>
    public Func<uint, bool>? InProduction { get; init; }
    /// <summary>같은 원본 정수 비용 표다.</summary>
    public Func<uint, int>? Cost { get; init; }
    /// <summary>원본 현재 SP를 읽는다.</summary>
    public Func<uint, float>? Money { get; init; }
    /// <summary>실제 TYPE의 번역 설명이다.</summary>
    public Func<uint, string>? Description { get; init; }
    /// <summary>실제 TYPE의 요구 에너지 문자열이다.</summary>
    public Func<uint, string>? Mana { get; init; }
    /// <summary>현재 실제 도움말 표시 원문이다.</summary>
    public Func<string>? HelpWord { get; init; }
    /// <summary>번역과 원본 고정 서식이다.</summary>
    public Func<string, IReadOnlyList<PriestMenuArgument>, string>? Format { get; init; }
    /// <summary>같은 새 메뉴 칸을 만든다.</summary>
    public Action? BeginFancy { get; init; }
    /// <summary>실제 제목 작성이다.</summary>
    public Action<string>? Title { get; init; }
    /// <summary>실제 머리 작성이다.</summary>
    public Action<string>? Header { get; init; }
    /// <summary>같은 현재 칸 취득이다.</summary>
    public Func<uint>? TakeMenu { get; init; }
    /// <summary>실제 하위 메뉴 작성이다.</summary>
    public Action<string, uint>? Submenu { get; init; }
    /// <summary>실제 항목 작성이다. 원본 포함/활성 구분과 문자열 인자는 호출자가 같은 수명 표로 부호화한다.</summary>
    public Action<string, uint, WorldObjectMenuParameter, bool, bool>? Item { get; init; }
    /// <summary>같은 현재 기술 부모다.</summary>
    public Func<uint>? CurrentTechnology { get; init; }
    /// <summary>실제 Damageable 부모 메뉴다.</summary>
    public Action<int>? BaseMenu { get; init; }
}

/// <summary>4735c0의 ASCII 마나 문자를 원본 그림자/활성 프레임으로 바꾼다. 점은 출력·활성 개수에서 제외한다.</summary>
/// <remarks>근거: cpppj src/client/RawFactoryMenu.cpp 18~28행이다. 2026-12-14 R6-G5c2b3에서 추가했다.</remarks>
public static class WorldFactoryMana
{
    /// <summary>실제 540ad8 문자열의 물리 그림 순서다.</summary>
    private const string Letters = "wrtsWRTS.?>";

    /// <summary>원문 C 문자열의 첫NUL에서 멈추며 연속 점은 개수에 넣지 않는다.</summary>
    public static string Format(string text, int active, uint manaType)
    {
        string result = ""; int count = 0;
        // 글자마다 글자 표에서 마나 글자 프레임 번호를 찾아 잇는다.
        foreach (char letter in text)
        {
            if (letter == '\0') break; if (letter == '.') continue;
            if (letter >= 128) throw new ArgumentOutOfRangeException(nameof(text), "마나 원본 signed ASCII 표 범위");
            int found = Letters.IndexOf(letter, StringComparison.Ordinal); int frame = found < 0 ? 0 : found;
            if (count < active) frame += 11;
            result += "~[I" + manaType + "." + frame + "]"; count++;
        }
        if (result.Length >= 250) throw new InvalidOperationException("원문 마나 문자열250바이트 진단");
        return result;
    }
}

/// <summary>454c00/4540d0/4752b0의 원본 순서·지식 정렬·슬롯 계산만 수행한다. 생산 명령 실행은 별도다.</summary>
/// <remarks>호출자는 완전히 공개된 같은 Session의 실제 Pool·188TYPE에서 사용한다. 근거: cpppj src/client/RawFactoryMenu.cpp 52~96행이다. 2026-12-14 R6-G5c2b3에서 추가했다.</remarks>
public sealed class RawWorldFactoryMenu
{
    /// <summary>같은 단일 풀이다.</summary>
    private readonly RawSidPool _pool;
    /// <summary>같은 현재 TYPE 표다.</summary>
    private readonly IReadOnlyList<OriginalTypeRecord> _types;
    /// <summary>같은 실제 내용물 검색 정책이다.</summary>
    private readonly ContainedFinderState _contained;
    /// <summary>실제 제외 목록이다.</summary>
    private readonly RawPostPopList _excluded;
    /// <summary>실제 명령·타입 전역이다.</summary>
    private readonly WorldFactoryMenuState _state;
    /// <summary>같은 게임·번역·controlled 메뉴 경계다.</summary>
    private readonly WorldFactoryMenuHooks _hooks;

    /// <summary>생성 중 게임 상태/메뉴를 바꾸지 않고 단일 참조만 보관한다.</summary>
    public RawWorldFactoryMenu(RawSidPool pool, IReadOnlyList<OriginalTypeRecord> types, ContainedFinderState contained,
        RawPostPopList excluded, WorldFactoryMenuState state, WorldFactoryMenuHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(types);
        ArgumentNullException.ThrowIfNull(contained); ArgumentNullException.ThrowIfNull(excluded);
        ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(hooks);
        if (pool.Edition != OriginalEdition.Patch1078 || types.Count != 188) throw new ArgumentException("Factory 메뉴10.78 실제 저장소 필요");
        _pool = pool; _types = types; _contained = contained; _excluded = excluded; _state = state; _hooks = hooks;
    }

    /// <summary>선택된 실제 경계가 미연결이면 빈 성공 대신 즉시 알린다.</summary>
    private static T Need<T>(T? hook) where T : Delegate => hook ?? throw new InvalidOperationException("Factory 메뉴 실제 조회/작성 미연결");
    /// <summary>같은 +a8/+ac를 가진 두 원본 Factory 표만 받는다.</summary>
    private ReadOnlySpan<byte> Raw(int sid)
    {
        if (sid <= 0 || sid >= _pool.Capacity) throw new ArgumentOutOfRangeException(nameof(sid));
        ReadOnlySpan<byte> raw = _pool.Slot(sid);
        uint table = BinaryPrimitives.ReadUInt32LittleEndian(raw);
        if (table != 0x509148u && table != 0x509210u) throw new InvalidOperationException("Factory 메뉴 파생 가상 표 미복원");
        return raw;
    }
    /// <summary>번역/조회 후에도 실제 타입 번호를 현재 표에서 읽는다.</summary>
    private OriginalTypeRecord Type(uint type) => type < _types.Count ? _types[(int)type] : throw new ArgumentOutOfRangeException(nameof(type));
    /// <summary>실제 번역 서식의 첫NUL/원본 스택 버퍼 한도를 유지한다.</summary>
    private string Format(string key, params PriestMenuArgument[] arguments)
    {
        string result = Need(_hooks.Format)(key, arguments);
        int nul = result.IndexOf('\0'); if (nul >= 0) result = result[..nul];
        if (result.Length >= 256) throw new InvalidOperationException("Factory 메뉴 원본 서식256바이트 한도");
        return result;
    }

    /// <summary>0은 번역된 None이다. 음수는 원본 repeat가 빈 문자열을 만드는 별도 경로다.</summary>
    public string Slots(int count)
    {
        string none = Format("None");
        if (count == 0) return none; if (count < 0) return "";
        if (count >= 256) throw new ArgumentOutOfRangeException(nameof(count), "Factory 슬롯 원본256바이트 버퍼");
        return WorldFactoryMana.Format(new string('?', count), -1, _state.ManaType);
    }

    /// <summary>내 일반 Factory만 특수 메뉴를 붙이고 Damageable 부모는 항상 마지막에 실행한다.</summary>
    /// <remarks>근거: cpppj src/client/RawFactoryMenu.cpp 52~54행이다.</remarks>
    public void Open(int factory)
    {
        if (Raw(factory)[34] == Need(_hooks.LocalOwner)() && Raw(factory)[10] != _state.Outpost) Available(factory);
        Need(_hooks.BaseMenu)(factory);
    }

    /// <summary>같은 종류가 중복돼도 항목은 각각 작성하며 남은 슬롯은 처음 한 번만 줄인다.</summary>
    /// <returns>남은 슬롯 수다.</returns>
    /// <remarks>근거: cpppj src/client/RawFactoryMenu.cpp 56~68행이다.</remarks>
    public int CurrentProduction(int factory)
    {
        Need(_hooks.BeginFancy)(); Need(_hooks.Title)(Format("Current Production\n"));
        int remaining = Need(_hooks.Capacity)(factory);
        var seen = new bool[255]; int written = 0;
        var finder = new RawContainedFinder(_pool, _contained);
        // 공장에 담긴 생산 항목을 돌며 타입을 중복 없이 모은다.
        for (int sid = finder.Begin(factory); sid != 0; sid = finder.Next())
        {
            ReadOnlySpan<byte> raw = _pool.Slot(sid);
            if ((raw[20] & 0x10) == 0) continue;
            uint type = BinaryPrimitives.ReadUInt16LittleEndian(raw[18..]); _ = Type(type);
            if (type >= (uint)seen.Length) throw new ArgumentOutOfRangeException(nameof(factory), "Factory 생산 중복 표 범위");
            if (Need(_hooks.Allowed)(type))
            {
                Need(_hooks.Item)(Format("%s~i%s%s~.", "", "", Need(_hooks.Description)(type)), _state.HelpCommand, new WorldObjectMenuParameter.Number(type), true, true);
                written++;
            }
            if (!seen[type]) { remaining--; seen[type] = true; }
        }
        if (written == 0) Need(_hooks.Header)(Format("No Production Yet.\n"));
        Need(_hooks.Item)(Need(_hooks.HelpWord)(), _state.HelpCommand, new WorldObjectMenuParameter.Text("researchHelp"), true, true);
        string label = Format("View Current Production"); uint child = Need(_hooks.TakeMenu)();
        Need(_hooks.Submenu)(label, child); return remaining;
    }

    /// <summary>기술 후보를 원래 순서로 만든 뒤 실제 CRT 비교/교환으로 정렬한다.</summary>
    /// <remarks>근거: cpppj src/client/RawFactoryMenu.cpp 70~96행이다. 생산 중인 행만 숨기며, 금지 목록은 포함 여부·슬롯 부족은 활성 여부에만 적용한다.</remarks>
    public void Available(int factory)
    {
        int remaining = CurrentProduction(factory);
        Need(_hooks.BeginFancy)(); Need(_hooks.Title)(Format("Knowledge Available\n"));
        Need(_hooks.Header)(Format("Production Slots Available: %s\n", Slots(remaining)));
        uint technology = Need(_hooks.CurrentTechnology)();
        if (technology >= (uint)_pool.Capacity) throw new ArgumentOutOfRangeException(nameof(factory), "Factory 현재 기술 부모 범위");
        var records = new List<KnowledgeRecord>();
        for (uint index = 0; ; index++)
        {
            // 지식 후보는 공장이 아니라 현재 플레이어의 기술 부모 내용물에서 읽는다. 공장에서 읽어 항상 빈 목록이던 것을 2026-12-19 2.301에서 고쳤다.
            uint type = Need(_hooks.TechnologyType)((int)technology, index);
            if (type == 0) break;
            OriginalTypeRecord record = Type(type);
            if (_state.Excluded.Contains(type)) continue;
            if (Type(Raw(factory)[10]).Theme != record.Theme && (Type(Raw(factory)[10]).Theme != 3 || (record.Flags2 & 0x800u) == 0)) continue;
            var row = new KnowledgeRecord();
            row.Type = type;
            row.Available = remaining >= 1;
            row.Mana = Need(_hooks.Mana)(type);
            row.Description = Need(_hooks.Description)(type);
            row.InProduction = Need(_hooks.InProduction)(type);
            int manaEnd = row.Mana.IndexOf('\0'); if (manaEnd >= 0) row.Mana = row.Mana[..manaEnd];
            int descriptionEnd = row.Description.IndexOf('\0'); if (descriptionEnd >= 0) row.Description = row.Description[..descriptionEnd];
            if (row.Mana.Length > 9 || row.Description.Length > 81) throw new InvalidOperationException("Factory 원본70바이트 지식 행 범위");
            records.Add(row);
            if (records.Count > 200) throw new InvalidOperationException("Factory 원본 지식 후보200행 범위");
        }
        KnowledgeSort.SortKnowledgeRecords(records, _types);
        bool any = false;
        // 아직 생산 중이지 않은 지식 기록을 메뉴 항목으로 만든다.
        foreach (var row in records)
        {
            if (row.InProduction) continue;
            any = true;
            string label = Format("%s%s", row.Description, "");
            bool include = !_excluded.Items().Contains(row.Type);
            Need(_hooks.Item)(label, _state.ResearchCommand, new WorldObjectMenuParameter.Number(unchecked((row.Type << 16) | (uint)factory)), include, row.Available);
        }
        if (!any) Need(_hooks.Item)(Format("All Knowledge is in Production"), _state.EmptyCommand, new WorldObjectMenuParameter.Number(0u), true, false);
        string putLabel = Format("Put Knowledge into Production"); uint putChild = Need(_hooks.TakeMenu)();
        Need(_hooks.Submenu)(putLabel, putChild);
        if (Need(_hooks.Level)(factory) < 3)
        {
            int cost = Need(_hooks.Cost)(Raw(factory)[10]); float money = Need(_hooks.Money)(Need(_hooks.LocalOwner)());
            bool affordable = Need(_hooks.Editor)() || (double)cost <= (double)money;
            Need(_hooks.Item)(Format("Upgrade costs %s%d~[IfortGump.3]", affordable ? "" : "~r", cost), _state.UpgradeCommand, new WorldObjectMenuParameter.Number(unchecked((uint)factory)), true, true);
        }
    }
}
