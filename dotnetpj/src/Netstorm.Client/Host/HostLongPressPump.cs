// PumpMouse 층의 왼쪽 버튼 길게 누르기 변환기다(11.01 추가, 터치·펜 환경용).
// 물리 왼쪽 누름을 보류 판정에 따라 즉시 전달하거나 길게 누르기로 바꾸고,
// 폴링·캡처·가장자리 스크롤이 큐와 같은 상태를 보도록 왼쪽 폴링을 가린다.
// 근거: cpppj/src/client/ClientMain.cpp 의 UpdateLongPress·EmitLongPress·ValidateLongPress·
// FilterPoll 경로(CP1452, 계약 2.6절).
// 2026-12-07 DN-LPRC-2b용으로 추가했다.
using Netstorm.Client.Input;
using Netstorm.Core.Original;

// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 HostLongPressPump 형식이 있다.
namespace Netstorm.Client.Host;

/// <summary>
/// 실제 왼쪽 버튼의 누름·뗌을 받아 길게 누르기 변환 결과를 입력 큐에 넣는 호스트 장치다.
/// 창·시계·게임 상태를 직접 읽지 않으며 시간은 호출자가 단조 초로 넘긴다.
/// 보류하지 않은 누름은 원본과 같은 순서·코드로 즉시 사건을 낸다.
/// </summary>
public sealed class HostLongPressPump
{
    // 설정을 읽는 장치다. null이면 누락 기본값(켜짐·1500)으로 동작한다.
    private readonly ConfigInterface? _configuration;

    // 물리 누름/뗌의 변환 상태기계다.
    private readonly LongPressTracker _tracker = new();

    /// <summary>
    /// 왼쪽 누름 순간의 대상 사실을 돌려준다. 2c(UI)·3·R6(월드·메타)에서 실제 조회로 교체한다.
    /// 기본값은 대상 없음(보류하지 않음)이며 설정·물리 표식은 펌프가 덧쓴다.
    /// </summary>
    public Func<int, int, LongPressFacts> QueryFacts { get; set; } = static (_, _) => new LongPressFacts { Surface = LongPressSurface.None };

    /// <summary>설정 장치와 함께 만든다. 설정이 없으면 누락 기본값으로만 동작한다.</summary>
    /// <param name="configuration">읽을 설정 장치. null이면 누락 기본값이다.</param>
    public HostLongPressPump(ConfigInterface? configuration)
    {
        _configuration = configuration;
    }

    // 설정 원문을 읽는다. 누락이면 빈 문자열(기본값 해석)이다.
    private string ReadRaw(string key)
    {
        // CP는 문자열 전체를 별도로 해석한다. 원문 ReadInt의 반환은 존재 여부가 아니라 값 변경 여부다.
        if (_configuration is null) return "";
        string raw = "";
        _configuration.ReadString(key, ref raw);
        return raw;
    }

    // 이번 누름에 쓸 보류 판정과 기준 시간(초)을 만든다. 설정 변경은 다음 누름부터 적용된다.
    private (LongPressDecision Decision, double HoldSeconds) DecidePress(int x, int y)
    {
        LongPressFacts facts = QueryFacts(x, y);
        // 설정 켜짐과 물리 출처는 펌프 층에서 확정한다(계약 2.2: 물리 포인터 입력에만 적용).
        facts.Enabled = LongPress.NormalizeEnabled(LongPress.ParseConfigInt(ReadRaw(LongPress.ConfigKey)));
        facts.Physical = true;
        LongPressDecision decision = LongPress.Decide(facts);
        double holdSeconds = LongPress.NormalizeMs(LongPress.ParseConfigInt(ReadRaw(LongPress.MsConfigKey))) / 1000.0;
        return (decision, holdSeconds);
    }

    // 상태기계가 낸 사건을 입력 큐에 같은 순서로 넣는다.
    private static void PushAll(InputQueue queue, LongPressEmit[] emits)
    {
        // 큐 사건은 코드와 논리 좌표를 그대로 둔다.
        foreach (LongPressEmit emit in emits) queue.Push(emit.Code, emit.X, emit.Y);
    }

    /// <summary>물리 왼쪽 누름이다. 보류면 큐에 아무것도 내지 않고, 아니면 원본과 같은 코드로 즉시 낸다.</summary>
    /// <param name="x">누름 X 좌표.</param>
    /// <param name="y">누름 Y 좌표.</param>
    /// <param name="modifiers">누름 때의 수정 키 비트.</param>
    /// <param name="nowSeconds">누름 시각(단조 초).</param>
    /// <param name="queue">넣을 입력 큐다.</param>
    public void LeftDown(int x, int y, uint modifiers, double nowSeconds, InputQueue queue)
    {
        (LongPressDecision decision, double holdSeconds) = DecidePress(x, y);
        // 보류하지 않으면 수정 키를 뺀 원본 코드로 즉시 내 기존 사건열을 바꾸지 않는다.
        uint effective = decision.Hold ? modifiers : 0;
        PushAll(queue, _tracker.LeftDown(x, y, effective, nowSeconds, decision, holdSeconds));
    }

    /// <summary>포인터 이동이다. 보류 중 허용치를 넘으면 보류한 왼쪽 누름을 즉시 낸다.</summary>
    /// <param name="x">이동 X 좌표.</param>
    /// <param name="y">이동 Y 좌표.</param>
    /// <param name="queue">넣을 입력 큐다.</param>
    public void Move(int x, int y, InputQueue queue) => PushAll(queue, _tracker.Move(x, y));

    /// <summary>물리 왼쪽 뗌이다. 보류 중이면 누름과 뗌을 차례로 내고, 변환 뒤면 삼킨다.</summary>
    /// <param name="x">뗌 X 좌표.</param>
    /// <param name="y">뗌 Y 좌표.</param>
    /// <param name="modifiers">뗌 때의 수정 키 비트.</param>
    /// <param name="queue">넣을 입력 큐다.</param>
    public void LeftUp(int x, int y, uint modifiers, InputQueue queue)
    {
        // 보류하지 않은 누름의 뗌은 원본 코드 그대로 내 기존 사건열을 바꾸지 않는다.
        uint effective = _tracker.Pending() ? modifiers : 0;
        PushAll(queue, _tracker.LeftUp(x, y, effective));
    }

    /// <summary>다른 버튼 누름·창 비활성·포인터 취소다. 보류 중이면 왼쪽 누름을 즉시 낸다.</summary>
    /// <param name="queue">넣을 입력 큐다.</param>
    public void Cancel(InputQueue queue) => PushAll(queue, _tracker.Cancel());

    /// <summary>시간 경과 확인이다. 보류 중 기준 시간에 닿으면 오른쪽 누름과 뗌을 낸다.</summary>
    /// <param name="nowSeconds">현재 시각(단조 초).</param>
    /// <param name="queue">넣을 입력 큐다.</param>
    public void Tick(double nowSeconds, InputQueue queue) => PushAll(queue, _tracker.Tick(nowSeconds));

    /// <summary>물리 폴링 코드에서 보류/변환 중인 왼쪽 누름과 지난 누름 비트를 숨긴다.</summary>
    /// <param name="code">폴링이 읽은 원본 코드.</param>
    /// <returns>키/다른 버튼의 폴링 비트는 원래 값 그대로 둔다.</returns>
    public uint FilterPoll(uint code) => _tracker.FilterPoll(code);

    /// <summary>왼쪽 버튼의 물리 상태 보고를 숨겨야 하는가. 가장자리 스크롤의 끌기 판정이 같은 값을 본다.</summary>
    /// <returns>보류·변환 중이면 참이다.</returns>
    public bool HidesLeft => _tracker.HidesLeft();

    /// <summary>보류 중이거나 뗌을 기다리는 중이다. 이 동안은 매 프레임 이동 확인과 시간 확인이 필요하다.</summary>
    /// <returns>활성 상태이면 참이다.</returns>
    public bool Active => _tracker.Active();
}
