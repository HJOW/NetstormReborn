using Netstorm.Core.Original;

// 원본 Carrier.cpp의 커서 평가·강조·클릭 명령·이동 확인 음향을 현재 월드에 연결한다.
namespace Netstorm.Client.Input;

// 원본 TYPE+78/+80의 현재 음향 핸들이다. 실제 TYPE 속성의 변화를 조회 시점에 읽는다.
public sealed class CarrierInputType
{
    /// <summary>일반 이동 확인 음향이며 문자열 포인터와 구별한다.</summary>
    /// <remarks>사용법은 이동 확인 때 같은 TYPE 번호로 조회한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public uint MoveSound { get; init; }

    /// <summary>운반물 내려놓기 음향이며 문자열 포인터와 구별한다.</summary>
    /// <remarks>사용법은 내려놓기 때 같은 TYPE 번호로 조회한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public uint DropSound { get; init; }
}

// 선택·강조 전역과 다른 Carrier.cpp 고유 전역의 단일 저장소다.
public sealed class CarrierInputState
{
    /// <summary>5453d8의 현재 커서 코드다.</summary>
    /// <remarks>사용법은 평가·강조 본체에서 쓰고 읽는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public uint Cursor { get; set; }

    /// <summary>5453dc의 희생 대상이다.</summary>
    /// <remarks>사용법은 희생 분배에서 쓰고 읽는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public uint Dais { get; set; }

    /// <summary>5412d0의 현재 타입 getter이며 원본 초기 번호다.</summary>
    /// <remarks>사용법은 이동 확인 음향 분기에서 비교한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public uint PriestType { get; set; } = 158;

    /// <summary>54126c의 현재 타입 getter이며 원본 초기 번호다.</summary>
    /// <remarks>사용법은 이동 확인 음향 분기에서 비교한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public uint GolemType { get; set; } = 133;

    /// <summary>5453ec/f0이며 자기 사각형에서만 -10000을 기록한다.</summary>
    /// <remarks>사용법은 자기 클릭 사각형 진입 때 쓴다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public (float X, float Y) InsidePoint { get; set; }

    /// <summary>5453e0의 진단용 이동점 표시다.</summary>
    /// <remarks>사용법은 강조 진입 때 읽는다. 일반 미션 부모가 0으로 초기화한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public bool Markers { get; set; }

    /// <summary>54541c의 signed 나머지와 DWORD 감김 증가를 보존한다.</summary>
    /// <remarks>사용법은 진단 표시 때 읽고 감김 증가로 쓴다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public int MarkerCounter { get; set; }

    /// <summary>54d928/531858의 실제 표시 타입 배열이다.</summary>
    /// <remarks>사용법은 진단 표시 때 순환 조회한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public IReadOnlyList<uint> MarkerTypes { get; set; } = [];
}

// 기존 큰 월드/포획/전송/희생 UI와 실제 커서·음향 장치를 공급한다.
public sealed class CarrierInputHooks
{
    /// <summary>492090의 사제 HP/지면 검사다.</summary>
    /// <remarks>사용법은 평가 진입 때 읽는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Func<Sid, bool>? Immobile { get; init; }

    /// <summary>4ac9f0(parent,mask,0,0)이며 두 호출을 합치지 않는다.</summary>
    /// <remarks>사용법은 평가 진입 때 마스크 0x20과 1로 각각 읽는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Func<Sid, uint, Sid>? Content { get; init; }

    /// <summary>426900의 현재 포획 후보·너겟 여부다.</summary>
    /// <remarks>사용법은 평가 진입 때 읽는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Func<Sid, RawPathPoint, (Sid Candidate, bool Nugget)>? Candidate { get; init; }

    /// <summary>426a70의 기존 전체 배치 검사다.</summary>
    /// <remarks>사용법은 자기 사각형의 내용물 분기에서 읽는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Func<Sid, uint, (float X, float Y)>? DropPoint { get; init; }

    /// <summary>462c80의 현재 Graph 번호다.</summary>
    /// <remarks>사용법은 후보 비교 때 양쪽을 각각 읽는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Func<Sid, uint>? Graph { get; init; }

    /// <summary>488340의 같은 지면 연결 검사다.</summary>
    /// <remarks>사용법은 바깥 사각형 분기에서 읽는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Func<RawPathPoint, RawPathPoint, bool>? Connected { get; init; }

    /// <summary>40d9d0의 현재 spot BYTE다.</summary>
    /// <remarks>사용법은 간헐천·귀환 분기에서 읽는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Func<RawPathPoint, uint>? Surface { get; init; }

    /// <summary>4b1fa0의 간헐천 조회다.</summary>
    /// <remarks>사용법은 간헐천 분기에서 읽는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Func<RawPathPoint, Sid>? Geyser { get; init; }

    /// <summary>4263a0의 귀환 조회다.</summary>
    /// <remarks>사용법은 귀환 분기에서 읽는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Func<RawPathPoint, Sid>? ReturnPlace { get; init; }

    /// <summary>4b2070의 제단 조회다.</summary>
    /// <remarks>사용법은 제단 분기에서 읽는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Func<RawPathPoint, Sid>? DaisAt { get; init; }

    /// <summary>427580(parent,target)의 별도 조건이다.</summary>
    /// <remarks>사용법은 간헐천 분기에서 읽는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Func<Sid, Sid, bool>? ValidGeyser { get; init; }

    /// <summary>4498e0(dais,parent)의 별도 조건이다.</summary>
    /// <remarks>사용법은 제단 분기에서 읽는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Func<Sid, Sid, bool>? AltarAllowed { get; init; }

    /// <summary>현재 540c70이며 효과 뒤 다시 조회한다.</summary>
    /// <remarks>사용법은 분배 진입 때 읽는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Func<uint>? LocalOwner { get; init; }

    /// <summary>현재 4d5580이며 효과 뒤 다시 조회한다.</summary>
    /// <remarks>사용법은 강조 진입 때 읽는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Func<uint>? Multiple { get; init; }

    /// <summary>5e4794의 실제 조건이다.</summary>
    /// <remarks>사용법은 희생 분배에서 읽는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Func<bool>? Checking { get; init; }

    /// <summary>447a50의 실제 조건이다.</summary>
    /// <remarks>사용법은 희생 분배에서 읽는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Func<bool>? EarlySacrifice { get; init; }

    /// <summary>원본 행 진단의 실제 소비자다.</summary>
    /// <remarks>사용법은 도달 불가 분기에서 행 번호로 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Action<uint>? Assertion { get; init; }

    /// <summary>4d5bb0의 실제 소비자다.</summary>
    /// <remarks>사용법은 강조·분배 진입 때 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Action<uint>? Highlight { get; init; }

    /// <summary>4a4410의 실제 소비자다.</summary>
    /// <remarks>사용법은 커서 지정 때 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Action<uint>? SelectCursor { get; init; }

    /// <summary>4d5c90의 세 독립 DWORD다.</summary>
    /// <remarks>사용법은 선택 해제 때 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Action<uint, uint, uint>? Select { get; init; }

    /// <summary>427340의 실제 요청이다.</summary>
    /// <remarks>사용법은 이동·희생 분배에서 호출한다. 서버 Start를 직접 호출하지 않는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Action<Sid, RawPathPoint, uint>? Request { get; init; }

    /// <summary>428e00의 현재 포획 요청이다.</summary>
    /// <remarks>사용법은 포획 분배에서 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Action<Sid>? Pickup { get; init; }

    /// <summary>427070의 실제 운반물 내려놓기 요청이다.</summary>
    /// <remarks>사용법은 내려놓기 분배에서 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Action<Sid, uint>? DropCargo { get; init; }

    /// <summary>4cf960의 실제 UI다.</summary>
    /// <remarks>사용법은 조기 희생 분배에서 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Action? EarlyLocal { get; init; }

    /// <summary>4a46d0의 실제 UI다.</summary>
    /// <remarks>사용법은 진단 표시 뒤 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Action? RefreshCursor { get; init; }

    /// <summary>4c9150(owner,EarlySacrifice)이다.</summary>
    /// <remarks>사용법은 원격 조기 희생 분배에서 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Action<uint>? EarlyRemote { get; init; }

    /// <summary>4cfc10(dais)이다.</summary>
    /// <remarks>사용법은 희생 분배에서 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Action<uint>? ShowSacrifice { get; init; }

    /// <summary>434970의 현재 표시 타입과 원문 snap 점이다.</summary>
    /// <remarks>사용법은 진단 표시 때 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Action<RawPathPoint, uint>? Marker { get; init; }

    /// <summary>4558f0의 실제 상한 미포함 난수다.</summary>
    /// <remarks>사용법은 이동 확인 음향에서 경계 밖 인덱스일 때 읽는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Func<int, int, int>? Random { get; init; }

    /// <summary>4a9cb0의 현재 사제·골렘 이름 표 인덱스다.</summary>
    /// <remarks>사용법은 이동 확인 음향에서 호출한다. 인접 index 4도 경계에 그대로 전달한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Action<bool, uint>? NamedSound { get; init; }

    /// <summary>4a9550(handle,0,0,0,1,0)의 실제 음향이다.</summary>
    /// <remarks>사용법은 이동 확인 음향에서 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Action<uint>? Sound { get; init; }
}

// 참조 대상은 현재 입력 몸체보다 오래 살아야 하며 별도 경로나 선택 사본을 만들지 않는다.
public sealed class RawCarrierInput
{
    /// <summary>원본 503b90의 자기 클릭 사각형 폭이다.</summary>
    /// <remarks>사용법은 평가 진입 때 snap 점에서 뺀다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    private const float InsideExtent = 0.9990000128746033f;

    /// <summary>동일한 실제 객체·내용물 풀이다.</summary>
    /// <remarks>사용법은 슬롯 조회 때 읽는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    private readonly RawSidPool _pool;

    /// <summary>현재 188TYPE다.</summary>
    /// <remarks>사용법은 genus·flags 조회 때 읽는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    private readonly IReadOnlyList<OriginalTypeRecord> _types;

    /// <summary>현재 TYPE 음향 핸들이다.</summary>
    /// <remarks>사용법은 이동 확인 때 같은 TYPE 번호로 읽는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    private readonly IReadOnlyList<CarrierInputType> _audio;

    /// <summary>실제 SoundProcess와 공유하는 TYPE+1f0 장부다.</summary>
    /// <remarks>사용법은 이동 확인 때 읽고 쓴다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    private readonly uint[] _stamps;

    /// <summary>같은 원본 55b4a8 프레임을 읽는다.</summary>
    /// <remarks>사용법은 이동 확인 때 장부와 비교한다. 원문의 const 참조를 같은 읽기 장치로 연결한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    private readonly Func<uint> _frame;

    /// <summary>커서·희생·진단 표시의 현재 전역이다.</summary>
    /// <remarks>사용법은 평가·강조·분배 본체에서 쓰고 읽는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    private readonly CarrierInputState _state;

    /// <summary>선택된 큰 실제 하위와 장치 경계다.</summary>
    /// <remarks>사용법은 각 분기에서 지연 조회한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    private readonly CarrierInputHooks _hooks;

    /// <summary>같은 188TYPE·음향 장부·PATCH를 검증한다.</summary>
    /// <param name="pool">동일한 실제 객체·내용물 풀이다.</param>
    /// <param name="types">현재 188TYPE다.</param>
    /// <param name="audio">현재 TYPE 음향 핸들이다.</param>
    /// <param name="stamps">실제 SoundProcess와 공유하는 장부다.</param>
    /// <param name="frame">같은 원본 프레임 읽기 장치다.</param>
    /// <param name="state">커서·희생·진단 표시의 현재 전역이다.</param>
    /// <param name="hooks">선택된 큰 실제 하위와 장치 경계다.</param>
    /// <remarks>사용법은 같은 실제 저장소에서 한 번 연결한다. cpppj RawCarrierInput.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public RawCarrierInput(RawSidPool pool, IReadOnlyList<OriginalTypeRecord> types, IReadOnlyList<CarrierInputType> audio, uint[] stamps, Func<uint> frame, CarrierInputState state, CarrierInputHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool);
        ArgumentNullException.ThrowIfNull(types);
        ArgumentNullException.ThrowIfNull(audio);
        ArgumentNullException.ThrowIfNull(stamps);
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(hooks);
        if (pool.Edition != OriginalEdition.Patch1078 || types.Count != 188 || audio.Count != 188 || stamps.Length < 188)
        {
            throw new ArgumentException("운반체 입력의 같은 PATCH/TYPE/음향 장부 누락");
        }

        _pool = pool; _types = types; _audio = audio; _stamps = stamps; _frame = frame; _state = state; _hooks = hooks;
    }

    /// <summary>도달한 미연결 효과만 그 지점에서 거부한다.</summary>
    /// <typeparam name="T">요구할 대리자 종류다.</typeparam>
    /// <param name="hook">호출자가 묶은 실제 장치다.</param>
    /// <returns>같은 실제 장치다.</returns>
    /// <remarks>사용법은 실제 효과를 내기 직전에 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    private static T Need<T>(T? hook) where T : Delegate => hook ?? throw new InvalidOperationException("운반체 실제 사용자 입력 하위 미연결");

    /// <summary>원본 물리 SID 범위만 확인한다.</summary>
    /// <param name="value">검사할 DWORD 값이다.</param>
    /// <returns>같은 번호의 SID다.</returns>
    /// <remarks>사용법은 외부 번호 진입 때 호출한다. free/dead 필터를 원문 앞에 추가하지 않는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    private Sid Number(uint value)
    {
        if (value == 0 || value >= (uint)_pool.Capacity)
        {
            throw new ArgumentOutOfRangeException(nameof(value), "운반체 입력 SID 물리 범위");
        }

        return new Sid(unchecked((ushort)value));
    }

    /// <summary>현재 물리 슬롯을 읽는다.</summary>
    /// <param name="parent">조회할 SID다.</param>
    /// <returns>현재 50BYTE 슬롯이다.</returns>
    /// <remarks>사용법은 바이트 조회 때 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    private ReadOnlySpan<byte> Raw(Sid parent)
    {
        if (parent.Value == 0 || parent.Value >= _pool.Capacity)
        {
            throw new ArgumentOutOfRangeException(nameof(parent), "운반체 입력 SID 물리 범위");
        }

        return _pool.Slot(parent.Value);
    }

    /// <summary>현재 타입과 실제 배열 범위를 검증한다.</summary>
    /// <param name="parent">조회할 SID다.</param>
    /// <returns>현재 TYPE 번호다.</returns>
    /// <remarks>사용법은 genus·flags 조회 때 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    private uint Type(Sid parent)
    {
        uint type = Raw(parent)[10];
        if (type >= (uint)_types.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(parent), "운반체 입력 TYPE 범위");
        }

        return type;
    }

    /// <summary>가상 효과 뒤 원본 위치에서 genus를 재조회한다.</summary>
    /// <param name="parent">조회할 SID다.</param>
    /// <returns>현재 TYPE+ec다.</returns>
    /// <remarks>사용법은 평가 진입 때 읽는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    private uint Genus(Sid parent) => _types[(int)Type(parent)].Flags2;

    /// <summary>현재 typeFlags를 genus와 구별한다.</summary>
    /// <param name="parent">조회할 SID다.</param>
    /// <returns>현재 TYPE+e8이다.</returns>
    /// <remarks>사용법은 평가 진입 때 읽는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    private uint Flags(Sid parent) => _types[(int)Type(parent)].Flags1;

    /// <summary>작은 원문 값을 낮은 바이트부터 결합한다.</summary>
    /// <param name="raw">현재 슬롯이다.</param>
    /// <param name="at">읽을 오프셋이다.</param>
    /// <param name="width">읽을 폭이다.</param>
    /// <returns>결합한 DWORD다.</returns>
    /// <remarks>사용법은 위치·WORD 조회 때 호출한다. 지정한 원본 폭만 읽는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    private static uint Read(ReadOnlySpan<byte> raw, int at, int width = 4)
    {
        uint value = 0;
        // width바이트를 리틀 엔디언으로 합쳐 값을 만든다.
        for (int i = 0; i < width; i++)
        {
            value |= (uint)raw[at + i] << (8 * i);
        }

        return value;
    }

    /// <summary>현재 위치 두 DWORD를 float 변환 없이 해석한다.</summary>
    /// <param name="parent">조회할 SID다.</param>
    /// <returns>현재 두 float 비트다.</returns>
    /// <remarks>사용법은 평가 진입 때 읽는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    private RawPathPoint Position(Sid parent)
    {
        ReadOnlySpan<byte> raw = Raw(parent);
        return new RawPathPoint(BitConverter.UInt32BitsToSingle(Read(raw, 14)), BitConverter.UInt32BitsToSingle(Read(raw, 18)));
    }

    /// <summary>반환 코드가 전역 cursor에 기록되는 분기와 직접 반환되는 분기를 구별한다.</summary>
    /// <param name="parent">평가할 운반체 SID다.</param>
    /// <param name="point">호출자의 점을 제자리에서 수정한다.</param>
    /// <returns>커서 코드다.</returns>
    /// <remarks>사용법은 강조·분배 진입 때 호출한다. 원본 저장된 float 사각형을 보존한다. cpppj RawCarrierInput.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public uint Evaluate(Sid parent, ref RawPathPoint point)
    {
        if ((Genus(parent) & 0x30000u) == 0)
        {
            Need(_hooks.Assertion)(0x7b6);
        }

        if ((Genus(parent) & 0x30000u) == 0 || (Raw(parent)[40] & 0x20u) != 0)
        {
            _state.Cursor = 6;
            return 6;
        }

        if (Need(_hooks.Immobile)(parent))
        {
            _state.Cursor = 6;
            return 6;
        }

        RawPathPoint position = Position(parent);
        (float snapX, float snapY) = RawCarrierDropPoint.Snap((position.X, position.Y));
        float lowX = snapX - InsideExtent, lowY = snapY - InsideExtent;
        Sid contained = Need(_hooks.Content)(parent, 0x20);
        Need(_hooks.Content)(parent, 1);
        if (lowX <= point.X && point.X <= snapX && lowY <= point.Y && point.Y <= snapY)
        {
            _state.InsidePoint = (-10000, -10000);
            if (contained.Value != 0 && (Flags(parent) & 0x1000000u) == 0)
            {
                Need(_hooks.DropPoint)(parent, Read(Raw(contained), 18, 2));
                return 6;
            }

            (Sid candidate, bool _) = Need(_hooks.Candidate)(parent, Position(parent));
            if ((Flags(parent) & 0x1000000u) == 0 && candidate.Value != 0)
            {
                uint graph = Need(_hooks.Graph)(parent);
                if (Need(_hooks.Graph)(candidate) == graph)
                {
                    return 8;
                }
            }

            return 6;
        }

        (Sid outer, bool nugget) = Need(_hooks.Candidate)(parent, point);
        if ((Genus(parent) & 0x20000u) == 0)
        {
            if (outer.Value == 0)
            {
                Sid dais = default;
                if ((Genus(parent) & 0x200000u) != 0 && (dais = Need(_hooks.DaisAt)(point)).Value != 0 && Need(_hooks.AltarAllowed)(dais, parent))
                {
                    RawPathPoint daisPosition = Position(dais);
                    point = daisPosition;
                    _state.Cursor = 0x11;
                }
                else if (!Need(_hooks.Connected)(Position(parent), point))
                {
                    Sid geyser = default, place = default;
                    if ((Need(_hooks.Surface)(point) & 2u) != 0 && (geyser = Need(_hooks.Geyser)(point)).Value != 0 && Need(_hooks.ValidGeyser)(parent, geyser))
                    {
                        RawPathPoint geyserPosition = Position(geyser);
                        point = geyserPosition;
                        _state.Cursor = 3;
                    }
                    else if ((Need(_hooks.Surface)(point) & 8u) != 0 && (place = Need(_hooks.ReturnPlace)(point)).Value != 0)
                    {
                        RawPathPoint placePosition = Position(place);
                        point = placePosition;
                        _state.Cursor = 3;
                    }
                    else
                    {
                        _state.Cursor = 6;
                    }
                }
                else
                {
                    dais = Need(_hooks.DaisAt)(point);
                    if (dais.Value == 0)
                    {
                        _state.Cursor = 0x12;
                    }
                    else
                    {
                        RawPathPoint p = Position(dais);
                        point = new RawPathPoint(p.X - 3.0f, p.Y - 3.0f);
                        _state.Cursor = 3;
                    }
                }
            }

            if ((Flags(parent) & 0x1000000u) == 0 && outer.Value != 0 && (nugget || contained.Value == 0))
            {
                uint graph = Need(_hooks.Graph)(parent);
                if (Need(_hooks.Graph)(outer) == graph)
                {
                    _state.Cursor = 0xd;
                }
            }

            return _state.Cursor;
        }

        if (outer.Value != 0 && (nugget || contained.Value == 0))
        {
            return 0xd;
        }

        if ((Need(_hooks.Surface)(point) & 2u) != 0 && Need(_hooks.Geyser)(point).Value != 0)
        {
            return 3;
        }

        if ((Need(_hooks.Surface)(point) & 8u) != 0 && Need(_hooks.ReturnPlace)(point).Value != 0)
        {
            return 3;
        }

        Sid last = Need(_hooks.DaisAt)(point);
        if (last.Value != 0)
        {
            RawPathPoint p = Position(last);
            point = new RawPathPoint(p.X - 3.0f, p.Y - 3.0f);
            return 3;
        }

        return 0x12;
    }

    /// <summary>실제 선택 모드5와 현재 마우스 폴링이 같은 평가기를 사용한다.</summary>
    /// <param name="number">강조할 DWORD 번호다.</param>
    /// <param name="point">현재 마우스 점이다.</param>
    /// <param name="force">강제 강조면 0이 아니다.</param>
    /// <remarks>사용법은 강조 진입 때 호출한다. 진단점·현재 다중 선택·평가 뒤 커서를 지정한다. cpppj RawCarrierInput.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public void Highlight(uint number, RawPathPoint point, uint force)
    {
        (float sx, float sy) = RawCarrierDropPoint.Snap((point.X, point.Y));
        point = new RawPathPoint(sx, sy);
        if (number == 0)
        {
            Need(_hooks.Assertion)(0xce);
            return;
        }

        Sid parent = Number(number);
        if (_state.Markers)
        {
            (float mx, float my) = RawCarrierDropPoint.Snap((point.X, point.Y));
            if (_state.MarkerTypes.Count == 0)
            {
                throw new InvalidOperationException("이동 진단 표시 타입 누락");
            }

            int index = _state.MarkerCounter % _state.MarkerTypes.Count;
            if (index < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(index), "이동 진단 표시 음수 나머지");
            }

            _state.MarkerCounter = unchecked(_state.MarkerCounter + 1);
            Need(_hooks.Marker)(new RawPathPoint(mx, my), _state.MarkerTypes[index]);
            Need(_hooks.RefreshCursor)();
        }

        if (force == 0 && Need(_hooks.Multiple)() == 0)
        {
            uint cursor = Evaluate(parent, ref point);
            Need(_hooks.SelectCursor)(cursor);
            return;
        }

        Need(_hooks.SelectCursor)(0x12);
    }

    /// <summary>원본이 현재 TYPE를 다시 읽는 시점을 프레임 중복 억제와 구별한다.</summary>
    /// <param name="parent">확인할 운반체 SID다.</param>
    /// <param name="index">이름 표 인덱스다.</param>
    /// <remarks>사용법은 분배 진입 때 음향 전에 호출한다. 같은 TYPE당 프레임 중복 음향을 억제한다. cpppj RawCarrierInput.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public void Acknowledge(Sid parent, int index)
    {
        if (_stamps[(int)Type(parent)] == _frame())
        {
            return;
        }

        _stamps[(int)Type(parent)] = _frame();
        if (Raw(parent)[10] == _state.PriestType)
        {
            if (index < 0 || index > 1)
            {
                index = Need(_hooks.Random)(0, 2000) / 1000;
            }

            Need(_hooks.NamedSound)(true, unchecked((uint)index));
            return;
        }

        if (Raw(parent)[10] == _state.GolemType)
        {
            if (index < 0 || index > 4)
            {
                index = Need(_hooks.Random)(0, 4000) / 1000;
            }

            Need(_hooks.NamedSound)(false, unchecked((uint)index));
            return;
        }

        Need(_hooks.Sound)(_audio[(int)Type(parent)].MoveSound);
    }

    /// <summary>클릭 전의 TYPE 포인터와 클릭 후 현재 owner·전역을 원문 시점에 각각 읽는다.</summary>
    /// <param name="number">클릭한 DWORD 번호다.</param>
    /// <param name="point">클릭 점이며 제자리에서 snap한다.</param>
    /// <remarks>사용법은 클릭 분배에서 호출한다. 클릭 의미를 분배하고 실제 요청만 송신한다. cpppj RawCarrierInput.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public void Commit(uint number, RawPathPoint point)
    {
        (float sx, float sy) = RawCarrierDropPoint.Snap((point.X, point.Y));
        point = new RawPathPoint(sx, sy);
        if (number == 0)
        {
            Need(_hooks.Highlight)(0);
            return;
        }

        Sid parent = Number(number);
        if ((Raw(parent)[40] & 1u) != 0)
        {
            return;
        }

        uint type = Type(parent);
        if ((_types[(int)type].Flags2 & 0x20000u) != 0)
        {
            if (point.X <= 7.0f)
            {
                point.X = 7.0f;
            }

            if (point.Y <= 5.0f)
            {
                point.Y = 5.0f;
            }
        }

        uint cursor = Evaluate(parent, ref point);
        switch (cursor)
        {
            case 3:
            case 0xd:
            case 0xe:
            case 0x12:
                if (Raw(parent)[34] == Need(_hooks.LocalOwner)())
                {
                    Acknowledge(parent, -1);
                }

                Need(_hooks.Request)(parent, point, 0);
                return;
            case 8:
            case 9:
                Need(_hooks.Pickup)(parent);
                Need(_hooks.Select)(0, 0, 1);
                return;
            case 10:
                if (Raw(parent)[34] == Need(_hooks.LocalOwner)())
                {
                    Need(_hooks.Sound)(_audio[(int)type].DropSound);
                }

                Need(_hooks.DropCargo)(parent, 0);
                Need(_hooks.Select)(0, 0, 1);
                return;
            case 6:
            case 0xb:
            case 0xc:
                Need(_hooks.Select)(0, 0, 1);
                return;
            case 0x11:
                {
                    Sid dais = Need(_hooks.DaisAt)(point);
                    if (dais.Value == 0)
                    {
                        Need(_hooks.Assertion)(0x153);
                        return;
                    }

                    if (Need(_hooks.Checking)() && (Genus(parent) & 0x200000u) == 0)
                    {
                        Need(_hooks.Assertion)(0x15a);
                    }

                    if (Need(_hooks.AltarAllowed)(dais, parent))
                    {
                        if (Need(_hooks.EarlySacrifice)())
                        {
                            if (Raw(parent)[34] == Need(_hooks.LocalOwner)())
                            {
                                Need(_hooks.EarlyLocal)();
                            }
                            else
                            {
                                Need(_hooks.EarlyRemote)(Raw(parent)[34]);
                            }

                            return;
                        }

                        Need(_hooks.Request)(parent, point, 1);
                        if (Raw(parent)[34] == Need(_hooks.LocalOwner)())
                        {
                            Acknowledge(parent, -1);
                            _state.Dais = dais.Value;
                            Need(_hooks.ShowSacrifice)(dais.Value);
                        }
                    }

                    return;
                }

            default:
                Need(_hooks.Assertion)(0x179);
                return;
        }
    }
}
