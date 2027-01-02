// 원본 Carrier 메뉴의 현재 조회/분기/문자열/명령 인자 순서를 유지한다.
using Netstorm.Client.Gump;
using Netstorm.Core.Original;

// 키보드와 마우스 입력을 다루는 네임스페이스다. 이 파일에는 WorldCarrierMenuState, WorldCarrierMenuHooks, RawWorldCarrierMenu 형식이 있다.
namespace Netstorm.Client.Input;

/// <summary>원문의 값형 모드와 전역을 보관한다.</summary>
/// <remarks>근거: cpppj src/client/RawCarrierMenu.h의 상태다. 2026-12-14 R6-G5c2b2에서 추가했다.</remarks>
public sealed class WorldCarrierMenuState
{
    /// <summary>로컬 소유자 번호다.</summary>
    public uint LocalOwner { get; set; } = 1;
    /// <summary>편집 모드다.</summary>
    public bool Editor { get; set; }
    /// <summary>실제 세션의 현재 로컬 소유자를 각 사용 시점에 조회한다.</summary>
    public Func<uint>? LocalOwnerRead { get; set; }
    /// <summary>실제 편집 DWORD를 각 사용 시점에 조회한다.</summary>
    public Func<bool>? EditorRead { get; set; }
    /// <summary>원본 지도 한 변 크기다.</summary>
    public float MapSize { get; set; }
    /// <summary>원문 사제 TYPE다.</summary>
    public uint PriestType { get; set; } = 152;
    /// <summary>원문 내려놓기 명령(PATCH 005428d0)이다.</summary>
    /// <remarks>2026-12-24 DN 2.427에서 cpppj RawCarrierMenu.h의 dropCommand 0x03000076으로 바로잡았다(시전 명령과 값이 뒤바뀌어 있었다).</remarks>
    public uint DropCommand { get; set; } = 0x03000076;
    /// <summary>원문 시전 명령(PATCH 00542b38)이다.</summary>
    /// <remarks>2026-12-24 DN 2.427에서 cpppj의 castCommand 0x0300011a로 바로잡았다.</remarks>
    public uint CastCommand { get; set; } = 0x0300011a;
    /// <summary>원문 도움말 명령이다.</summary>
    public uint HelpCommand { get; set; } = 0x02000017;
    /// <summary>CD 전용 SP다.</summary>
    public float CdSp { get; set; }
}

/// <summary>메뉴 계산 밖의 실제 가상 조회·환불·현재 설정·번역·내용물 몸체를 공급한다.</summary>
/// <remarks>근거: cpppj src/client/RawCarrierMenu.h의 hooks다. 2026-12-14 R6-G5c2b2에서 추가했다.</remarks>
public sealed class WorldCarrierMenuHooks
{
    /// <summary>같은 실제 거동 불가 조회다.</summary>
    public Func<int, bool>? GroundImmobile { get; init; }
    /// <summary>같은 실제 이동 종류 조회다.</summary>
    public Func<uint, uint>? MovementType { get; init; }
    /// <summary>같은 실제 경로 조회다.</summary>
    public Func<int, uint, int>? FindPath { get; init; }
    /// <summary>같은 실제 경로 활성 조회다.</summary>
    public Func<int, bool>? PathActive { get; init; }
    /// <summary>같은 실제 내려놓기 위치 조회다.</summary>
    public Func<int, uint, float[]>? DropPoint { get; init; }
    /// <summary>같은 실제 내용물 타입 설명이다.</summary>
    public Func<uint, string>? Description { get; init; }
    /// <summary>원문 번역·고정 서식이다.</summary>
    public Func<string, IReadOnlyList<PriestMenuArgument>, string>? Format { get; init; }
    /// <summary>실제 정보 머리 작성이다.</summary>
    public Action<string>? Header { get; init; }
    /// <summary>실제 항목 작성이다.</summary>
    public Action<string, uint, uint, bool>? Item { get; init; }
    /// <summary>실제 회수/공통 객체 메뉴를 항상 마지막에 호출한다.</summary>
    public Action<int>? DamageableMenu { get; init; }
    /// <summary>실제 사건 보유 여부다.</summary>
    public Func<int, uint, bool>? HasEvent { get; init; }
    /// <summary>같은 실제 패치 비용 조회다.</summary>
    public Func<uint, int>? PatchCost { get; init; }
    /// <summary>같은 현재 SP다.</summary>
    public Func<uint, float>? Money { get; init; }
}

/// <summary>같은 Pool/TYPE를 조회하는 실제 몸체다.</summary>
/// <remarks>호출자는 완전히 공개된 같은 Session의 실제 Pool·188TYPE에서 사용한다. 근거: cpppj src/client/RawCarrierMenu.cpp 48~84행이다. 2026-12-14 R6-G5c2b2에서 추가했다.</remarks>
public sealed class RawWorldCarrierMenu
{
    /// <summary>같은 단일 풀이다.</summary>
    private readonly RawSidPool _pool;
    /// <summary>같은 현재 TYPE 속성 표다.</summary>
    private readonly IReadOnlyList<OriginalTypeRecord> _types;
    /// <summary>같은 내용물 전역이다.</summary>
    private readonly ContainedFinderState _contained;
    /// <summary>원문의 값형 모드와 전역이다.</summary>
    private readonly WorldCarrierMenuState _state;
    /// <summary>선택된 실제 외부 몸체다.</summary>
    private readonly WorldCarrierMenuHooks _hooks;

    /// <summary>판본별 현재 TYPE 개수를 확인하고 실제 효과는 아직 실행하지 않는다.</summary>
    public RawWorldCarrierMenu(RawSidPool pool, IReadOnlyList<OriginalTypeRecord> types, ContainedFinderState contained, WorldCarrierMenuState state, WorldCarrierMenuHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(types);
        ArgumentNullException.ThrowIfNull(contained); ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(hooks);
        if (types.Count != 188) throw new ArgumentException("Carrier 메뉴 TYPE 표 크기 오류");
        _pool = pool; _types = types; _contained = contained; _state = state; _hooks = hooks;
    }

    /// <summary>도달한 실제 하위를 빈 성공/금액/위치로 대체하지 않는다.</summary>
    private static T Need<T>(T? hook) where T : Delegate => hook ?? throw new InvalidOperationException("실제 Carrier 메뉴 하위 미연결");
    /// <summary>메뉴가 실제 읽는 물리 SID 범위만 확인한다.</summary>
    private ReadOnlySpan<byte> Raw(int sid) => sid > 0 && sid < _pool.Capacity ? _pool.Slot(sid) : throw new ArgumentOutOfRangeException(nameof(sid));
    /// <summary>현재 TYPE 참조를 복사하지 않는다.</summary>
    private OriginalTypeRecord Type(uint type) => type < _types.Count ? _types[(int)type] : throw new ArgumentOutOfRangeException(nameof(type));
    /// <summary>현재 소유자 BYTE다.</summary>
    private uint Owner(int sid) => Raw(sid)[34];
    /// <summary>정렬되지 않은 contained WORD를 원본 little endian으로 읽는다.</summary>
    private static uint Word(ReadOnlySpan<byte> raw, int offset) => (uint)(raw[offset] | (raw[offset + 1] << 8));
    /// <summary>원문 printf의 NUL 뒤 바이트는 메뉴 텍스트에 포함하지 않는다.</summary>
    private string Format(string key, params PriestMenuArgument[] arguments)
    {
        string text = Need(_hooks.Format)(key, arguments);
        int nul = text.IndexOf('\0'); if (nul >= 0) text = text[..nul];
        if (text.Length >= 256) throw new InvalidOperationException("Carrier 메뉴 원본256바이트 서식 초과");
        return text;
    }
    /// <summary>현재 세션 연결이 있으면 명령/금액 callback 뒤에도 같은 Player 전역을 다시 읽는다.</summary>
    private uint LocalOwner() => _state.LocalOwnerRead is { } read ? read() : _state.LocalOwner;
    /// <summary>기존 두 판본의 값형 fixture 경로는 그대로 유지한다.</summary>
    private bool Editor() => _state.EditorRead is { } read ? read() : _state.Editor;

    /// <summary>이동·위치·SP·사건 콜백 뒤 다시 읽는 필드와 이미 보존한 내용물 타입/flags를 구분한다.</summary>
    /// <remarks>근거: cpppj src/client/RawCarrierMenu.cpp 48~84행이다.</remarks>
    public void Open(int carrier)
    {
        if ((Type(Raw(carrier)[10]).Flags1 & 0x1000000u) == 0)
        {
            bool immobile = (Raw(carrier)[40] & 0x20) != 0 || Need(_hooks.GroundImmobile)(carrier);
            var finder = new RawContainedFinder(_pool, _contained);
            int content = finder.Begin(carrier); _ = Format("~wNothing");
            // 운반체에 담긴 내용물을 돌며 메뉴 항목을 만든다.
            for (; content != 0; content = finder.Next())
            {
                uint type = Word(Raw(content), 18); string description = Need(_hooks.Description)(type); bool flying = false;
                if ((Type(Raw(carrier)[10]).Flags2 & 0x20000u) != 0)
                {
                    uint process = Need(_hooks.MovementType)(Raw(carrier)[10]);
                    int path = Need(_hooks.FindPath)(carrier, process);
                    flying = path != 0 && Need(_hooks.PathActive)(path);
                }
                float[] point = Need(_hooks.DropPoint)(carrier, type);
                bool enabled = ValidPoint(point);
                uint flags = Word(Raw(content), 20); string suffix;
                if (immobile || flying) { suffix = Format(immobile ? "~r~E(Not while paralyzed)" : "~r~E(Not while flying)"); enabled = false; }
                else if ((flags & 1u) != 0)
                {
                    int amount = Need(_hooks.PatchCost)(type);
                    float sp = Need(_hooks.Money)(LocalOwner()); enabled = Editor() || (double)amount <= (double)sp;
                    suffix = Format("for %s%d~[IfortGump.3]", enabled ? "" : "~r~E", amount);
                }
                else suffix = "";
                if (suffix.Length >= 128) throw new InvalidOperationException("Carrier 메뉴 원본128바이트 안내 초과");
                if ((flags & 1u) == 0)
                {
                    string label = Format("Carrying: ~i%s~.\n", description);
                    Need(_hooks.Header)(label);
                    if (Owner(carrier) == LocalOwner())
                    {
                        string text = Format("%sDrop~. ~i%s~. %s", enabled ? "" : "~r~E", description, suffix);
                        Need(_hooks.Item)(text, _state.DropCommand, unchecked((uint)carrier), !immobile && enabled);
                    }
                }
                else if (Owner(carrier) == LocalOwner())
                {
                    bool blocked = Need(_hooks.HasEvent)(carrier, 0x493); bool building = false;
                    if (Raw(carrier)[10] == _state.PriestType) building = Need(_hooks.HasEvent)(carrier, 0x25d);
                    string text = Format("%sCast~. ~i%s~.~[I%d.*] %s", enabled ? "" : "~r~E", description, unchecked((int)type), suffix);
                    Need(_hooks.Item)(text, _state.CastCommand, unchecked((uint)carrier), !immobile && enabled && !blocked && !building);
                    string about = Format("About %s", description);
                    Need(_hooks.Item)(about, _state.HelpCommand, type, true);
                }
            }
        }
        Need(_hooks.DamageableMenu)(carrier);
    }

    /// <summary>원본 지도 한 변 검사다.</summary>
    private bool ValidPoint(float[] point)
    {
        float bound = _state.MapSize;
        return point[0] > 0.0f && point[0] < bound && point[1] > 0.0f && point[1] < bound;
    }
}
