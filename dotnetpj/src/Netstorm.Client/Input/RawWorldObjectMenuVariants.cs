// 현재 원문 조회 순서와 번역/가상 효과 뒤 재조회를 보존한다.
using Netstorm.Core.Original;

// 키보드와 마우스 입력을 다루는 네임스페이스다. 이 파일에는 WorldObjectMenuVariantHooks, WorldObjectMenuVariantCommands, RawWorldObjectMenuVariants 형식이 있다.
namespace Netstorm.Client.Input;

/// <summary>파생 메뉴의 실제 전역·조회·작성 장치다.</summary>
/// <remarks>사용법은 제품 Game이 같은 실제 Session·메뉴 장치로 채워 순수 본체에 전달한다. 근거: cpppj src/client/RawObjectMenuVariants.h의 hooks다. 2026-12-14 R6-G5c2b1에서 추가했다.</remarks>
public sealed class WorldObjectMenuVariantHooks
{
    /// <summary>같은 현재 전역을 읽는다.</summary>
    public Func<uint, uint>? Global { get; init; }
    /// <summary>현재 로컬 소유자다.</summary>
    public Func<uint>? LocalOwner { get; init; }
    /// <summary>현재 객체의 최대 HP다.</summary>
    public Func<int, int>? MaximumHp { get; init; }
    /// <summary>현재 객체의 예약 존재 여부다.</summary>
    public Func<int, bool>? EventZero { get; init; }
    /// <summary>현재 소유자의 brain 보유 여부다.</summary>
    public Func<int, bool>? HasBrain { get; init; }
    /// <summary>소유자의 AI 메뉴를 연다.</summary>
    public Action<uint>? AiMenu { get; init; }
    /// <summary>실제 가상 개수다.</summary>
    public Func<int, uint>? Count { get; init; }
    /// <summary>원문 번역이다.</summary>
    public Func<string, string>? Translate { get; init; }
    /// <summary>현재 도움말 문구다.</summary>
    public Func<string>? HelpWord { get; init; }
    /// <summary>원문 서식이다.</summary>
    public Func<string, int, string>? Format { get; init; }
    /// <summary>실제 정보 머리 작성이다.</summary>
    public Action<string>? Header { get; init; }
    /// <summary>실제 항목 작성이다.</summary>
    public Action<string, uint, uint, bool, bool>? Item { get; init; }
    /// <summary>실제 구분선 작성이다.</summary>
    public Action? Separator { get; init; }
    /// <summary>실제 공통 객체 메뉴다.</summary>
    public Action<int>? Object { get; init; }
    /// <summary>실제 Damageable 메뉴다.</summary>
    public Action<int>? Damageable { get; init; }
    /// <summary>실제 회수 항목 작성이다.</summary>
    public Action<int, uint, uint>? Salvage { get; init; }
}

/// <summary>보호 PE의 실제 초기 명령 DWORD다. 호스트 함수 주소가 아니다.</summary>
public static class WorldObjectMenuVariantCommands
{
    /// <summary>원문 주소→초기 ID 쌍이다.</summary>
    private static readonly (uint Address, uint Code)[] Commands =
    [
        (0x542ad4u, 0x030000f8u), (0x542b5cu, 0x02000125u), (0x542b60u, 0x02000126u), (0x542b64u, 0x02000127u),
        (0x542a2cu, 0x030000ceu), (0x5427acu, 0x0200002du), (0x5428c8u, 0x03000074u), (0x542754u, 0x02000017u), (0x542974u, 0x020000a0u),
    ];

    /// <summary>확인한 원문 주소만 동일 초기 ID로 돌려준다.</summary>
    public static uint? CommandValue(uint address)
    {
        // 원본 주소에 해당하는 명령 코드를 찾아 돌려준다.
        foreach (var (source, code) in Commands) if (source == address) return code;
        return null;
    }

    /// <summary>새 파생 명령이 같은 표를 공유하는지 판정한다.</summary>
    public static bool IsCommand(uint code)
    {
        // 코드가 이 명령 표에 있는지 확인한다.
        foreach (var (_, value) in Commands) if (value == code) return true;
        return false;
    }
}

/// <summary>판본을 혼합하거나 별도 슬롯 사본을 만들지 않는다.</summary>
/// <remarks>호출자는 완전히 공개된 같은 Session의 실제 Pool에서 사용한다. 근거: cpppj src/client/RawObjectMenuVariants.cpp 28~87행이다. 2026-12-14 R6-G5c2b1에서 추가했다.</remarks>
public sealed class RawWorldObjectMenuVariants
{
    /// <summary>같은 실제 풀이다.</summary>
    private readonly RawSidPool _pool;
    /// <summary>실행 경로에서 도달한 실제 외부 몸체다.</summary>
    private readonly WorldObjectMenuVariantHooks _hooks;

    /// <summary>같은 판본을 검증하고 참조만 보관한다.</summary>
    public RawWorldObjectMenuVariants(RawSidPool pool, WorldObjectMenuVariantHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(hooks);
        if (pool.Edition != OriginalEdition.Patch1078) throw new ArgumentException("파생 객체 메뉴 10.78 풀 필요");
        _pool = pool; _hooks = hooks;
    }

    /// <summary>선택된 필수 경계를 빈 성공으로 바꾸지 않는다.</summary>
    private static T Need<T>(T? hook) where T : Delegate => hook ?? throw new InvalidOperationException("파생 객체 메뉴 실제 하위 미연결");
    /// <summary>free/dead 필터는 원문 파생 앞에 추가하지 않는다.</summary>
    private ReadOnlySpan<byte> Raw(int sid) => sid > 0 && sid < _pool.Capacity ? _pool.Slot(sid) : throw new ArgumentOutOfRangeException(nameof(sid));
    /// <summary>정렬되지 않은 원본 바이트를 정확한 폭으로 결합한다.</summary>
    private uint Read(int sid, int offset, int width)
    {
        ReadOnlySpan<byte> raw = Raw(sid); uint value = 0;
        // width바이트를 리틀 엔디언으로 합쳐 값을 만든다.
        for (int index = 0; index < width; index++) value |= (uint)raw[offset + index] << (index * 8);
        return value;
    }
    /// <summary>각 소비 시점에 같은 실제 전역을 조회한다.</summary>
    private uint Global(uint address) => Need(_hooks.Global)(address);

    /// <summary>원문 특수 접두 뒤 정확한 공통 부모만 실행한다.</summary>
    /// <param name="sid">대상 객체 SID다.</param>
    /// <param name="originalBody">원문 populate(+a8) 주소다.</param>
    public void Open(int sid, uint originalBody)
    {
        _ = Raw(sid);
        switch (originalBody)
        {
            case 0x41c210u:
                if (Global(0x594fa4u) == 0 && Raw(sid)[34] == Need(_hooks.LocalOwner)())
                {
                    int hp = unchecked((int)Read(sid, 26, 4));
                    string label = Need(_hooks.Translate)("Meltdown!");
                    int maximum = Need(_hooks.MaximumHp)(sid);
                    uint command = Global(0x542ad4u);
                    Need(_hooks.Item)(label, command, unchecked((uint)sid), true, maximum / 2 < hp);
                }
                Need(_hooks.Damageable)(sid); return;
            case 0x422000u:
                if (Global(0x5c85a4u) != 0)
                {
                    (string Text, uint Address)[] rows = [("Set as Cracked", 0x542b5cu), ("Set as Normal", 0x542b60u), ("Set as Hard", 0x542b64u)];
                    // 금 감·보통·강화 세 가지 다리 상태 메뉴 항목을 만든다.
                    foreach (var (text, address) in rows)
                    {
                        string label = Need(_hooks.Translate)(text);
                        uint command = Global(address);
                        Need(_hooks.Item)(label, command, unchecked((uint)sid), true, true);
                    }
                }
                Need(_hooks.Object)(sid); return;
            case 0x462390u:
                if (Global(0x5c85a4u) != 0) Need(_hooks.Item)("Turn To Spell!", Global(0x542a2cu), unchecked((uint)sid), true, true);
                {
                    uint include = Global(0x55a480u); uint command = Global(0x5427acu);
                    Need(_hooks.Item)("CHEAT Dig Up", command, unchecked((uint)sid), include != 0, true);
                }
                Need(_hooks.Object)(sid); return;
            case 0x462550u:
            {
                uint type = Raw(sid)[10]; uint command = Global(0x542754u);
                string label = Need(_hooks.HelpWord)();
                Need(_hooks.Item)(label, command, type, true, true); return;
            }
            case 0x485600u:
            {
                string pattern = Need(_hooks.Translate)("Storm Power: ~i%d~.\n");
                string text = Need(_hooks.Format)(pattern, unchecked((int)Read(sid, 12, 2)));
                Need(_hooks.Header)(text); Need(_hooks.Damageable)(sid); return;
            }
            case 0x48eca0u:
            {
                uint type = Raw(sid)[10]; uint count = Need(_hooks.Count)(sid);
                Need(_hooks.Salvage)(sid, type, count); Need(_hooks.Object)(sid); return;
            }
            case 0x4dcca0u:
                if (Need(_hooks.HasBrain)(sid)) Need(_hooks.AiMenu)(Raw(sid)[34]);
                if (Raw(sid)[34] == Global(0x540c70u))
                {
                    string label = Need(_hooks.Translate)("View Netstorm Knowledge");
                    uint command = Global(0x542974u);
                    Need(_hooks.Item)(label, command, 0, true, true);
                }
                Need(_hooks.Separator)(); Need(_hooks.Damageable)(sid); return;
            case 0x420b30u:
            {
                bool enabled = !Need(_hooks.EventZero)(sid);
                if (Global(0x55a480u) == 0 && Global(0x5c85a4u) == 0)
                {
                    bool include = Raw(sid)[34] == Global(0x540c70u);
                    uint command = Global(0x5428c8u);
                    Need(_hooks.Item)("Detonate!", command, unchecked((uint)sid), include, enabled);
                }
                else Need(_hooks.Item)("Turn To Obelisk!", Global(0x542a2cu), unchecked((uint)sid), true, enabled);
                Need(_hooks.Object)(sid); return;
            }
            default: throw new InvalidOperationException("현재 객체 메뉴의 실제 파생+a8 미연결: " + originalBody);
        }
    }
}
