using System.Buffers.Binary;
using Netstorm.Client.Gump;

// 원문 413dd0의 선택적 AI 디버그 메뉴(신전 우클릭, showSoftAsserts가 켜졌을 때만)를 현재 Player/brain과 메뉴 작성기에 연결한다.
// 근거: cpppj src/client/RawAiDebugMenu.h/.cpp. (2026-12-24 DN 2.429 R6-05에서 추가)
namespace Netstorm.Client.Input;

/// <summary>AI 디버그 메뉴가 읽는 현재 상태다. 각 값은 효과 직전에 다시 읽는다.</summary>
/// <remarks>근거: cpppj AiDebugMenuReads. 2026-12-24 DN 2.429에서 추가했다.</remarks>
public sealed class AiDebugMenuReads
{
    /// <summary>showSoftAsserts 현재 값이다. 0이면 메뉴를 만들지 않는다.</summary>
    public Func<uint>? Checking { get; init; }
    /// <summary>소유자의 180바이트 Player 행이다.</summary>
    public Func<uint, ReadOnlyMemory<byte>>? Player { get; init; }
    /// <summary>brain 토큰의 실제 AI 메모리 본문이다.</summary>
    public Func<uint, ReadOnlyMemory<byte>>? Body { get; init; }
    /// <summary>원문 로그 전역 주소의 현재 값이다.</summary>
    public Func<uint, uint>? Debug { get; init; }
    /// <summary>원문 명령 전역 주소(0x542a34·0x542a38·0x5428d8)의 현재 명령 값이다.</summary>
    public Func<uint, uint>? Command { get; init; }
}

/// <summary>AI 디버그 메뉴의 메뉴 작성 경계다.</summary>
/// <remarks>근거: cpppj AiDebugMenuHooks. 2026-12-24 DN 2.429에서 추가했다.</remarks>
public sealed class AiDebugMenuHooks
{
    /// <summary>4b9390의 요청 폭·서식·인자로 한 줄을 만든다.</summary>
    public Func<uint, string, IReadOnlyList<PriestMenuArgument>, string>? Format { get; init; }
    /// <summary>번역 없는 원문 머리 문자열을 쓴다.</summary>
    public Action<string>? Header { get; init; }
    /// <summary>checked·label·command·param·include·enabled 체크 항목을 쓴다.</summary>
    public Action<bool, string, uint, uint, bool, bool>? Checked { get; init; }
    /// <summary>477bb0(0)의 수직 하위 메뉴 시작이다.</summary>
    public Action<uint>? Begin { get; init; }
    /// <summary>475c00의 현재 메뉴를 한 번 꺼낸다.</summary>
    public Func<uint>? Take { get; init; }
    /// <summary>label·child·enabled·checked 하위 메뉴 항목이다.</summary>
    public Action<string, uint, bool, bool>? Submenu { get; init; }
}

/// <summary>원문 413dd0 AI 디버그 메뉴 작성기다. 사용법은 신전 메뉴(0x4dcca0)에서 brain이 있는 소유자에 대해 <see cref="Open"/>을 부른다.</summary>
/// <remarks>근거: cpppj client/RawAiDebugMenu.cpp. checking 0·소유자 비양수·brain 0이면 효과 없이 돌아간다. 2026-12-24 DN 2.429에서 추가했다.</remarks>
public static class RawAiDebugMenu
{
    /// <summary>목표 0..4의 원문 이름표다.</summary>
    private static readonly string[] Goals = ["None", "Player", "Geyser", "Attack", "Hookup"];

    /// <summary>원문 진단 행 순서(라벨, 로그 전역 주소)다.</summary>
    private static readonly (string Label, uint Address)[] Diagnostics =
        [("Debug Bridge", 0x52f3cc), ("Debug Geyser", 0x52f3e4), ("Debug Lay Piece", 0x52f3d0), ("Debug Build", 0x52f3d4), ("Debug Move", 0x52f3d8), ("Debug Dry Spot", 0x52f3dc), ("Debug Factory", 0x52f3e0)];

    /// <summary>도달한 하위 경계가 없으면 빈 메뉴 성공 대신 명시 실패한다.</summary>
    private static T Need<T>(T? hook) where T : Delegate => hook ?? throw new InvalidOperationException("AI 메뉴 실제 하위 미연결");

    /// <summary>원문 비정렬 DWORD를 같은 폭으로 읽는다.</summary>
    private static uint Word(ReadOnlyMemory<byte> bytes, int offset)
    {
        if (offset > bytes.Length || bytes.Length - offset < 4) throw new ArgumentOutOfRangeException(nameof(offset), "AI 메뉴 현재 DWORD 물리범위");
        return BinaryPrimitives.ReadUInt32LittleEndian(bytes.Span[offset..]);
    }

    /// <summary>checking과 현재 brain 단락 뒤 원문 메뉴 효과를 원래 순서대로 작성한다.</summary>
    /// <param name="owner">신전 소유자 번호다.</param>
    /// <param name="reads">현재 상태 읽기다.</param>
    /// <param name="hooks">메뉴 작성 경계다.</param>
    public static void Open(uint owner, AiDebugMenuReads reads, AiDebugMenuHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(reads); ArgumentNullException.ThrowIfNull(hooks);
        if (Need(reads.Checking)() == 0 || unchecked((int)owner) <= 0) return;
        if (owner >= 9) throw new ArgumentOutOfRangeException(nameof(owner), "AI 메뉴 Player owner 물리범위");
        ReadOnlyMemory<byte> player = Need(reads.Player)(owner); // 원문은 처음 계산한 Player 행 주소를 콜백 동안 보관한다.
        uint Brain() => Word(player, 0xb0); // 같은 행의 현재 +b0만 효과 콜백 뒤 다시 읽는다.
        if (Brain() == 0) return;
        // brain 본문의 offset 위치 값을 읽으며 토큰이 0이면 예외를 던진다.
        uint Field(uint token, int offset) => token == 0 ? throw new ArgumentOutOfRangeException(nameof(token), "AI 메뉴 재조회 NULL brain") : Word(Need(reads.Body)(token), offset);
        // 서식 문자열에 값 하나를 넣어 메뉴 글자를 만든다.
        string Print(string pattern, PriestMenuArgument value) => Need(hooks.Format)(80, pattern, [value]);
        if (Field(Brain(), 0x258) == 0) Need(hooks.Header)("NOT INITIALIZED\n"); // decimal 600은 초기화 표식 0x258이다.
        Need(hooks.Header)(Print("~kMoney=%d~.\n", unchecked((int)Field(Brain(), 0x2d8))));
        uint goal = Field(Brain(), 0x2d4);
        if (goal >= Goals.Length) throw new ArgumentOutOfRangeException(nameof(owner), "AI 메뉴 목표 문자열표 범위");
        Need(hooks.Header)(Print("~kGoal=%s~.\n", Goals[goal]));
        Need(hooks.Checked)(Field(Brain(), 0xb00) != 0, "AI Reporting", Need(reads.Command)(0x542a34), owner, true, true);
        Need(hooks.Begin)(0);
        // 같은 현재 로그 값을 각 행 바로 앞에서 조회한다.
        foreach ((string label, uint address) in Diagnostics)
        {
            uint command = Need(reads.Command)(0x542a38);
            Need(hooks.Checked)(Need(reads.Debug)(address) == 29, label, command, address, true, true);
        }
        Need(hooks.Submenu)("AI Debug", Need(hooks.Take)(), true, false);
        uint captured = Brain(); // 원문은 AI Debug 작성 뒤 한 번 읽은 본문을 모든 파라미터 행에서 보관한다.
        Need(hooks.Begin)(0); Need(hooks.Begin)(0);
        // 현재 값과 같으면 체크 표시를 한 AI 디버그 설정 항목을 추가한다.
        void Parameter(string label, int offset, uint expected, uint packed, bool zeroFloat = false)
        {
            uint value = Field(captured, offset);
            bool check = zeroFloat ? BitConverter.UInt32BitsToSingle(value) == 0.0f : value == expected;
            Need(hooks.Checked)(check, label, Need(reads.Command)(0x5428d8), owner | packed, true, true);
        }
        // 지금까지 만든 항목을 묶어 지정한 이름의 하위 메뉴로 붙인다.
        void Finish(string label) => Need(hooks.Submenu)(label, Need(hooks.Take)(), true, false);
        Parameter("0", 0x220, 0, 0, true); Parameter("1", 0x220, 0x3f800000, 0x10000); Parameter("2", 0x220, 0x40000000, 0x20000); Parameter("6", 0x220, 0x40c00000, 0x60000); Finish("aiBridgeDrawRate");
        Need(hooks.Begin)(0); Parameter("2", 0x228, 0x40000000, 0x20010); Parameter("3", 0x228, 0x40400000, 0x30010); Parameter("4", 0x228, 0x40800000, 0x40010); Finish("aiTimeBetweenMoves");
        Need(hooks.Begin)(0); Parameter("3", 0x230, 3, 0x30020); Parameter("6", 0x230, 6, 0x60020); Parameter("9", 0x230, 9, 0x90020); Finish("aiGeyserAttachments");
        Need(hooks.Begin)(0); Parameter("3", 0x234, 3, 0x30030); Parameter("6", 0x234, 6, 0x60030); Parameter("10", 0x234, 10, 0xa0030); Finish("aiCollectors");
        Need(hooks.Begin)(0); Parameter("0", 0x24c, 0, 0x40); Parameter("8", 0x24c, 8, 0x80040); Parameter("30", 0x24c, 30, 0x1e0040); Finish("aiMoneyRechargeRate"); Finish("AI Parameters");
    }
}
