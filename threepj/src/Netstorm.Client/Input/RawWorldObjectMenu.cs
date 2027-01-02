// 공통 객체·Damageable·회수 메뉴의 원문 조건과 명령 인자를 보존한다.
using Netstorm.Client.Gump;
using Netstorm.Core.Original;

// 키보드와 마우스 입력을 다루는 네임스페이스다. 이 파일에는 WorldObjectMenuParameter, Number, Text 등 형식이 있다.
namespace Netstorm.Client.Input;

/// <summary>원문 명령 인자는 정수 또는 수명이 있는 문자열이다. PE 포인터를 호스트 주소로 해석하지 않는다.</summary>
public abstract record WorldObjectMenuParameter
{
    /// <summary>정수 인자다.</summary>
    public sealed record Number(uint Value) : WorldObjectMenuParameter;
    /// <summary>문자열 인자다.</summary>
    public sealed record Text(string Value) : WorldObjectMenuParameter;
}

/// <summary>메뉴 계산 밖의 실제 가상 조회·환불·현재 설정·번역·Player 메뉴를 공급한다.</summary>
/// <remarks>사용법은 제품 Game이 같은 실제 Session·메뉴 장치로 채워 순수 본체에 전달한다. 근거: cpppj src/client/RawObjectMenu.h 24~36행이다. 2026-12-14 R6-G5c2b1에서 추가했다.</remarks>
public sealed class WorldObjectMenuHooks
{
    /// <summary>기존 실제 HP 보유 여부다.</summary>
    public Func<int, bool>? HasHitPoints { get; init; }
    /// <summary>실제 객체의 가상 개수다.</summary>
    public Func<int, uint>? Count { get; init; }
    /// <summary>회수 행 뒤에 추가 행을 작성한다. 평소에는 아무것도 하지 않으며 21차 캠페인의 업그레이드 행에만 쓴다. 2026-12-29 DN 2.505(DN-KYIS-08)에서 추가했다.</summary>
    public Action<int>? ExtraItem { get; init; }
    /// <summary>현재 타입/개수 인자의 실제 환불이다.</summary>
    public Func<int, uint, uint, int>? SalvageRefund { get; init; }
    /// <summary>원문 번역·고정 서식이다.</summary>
    public Func<string, IReadOnlyList<PriestMenuArgument>, string>? Format { get; init; }
    /// <summary>실제 controlled 메뉴의 현재 항목 수다.</summary>
    public Func<uint>? ItemCount { get; init; }
    /// <summary>실제 controlled 구분선 작성이다.</summary>
    public Action? Separator { get; init; }
    /// <summary>실제 항목 작성이다. 문자열 인자는 호출자가 같은 수명 표로 부호화한다.</summary>
    public Action<string, uint, WorldObjectMenuParameter>? Item { get; init; }
    /// <summary>실제 Player 하위 메뉴 작성이다.</summary>
    public Action<string, uint>? Submenu { get; init; }
    /// <summary>원문 global.salvageSid를 같은 현재 설정에 쓴다.</summary>
    public Action<string, string>? SetConfig { get; init; }
    /// <summary>실제 owner→subscriber 조회다.</summary>
    public Func<uint, uint>? OwnerSubscriber { get; init; }
    /// <summary>실제 Player 메뉴 열기다.</summary>
    public Func<uint, bool, bool, uint>? PlayerMenu { get; init; }
}

/// <summary>원문 전역과 값형 독립 입력을 함께 보관하는 상태다.</summary>
/// <remarks>값형 독립 입력을 보존하면서 실제 세션의 현재 전역을 읽는다. 근거: cpppj src/client/RawObjectMenu.h 11~22행이다. 2026-12-14 R6-G5c2b1에서 추가했다.</remarks>
public sealed class WorldObjectMenuState
{
    /// <summary>로컬 번호다.</summary>
    public uint LocalOwner { get; set; } = 1;
    /// <summary>편집 모드다.</summary>
    public bool Editor { get; set; }
    /// <summary>특수 모드다.</summary>
    public bool Special { get; set; }
    /// <summary>회수 금지 모드다.</summary>
    public bool ChargeBlocked { get; set; }
    /// <summary>현재 회수 금지 DWORD다.</summary>
    public uint DenySalvage { get; set; }
    /// <summary>성장 비 차단 TYPE다.</summary>
    public uint GrowingRainBlocker { get; set; } = 150;
    /// <summary>너겟 TYPE다.</summary>
    public uint Nugget { get; set; } = 154;
    /// <summary>회수 억제 TYPE다.</summary>
    public uint SuppressedSalvage { get; set; } = 122;
    /// <summary>원문 직접 객체 명령이다.</summary>
    public uint HurtCommand { get; set; } = 0x030000e2;
    /// <summary>원문 직접 객체 명령이다.</summary>
    public uint DestroyCommand { get; set; } = 0x03000015;
    /// <summary>원문 직접 객체 명령이다.</summary>
    public uint MakeYoursCommand { get; set; } = 0x030000af;
    /// <summary>원문 도움말 명령이다.</summary>
    public uint HelpCommand { get; set; } = 0x02000017;
    /// <summary>원문 문자열 안내 명령이다.</summary>
    public uint TellCommand { get; set; } = 0x02000095;
    /// <summary>원문 회수 명령이다.</summary>
    public uint SalvageCommand { get; set; } = 0x0200005d;
    /// <summary>현재 도움말 문구다. NULL과 빈 값을 구별한다.</summary>
    public string? HelpWord { get; set; }
    /// <summary>실제 Client의 현재 도움말 캐시를 항목 작성 위치에서 읽는다.</summary>
    public Func<string?>? HelpWordRead { get; set; }
    /// <summary>실제 세션의 현재 로컬 소유자를 각 분기에서 읽는다.</summary>
    public Func<uint>? LocalOwnerRead { get; set; }
    /// <summary>실제 세션의 현재 회수 금지 전역을 각 분기에서 읽는다.</summary>
    public Func<uint>? DenySalvageRead { get; set; }
    /// <summary>현재 편집 DWORD를 값형과 구별하여 직접 조회한다.</summary>
    public Func<bool>? EditorRead { get; set; }
    /// <summary>현재 특수 모드를 값형과 구별하여 직접 조회한다.</summary>
    public Func<bool>? SpecialRead { get; set; }
    /// <summary>현재 미션 전역을 값형과 구별하여 직접 조회한다.</summary>
    public Func<bool>? ChargeBlockedRead { get; set; }
}

/// <summary>같은 Pool/TYPE를 조회하는 세 원문 몸체다. Carrier/Priest는 마지막 기본 메뉴 호출에 이 객체를 연결한다.</summary>
/// <remarks>호출자는 완전히 공개된 같은 Session의 실제 Pool·188TYPE에서 사용한다. 근거: cpppj src/client/RawObjectMenu.cpp 14~95행이다. 2026-12-14 R6-G5c2b1에서 추가했다.</remarks>
public sealed class RawWorldObjectMenu
{
    /// <summary>같은 실제50바이트 객체 풀이다.</summary>
    private readonly RawSidPool _pool;
    /// <summary>호출 시점의 TYPE 표다.</summary>
    private readonly IReadOnlyList<OriginalTypeRecord> _types;
    /// <summary>현재 원문 전역이다.</summary>
    private readonly WorldObjectMenuState _state;
    /// <summary>선택된 실제 외부 몸체다.</summary>
    private readonly WorldObjectMenuHooks _hooks;

    /// <summary>같은 판본과 물리 폭을 검증하고 참조만 보관한다.</summary>
    public RawWorldObjectMenu(RawSidPool pool, IReadOnlyList<OriginalTypeRecord> types, WorldObjectMenuState state, WorldObjectMenuHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(types);
        ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(hooks);
        if (pool.Edition != OriginalEdition.Patch1078 || types.Count != 188) throw new ArgumentException("객체 메뉴 10.78 풀/TYPE 오류");
        _pool = pool; _types = types; _state = state; _hooks = hooks;
    }

    /// <summary>미연결 실제 효과를 빈 메뉴나 성공으로 바꾸지 않는다.</summary>
    private static T Need<T>(T? hook) where T : Delegate => hook ?? throw new InvalidOperationException("실제 객체 메뉴 하위 미연결");
    /// <summary>원문 물리 SID를 조회한다. free/dead를 임의로 생략하지 않는다.</summary>
    private ReadOnlySpan<byte> Raw(int sid) => sid > 0 && sid < _pool.Capacity ? _pool.Slot(sid) : throw new ArgumentOutOfRangeException(nameof(sid));
    /// <summary>호출 시점의 TYPE 인자를 읽는다.</summary>
    private OriginalTypeRecord Type(uint number) => number < _types.Count ? _types[(int)number] : throw new ArgumentOutOfRangeException(nameof(number));
    /// <summary>소유자를 현재 슬롯에서 읽는다.</summary>
    private uint Owner(int sid) => Raw(sid)[34];
    /// <summary>값형 독립 입력을 보존하면서 실제 세션의 현재 전역을 읽는다.</summary>
    private uint LocalOwner() => _state.LocalOwnerRead is { } read ? read() : _state.LocalOwner;
    /// <summary>원본 편집 전역의 각 소비 시점을 합치지 않는다.</summary>
    private bool Editor() => _state.EditorRead is { } read ? read() : _state.Editor;
    /// <summary>호출 중 변경된 특수 모드도 다음 분기에 반영한다.</summary>
    private bool Special() => _state.SpecialRead is { } read ? read() : _state.Special;
    /// <summary>현재 미션 전역을 별도 스냅숏으로 고정하지 않는다.</summary>
    private bool ChargeBlocked() => _state.ChargeBlockedRead is { } read ? read() : _state.ChargeBlocked;
    /// <summary>환불/메뉴 작성 뒤 같은 현재 회수 금지 DWORD를 재조회한다.</summary>
    private uint DenySalvage() => _state.DenySalvageRead is { } read ? read() : _state.DenySalvage;
    /// <summary>번역된 고정 서식만 허용하고 호스트 스택 버퍼 초과는 예외로 거부한다.</summary>
    private string Format(string key, params PriestMenuArgument[] arguments)
    {
        string text = Need(_hooks.Format)(key, arguments);
        int nul = text.IndexOf('\0'); if (nul >= 0) text = text[..nul];
        if (text.Length >= 256) throw new InvalidOperationException("객체 메뉴 원본 서식 버퍼 초과");
        return text;
    }

    /// <summary>편집/치트·도움말·소유자·Player 메뉴다.</summary>
    /// <remarks>Player 하위 메뉴의 번역 시점은 PATCH가 생성 전이다. 근거: cpppj src/client/RawObjectMenu.cpp 44~66행이다.</remarks>
    public void Open(int sid)
    {
        _ = Raw(sid);
        if (Editor()) Need(_hooks.Item)("Destroy", _state.DestroyCommand, new WorldObjectMenuParameter.Number(unchecked((uint)sid)));
        else if (Special() && ChargeBlocked())
        {
            if (Need(_hooks.HasHitPoints)(sid)) Need(_hooks.Item)("CHEAT Hurt Me!", _state.HurtCommand, new WorldObjectMenuParameter.Number(unchecked((uint)sid)));
            Need(_hooks.Item)("CHEAT Destroy", _state.DestroyCommand, new WorldObjectMenuParameter.Number(unchecked((uint)sid)));
            Need(_hooks.Item)("CHEAT Make Yours", _state.MakeYoursCommand, new WorldObjectMenuParameter.Number(unchecked((uint)sid)));
        }
        string? help = _state.HelpWordRead is { } read ? read() : _state.HelpWord;
        if (help is null) throw new InvalidOperationException("원문 객체 메뉴 helpWord NULL");
        Need(_hooks.Item)(help, _state.HelpCommand, new WorldObjectMenuParameter.Number(Raw(sid)[10]));
        if (Editor() || Special())
        {
            string label = Format("CHEAT Set Owner");
            Need(_hooks.Item)(label, _state.TellCommand, new WorldObjectMenuParameter.Text("SetOwner"));
        }
        if (Owner(sid) != 0)
        {
            uint subscriber = Need(_hooks.OwnerSubscriber)(Owner(sid));
            string label = Format("Player");
            uint menu = Need(_hooks.PlayerMenu)(subscriber, true, false);
            Need(_hooks.Submenu)(label, menu);
        }
    }

    /// <summary>내 객체의 가상 개수→회수 뒤 공통 객체 메뉴다.</summary>
    /// <remarks>가상 조회 콜백이 슬롯의 타입을 바꿀 수 있으므로 판본별 원문 인자 snapshot 시점을 지킨다. 근거: cpppj src/client/RawObjectMenu.cpp 68~77행이다.</remarks>
    public void OpenDamageable(int sid)
    {
        if (Owner(sid) == LocalOwner())
        {
            uint type = Raw(sid)[10]; uint count = Need(_hooks.Count)(sid); AddSalvage(sid, type, count); _hooks.ExtraItem?.Invoke(sid);
        }
        Open(sid);
    }

    /// <summary>현재 슬롯의 조건과 명시 타입의 flags2를 구분한다. 음수 환불은 DWORD 부호 반전 후 원문 %d로 출력한다.</summary>
    /// <remarks>근거: cpppj src/client/RawObjectMenu.cpp 79~95행이다.</remarks>
    public void AddSalvage(int sid, uint type, uint count)
    {
        if (Owner(sid) != LocalOwner()) return;
        uint currentType = Raw(sid)[10]; OriginalTypeRecord current = Type(currentType);
        if ((current.Flags2 & 0x200u) == 0 && currentType != _state.GrowingRainBlocker && current.Cost == 0.0f) return;
        if (type == _state.Nugget || Editor()) return;
        int refund = Need(_hooks.SalvageRefund)(sid, type, count);
        int amount = refund < 0 ? unchecked((int)(0u - unchecked((uint)refund))) : refund;
        string label = Format(refund < 0 ? "Salvage costs %d~[IfortGump.3]" : "Salvage gains %d~[IfortGump.3]", amount);
        uint flags = Type(type).Flags2;
        if (Need(_hooks.ItemCount)() != 0) Need(_hooks.Separator)();
        if (DenySalvage() != 0) { Need(_hooks.Item)(label, _state.TellCommand, new WorldObjectMenuParameter.Text("DenySalvage")); return; }
        Need(_hooks.SetConfig)("global.salvageSid", sid.ToString(System.Globalization.CultureInfo.InvariantCulture));
        if ((flags & 0x200u) != 0) { Need(_hooks.Item)(label, _state.TellCommand, new WorldObjectMenuParameter.Text("SalvageVortex")); return; }
        if ((flags & 0x4000u) != 0) { Need(_hooks.Item)(label, _state.TellCommand, new WorldObjectMenuParameter.Text("SalvageInf")); return; }
        if (Raw(sid)[10] == _state.SuppressedSalvage) return;
        Need(_hooks.Item)(label, _state.SalvageCommand, new WorldObjectMenuParameter.Number(unchecked((uint)sid)));
    }
}
