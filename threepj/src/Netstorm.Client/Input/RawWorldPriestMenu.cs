// 실제 사제 메뉴의 조건/순서와 두 번의 금액 조회를 원본 기계어대로 유지한다.
using System.Buffers.Binary;
using Netstorm.Client.Gump;
using Netstorm.Core.Original;

// 키보드와 마우스 입력을 다루는 네임스페이스다. 이 파일에는 WorldPriestMenuState, WorldPriestMenuHooks, RawWorldPriestMenu 형식이 있다.
namespace Netstorm.Client.Input;

/// <summary>원문의 mutable 타입·명령·모드 전역이다. 기본값은 보호 PE의 초기 DWORD이며 매 사용 시 재조회한다.</summary>
/// <remarks>근거: cpppj src/client/RawPriestMenu.h 17~27행이다. 2026-12-14 R6-G5c2b2에서 추가했다.</remarks>
public sealed class WorldPriestMenuState
{
    /// <summary>로컬 소유자 번호다.</summary>
    public uint LocalOwner { get; set; } = 1;
    /// <summary>원본 신전 표시 순서다.</summary>
    public uint[] Temples { get; set; } = [123, 124, 125];
    /// <summary>원문 워크샾 표시 순서다.</summary>
    public uint[] Workshops { get; set; } = [85, 86, 87, 88];
    /// <summary>원문 전초·대단·제단·파괴 타입이다.</summary>
    public uint Outpost { get; set; } = 126;
    /// <summary>원문 대단 타입이다.</summary>
    public uint Dais { get; set; } = 165;
    /// <summary>원문 제단 타입이다.</summary>
    public uint Altar { get; set; } = 164;
    /// <summary>원문 파괴 타입이다.</summary>
    public uint Devastation { get; set; } = 168;
    /// <summary>원문 건설·기도·지식 입력 토큰이다.</summary>
    public uint BuildCommand { get; set; } = 0x02000060;
    /// <summary>원문 기도 입력 토큰이다.</summary>
    public uint PrayCommand { get; set; } = 0x030000de;
    /// <summary>원문 지식 입력 토큰이다.</summary>
    public uint KnowledgeCommand { get; set; } = 0x020000a0;
    /// <summary>전투 모드 보관값이다.</summary>
    public bool WorkshopMode { get; set; }
    /// <summary>특수 모드 보관값이다.</summary>
    public bool Special { get; set; }
    /// <summary>편집 보관값이다.</summary>
    public bool Editor { get; set; }
    /// <summary>미션 보관값이다.</summary>
    public bool ChargeBlocked { get; set; }
    /// <summary>연결됐으면 실제 00540c70을 해당 읽기 시점에 조회한다.</summary>
    public Func<uint>? LocalOwnerRead { get; set; }
    /// <summary>실제 전투 모드·편집·미션의 현재 저장소를 읽는다.</summary>
    public Func<bool>? WorkshopModeRead { get; set; }
    /// <summary>실제 편집 DWORD를 읽는다.</summary>
    public Func<bool>? EditorRead { get; set; }
    /// <summary>실제 미션 DWORD를 읽는다.</summary>
    public Func<bool>? ChargeBlockedRead { get; set; }
}

/// <summary>복원한 계산을 대신하지 않는 실제 현재 조회·번역·GUI/커서 효과 경계다. 도달한 경계만 필수로 검사한다.</summary>
/// <remarks>근거: cpppj src/client/RawPriestMenu.h 29~48행이다. 2026-12-14 R6-G5c2b2에서 추가했다.</remarks>
public sealed class WorldPriestMenuHooks
{
    /// <summary>같은 Host의 실제 사건 보유 여부다. 493/25d를 구분한다.</summary>
    public Func<int, uint, bool>? HasEvent { get; init; }
    /// <summary>같은 실제 거동 불가 조회다.</summary>
    public Func<int, bool>? Immobile { get; init; }
    /// <summary>같은 실제 현재 기술 SID다.</summary>
    public Func<uint>? CurrentTechnology { get; init; }
    /// <summary>부모·마스크·종류의 실제 내용물 타입 조회다. SID가 아닌 타입 WORD를 반환한다.</summary>
    public Func<int, uint, uint, uint>? ContainedType { get; init; }
    /// <summary>같은 현재 실제 허용 조회다.</summary>
    public Func<uint, bool>? Allowed { get; init; }
    /// <summary>실제 인코딩 비용 표를 디코딩한 정수다.</summary>
    public Func<uint, int>? Cost { get; init; }
    /// <summary>현재 SP다. 두 선택 조회를 합치지 않는다.</summary>
    public Func<uint, float>? Money { get; init; }
    /// <summary>실제 번역된 타입 설명이다.</summary>
    public Func<uint, string>? Description { get; init; }
    /// <summary>번역과 원본 고정 서식 처리다.</summary>
    public Func<string, IReadOnlyList<PriestMenuArgument>, string>? Format { get; init; }
    /// <summary>기존 장식 세로 메뉴 생성이다.</summary>
    public Action? BeginFancy { get; init; }
    /// <summary>기존 세로 메뉴 생성이다.</summary>
    public Action? BeginVertical { get; init; }
    /// <summary>기존 제목 작성이다.</summary>
    public Action<string>? Title { get; init; }
    /// <summary>기존 메뉴 가져오기다.</summary>
    public Func<uint>? TakeMenu { get; init; }
    /// <summary>기존 하위 메뉴 작성이다.</summary>
    public Action<string, uint, bool>? Submenu { get; init; }
    /// <summary>기존 항목 작성이다.</summary>
    public Action<string, uint, uint, bool>? Item { get; init; }
    /// <summary>항상 마지막에 실행하는 기본 객체 메뉴다.</summary>
    public Action<int>? BaseMenu { get; init; }
    /// <summary>선택 실패의 실제 안내다.</summary>
    public Action<string>? Tell { get; init; }
    /// <summary>실제 내용물 미리보기 생성이다.</summary>
    public Func<int, uint, int>? CreatePreview { get; init; }
    /// <summary>실제 커서 소유권 이동이다.</summary>
    public Action<int, uint>? TakePreview { get; init; }
    /// <summary>기존 구분선 작성이다.</summary>
    public Action? Separator { get; init; }
}

/// <summary>메뉴 계산은 같은 Pool/TYPE/프레임/9Player/제외목록을 읽는다. 새 게임 상태나 기술 목록 사본은 만들지 않는다.</summary>
/// <remarks>호출자는 완전히 공개된 같은 Session의 실제 Pool·188TYPE에서 사용한다. 근거: cpppj src/client/RawPriestMenu.cpp 26~137행이다. 2026-12-14 R6-G5c2b2에서 추가했다.</remarks>
public sealed class RawWorldPriestMenu
{
    /// <summary>실제 사건과 내용물 기술/기도 플래그다.</summary>
    private const uint Blocked = 0x493;
    /// <summary>실제 건설 사건이다.</summary>
    private const uint Building = 0x25d;
    /// <summary>실제 기술 플래그다.</summary>
    private const uint Technology = 4;
    /// <summary>실제 기도 플래그다.</summary>
    private const uint Prayer = 1;

    /// <summary>같은 단일 풀이다.</summary>
    private readonly RawSidPool _pool;
    /// <summary>같은 현재 TYPE 속성 표다.</summary>
    private readonly IReadOnlyList<OriginalTypeRecord> _types;
    /// <summary>현재 물리프레임의 원본 코드 표다.</summary>
    private readonly IReadOnlyList<RiftTypeFrames> _frames;
    /// <summary>같은 9×0xb4 Player 기록이다.</summary>
    private readonly byte[] _players;
    /// <summary>실제 건설금지 타입 목록이다.</summary>
    private readonly RawPostPopList _excluded;
    /// <summary>같은 내용물 타입/권한 전역이다.</summary>
    private readonly ContainedFinderState _contained;
    /// <summary>호출 중에도 현재 값을 다시 읽는 원본 전역이다.</summary>
    private readonly WorldPriestMenuState _state;
    /// <summary>필수 실제조회와 GUI/커서 효과의 외부 경계다.</summary>
    private readonly WorldPriestMenuHooks _hooks;

    /// <summary>모든 참조와 훅의 실제 대상은 메뉴보다 오래 살아야 한다. 첫 복원은 PATCH10.78만 받는다.</summary>
    public RawWorldPriestMenu(RawSidPool pool, IReadOnlyList<OriginalTypeRecord> types, IReadOnlyList<RiftTypeFrames> frames,
        byte[] players, RawPostPopList excluded, ContainedFinderState contained, WorldPriestMenuState state, WorldPriestMenuHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(types);
        ArgumentNullException.ThrowIfNull(frames); ArgumentNullException.ThrowIfNull(players);
        ArgumentNullException.ThrowIfNull(excluded); ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(hooks);
        if (pool.Edition != OriginalEdition.Patch1078 || types.Count != 188 || frames.Count != types.Count || players.Length != 9 * 180)
            throw new ArgumentException("사제 메뉴 PATCH 공유 저장소 크기 오류");
        _pool = pool; _types = types; _frames = frames; _players = players; _excluded = excluded; _contained = contained; _state = state; _hooks = hooks;
    }

    /// <summary>도달한 실제 하위를 빈 성공으로 바꾸지 않는다.</summary>
    private static T Need<T>(T? hook) where T : Delegate => hook ?? throw new InvalidOperationException("사제 메뉴의 실제 효과/조회 미연결");
    /// <summary>원본 메뉴는 상태 비트로 별도 free/dead 필터를 하지 않는다. 잘못된 물리 SID만 거부한다.</summary>
    private ReadOnlySpan<byte> Raw(int sid) => sid > 0 && sid < _pool.Capacity ? _pool.Slot(sid) : throw new ArgumentOutOfRangeException(nameof(sid));
    /// <summary>메뉴에서 실제 도달한 타입 속성만 확인한다.</summary>
    private OriginalTypeRecord Type(uint type) => type < _types.Count ? _types[(int)type] : throw new ArgumentOutOfRangeException(nameof(type));
    /// <summary>정렬되지 않은 원본 WORD/DWORD 필드를 낮은 바이트부터 읽는다.</summary>
    private static uint Read(ReadOnlySpan<byte> raw, int offset, int width = 4)
    {
        uint result = 0;
        // width바이트를 리틀 엔디언으로 합쳐 값을 만든다.
        for (int index = 0; index < width; index++) result |= (uint)raw[offset + index] << (8 * index);
        return result;
    }
    /// <summary>콜백 뒤에도 현재 동일 Player span을 다시 읽는다.</summary>
    private uint Player(uint owner, int offset)
    {
        if (owner >= 9 || offset + 4 > 180) throw new ArgumentOutOfRangeException(nameof(owner));
        return Read(_players, unchecked((int)owner * 180 + offset));
    }
    /// <summary>번역기는 원본 %s/%d 인자 순서를 보존한다. 반환 NUL 뒤 바이트는 원본 문자열이 아니므로 제거한다.</summary>
    private string Format(string key, params PriestMenuArgument[] arguments)
    {
        string result = Need(_hooks.Format)(key, arguments);
        int nul = result.IndexOf('\0'); if (nul >= 0) result = result[..nul];
        if (result.Length >= 256) throw new InvalidOperationException("사제 메뉴 원본 포맷 버퍼 한도 초과");
        return result;
    }
    /// <summary>실제 세션이 연결한 원본 전역 조회기를 각 사용 시점에 호출한다.</summary>
    private uint LocalOwner() => _state.LocalOwnerRead is { } read ? read() : _state.LocalOwner;
    /// <summary>전투 모드와 다른 특수 모드를 합치지 않는다.</summary>
    private bool WorkshopMode() => _state.WorkshopModeRead is { } read ? read() : _state.WorkshopMode;
    /// <summary>원본 편집 조건을 현재 로더에서 읽는다.</summary>
    private bool Editor() => _state.EditorRead is { } read ? read() : _state.Editor;
    /// <summary>원본 미션 조건을 현재 저장소에서 읽는다.</summary>
    private bool ChargeBlocked() => _state.ChargeBlockedRead is { } read ? read() : _state.ChargeBlocked;
    /// <summary>실제 FrameCode의 첫바이트는 signed char다. 큰 frame이나 음수 frame의 원본 무효메모리는 호스트 예외다.</summary>
    private int FrameState(int priest)
    {
        ReadOnlySpan<byte> raw = Raw(priest); uint type = raw[10]; _ = Type(type);
        var codes = _frames[(int)type].Codes; uint frame = Read(raw, 36, 4);
        if (frame >= (uint)codes.Count) throw new ArgumentOutOfRangeException(nameof(priest), "사제 메뉴 현재 물리프레임 범위 오류");
        return codes[(int)frame].Side - 'A';
    }
    /// <summary>동일 내용을 여러 번 묻더라도 현재 기술과 체인을 매 호출 새로 조회한다.</summary>
    private bool HasTheme(int theme)
    {
        uint technology = Need(_hooks.CurrentTechnology)();
        if (technology == 0 || technology >= (uint)_pool.Capacity) throw new ArgumentOutOfRangeException(nameof(technology), "사제 메뉴 현재 기술 SID 오류");
        var finder = new RawContainedFinder(_pool, _contained);
        // 현재 기술 객체에 담긴 기술 항목을 돌며 테마를 확인한다.
        for (int sid = finder.Begin(unchecked((int)technology)); sid != 0; sid = finder.Next())
        {
            ReadOnlySpan<byte> raw = Raw(sid);
            if ((Read(raw, 20, 2) & Technology) == 0) continue;
            uint type = Read(raw, 18, 2); OriginalTypeRecord record = Type(type);
            if (record.Theme == theme && (record.Flags2 & 0x800u) == 0) return true;
        }
        return false;
    }

    /// <summary>금액부족은 접두와 마나 아이콘군만 바꾸며 행 활성화에는 포함하지 않는다.</summary>
    /// <remarks>근거: cpppj src/client/RawPriestMenu.cpp 75~90행이다.</remarks>
    public void AddBuild(uint type, bool disabled, int priest, bool manaIcon)
    {
        if (!Need(_hooks.Allowed)(type)) return;
        int amount = Need(_hooks.Cost)(type); float money = Need(_hooks.Money)(LocalOwner());
        bool affordable = Editor() || (double)amount <= (double)money;
        string price = amount != 0 ? Format(" for %s%d~[IfortGump.3]", affordable ? "" : "~r", amount) : "";
        bool excluded = _excluded.Items().Contains(type); disabled = disabled || excluded; string label;
        if (type == _state.Dais || type == _state.Altar)
        {
            uint level = (Player(LocalOwner(), 0x70) >> 8) & 255u;
            label = Format("Build Level %d %s%s", unchecked((int)level) + 1, Need(_hooks.Description)(type), price);
        }
        else if (manaIcon)
        {
            int theme = unchecked((int)(unchecked((uint)Type(type).Theme) + (affordable ? 4u : 0u)));
            label = Format("~[Imana.%d] Build %s%s", theme, Need(_hooks.Description)(type), price);
        }
        else label = Format("Build %s%s", Need(_hooks.Description)(type), price);
        Need(_hooks.Item)(label, _state.BuildCommand, unchecked((type << 16) | (uint)priest), !disabled);
    }

    /// <summary>워크샾테마→첫 금액→둘째 금액 검사 뒤 실제 미리보기 Form을 커서로 넘긴다.</summary>
    /// <remarks>근거: cpppj src/client/RawPriestMenu.cpp 92~101행이다.</remarks>
    public bool SelectBuild(uint type, int priest)
    {
        OriginalTypeRecord record = Type(type);
        if (!Editor() && (record.Flags2 & 0x4000u) != 0 && !HasTheme(record.Theme)) { Need(_hooks.Tell)("NoTechTheme"); return false; }
        float first = Need(_hooks.Cost)(type); float firstMoney = Need(_hooks.Money)(LocalOwner());
        if (!Editor() && !(first <= firstMoney)) { Need(_hooks.Tell)("BuildNoBucks"); return false; }
        int second = Need(_hooks.Cost)(type); float secondMoney = Need(_hooks.Money)(LocalOwner());
        if (!Editor() && !((double)second <= (double)secondMoney)) return false;
        int preview = Need(_hooks.CreatePreview)(priest, type); Need(_hooks.TakePreview)(preview, 0x160); return true;
    }

    /// <summary>사제의 비가상 기본 객체메뉴 호출을 포함한 전체 원본 분기 순서다.</summary>
    /// <remarks>근거: cpppj src/client/RawPriestMenu.cpp 103~137행이다.</remarks>
    public void Open(int priest)
    {
        ReadOnlySpan<byte> raw = Raw(priest);
        if (raw[34] != LocalOwner() || Need(_hooks.HasEvent)(priest, Blocked)) { Need(_hooks.BaseMenu)(priest); return; }
        Need(_hooks.BeginFancy)(); Need(_hooks.Title)(Format("Construct Building\n"));
        uint owner = raw[34]; bool templePresent = Player(owner, 0x7c) != 0 || Player(owner, 0x84) != 0;
        Need(_hooks.BeginVertical)();
        // 신전 타입마다 건설 메뉴 항목을 추가한다.
        foreach (uint temple in _state.Temples) AddBuild(temple, templePresent, priest, true);
        string templeLabel = Format("%sTemple", templePresent ? "~x" : "");
        uint templeMenu = Need(_hooks.TakeMenu)(); Need(_hooks.Submenu)(templeLabel, templeMenu, !templePresent);
        bool workshopAllowed = false;
        // 허용된 워크샾이 하나라도 있는지 확인한다.
        foreach (uint workshop in _state.Workshops) if (Need(_hooks.Allowed)(workshop)) { workshopAllowed = true; break; }
        if (workshopAllowed && (WorkshopMode() || _state.Special || Editor()))
        {
            Need(_hooks.BeginVertical)();
            // 표시 순서(Sun·Wind·Rain·Thunder)의 계열 번호는 3·0·1·2다. 3을 두 번 더하던 오류를 2.299에서 고쳤다.
            for (int index = 0; index < _state.Workshops.Length; index++)
                AddBuild(_state.Workshops[index], !Editor() && !HasTheme((index + 3) % 4), priest, true);
            string label = Format("Workshop"); uint menu = Need(_hooks.TakeMenu)(); Need(_hooks.Submenu)(label, menu, true);
        }
        uint outpost = _state.Outpost; uint technology = Need(_hooks.CurrentTechnology)();
        if (technology >= (uint)_pool.Capacity) throw new ArgumentOutOfRangeException(nameof(technology), "사제 메뉴 기술 범위 오류");
        if (Need(_hooks.ContainedType)(unchecked((int)technology), Technology, outpost) != 0 || !ChargeBlocked() || Editor()) AddBuild(outpost, false, priest, false);
        bool daisPresent = Player(owner, 0x8c) != 0 || Player(owner, 0x94) != 0; AddBuild(_state.Dais, daisPresent, priest, false);
        bool immobile = Need(_hooks.Immobile)(priest); bool constructDisabled = immobile;
        if (!constructDisabled) constructDisabled = Need(_hooks.HasEvent)(priest, Building);
        if (!constructDisabled) { int frame = FrameState(priest); constructDisabled = frame >= 10 && frame <= 14; }
        string constructLabel = Format("%sConstruct~.", immobile ? "~r" : "");
        uint constructMenu = Need(_hooks.TakeMenu)(); Need(_hooks.Submenu)(constructLabel, constructMenu, !constructDisabled);
        if (!ChargeBlocked() && Need(_hooks.ContainedType)(priest, Prayer, _state.Devastation) == 0 && !immobile && !Need(_hooks.HasEvent)(priest, Building))
        {
            int frame = FrameState(priest);
            if (!(frame >= 10 && frame <= 14) && !Need(_hooks.HasEvent)(priest, Blocked))
            {
                Need(_hooks.BeginFancy)(); Need(_hooks.Title)(Format("Prayer\n"));
                Need(_hooks.Item)(Format("Devastation"), _state.PrayCommand, unchecked((_state.Devastation << 16) | (uint)priest), true);
                string prayerLabel = Format("%sPray~.", "");
                uint prayerMenu = Need(_hooks.TakeMenu)(); Need(_hooks.Submenu)(prayerLabel, prayerMenu, true);
            }
        }
        Need(_hooks.Item)(Format("View Netstorm Knowledge"), _state.KnowledgeCommand, 0, true);
        Need(_hooks.Separator)(); Need(_hooks.BaseMenu)(priest);
    }
}
