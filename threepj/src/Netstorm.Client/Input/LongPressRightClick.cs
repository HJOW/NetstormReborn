// 왼쪽 버튼을 오래 누르면 오른쪽 클릭으로 처리하는 기능(11.01 추가, 터치·펜 환경용)의 값 해석과 보류 판정이다.
// 이 파일은 창·게임 규칙에 의존하지 않는다. 게임 쪽이 좌표의 대상 정보를 모아 넘기면 "왼쪽 누름을 보류할지"만 정한다.
// 근거: cpppj/src/client/LongPressRightClick.h·LongPressRightClick.cpp (2026-12-07 DN-LPRC-2a에서 이식, CP-LPRC-5 이전 기준).
// 공통 계약: docs/long-press-right-click-20261206.md 2.4절.
using System.Globalization;

// 키보드와 마우스 입력을 다루는 네임스페이스다. 이 파일에는 LongPressSurface, LongPressReason, LongPressFacts 등 형식이 있다.
namespace Netstorm.Client.Input;

// 왼쪽 누름 아래에 무엇이 있는지를 구별한다.
public enum LongPressSurface : byte
{
    // 지도/창 어디에도 오른쪽 동작이 걸리지 않는 곳이다(창 밖·HUD 장식 등).
    None = 0,
    // 일반 미션/편집 모드의 월드 지도 영역이다.
    World = 1,
    // 멀티플레이 메타맵 지도 영역이다.
    Meta = 2,
    // Gump(UI) 영역이다.
    Ui = 3,
}

// 보류 판정의 사유다. 시험과 진단 기록에서 이유를 구별하는 용도다.
public enum LongPressReason : byte
{
    // 설정이 꺼져 있다.
    Disabled = 0,
    // 합성 입력이다.
    Synthetic = 1,
    // 다른 버튼이 눌려 있다.
    OtherButton = 2,
    // 조각을 든 상태다.
    PieceHeld = 3,
    // 다른 Gump가 이미 포인터를 캡처 중이다.
    Captured = 4,
    // 월드 입력이 정지로 막혔다.
    Paused = 5,
    // 모달 때문에 월드 대상이 아니다.
    Modal = 6,
    // 오른쪽 동작이 없는 곳이다.
    NotTarget = 7,
    // 누르는 동안 의미가 있는 UI라서 원래 동작을 우선한다.
    ExcludedUi = 8,
    // 오른쪽 누름이 동작하는 UI 대상이다.
    UiTarget = 9,
    // 월드(또는 메타) 객체 대상이다.
    ObjectTarget = 10,
    // 선택 모드에서 오른쪽 누름이 선택 해제/취소가 되는 월드 위치다.
    SelectionTarget = 11,
    // 메타맵 항해 메뉴 위치다.
    SailTarget = 12,
}

// 보류 판정에 필요한 사실이다. 게임 쪽이 부작용 없는 조회로 채운다.
public struct LongPressFacts
{
    // 설정이 켜져 있다.
    public bool Enabled;
    // 물리 입력이다. MOD·스크립트·MCP가 넣은 합성 입력은 거짓이다.
    public bool Physical;
    // 왼쪽 외의 마우스 버튼이 이미 눌려 있다.
    public bool OtherButtonDown;
    // 조각(다리 등)을 든 상태다(커서 드롭 미리보기 활성). 이때 오른쪽은 회전이므로 변환하지 않는다.
    public bool PieceHeld;
    // 게임이 정지 중이다. 월드 오른쪽 동작은 정지 중 실행되지 않는다.
    public bool Paused;
    // 다른 Gump가 이미 포인터를 캡처 중이다(진행 중인 끌기).
    public bool Captured;
    // 월드 입력을 막는 모달 대화가 열려 있다. UI 대상만 판정한다.
    public bool Modal;
    // 누른 좌표 아래의 종류다.
    public LongPressSurface Surface;
    // Surface가 Ui일 때 도움말 문자열 또는 오른쪽 태그처럼 오른쪽 누름이 실제로 동작하는 대상이 있다.
    public bool UiRightEffect;
    // Surface가 Ui일 때 누르는 동안 의미가 있어 원래 동작을 우선하는 대상이다(슬라이더·스크롤 막대 끌기·텍스트 입력).
    public bool UiExcluded;
    // 월드 선택 모드다. 0이 일반이고 0이 아니면 오른쪽 누름이 선택 해제/취소로 동작한다.
    public uint InputMode;
    // Ctrl 강제를 반영한 Pick이 유효 객체를 돌려준다.
    public bool PickedObject;
    // 메타맵의 빈 바다에서 오른쪽 누름이 항해 메뉴를 여는 상태다.
    public bool MetaSailMenu;
}

// 보류 판정의 결과다.
public readonly record struct LongPressDecision(bool Hold, LongPressReason Reason);

// 큐에 넣을 입력 사건 하나다. 코드는 InputCode 비트(버튼·뗌·수정 키)를 이미 합친 값이다.
public readonly record struct LongPressEmit(uint Code, int X, int Y);

/// <summary>
/// 왼쪽 누름의 설정 정규화·Tell 해석·보류 판정을 모은 순수 장치다.
/// 창·시계·게임 상태를 직접 읽지 않으며 시간은 호출자가 단조 초로 넘긴다.
/// 근거: cpppj LongPressRightClick.cpp의 값 해석 구현 (2026-12-07 DN-LPRC-2a에서 이식).
/// </summary>
public static class LongPress
{
    // 켜짐/꺼짐 설정 키다. 0 꺼짐, 1 켜짐이며 누락이나 그 밖의 값은 켜짐이다.
    public const string ConfigKey = "longPressRightClick";

    // 기준 시간(밀리초) 설정 키다. 선택지 밖의 값은 기본 1500으로 복원한다.
    public const string MsConfigKey = "longPressRightClickMs";

    // 기준 시간 선택지(밀리초)다. 1.0~3.0초를 0.5초 단위로 고른다.
    public static readonly int[] MsChoices = { 1000, 1500, 2000, 2500, 3000 };

    // 기본 기준 시간(밀리초)이다.
    public const int DefaultMs = 1500;

    // 누름 뒤 포인터가 이 논리 화면 픽셀(가로·세로 각각)을 넘으면 길게 누르기를 취소한다. 터치의 손떨림을 허용하는 값이다.
    public const int MoveTolerance = 8;

    // Tell 대상 해석에 쓰는 접두(소문자로 비교한다)다.
    private const string EnabledTargetPrefix = "patch1101.setlongpress(";
    private const string MsTargetPrefix = "patch1101.setlongpressms(";

    /// <summary>켜짐/꺼짐 값을 정규화한다. 값이 없으면(누락) 기본 켜짐이고, 0만 꺼짐이며 그 밖은 켜짐이다.</summary>
    /// <param name="configured">설정에서 읽은 값(없으면 누락).</param>
    /// <returns>누락이면 참, 0이면 거짓, 그 밖은 참이다.</returns>
    public static bool NormalizeEnabled(int? configured) => !configured.HasValue || configured.Value != 0;

    /// <summary>기준 시간을 정규화한다. 선택지(1000·1500·2000·2500·3000) 밖이나 누락이면 1500이다.</summary>
    /// <param name="configured">설정에서 읽은 값(없으면 누락).</param>
    /// <returns>선택지에 있으면 그 값, 없으면 기본값이다.</returns>
    public static int NormalizeMs(int? configured)
    {
        // 선택지에 정확히 일치하는 값만 인정한다. 500의 배수가 아니거나 범위 밖이면 기본값이다.
        if (configured.HasValue)
        {
            // 설정값이 허용 선택지 중 하나면 그 값을 돌려준다.
            foreach (int choice in MsChoices)
            {
                if (choice == configured.Value) return choice;
            }
        }
        return DefaultMs;
    }

    /// <summary>설정 문자열 전체가 부호 없는 정수일 때만 읽는다. 빈 값·부호·공백·뒷글자·넘침은 누락으로 정규화한다.</summary>
    /// <param name="configured">설정에서 읽은 원문 문자열.</param>
    /// <returns>모두 숫자이고 int 범위에 들 때만 값, 아니면 누락이다.</returns>
    public static int? ParseConfigInt(string configured)
    {
        // 원문 ReadInt의 반환은 존재 여부가 아니라 값 변경 여부이므로 문자열 전체를 별도로 해석한다.
        if (configured.Length == 0) return null;
        // 설정 문자열이 숫자로만 이루어졌는지 검사한다.
        foreach (char c in configured)
        {
            if (c < '0' || c > '9') return null;
        }
        // 부호·공백을 허용하지 않고 넘치면 실패한다.
        if (int.TryParse(configured, NumberStyles.None, CultureInfo.InvariantCulture, out int value)) return value;
        return null;
    }

    // 소문자로 바꾼 대상이 접두로 시작하고 ')'로 끝나면 사이의 숫자 글자만 돌려준다. 숫자가 아닌 글자나 빈 값은 빈 결과다.
    private static int? ParseCommandNumber(string target, string prefix)
    {
        // 대소문자를 무시하기 위한 사본이다.
        string lower = target.ToLowerInvariant();
        if (lower.Length <= prefix.Length || !lower.StartsWith(prefix, StringComparison.Ordinal) || lower[^1] != ')') return null;
        // 괄호 안 본문이다.
        string digits = lower.Substring(prefix.Length, lower.Length - prefix.Length - 1);
        // 선행 0과 지나치게 긴 값을 거부한다.
        if (digits.Length == 0 || digits.Length > 6 || (digits.Length > 1 && digits[0] == '0')) return null;
        // 명령 인수의 모든 글자가 숫자인지 검사한다.
        foreach (char c in digits)
        {
            if (c < '0' || c > '9') return null;
        }
        // 부호·공백·글자가 섞이면 거부한다.
        if (int.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out int value)) return value;
        return null;
    }

    /// <summary>"Patch1101.SetLongPress(0|1)" Tell 대상을 해석한다. 대소문자는 무시하고 한 자리 0/1만 인정하며 그 밖은 빈 값이다.</summary>
    /// <param name="target">Tell 대상 원문.</param>
    /// <returns>0 또는 1일 때만 값, 아니면 누락이다.</returns>
    public static int? ParseEnabledTarget(string target)
    {
        // 한 자리 0/1만 인정한다.
        int? value = ParseCommandNumber(target, EnabledTargetPrefix);
        if (value.HasValue && (value.Value == 0 || value.Value == 1)) return value;
        return null;
    }

    /// <summary>"Patch1101.SetLongPressMs(1000|1500|2000|2500|3000)" Tell 대상을 해석한다. 선택지 밖의 값·부호·공백·선행 0은 빈 값이다.</summary>
    /// <param name="target">Tell 대상 원문.</param>
    /// <returns>선택지에 있을 때만 값, 아니면 누락이다.</returns>
    public static int? ParseMsTarget(string target)
    {
        // 선택지에 정확히 일치하는 값만 인정한다.
        int? value = ParseCommandNumber(target, MsTargetPrefix);
        if (value.HasValue)
        {
            // 해석한 값이 허용 선택지에 있을 때만 그 값을 돌려준다.
            foreach (int choice in MsChoices)
            {
                if (choice == value.Value) return value;
            }
        }
        return null;
    }

    /// <summary>메뉴에 표시할 기준 시간 문구의 영어 키다(예: 1500 → "1.5 sec"). 번역 키와 같아야 하므로 형식을 바꾸지 않는다.</summary>
    /// <param name="milliseconds">기준 시간(밀리초).</param>
    /// <returns>"초.첫째자리 sec" 형식이다.</returns>
    public static string TimeLabel(int milliseconds)
    {
        // 정수 초와 소수 첫째 자리만 쓴다(500 단위라 정확하다).
        return (milliseconds / 1000).ToString(CultureInfo.InvariantCulture) + "."
            + ((milliseconds % 1000) / 100).ToString(CultureInfo.InvariantCulture) + " sec";
    }

    /// <summary>사실로부터 왼쪽 누름을 보류할지 정한다. 순서는 설정→입력 출처→다른 버튼→조각→캡처→좌표 종류 순이다.</summary>
    /// <param name="facts">게임 쪽이 채운 좌표 사실.</param>
    /// <returns>보류 여부와 사유다.</returns>
    public static LongPressDecision Decide(LongPressFacts facts)
    {
        // 앞선 일반 조건이 하나라도 걸리면 원본처럼 즉시 전달로 정한다. 좌표 종류는 마지막에 본다.
        if (!facts.Enabled) return new LongPressDecision(false, LongPressReason.Disabled);
        if (!facts.Physical) return new LongPressDecision(false, LongPressReason.Synthetic);
        if (facts.OtherButtonDown) return new LongPressDecision(false, LongPressReason.OtherButton);
        // 조각을 든 상태의 오른쪽 클릭은 회전이므로 변환하지 않는다(D11).
        if (facts.PieceHeld) return new LongPressDecision(false, LongPressReason.PieceHeld);
        if (facts.Captured) return new LongPressDecision(false, LongPressReason.Captured);
        switch (facts.Surface)
        {
            case LongPressSurface.Ui:
                // 끌기·입력 중인 UI는 원래 동작을 우선한다.
                if (facts.UiExcluded) return new LongPressDecision(false, LongPressReason.ExcludedUi);
                return facts.UiRightEffect
                    ? new LongPressDecision(true, LongPressReason.UiTarget)
                    : new LongPressDecision(false, LongPressReason.NotTarget);
            case LongPressSurface.World:
            case LongPressSurface.Meta:
                // 모달이 월드 입력을 막는 동안 월드 오른쪽 동작은 없다.
                if (facts.Modal) return new LongPressDecision(false, LongPressReason.Modal);
                if (facts.Paused) return new LongPressDecision(false, LongPressReason.Paused);
                // 선택 모드의 오른쪽 누름은 선택 해제/취소다.
                if (facts.InputMode != 0) return new LongPressDecision(true, LongPressReason.SelectionTarget);
                if (facts.PickedObject) return new LongPressDecision(true, LongPressReason.ObjectTarget);
                if (facts.Surface == LongPressSurface.Meta && facts.MetaSailMenu) return new LongPressDecision(true, LongPressReason.SailTarget);
                return new LongPressDecision(false, LongPressReason.NotTarget);
            case LongPressSurface.None:
            default:
                return new LongPressDecision(false, LongPressReason.NotTarget);
        }
    }
}

/// <summary>
/// 물리 왼쪽 버튼의 누름/뗌을 받아 길게 누르기 변환 결과를 큐 사건 열로 돌려주는 상태기계다.
/// 창·시계·게임 상태를 직접 읽지 않으며 시간은 호출자가 단조 초로 넘긴다. 꺼짐이거나 보류하지 않은 누름은 원본과 같은 순서로 즉시 사건을 낸다.
/// 근거: cpppj LongPressTracker (2026-12-07 DN-LPRC-2a에서 이식).
/// </summary>
public sealed class LongPressTracker
{
    // 상태다. Idle 대기, Passed 왼쪽 누름이 이미 전달됨, Pending 보류 중, Fired 오른쪽으로 바꿈(왼쪽 뗌 삼킴 대기).
    private enum State : byte
    {
        /// <summary>왼쪽 버튼을 누르지 않은 대기 상태다.</summary>
        Idle = 0,
        /// <summary>누름을 그대로 통과시킨 상태다.</summary>
        Passed = 1,
        /// <summary>길게 누를지 지켜보며 누름을 보류한 상태다.</summary>
        Pending = 2,
        /// <summary>길게 누른 것으로 판정해 오른쪽 클릭을 낸 상태다.</summary>
        Fired = 3,
    }

    // 현재 상태다.
    private State _state = State.Idle;
    // 누름 좌표다.
    private int _originX;
    private int _originY;
    // 누름 때의 수정 키 비트다.
    private uint _modifiers;
    // 누름 시각이다.
    private double _startSeconds;
    // 이번 누름의 기준 시간이다.
    private double _holdSeconds;

    // 보류한 왼쪽 누름 사건이다.
    private LongPressEmit HeldDown() => new(InputCode.LeftButton | _modifiers, _originX, _originY);

    /// <summary>왼쪽 누름이다. 판정이 보류가 아니면 즉시 누름 사건을 내고, 보류면 아무것도 내지 않는다. 기준 시간(초)을 함께 기억한다.</summary>
    /// <param name="x">누름 X 좌표.</param>
    /// <param name="y">누름 Y 좌표.</param>
    /// <param name="modifiers">누름 때의 수정 키 비트.</param>
    /// <param name="nowSeconds">누름 시각(단조 초).</param>
    /// <param name="decision">보류 판정 결과.</param>
    /// <param name="holdSeconds">이번 누름의 기준 시간(초).</param>
    /// <returns>큐에 넣을 사건 열이다(보류면 비어 있다).</returns>
    public LongPressEmit[] LeftDown(int x, int y, uint modifiers, double nowSeconds, LongPressDecision decision, double holdSeconds)
    {
        // 이전 보류가 남았으면 먼저 전달하고 새 물리 누름의 판정을 기억한다.
        LongPressEmit[] result = Cancel();
        _originX = x; _originY = y; _modifiers = modifiers; _startSeconds = nowSeconds; _holdSeconds = holdSeconds;
        _state = decision.Hold ? State.Pending : State.Passed;
        if (!decision.Hold)
        {
            Array.Resize(ref result, result.Length + 1);
            result[^1] = HeldDown();
        }
        return result;
    }

    /// <summary>포인터 이동이다. 보류 중 허용치(가로·세로 각각 MoveTolerance)를 넘으면 보류한 왼쪽 누름을 즉시 낸다.</summary>
    /// <param name="x">이동 X 좌표.</param>
    /// <param name="y">이동 Y 좌표.</param>
    /// <returns>취소로 낸 사건 열(유지이면 비어 있다).</returns>
    public LongPressEmit[] Move(int x, int y)
    {
        // 좌표 차이는 64비트로 비교하여 화면 밖 극단 좌표에서도 넘침을 피한다.
        long dx = (long)x - _originX, dy = (long)y - _originY;
        if (Pending() && (dx > LongPress.MoveTolerance || dx < -LongPress.MoveTolerance || dy > LongPress.MoveTolerance || dy < -LongPress.MoveTolerance)) return Cancel();
        return Array.Empty<LongPressEmit>();
    }

    /// <summary>왼쪽 뗌이다. 보류 중이면 누름과 뗌을 차례로 내고, 기준 시간 뒤(오른쪽으로 바뀜)라면 뗌을 삼키며, 그 밖은 뗌을 그대로 낸다.</summary>
    /// <param name="x">뗌 X 좌표.</param>
    /// <param name="y">뗌 Y 좌표.</param>
    /// <param name="modifiers">뗌 때의 수정 키 비트.</param>
    /// <returns>짧게 눌렀으면 원래 누름/뗌, 변환했으면 비어 있다.</returns>
    public LongPressEmit[] LeftUp(int x, int y, uint modifiers)
    {
        // 짧게 눌렀으면 원래 누름/뗌을 보존하고 오른쪽으로 변환했으면 물리 뗌만 소비한다.
        var result = new List<LongPressEmit>();
        if (Pending()) result.Add(HeldDown());
        if (_state != State.Fired) result.Add(new LongPressEmit(InputCode.LeftButton | InputCode.Release | modifiers, x, y));
        _state = State.Idle;
        return result.ToArray();
    }

    /// <summary>다른 버튼 누름·창 비활성·포인터 취소다. 보류 중이면 왼쪽 누름을 즉시 낸다.</summary>
    /// <returns>보류 중이면 원래 누름 하나, 아니면 비어 있다.</returns>
    public LongPressEmit[] Cancel()
    {
        // 취소는 보류만 풀며 이미 변환된 누름의 뗌 삼킴 상태는 유지한다.
        if (!Pending()) return Array.Empty<LongPressEmit>();
        _state = State.Passed;
        return new[] { HeldDown() };
    }

    /// <summary>시간 경과 확인이다. 보류 중 기준 시간에 닿으면 같은 좌표·수정 키로 오른쪽 누름과 뗌을 낸다.</summary>
    /// <param name="nowSeconds">현재 시각(단조 초).</param>
    /// <returns>경계에 닿은 첫 확인에서만 오른쪽 누름·뗌 2개, 아니면 비어 있다.</returns>
    public LongPressEmit[] Tick(double nowSeconds)
    {
        // 경계값에 도달한 첫 확인에서만 오른쪽 누름과 뗌을 만든다.
        if (!Pending() || nowSeconds - _startSeconds < _holdSeconds) return Array.Empty<LongPressEmit>();
        _state = State.Fired;
        return new[]
        {
            new LongPressEmit(InputCode.RightButton | _modifiers, _originX, _originY),
            new LongPressEmit(InputCode.RightButton | InputCode.Release | _modifiers, _originX, _originY),
        };
    }

    /// <summary>왼쪽 버튼의 물리 상태 보고를 숨겨야 하는가(보류 중과 오른쪽으로 바꾼 뒤 뗄 때까지). 폴링 경로가 큐와 어긋나지 않게 한다.</summary>
    /// <returns>보류·변환 중이면 참이다.</returns>
    public bool HidesLeft() => _state == State.Pending || _state == State.Fired;

    /// <summary>보류 중이거나 뗌을 기다리는 중이다. 이 동안은 매 프레임 Move/Tick과 실제 버튼 상태 확인이 필요하다.</summary>
    /// <returns>활성 상태이면 참이다.</returns>
    public bool Active() => HidesLeft();

    /// <summary>시간 도달 전의 보류 상태인지 읽는다. 취소 뒤 같은 누름을 다시 보류하지 않는다.</summary>
    /// <returns>보류 중이면 참이다.</returns>
    public bool Pending() => _state == State.Pending;

    /// <summary>물리 폴링 코드에서 보류/변환 중인 왼쪽 누름과 지난 누름 비트를 숨긴다.</summary>
    /// <param name="code">폴링이 읽은 원본 코드.</param>
    /// <returns>키/다른 버튼의 폴링 비트는 원래 값 그대로 둔다.</returns>
    public uint FilterPoll(uint code)
    {
        return HidesLeft() && (code & 0x00ff0000u) == InputCode.LeftButton
            ? (code | InputCode.Release) & ~InputCode.PressedSince
            : code;
    }
}
