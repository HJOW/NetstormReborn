using System.Text;

// 원문 Recorder.cpp의 200개 이벤트 판독·프레임 실행·라벨 조회를 같은 현재 상태에 적용한다.
namespace Netstorm.Core.Original;

// Recorder.cpp의 NUM_EVENTS와 원문 이벤트 40BYTE·이전 시각·현재/개수를 담는 네임스페이스다. 2026-12-02 H-1f1b21d에서 추가됐다.

// 원문 각 이벤트의 +20 이름·+34·38 좌표·+3c canon·+40 회전·+44 지연에 해당하는 40BYTE다. 2026-12-02 H-1f1b21d에서 추가됐다.
public sealed class BuildReplayEvent
{
    /// <summary>NUL 포함 원문 20BYTE 이름이다. RL 라벨도 같은 영역을 쓴다. 2026-12-02 H-1f1b21d에서 추가됐다.</summary>
    public byte[] Name { get; } = new byte[20];

    /// <summary>단정도 X 좌표다. 라벨 판정은 원문 보드 범위를 쓴다. 2026-12-02 H-1f1b21d에서 추가됐다.</summary>
    public float X { get; set; }

    /// <summary>단정도 Y 좌표다. 라벨 판정은 원문 보드 범위를 쓴다. 2026-12-02 H-1f1b21d에서 추가됐다.</summary>
    public float Y { get; set; }

    /// <summary>읽기는 signed DWORD이며 송신은 lowWORD만 쓴다. 2026-12-02 H-1f1b21d에서 추가됐다.</summary>
    public int Argument { get; set; }

    /// <summary>읽기는 signed DWORD이며 송신은 lowBYTE만 쓴다. 2026-12-02 H-1f1b21d에서 추가됐다.</summary>
    public int Rotation { get; set; }

    /// <summary>이전 소비 시각과의 차이에 strict greater를 적용하는 단정도 기한이다. 2026-12-02 H-1f1b21d에서 추가됐다.</summary>
    public float Delay { get; set; }
}

// 원문 이벤트 배열과 +1f68 이전 시각/+1f70 위치/+1f74 개수다. 미판독 tail은 호출자가 제공한 물리를 보존한다. 2026-12-02 H-1f1b21d에서 추가됐다.
public sealed class BuildReplayState
{
    /// <summary>원문 200행 상한이다. 진단을 넘어서면 배열 밖 쓰기를 합성하지 않는다. 2026-12-02 H-1f1b21d에서 추가됐다.</summary>
    public const int EventLimit = 200;

    /// <summary>실제 판독한 필드만 파일 엔진이 바꾸며 매번 전체 배열을 지우지 않는다. 2026-12-02 H-1f1b21d에서 추가됐다.</summary>
    public BuildReplayEvent[] Events { get; } = Enumerable.Range(0, EventLimit).Select(_ => new BuildReplayEvent()).ToArray();

    /// <summary>새 이벤트를 소비할 때 현재 시각을 먼저 저장한다. 2026-12-02 H-1f1b21d에서 추가됐다.</summary>
    public double PreviousTime { get; set; }

    /// <summary>원문 signed 비교를 수행하는 현재 DWORD다. 2026-12-02 H-1f1b21d에서 추가됐다.</summary>
    public uint Current { get; set; }

    /// <summary>원문 signed 비교를 수행하는 개수 DWORD다. 2026-12-02 H-1f1b21d에서 추가됐다.</summary>
    public uint Count { get; set; }
}

// 계산 밖의 실제 현재 보드 판정과 라벨 선택을 연결한다. 파일·프레임·송신·반납은 여기서 처리하지 않는다. 2026-12-02 H-1f1b21d에서 추가됐다.
public static class RawBuildReplay
{
    /// <summary>선택된 실제 하위만 요구하며 빈 경계로 동작을 생략하지 않는다. 2026-12-02 H-1f1b21d에서 추가됐다.</summary>
    private static T Need<T>(T? hook) where T : class => hook ?? throw new InvalidOperationException("건설 기록 재생의 실제 하위 미연결");

    /// <summary>원문 C 문자열을 지정된 현재 BYTE부터 읽는다. 라벨은 prefix 검사 없이 두 BYTE를 생략한다. 2026-12-02 H-1f1b21d에서 추가됐다.</summary>
    private static string EventName(BuildReplayEvent current, int offset)
    {
        // NUL이 없으면 원문 배열 끝까지 읽지 않고 거부한다.
        int end = Array.IndexOf(current.Name, (byte)0, offset);
        if (end < 0) throw new ArgumentOutOfRangeException(nameof(offset), "건설 재생 이벤트 이름 NUL 누락");
        return Encoding.Latin1.GetString(current.Name, offset, end - offset);
    }

    /// <summary>count 뒤의 tail도 원문처럼 실제200행 물리 안에서 조회하며 호스트 밖의 인덱스만 거부한다. 2026-12-02 H-1f1b21d에서 추가됐다.</summary>
    private static BuildReplayEvent Current(BuildReplayState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (state.Current >= BuildReplayState.EventLimit) throw new ArgumentOutOfRangeException(nameof(state), "건설 재생 현재 이벤트 물리 범위");
        return state.Events[state.Current];
    }

    /// <summary>원문 495710: 현재 이벤트의 좌표가 보드 밖이면 참이다. 2026-12-02 H-1f1b21d에서 추가됐다.</summary>
    public static bool IsBuildReplayLabel(BuildReplayState state, Func<float, float, bool>? validPoint)
    {
        BuildReplayEvent current = Current(state);
        return !Need(validPoint)(current.X, current.Y);
    }

    /// <summary>원문 495730: callback이 있으면 현재 좌표를 재조회하고 라벨의 RL 길이2를 생략하거나 빈 이름과 SID를 전달한다. 2026-12-02 H-1f1b21d에서 추가됐다.</summary>
    public static void NotifyBuildReplayLabel(BuildReplayState state, uint sid, Func<float, float, bool>? validPoint, Action<string, uint>? label)
    {
        // NULL callback은 현재 이벤트/좌표를 조회하지 않고 자연 반환한다.
        if (label is null) return;
        BuildReplayEvent current = Current(state);
        string name = Need(validPoint)(current.X, current.Y) ? string.Empty : EventName(current, 2);
        label(name, sid);
    }
}
