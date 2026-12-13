using System.Buffers.Binary;
using System.Text;
using Netstorm.Core.Original;

namespace Netstorm.Client.Gump; // 원본 참가자 하위 메뉴의 실제 상태와 작성 경계다.

/// <summary>참가자 메뉴에서 진단 후 계속하는 원본 조건이다.</summary>
public enum PlayerMenuAssertion
{
    /// <summary>사제 소유자 번호가 범위를 벗어났다.</summary>
    PriestOwner,
    /// <summary>메타맵에서 전투 참가자 번호를 조회했다.</summary>
    MetamapNumber
}

/// <summary>두 정적 송금 문자열과 원본 메뉴 명령의 장기 소유자다.</summary>
public sealed class PlayerMenuState
{
    /// <summary>미션과 대기실의 각 104바이트 정적 송금 문자열이다.</summary>
    public byte[] SendMission { get; } = new byte[104];
    /// <summary>대기실의 104바이트 정적 송금 문자열이다.</summary>
    public byte[] SendLobby { get; } = new byte[104];
    /// <summary>실제 정적 문자열을 식별하는 미션 토큰이다.</summary>
    public uint MissionTextToken { get; set; } = 0x005cad98;
    /// <summary>실제 정적 문자열을 식별하는 대기실 토큰이다.</summary>
    public uint LobbyTextToken { get; set; } = 0x005cae00;
    /// <summary>참가자 정보 명령이다.</summary>
    public uint ViewInfo { get; set; } = 0x0200009b;
    /// <summary>사제 찾기 명령이다.</summary>
    public uint FindPriest { get; set; } = 0x020000b8;
    /// <summary>안내 창 명령이다.</summary>
    public uint Tell { get; set; } = 0x02000095;
    /// <summary>무시 상태 0과 비영에서 사용할 명령이다.</summary>
    public uint[] Ignore { get; } = [0x020000ee, 0x020000ef];
    /// <summary>귓속말 상태 0과 비영에서 사용할 명령이다.</summary>
    public uint[] Whisper { get; } = [0x02000027, 0x02000101];
    /// <summary>300·700·1000·임의·전체 송금 명령 순서다.</summary>
    public uint[] Send { get; } = [0x02000120, 0x02000108, 0x020000ec, 0x02000100, 0x0200012b];
    /// <summary>동맹 요청 명령이다.</summary>
    public uint RequestAlliance { get; set; } = 0x020000fb;
    /// <summary>동맹 해제 명령이다.</summary>
    public uint BreakAlliance { get; set; } = 0x020000fa;

    /// <summary>두 정적 토큰을 현재 실제 NUL 종료 표시 문자열로 해석한다.</summary>
    /// <param name="token">메뉴가 명령에 전달한 원본 정적 토큰이다.</param>
    /// <returns>일치하는 현재 문자열이며 다른 토큰은 null이다.</returns>
    public string? ResolveText(uint token)
    {
        byte[]? bytes = token == MissionTextToken ? SendMission : token == LobbyTextToken ? SendLobby : null;
        if (bytes is null) return null;
        int end = Array.IndexOf(bytes, (byte)0);
        return end >= 0 ? Encoding.Latin1.GetString(bytes, 0, end) : throw new ArgumentException("참가자 메뉴 정적 문자열 NUL 없음");
    }
}

/// <summary>참가자 메뉴가 실제 선택 위치에서 빌리는 상태·통신·메뉴 작성 장치다.</summary>
public sealed class PlayerMenuHooks
{
    /// <summary>현재 미션 여부다.</summary>
    public Func<bool>? Mission { get; set; }
    /// <summary>현재 요새 여부다.</summary>
    public Func<bool>? Fort { get; set; }
    /// <summary>현재 송금 허용 여부다.</summary>
    public Func<bool>? AllowSend { get; set; }
    /// <summary>현재 동맹 요청 허용 여부다.</summary>
    public Func<bool>? AllowOffer { get; set; }
    /// <summary>현재 동맹 해제 허용 여부다.</summary>
    public Func<bool>? AllowBreak { get; set; }
    /// <summary>원본 진단을 실제 소유자에게 전달한다.</summary>
    public Action<PlayerMenuAssertion>? Assertion { get; set; }
    /// <summary>현재 주소와 포트를 실제 파서로 전달한다.</summary>
    public Action<string, uint>? ParseAddress { get; set; }
    /// <summary>현재 메타 참가자 신뢰도다.</summary>
    public Func<uint, uint>? Reliability { get; set; }
    /// <summary>현재 참가자의 채팅 무시 여부다.</summary>
    public Func<uint, bool>? Ignored { get; set; }
    /// <summary>현재 참가자의 귓속말 상태다.</summary>
    public Func<uint, byte>? Whispered { get; set; }
    /// <summary>현재 소유자의 실제 SP다.</summary>
    public Func<uint, float>? Money { get; set; }
    /// <summary>현재 언어의 표시 바이트를 반환한다.</summary>
    public Func<string, string>? Translate { get; set; }
    /// <summary>번역하지 않는 원본 문자열·정수 서식이다.</summary>
    public Func<string, IReadOnlyList<PriestMenuArgument>, string>? Print { get; set; }
    /// <summary>현재 controlled 스택에 장식 메뉴를 시작한다.</summary>
    public Action? BeginFancy { get; set; }
    /// <summary>현재 controlled 스택에 세로 메뉴를 시작한다.</summary>
    public Action? BeginVertical { get; set; }
    /// <summary>현재 메뉴에 구분선을 쓴다.</summary>
    public Action? Separator { get; set; }
    /// <summary>현재 메뉴의 제목을 쓴다.</summary>
    public Action<string>? Title { get; set; }
    /// <summary>현재 메뉴의 설명 행을 쓴다.</summary>
    public Action<string>? Header { get; set; }
    /// <summary>현재 controlled 메뉴를 꺼낸다.</summary>
    public Func<uint>? TakeMenu { get; set; }
    /// <summary>현재 메뉴에 자식 메뉴를 붙인다.</summary>
    public Action<string, uint>? Submenu { get; set; }
    /// <summary>표시·명령·인자·포함·활성 상태를 원본대로 전달한다.</summary>
    public Action<string, uint, uint, uint, uint>? Item { get; set; }
    /// <summary>현재 체크 상태와 명령을 전달한다.</summary>
    public Action<uint, string, uint, uint>? Checked { get; set; }
}

/// <summary>cpppj RawPlayerMenu.cpp의 PATCH 참가자 하위 메뉴를 같은 현재 기록으로 작성한다.</summary>
public sealed class RawPlayerMenu
{
    /// <summary>같은 Player·메타·현재 모드 조회다.</summary>
    private readonly RawPlayerIdentity _identity;
    /// <summary>같은 방향별 9×9 동맹 표다.</summary>
    private readonly ReadOnlyMemory<uint> _alliances;
    /// <summary>같은 참가자 9명의 관전자 표다.</summary>
    private readonly ReadOnlyMemory<byte> _hidden;
    /// <summary>같은 참가자 9명의 사제 상태다.</summary>
    private readonly ReadOnlyMemory<uint> _priests;
    /// <summary>같은 정적 문자열과 명령의 장기 소유자다.</summary>
    private readonly PlayerMenuState _state;
    /// <summary>선택된 실제 GUI·통신 조회다.</summary>
    private readonly PlayerMenuHooks _hooks;

    /// <summary>원본 판본과 실제 표의 물리 폭을 확인하고 같은 저장소를 빌린다.</summary>
    public RawPlayerMenu(RawPlayerIdentity identity, ReadOnlyMemory<uint> alliances, ReadOnlyMemory<byte> hidden,
        ReadOnlyMemory<uint> priests, PlayerMenuState state, PlayerMenuHooks hooks)
    {
        _identity = identity ?? throw new ArgumentNullException(nameof(identity));
        _state = state ?? throw new ArgumentNullException(nameof(state)); _hooks = hooks ?? throw new ArgumentNullException(nameof(hooks));
        if (identity.Edition() != OriginalEdition.Patch1078 || alliances.Length != 81 || hidden.Length != 9 || priests.Length != 9)
            throw new ArgumentException("참가자 메뉴 PATCH 공유 상태 오류");
        _alliances = alliances; _hidden = hidden; _priests = priests;
    }

    /// <summary>도달한 실제 조회만 요구한다.</summary>
    private static T Need<T>(T? callback) where T : Delegate => callback ?? throw new InvalidOperationException("참가자 메뉴 실제 장치 미연결");
    /// <summary>현재 전투 상태다.</summary>
    private bool Battle() => Need(_identity.CurrentInputs().Battle)();
    /// <summary>현재 미션 상태다.</summary>
    private bool Mission() => Need(_hooks.Mission)();
    /// <summary>현재 메타맵 상태다.</summary>
    private bool Meta() => Need(_identity.CurrentInputs().Metamap)();
    /// <summary>현재 편집 상태다.</summary>
    private bool Editor() => Need(_identity.CurrentInputs().Editor)();
    /// <summary>현재 로컬 구독자다.</summary>
    private uint MySubscriber() => Need(_identity.CurrentInputs().Subscriber)();
    /// <summary>현재 로컬 소유자다.</summary>
    private uint LocalOwner() => Need(_identity.CurrentInputs().LocalOwner)();
    /// <summary>현재 구독자의 실제 소유자를 조회한다.</summary>
    private uint Owner(uint subscriber) => _identity.OwnerForSubscriber(subscriber);
    /// <summary>같은 Player의 실제 180바이트를 빌린다.</summary>
    private ReadOnlySpan<byte> Player(uint owner) => owner < 9 ? _identity.PlayerRecords().AsSpan(checked((int)owner * 180), 180)
        : throw new ArgumentOutOfRangeException(nameof(owner), "참가자 메뉴 Player 범위 오류");
    /// <summary>현재 메타 기록의 실제 460바이트를 빌린다.</summary>
    private ReadOnlySpan<byte> Metadata(uint index)
    {
        ReadOnlyMemory<byte> meta = _identity.MetaMemory();
        if (meta.Length != 40 * 460 || index >= 40) throw new ArgumentOutOfRangeException(nameof(index), "참가자 메뉴 메타 기록 범위 오류");
        return meta.Span.Slice(checked((int)index * 460), 460);
    }
    /// <summary>비정렬 WORD 또는 DWORD를 원본 폭으로 읽는다.</summary>
    private static uint Read(ReadOnlySpan<byte> bytes, int offset, int width = 4) => width switch
    {
        2 => BinaryPrimitives.ReadUInt16LittleEndian(bytes.Slice(offset, 2)),
        4 => BinaryPrimitives.ReadUInt32LittleEndian(bytes.Slice(offset, 4)),
        _ => throw new ArgumentOutOfRangeException(nameof(width), "참가자 메뉴 필드 폭 오류")
    };
    /// <summary>지정 폭 안의 첫 NUL 앞 표시 바이트만 읽는다.</summary>
    private static string Text(ReadOnlySpan<byte> bytes, int offset, int capacity)
    {
        ReadOnlySpan<byte> part = bytes.Slice(offset, capacity); int end = part.IndexOf((byte)0);
        return end >= 0 ? Encoding.Latin1.GetString(part[..end]) : throw new ArgumentException("참가자 메뉴 문자열 NUL 없음");
    }
    /// <summary>현재 메타 진단 뒤 참가자 번호의 하위 바이트를 반환한다.</summary>
    private uint Number(uint owner)
    {
        _ = Player(owner); if (Meta()) Need(_hooks.Assertion)(PlayerMenuAssertion.MetamapNumber); return owner & 255u;
    }
    /// <summary>현재 참여 플래그와 사제 상태로 사망을 판정한다.</summary>
    private bool Dead(uint owner)
    {
        if (owner < 1 || owner > 8) { Need(_hooks.Assertion)(PlayerMenuAssertion.PriestOwner); return true; }
        return (Player(owner)[0x50] & 0x22) == 0 || _priests.Span[(int)owner] == 2;
    }
    /// <summary>현재 참여 플래그와 사제 상태로 포획을 판정한다.</summary>
    private bool Captured(uint owner)
    {
        if (owner < 1 || owner > 8) { Need(_hooks.Assertion)(PlayerMenuAssertion.PriestOwner); return true; }
        return (Player(owner)[0x50] & 0x22) != 0 && _priests.Span[(int)owner] == 1;
    }
    /// <summary>SP를 먼저 읽고 편집 여부와 실제 금액을 비교한다.</summary>
    private bool CanAfford(float amount) { float money = Need(_hooks.Money)(LocalOwner()); return Editor() || amount <= money; }
    /// <summary>현재 번역 뒤 원본 문자열·정수 서식을 실행한다.</summary>
    private string Format(string key, params PriestMenuArgument[] args) => Print(Need(_hooks.Translate)(key), args);
    /// <summary>번역하지 않는 서식 결과의 첫 NUL과 256바이트 경계를 지킨다.</summary>
    private string Print(string pattern, params PriestMenuArgument[] args)
    {
        string text = Need(_hooks.Print)(pattern, args); int end = text.IndexOf('\0'); if (end >= 0) text = text[..end];
        return text.Length < 256 ? text : throw new ArgumentOutOfRangeException(nameof(pattern), "참가자 메뉴 서식 256바이트 초과");
    }
    /// <summary>정적 버퍼에 NUL까지 쓰고 뒤의 기존 바이트는 보존한다.</summary>
    private static void Store(Span<byte> target, string text)
    {
        byte[] bytes = Encoding.Latin1.GetBytes(text); if (bytes.Length >= target.Length) throw new ArgumentOutOfRangeException(nameof(text), "참가자 메뉴 정적 버퍼 초과");
        bytes.CopyTo(target); target[bytes.Length] = 0;
    }
    /// <summary>정적 토큰을 현재 갱신된 실제 문자열로 해석한다.</summary>
    public string TextParameter(uint token)
    {
        return _state.ResolveText(token) ?? throw new ArgumentOutOfRangeException(nameof(token), "참가자 메뉴 정적 토큰 오류");
    }
    /// <summary>원본 다섯 송금 행의 상태·색·정적 문자열을 실제 순서대로 작성한다.</summary>
    private void SendMoney(uint subscriber, uint owner)
    {
        Need(_hooks.BeginVertical)(); bool mission = Mission(); string command = Print("asksend(%d)", unchecked((int)Owner(subscriber)));
        Store(mission ? _state.SendMission : _state.SendLobby, command);
        bool hidden = false; if (!mission) { _ = Owner(MySubscriber()); hidden = _hidden.Span[(int)owner] != 0; }
        float[] amounts = [300, 700, 1000, 1, 1];
        string[] labels = ["Send %s300~[IfortGump.3]", "Send %s700~[IfortGump.3]", "Send %s1000~[IfortGump.3]", "Send %s X~[IfortGump.3]", "Send %s All~[IfortGump.3]"];
        // 각 행의 활성 판정과 SP·번역을 원본 호출 순서로 다시 읽는다.
        for (int index = 0; index < amounts.Length; index++)
        {
            bool enabled = (!hidden || index == 4) && (Player(owner)[0x50] & 0x21) != 0 && Need(_hooks.AllowSend)();
            bool affordable = CanAfford(amounts[index]); string label = Format(labels[index], affordable ? "" : "~r");
            if (mission && index == 4) Need(_hooks.Item)(label, _state.Tell, _state.MissionTextToken, 1, enabled ? 1u : 0u);
            else { uint current = Owner(subscriber); Need(_hooks.Item)(label, _state.Send[index], current, hidden ? 0u : 1u, enabled ? 1u : 0u); }
        }
        string title = Format("Send Money"); uint child = Need(_hooks.TakeMenu)(); Need(_hooks.Submenu)(title, child);
        if (!Need(_hooks.Fort)()) Need(_hooks.Separator)();
    }
    /// <summary>현재 구독자의 참가자 하위 전체를 만들고 controlled 토큰을 반환한다.</summary>
    public uint Open(uint subscriber)
    {
        uint owner = Owner(subscriber); if (owner == 0) return 0;
        string name = Mission() ? Text(Player(owner), 0x0c, 32) : _identity.NameForSubscriber(subscriber);
        Need(_hooks.BeginFancy)(); string title = Format("Player %s\n", name); Need(_hooks.Title)(title);
        if (Battle() && Player(owner)[0x30] != 0) Need(_hooks.ParseAddress)(Text(Player(owner), 0x30, 32), 0);
        if (Meta()) Need(_hooks.ParseAddress)(Text(Metadata(owner), 0x1a0, 44), 0);
        if (!Editor())
        {
            if (Battle())
            {
                owner = Owner(subscriber);
                if (!Mission()) { string status = Format((Player(owner)[0x50] & 1) != 0 ? "Status: ~iOnline~.\n" : "Status: ~r~EDISCONNECTED~.\n"); Need(_hooks.Header)(status); }
                string condition = Format(Dead(owner) ? "Dead" : Captured(owner) ? "Captured" : "Alive");
                string priest = Format("Priest: ~i%s~.\n", condition); Need(_hooks.Header)(priest); bool allied = false;
                // 두 방향 동맹을 각 접근 시 현재 표에서 읽는다.
                for (uint candidate = 1; candidate < 9; candidate++)
                {
                    if (Read(Player(candidate), 0x2c) == 0 || candidate == owner || _alliances.Span[(int)(owner * 9 + candidate)] == 0) continue;
                    string pattern = Need(_hooks.Translate)("Allied with ~i%s~."); string text = Print(pattern, Text(Player(candidate), 0x0c, 32));
                    if (_alliances.Span[(int)(candidate * 9 + owner)] == 0) text += Format("(One-Way)");
                    text += '\n'; if (text.Length >= 256) throw new ArgumentOutOfRangeException(nameof(subscriber), "참가자 동맹 서식 초과");
                    Need(_hooks.Header)(text); allied = true;
                }
                if (!allied) Need(_hooks.Header)(Format("Allied with nobody.\n"));
            }
            bool chatItem = false;
            if (!Mission() || subscriber == MySubscriber())
            {
                _ = _identity.AddressForSubscriber(subscriber);
                if (Meta())
                {
                    byte[] finder = new byte[PlayerIdentityValues.RecordBytes]; RawPlayerIdentity.Initialize(finder, 1);
                    BinaryPrimitives.WriteUInt32LittleEndian(finder.AsSpan(4, 4), subscriber);
                    if (_identity.Resolve(finder) && Read(finder, 0) != 0)
                    {
                        uint index = Read(finder, 0); ReadOnlySpan<byte> entry = Metadata(index);
                        string pattern = Need(_hooks.Translate)("Version: ~i%d.%d~.\n");
                        string text = Print(pattern, unchecked((int)Read(entry, 0xb0, 2)), unchecked((int)Read(entry, 0xb2, 2))); Need(_hooks.Header)(text);
                        pattern = Need(_hooks.Translate)("Reliability: ~i%d%%~.\n"); uint score = Need(_hooks.Reliability)(index);
                        text = Print(pattern, unchecked((int)score)); Need(_hooks.Header)(text);
                        uint games = Math.Min(Read(entry, 0x54, 2), 0x7fbcu); Need(_hooks.Header)(Format("Games Played: ~i%d~.\n", unchecked((int)games)));
                        if (Meta() || !Mission()) Need(_hooks.Item)(Format("View Player Info"), _state.ViewInfo, subscriber, subscriber, 1);
                    }
                }
                bool ignored = Need(_hooks.Ignored)(subscriber); byte whispered = Need(_hooks.Whispered)(subscriber);
                if (subscriber != MySubscriber())
                {
                    Need(_hooks.Checked)(ignored ? 1u : 0u, Format("Ignore chat"), _state.Ignore[ignored ? 1 : 0], subscriber); chatItem = true;
                    if (subscriber != MySubscriber()) Need(_hooks.Checked)(whispered, Format("Whisper To"), _state.Whisper[whispered != 0 ? 1 : 0], subscriber);
                }
            }
            if (Battle())
            {
                owner = Owner(subscriber); if (chatItem) Need(_hooks.Separator)(); uint local = Owner(MySubscriber()); _ = Player(local);
                string label = Format("Find Priest!"); bool enabled = !Dead(owner); Need(_hooks.Item)(label, _state.FindPriest, owner, 1, enabled ? 1u : 0u);
                if (subscriber != MySubscriber() && _hidden.Span[(int)Number(local)] == 0) SendMoney(subscriber, owner);
                if (Battle() && !Need(_hooks.Fort)())
                {
                    uint me = Owner(MySubscriber()); _ = Player(me); _ = Owner(MySubscriber()); uint target = Owner(subscriber);
                    if (subscriber != MySubscriber() && _hidden.Span[(int)Number(me)] == 0)
                    {
                        bool allied = (Read(Player(LocalOwner()), 0x54) & (1u << (int)(target & 31))) != 0;
                        bool allowed = Need(allied ? _hooks.AllowBreak : _hooks.AllowOffer)() && _hidden.Span[(int)target] == 0;
                        string text = Format(allied ? "Break Alliance" : "Request Alliance");
                        Need(_hooks.Item)(text, allied ? _state.BreakAlliance : _state.RequestAlliance, target, 1, allowed ? 1u : 0u);
                    }
                }
            }
        }
        return Need(_hooks.TakeMenu)();
    }
}

/// <summary>참가자 하위 메뉴를 같은 실제 controlled Gump 작성기와 연결한다.</summary>
public static class PlayerMenuControlsBinding
{
    /// <summary>기존 상태 조회는 보존하며 실제 제목·행·자식·스택 작성만 연결한다.</summary>
    public static void Bind(PlayerMenuHooks hooks, MenuGumpWidgets widgets, MenuGumpControls controls, MenuGump menus)
    {
        ArgumentNullException.ThrowIfNull(hooks); ArgumentNullException.ThrowIfNull(widgets);
        ArgumentNullException.ThrowIfNull(controls); ArgumentNullException.ThrowIfNull(menus);
        hooks.BeginFancy = () => _ = widgets.BeginFancy(); hooks.BeginVertical = () => _ = widgets.BeginVertical();
        hooks.Separator = controls.AddSeparator; hooks.TakeMenu = menus.TakeCurrent;
        hooks.Title = text => controls.AddTitle(Encoding.Latin1.GetBytes(text));
        hooks.Header = text => controls.AddHeader(Encoding.Latin1.GetBytes(text));
        hooks.Item = (text, command, parameter, include, enabled) => controls.AddText(Encoding.Latin1.GetBytes(text), command, parameter, include != 0, enabled != 0, false);
        hooks.Checked = (check, text, command, parameter) => controls.AddChecked(check != 0, Encoding.Latin1.GetBytes(text), command, parameter, true, true);
        hooks.Submenu = (text, child) => controls.AddSubmenu(Encoding.Latin1.GetBytes(text), child, true, false);
    }
}
