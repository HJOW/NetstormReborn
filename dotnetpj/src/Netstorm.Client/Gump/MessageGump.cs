using Netstorm.Core.Original;

namespace Netstorm.Client.Gump; // 같은 원문 TextGump의 PATCH/CD 메시지 생성 분배 영역이다.

/// <summary>cpppj/src/client/MessageGump.cpp의 현재 필드/이름 주소와 원문 효과 순서를 직역한다.</summary>
public sealed class MessageGump
{
    /// <summary>10.78 원문 메시지 파생 가상표다.</summary>
    public const uint PatchVtable = 0x517b60;
    /// <summary>10.72 원문 메시지 파생 가상표다.</summary>
    public const uint CdVtable = 0x506658;
    /// <summary>원문 비활성 안내의 네 번째 색은u다.</summary>
    private const string InactiveColors = "brwumylo";
    /// <summary>원문 동맹64서식의 같은8색 표다.</summary>
    private const string AlliedColors = "brwgmylo";
    /// <summary>실제 공통 생성 상태에서 처음 선택한 판본이다.</summary>
    private readonly OriginalEdition _edition;
    /// <summary>init 전용 함수 장치와 캡처된 실제 owner의 같은 수명을 빌린다.</summary>
    private readonly MessageGumpHooks _hooks;
    /// <summary>현재 실제 필수 장치를 검증하며 노드/표/이름을 생성하거나 조회하지 않는다.</summary>
    public MessageGump(GumpCreateState create, MessageGumpHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(create); ArgumentNullException.ThrowIfNull(hooks);
        if (hooks.Node is null || hooks.ConstructText is null || hooks.Challenge is null || hooks.PlayerName is null || hooks.Translate is null || hooks.Style is null || hooks.Fit is null)
            throw new ArgumentException("메시지 실제 TextGump/이름/번역/측정 연결 누락", nameof(hooks));
        _edition = create.Collection.Edition; _hooks = hooks with { };
    }
    /// <summary>선택된 실제 장치가 없으면 그 호출 위치에서 앞선 효과를 보존하고 실패한다.</summary>
    private static T Need<T>(T? value) where T : Delegate => value ?? throw new InvalidOperationException("메시지의 실제 선택 장치 미연결");
    /// <summary>외부 효과 뒤에도 같은 현재 공유 노드를 다시 조회한다.</summary>
    private MessageGumpNode Node(uint token) => token != 0 ? _hooks.Node!(token) ?? throw new InvalidOperationException("메시지 현재 공유 노드 없음") : throw new ArgumentOutOfRangeException(nameof(token));
    /// <summary>선택된 현재 이름 주소를 복제하지 않고 보관한다.</summary>
    private ReadOnlyMemory<byte> Name(int player) => _hooks.Challenge!() != 0 ? Need(_hooks.ChallengePlayerText)(player) : Need(_hooks.PlayerText)(player);
    /// <summary>이름을 쓰지 않는 종류도 원문 실제 조회를 실행하며 내용을 미리 읽지 않는다.</summary>
    private void NameOnly(int player)
    {
        if (_hooks.Challenge!() != 0) Need(_hooks.ChallengePlayerName)(player); else _hooks.PlayerName!(player);
    }
    /// <summary>원문 고정 이름의 현재 첫 NUL은 번역이 끝난 뒤에 읽는다.</summary>
    private void NamedStyle(uint token, string translated, ReadOnlyMemory<byte> name) =>
        _hooks.Style!(token, MessageTextFormat.Warning(translated, System.Text.Encoding.Latin1.GetBytes(MessageTextFormat.CurrentName(name))));
    /// <summary>일반 안내는 두 필수 장치를 시계 앞에서 확인하고 기한·Idle 순서로 실행한다.</summary>
    private void Timed(uint token, double duration, bool checkIdleFirst = true)
    {
        if (_hooks.WallSeconds is null || (checkIdleFirst && _hooks.Idle is null)) throw new InvalidOperationException("메시지 실제 기한/Idle 미연결");
        double now = _hooks.WallSeconds(); Node(token).Deadline = duration + now; Need(_hooks.Idle)(token, true);
    }
    /// <summary>공통 Text 생성 뒤 파생 작성 필드만 쓰며 reserved/trailing을 보존한다.</summary>
    private void Initialize(uint token, uint table, int kind, int player, int parameter)
    {
        _hooks.ConstructText!(token); Node(token).Vtable = table; Node(token).Deadline = 0;
        Node(token).Kind = kind; Node(token).Player = player; Node(token).Parameter = parameter;
    }
    /// <summary>원문 접속/동맹/정지/시간/Warning의 실제 생성 분기를 같은 현재 노드에 실행한다.</summary>
    public uint Construct(uint token, int kind, int player, int parameter, ReadOnlyMemory<byte>? source = null)
    {
        if (_edition == OriginalEdition.Cd1072) return ConstructCd(token, kind, player, parameter);
        // 보호 PE 004d0600의 18칸 분기표 전체다. 12~15(피격·Spell 획득·Cheated)는 cpppj 1566에서 복원돼 2026-12-24 DN 2.442에서 옮겼다.
        if (kind is < 1 or > 18) throw new InvalidOperationException("다른 원본 메시지 종류의 생성 분기 미복원 kind=" + kind);
        Initialize(token, PatchVtable, kind, player, parameter);
        ReadOnlyMemory<byte> first = default;
        if (kind is 2 or 3 or 4 or 5 or 6 or 7 or 8 or 15) first = Name(player); else NameOnly(player);
        if (Node(token).Kind == 15)
        {
            // Cheated: 경고음 뒤 현재 Player 번호를 다시 읽고 8색(brwumylo)·번역 뒤 현재 이름으로 쓴다. 기한·Idle은 만들지 않는다(원문 004d074a, cpppj 1566, 2026-12-24 DN 2.442).
            Need(_hooks.WarningSound)(); int owner = Node(token).Player;
            if (owner is >= 1 and <= 8) NamedStyle(token, _hooks.Translate!($"~E~{InactiveColors[owner - 1]}%s~w Cheated"), first);
        }
        else if (Node(token).Kind is 3 or 5)
        {
            if (Node(token).Kind == 5)
            {
                Need(_hooks.WarningSound)(); int owner = Node(token).Player;
                if (owner is >= 1 and <= 8) NamedStyle(token, _hooks.Translate!($"~E~{AlliedColors[owner - 1]}%s~w has disconnected"), first);
            }
            else if (_hooks.Challenge!() != 0) NamedStyle(token, _hooks.Translate!("~E~w%s is present"), first);
            else if (Need(_hooks.Battle)())
            {
                int owner = Node(token).Player;
                if (owner is >= 1 and <= 8) NamedStyle(token, _hooks.Translate!($"~E~{AlliedColors[owner - 1]}%s~w is present"), first);
            }
            Timed(token, 10);
        }
        else if (Node(token).Kind is 4 or 18)
        {
            if (Node(token).Kind == 4)
            {
                Need(_hooks.WarningSound)(); int owner = Node(token).Player;
                if (owner is >= 1 and <= 8) _hooks.Style!(token, MessageTextFormat.Money(_hooks.Translate!($"~E~{AlliedColors[owner - 1]}%s~w sent you %d Storm Power"), first, parameter, true));
            }
            else
            {
                string translated = _hooks.Translate!("~E~wResource Injection of %d sp was received");
                _hooks.Style!(token, MessageTextFormat.Money(translated, default, Node(token).Parameter, false));
            }
            Timed(token, 10);
        }
        else if (Node(token).Kind is 1 or 2)
        {
            Need(_hooks.WarningSound)();
            if (Node(token).Kind == 1) _hooks.Style!(token, _hooks.Translate!("~wServer not responding"));
            else
            {
                int owner = Node(token).Player;
                if (owner is >= 1 and <= 8) NamedStyle(token, _hooks.Translate!($"~E~{InactiveColors[owner - 1]}%s~w not responding"), first);
            }
        }
        else if (Node(token).Kind is 6 or 8)
        {
            bool broken = Node(token).Kind == 8; if (broken) Need(_hooks.WarningSound)(); int row = Node(token).Player;
            if (!broken)
            {
                if (row is >= 1 and <= 8) NamedStyle(token, _hooks.Translate!($"~E~{AlliedColors[row - 1]}%s~w wishes to declare a Draw"), first);
            }
            else
            {
                int column = Node(token).Parameter;
                if (row is >= 1 and <= 8 && column is >= 1 and <= 8)
                {
                    string translated = _hooks.Translate!($"~E~{AlliedColors[row - 1]}%s~w and ~{AlliedColors[column - 1]}%s~w have broken their Alliance");
                    ReadOnlyMemory<byte> second = Need(_hooks.PlayerText)(Node(token).Parameter);
                    _hooks.Style!(token, MessageTextFormat.Allied(translated, first, second));
                }
            }
            Timed(token, 10);
        }
        else if (Node(token).Kind is 7 or 9 or 10 or 12 or 13 or 14)
        {
            if (Node(token).Kind == 10) _hooks.Style!(token, _hooks.Translate!("~E~wGame completed!"));
            // 섬·유닛 피격과 Spell 획득 안내다. 14는 원문처럼 끝 공백을 둔다(PE 00516098/74/58, cpppj 1566, 2026-12-24 DN 2.442).
            else if (Node(token).Kind == 12) _hooks.Style!(token, _hooks.Translate!("~E~rYour island is under attack!"));
            else if (Node(token).Kind == 13) _hooks.Style!(token, _hooks.Translate!("~E~rYour units are under attack!"));
            else if (Node(token).Kind == 14) _hooks.Style!(token, _hooks.Translate!("~E~rA Spell was collected "));
            else if (Node(token).Kind == 9) _hooks.Style!(token, _hooks.Translate!("~E~wGame started!"));
            else
            {
                Need(_hooks.WarningSound)(); int row = Node(token).Player, column = Node(token).Parameter;
                if (row is >= 1 and <= 8 && column is >= 1 and <= 8)
                {
                    string translated = _hooks.Translate!($"~E~{AlliedColors[row - 1]}%s~w and ~{AlliedColors[column - 1]}%s~w are now Allies");
                    ReadOnlyMemory<byte> second = Need(_hooks.PlayerText)(Node(token).Parameter);
                    _hooks.Style!(token, MessageTextFormat.Allied(translated, first, second));
                }
            }
            Timed(token, 10);
        }
        else if (Node(token).Kind == 16)
        {
            int seconds = Need(_hooks.GameTimeSeconds)(); int hours = (seconds / 60) / 60, minutes = (seconds / 60) % 60, remainder = (seconds % 60) % 60;
            string translated = _hooks.Translate!("~E~yGame Time~r:~w %d:%02d:%02d");
            _hooks.Style!(token, MessageTextFormat.Time(translated, hours, minutes, remainder)); Timed(token, 0.1, false);
        }
        else if (Node(token).Kind == 17)
        {
            Need(_hooks.WarningSound)(); string translated = _hooks.Translate!("%s");
            _hooks.Style!(token, MessageTextFormat.Warning(translated, source)); Timed(token, 10, false);
        }
        else _hooks.Style!(token, _hooks.Translate!("~E~wGame Paused!"));
        _hooks.Fit!(token, 0, 0); return token;
    }
    /// <summary>CD1~11은 CD 가상표/문구·최초 이름 선택/고정 case와 원문10초 꼬리를 사용한다.</summary>
    private uint ConstructCd(uint token, int kind, int player, int parameter)
    {
        if (kind is < 1 or > 11) throw new InvalidOperationException("CD10.72에 없는 메시지 종류");
        Initialize(token, CdVtable, kind, player, parameter); ReadOnlyMemory<byte> first = default; bool names = kind is >= 2 and <= 8;
        if (names) first = Name(player); else NameOnly(player);
        int selected = Node(token).Kind;
        if (selected is 1 or 2 or 4 or 5 or 7 or 8) Need(_hooks.WarningSound)();
        switch (selected)
        {
            case 1: _hooks.Style!(token, _hooks.Translate!("~wServer not responding")); break;
            case >= 2 and <= 6:
                string pattern = selected switch { 2 => "~w%s not responding", 3 => "~w%s is present", 4 => "~w%s sent you Storm Power", 5 => "~w%s has disconnected", _ => "~w%s wishes to declare a Draw" };
                NamedStyle(token, _hooks.Translate!(pattern), first); break;
            case 7 or 8:
                ReadOnlyMemory<byte> second = Need(_hooks.PlayerText)(parameter);
                string translated = _hooks.Translate!(selected == 7 ? "~w%s and %s are now Allies" : "~w%s and %s have broken their Alliance.");
                _hooks.Style!(token, MessageTextFormat.Allied(translated, first, second)); break;
            case 9: _hooks.Style!(token, _hooks.Translate!("~wGame started!")); break;
            case 10: _hooks.Style!(token, _hooks.Translate!("~wGame completed!")); break;
            case 11: _hooks.Style!(token, _hooks.Translate!("~wGame Paused!")); break;
        }
        if (selected is >= 3 and <= 10) Timed(token, 10);
        _hooks.Fit!(token, 0, 0); return token;
    }
}
