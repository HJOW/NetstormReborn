using System.Buffers.Binary;

// cpppj/src/o/RawManaBoltRegular.cpp의 현재 프레임과 건설 대상 옆 위치다.
namespace Netstorm.Core.Original;

/// <summary>cpppj/src/o/RawManaBoltRegular.cpp의 효과 뒤에도 현재 값을 읽는 원문 간격과 표시 간격이다.</summary>
public sealed class ManaBoltRegularState
{
    /// <summary>다음 정기 호출 간격이다.</summary>
    public float Interval { get; set; } = .05f;
    /// <summary>실제 도착과 정기가 같은 간격 주소를 빌릴 때의 장기 owner다.</summary>
    public FloatBox? SharedInterval { get; set; }
    /// <summary>대상 옆 아이콘의 가로·세로 픽셀 간격이다.</summary>
    public int Spacing { get; set; } = 16;
    /// <summary>효과 뒤 실제 공통 간격 또는 독립 입력을 다시 읽는다.</summary>
    public float CurrentInterval => SharedInterval?.Value ?? Interval;
}

/// <summary>원문 계산 밖의 실제 프레임·화면·공간·음향 효과다.</summary>
public sealed record ManaBoltRegularHooks
{
    /// <summary>현재 볼트의 프레임을 같은 실제 객체에 설정한다.</summary>
    public Action<int, int, uint>? SetFrame { get; init; }
    /// <summary>최초 event0/count0의 위치 음향이다.</summary>
    public Action<float, float, string>? Sound { get; init; }
    /// <summary>현재 카메라로 월드 좌표를 정수 화면점에 투영한다.</summary>
    public Func<float, float, (int X, int Y)>? Project { get; init; }
    /// <summary>현재 카메라로 정수 화면점을 float 월드 좌표로 바꾼다.</summary>
    public Func<int, int, (float X, float Y)>? Inverse { get; init; }
    /// <summary>볼트의 실제 가상 공간 해제다.</summary>
    public Action<int, uint>? Unpop { get; init; }
    /// <summary>볼트의 실제 가상 삭제다.</summary>
    public Action<int, uint>? Destroy { get; init; }
    /// <summary>계산한 월드 위치에 실제 가상 등록한다.</summary>
    public Action<int, float, float, uint>? Pop { get; init; }
    /// <summary>있으면 현재 TYPE의 실제 SHP0 진단과 프레임을 읽는다.</summary>
    public Func<uint, SquidDisplayFrame>? FrameZero { get; init; }
}

/// <summary>동일 finder·TYPE·SHP로 마나 볼트의 현재 정기를 실행한다.</summary>
public sealed class RawManaBoltRegular
{
    /// <summary>현재 볼트와 대상 raw의 실제 풀이다.</summary>
    private readonly RawSidPool _pool;
    /// <summary>현재 TYPE별 유효성과 플래그다.</summary>
    private readonly IReadOnlyList<OriginalTypeRecord> _types;
    /// <summary>현재 방향 글자와 프레임 구간이다.</summary>
    private readonly IReadOnlyList<RiftTypeFrames> _frames;
    /// <summary>현재 TYPE의 실제 SHP와 프레임0이다.</summary>
    private readonly IReadOnlyList<SquidDisplayShape> _shapes;
    /// <summary>같은 공간 finder의 현재 대상 검색이다.</summary>
    private readonly RawManaBoltArrival _arrival;
    /// <summary>현재 간격과 화면 간격이다.</summary>
    private readonly ManaBoltRegularState _state;
    /// <summary>선택 효과의 함수 사본이다.</summary>
    private readonly ManaBoltRegularHooks _hooks;
    /// <summary>다른 장치와 실제 풀 정체성을 검사한다.</summary>
    public RawSidPool Pool => _pool;
    /// <summary>PATCH와 전체 자료 폭 및 같은 대상 검색 풀을 확인한다.</summary>
    public RawManaBoltRegular(RawSidPool pool, IReadOnlyList<OriginalTypeRecord> types, IReadOnlyList<RiftTypeFrames> frames, IReadOnlyList<SquidDisplayShape> shapes, RawManaBoltArrival arrival, ManaBoltRegularState state, ManaBoltRegularHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(types); ArgumentNullException.ThrowIfNull(frames); ArgumentNullException.ThrowIfNull(shapes); ArgumentNullException.ThrowIfNull(arrival); ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(hooks);
        if (pool.Edition != OriginalEdition.Patch1078 || types.Count != 188 || frames.Count != types.Count || shapes.Count != types.Count || !ReferenceEquals(pool, arrival.Pool)) throw new ArgumentException("마나 볼트 주기 판본/같은 월드 오류");
        _pool = pool; _types = types; _frames = frames; _shapes = shapes; _arrival = arrival; _state = state; _hooks = hooks with { };
    }
    /// <summary>도달한 실제 효과가 없으면 빈 성공으로 대신하지 않는다.</summary>
    private static T Need<T>(T? value) where T : class => value ?? throw new InvalidOperationException("마나 볼트 주기 효과 미연결");
    /// <summary>현재 가상표만 선택하며 TYPE 바이트를 미리 고정하지 않는다.</summary>
    public bool Handles(int sid) => BinaryPrimitives.ReadUInt32LittleEndian(_pool.Slot(sid)) == 0x509810;
    /// <summary>원문 프레임·대상 옆 현재 위치 또는 가상 삭제를 순서대로 실행한다.</summary>
    public float Run(int sid, uint ev, uint count)
    {
        if (!Handles(sid)) throw new InvalidOperationException("다른 마나 볼트 주기 가상 몸체"); ReadOnlySpan<byte> raw = _pool.Slot(sid); byte type = raw[10]; int frameNumber = BinaryPrimitives.ReadInt32LittleEndian(raw[36..]);
        int direction = RawPathAnimation.Direction(_frames[type], frameNumber); if (direction < 0 || direction >= 16) throw new ArgumentOutOfRangeException(nameof(sid), "마나 볼트 주기 글자 구간");
        RiftTypeFrames.LetterRun run = _frames[type].Run((byte)('A' + direction)); if (run.Count <= 0) throw new InvalidOperationException("마나 볼트 주기 frame 나머지0");
        if (ev == 0 && count == 0) Need(_hooks.Sound)(BinaryPrimitives.ReadSingleLittleEndian(raw[14..]), BinaryPrimitives.ReadSingleLittleEndian(raw[18..]), "influenceIcon.wav");
        Need(_hooks.SetFrame)(sid, unchecked((int)count) % run.Count + run.First, 0); if (ev != 1) return _state.CurrentInterval;
        int target = _arrival.Target(sid); if (target == 0 || (_pool.Slot(target)[40] & 1) == 0) { Need(_hooks.Destroy)(sid, 0); return -1f; }
        uint currentType = _pool.Slot(sid)[10]; SquidDisplayFrame frame;
        if (_hooks.FrameZero is { } frameZero) frame = frameZero(currentType).Clone();
        else
        {
            SquidDisplayShape shape = _shapes[(int)currentType]; OriginalTypeRecord record = _types[(int)currentType];
            if (!shape.Loaded || shape.FrameCount <= 0 || shape.Frames.Count == 0 || record.MaxHitPoints is -0x22222223 or -0x32323233) throw new InvalidOperationException("마나 볼트 자기 TYPE frame0 SHP 오류"); frame = shape.Frames[0].Clone();
        }
        ReadOnlySpan<byte> targetRaw = _pool.Slot(target); (int x, int y) = Need(_hooks.Project)(BinaryPrimitives.ReadSingleLittleEndian(targetRaw[14..]), BinaryPrimitives.ReadSingleLittleEndian(targetRaw[18..]));
        x = unchecked(x - (frame.Width + frame.HotspotX + _state.Spacing)); uint index = BinaryPrimitives.ReadUInt16LittleEndian(_pool.Slot(sid)[12..]); y = unchecked(y - (int)((index + 1) * (uint)_state.Spacing));
        Need(_hooks.Unpop)(sid, 0); (float worldX, float worldY) = Need(_hooks.Inverse)(x, y); Need(_hooks.Pop)(sid, worldX, worldY, 0); return _state.CurrentInterval;
    }
}
