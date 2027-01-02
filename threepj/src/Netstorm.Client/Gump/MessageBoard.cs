namespace Netstorm.Client.Gump; // 원문004d3090의 공통20칸 메시지 serial과 실제 Gump 수명 영역이다.

/// <summary>현재 루트 직계 자식에서 조회한 같은 메시지의 식별 필드다.</summary>
/// <param name="Token">실제 노드의 호스트 주소 토큰이다.</param>
/// <param name="Serial">공통 생성기가 부여한 원문 serial이다.</param>
/// <param name="Kind">원문+a4의 메시지 종류다.</param>
/// <param name="Player">원문+a8의 소유자 검색 키다.</param>
/// <param name="Parameter">원문+b8의 매개변수 검색 키다.</param>
public readonly record struct MessageBoardRecord(uint Token, uint Serial, int Kind, int Player, int Parameter);

/// <summary>메뉴/미션 루트가 바뀌어도 보존하는 같은20DWORD와 현재 출력 전역이다.</summary>
public sealed class MessageBoardState
{
    /// <summary>첫 -1만 원문 첫 호출 초기화 표식이며 나머지 칸은0이다.</summary>
    public uint[] Serials { get; } = [uint.MaxValue, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0];
    /// <summary>현재 미션 억제 getter가 없는 독립 입력의 원문00594fa4다.</summary>
    public bool Suppressed { get; set; }
    /// <summary>생성된 실제 폭을 빼는 현재 화면 폭이다.</summary>
    public int ScreenWidth { get; set; }
}

/// <summary>현재 노드 조회·지연 삭제·실제 파생 생성·폭/부착을 같은 UI에 빌리는 장치다.</summary>
public sealed class MessageBoardHooks
{
    /// <summary>각 Show 진입에 한 번만 읽는 같은 현재 미션 억제다.</summary>
    public Func<bool>? Suppressed { get; init; }
    /// <summary>현재 공통 루트의 비dead 직계 자식만 serial로 찾는다.</summary>
    public Func<uint, MessageBoardRecord?>? Lookup { get; init; }
    /// <summary>검색된 같은 실제 노드에 지연 Kill을 요청한다.</summary>
    public Action<uint>? Kill { get; init; }
    /// <summary>유효한 문자열 주소를 사용하는 기존 실제 생성기다.</summary>
    public Func<int, int, int, string, MessageBoardRecord>? Create { get; init; }
    /// <summary>원문 NULL과 빈 문자열을 구별하며 연결 시 기존 Create보다 우선한다.</summary>
    public Func<int, int, int, string?, MessageBoardRecord>? CreateText { get; init; }
    /// <summary>실제 생성/측정 뒤 현재 노드 폭을 원문 정수로 읽는다.</summary>
    public Func<uint, int>? Width { get; init; }
    /// <summary>같은 현재 루트에 원문 좌표로 부착한다.</summary>
    public Action<uint, int, int>? Attach { get; init; }
}

/// <summary>cpppj/src/client/MessageBoard.cpp의 억제·첫 빈 칸·현재 serial 검색·생성/삭제 순서다.</summary>
public sealed class MessageBoard
{
    /// <summary>Client 수명의 같은 원문20칸과 현재 화면 전역이다.</summary>
    private readonly MessageBoardState _state;
    /// <summary>원문 함수 객체처럼 값 복사한 장치이며 실제 owner는 같은 수명을 빌린다.</summary>
    private readonly MessageBoardHooks _hooks;
    /// <summary>같은 UI의 실제 필수 장치를 확인하며 원문20칸은 아직 초기화하지 않는다.</summary>
    public MessageBoard(MessageBoardState state, MessageBoardHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(hooks);
        if (hooks.Lookup is null || hooks.Kill is null || (hooks.Create is null && hooks.CreateText is null) || hooks.Width is null || hooks.Attach is null)
            throw new ArgumentException("메시지 표 실제 Gump 연결 누락", nameof(hooks));
        _state = state; _hooks = new() { Suppressed = hooks.Suppressed, Lookup = hooks.Lookup, Kill = hooks.Kill,
            Create = hooks.Create, CreateText = hooks.CreateText, Width = hooks.Width, Attach = hooks.Attach };
    }
    /// <summary>기존 문자열 주소를 빈 문자열/NULL과 혼동하지 않고 같은 부모에 전달한다.</summary>
    public void Show(int kind, int player, bool enabled, int parameter, string text)
    {
        ArgumentNullException.ThrowIfNull(text); ShowText(kind, player, enabled, parameter, text);
    }
    /// <summary>각 현재 칸을 원문 순서로 조회하고 중복에서 멈추며 첫 빈 칸에만 생성한다.</summary>
    public void ShowText(int kind, int player, bool enabled, int parameter, string? text)
    {
        bool suppressed = _hooks.Suppressed?.Invoke() ?? _state.Suppressed;
        if (suppressed && kind is not (11 or 16)) return;
        if (_state.Serials[0] == uint.MaxValue) Array.Clear(_state.Serials);
        int firstEmpty = _state.Serials.Length, index = 0; MessageBoardRecord? found = null;
        // 중복에서 멈춘 뒤의 stale 칸은 미리 정리하지 않고 매번 현재 serial만 읽는다.
        for (; index < _state.Serials.Length; index++)
        {
            if (_state.Serials[index] != 0)
            {
                found = _hooks.Lookup!(_state.Serials[index]);
                if (found is null) _state.Serials[index] = 0;
                else if (found.Value.Kind == kind && found.Value.Player == player && found.Value.Parameter == parameter && found.Value.Kind != 17) break;
                else found = null;
            }
            if (_state.Serials[index] == 0 && firstEmpty == _state.Serials.Length) firstEmpty = index;
        }
        if (!enabled)
        {
            if (found is { } current) _hooks.Kill!(current.Token);
            if (index < _state.Serials.Length) _state.Serials[index] = 0;
            return;
        }
        if (firstEmpty == _state.Serials.Length) return;
        if (_hooks.CreateText is null && text is null) throw new InvalidOperationException("메시지 NULL 포인터의 실제 생성 장치 미연결");
        MessageBoardRecord created = _hooks.CreateText is { } create ? create(kind, player, parameter, text) : _hooks.Create!(kind, player, parameter, text!);
        _state.Serials[firstEmpty] = created.Serial;
        int width = _hooks.Width!(created.Token);
        _hooks.Attach!(created.Token, unchecked(_state.ScreenWidth - width), firstEmpty * 12);
    }
    /// <summary>원문 float10초를 double 벽 시각에 더해 double 기한으로 저장한다.</summary>
    public static double WarningDeadline(double wallSeconds) => wallSeconds + 10.0;
    /// <summary>기한0은 영구이며 NaN/음수도 원문 비영·크기 비교 의미를 그대로 사용한다.</summary>
    public static bool WarningExpired(double deadline, double wallSeconds) => deadline != 0.0 && wallSeconds >= deadline;
}
