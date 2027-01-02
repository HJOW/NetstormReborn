// 공통 객체 메뉴의 원본 가상+ac와 객체 중심 위치 계산을 보존한다.
using System.Buffers.Binary;
using Netstorm.Core.Original;

// 키보드와 마우스 입력을 다루는 네임스페이스다. 이 파일에는 WorldObjectMenuOpenHooks, RawWorldObjectMenuOpen 형식이 있다.
namespace Netstorm.Client.Input;

/// <summary>메뉴 생성·제목·실제 파생 분배·좌표 변환을 공급하는 장치다.</summary>
/// <remarks>사용법은 제품 Game이 같은 실제 Session·메뉴 장치로 채워 순수 본체에 전달한다. 근거: cpppj src/client/RawObjectMenuOpen.h 8~19행이다. 2026-12-14 R6-G5c2a에서 추가했다.</remarks>
public sealed class WorldObjectMenuOpenHooks
{
    /// <summary>다이스와 같은 좌표의 현재 제단을 조회한다.</summary>
    public Func<int, int>? Altar { get; init; }
    /// <summary>실제 제단의 가상+ac로 같은 사건 참조를 넘긴다.</summary>
    public Func<int, InputEvent, uint>? Delegate { get; init; }
    /// <summary>실제 controlled 장식 메뉴를 생성한다.</summary>
    public Action? BeginFancy { get; init; }
    /// <summary>실제 제목과 정보를 작성한다.</summary>
    public Action<int>? Summary { get; init; }
    /// <summary>현재 객체의 실제 가상 파생 항목을 작성한다.</summary>
    public Action<int>? Populate { get; init; }
    /// <summary>현재 카메라로 월드 좌표를 정수 화면 좌표로 투영한다.</summary>
    /// <remarks>원문 ProjectCameraView처럼 정수 배열을 돌려준다. 2026-12-22 DN-OBJPOS-1에서 float 비트 오해를 고쳤다.</remarks>
    public Func<float, float, int[]>? Project { get; init; }
    /// <summary>실제 첫 종속 Form을 조회한다.</summary>
    public Func<int, int>? Content { get; init; }
    /// <summary>내용물 kind의 현재 TYPE 사정거리를 조회한다.</summary>
    public Func<uint, float>? Range { get; init; }
    /// <summary>현재 메뉴의 기본 폭을 조회한다.</summary>
    public Func<float>? MenuWidth { get; init; }
    /// <summary>현재 화면 폭을 조회한다.</summary>
    public Func<int>? ScreenWidth { get; init; }
    /// <summary>같은 controlled 메뉴를 객체에 부착한다.</summary>
    public Action<int, int, int>? Attach { get; init; }
}

/// <summary>cpppj 공통 객체 메뉴 열기의 순수 본체다.</summary>
/// <remarks>호출자는 완전히 공개된 같은 Session의 실제 Pool·188TYPE에서 사용한다. 근거: cpppj src/client/RawObjectMenuOpen.cpp 22~81행이다. 2026-12-14 R6-G5c2a에서 추가했다.</remarks>
public sealed class RawWorldObjectMenuOpen
{
    /// <summary>같은 10.78 풀이다.</summary>
    private readonly RawSidPool _pool;
    /// <summary>콜백 뒤 다시 읽는 현재 188TYPE다.</summary>
    private readonly IReadOnlyList<OriginalTypeRecord> _types;
    /// <summary>실행 경로에서 도달한 실제 외부 몸체다.</summary>
    private readonly WorldObjectMenuOpenHooks _hooks;

    /// <summary>같은 판본과 물리 폭을 검증하고 참조만 보관한다.</summary>
    public RawWorldObjectMenuOpen(RawSidPool pool, IReadOnlyList<OriginalTypeRecord> types, WorldObjectMenuOpenHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(types); ArgumentNullException.ThrowIfNull(hooks);
        if (pool.Edition != OriginalEdition.Patch1078 || types.Count != 188) throw new ArgumentException("공통 객체 메뉴 10.78 풀/TYPE 오류");
        _pool = pool; _types = types; _hooks = hooks;
    }

    /// <summary>미연결 제목·가상 메뉴·부착을 빈 성공으로 처리하지 않는다.</summary>
    private static T Need<T>(T? hook) where T : Delegate => hook ?? throw new InvalidOperationException("공통 객체 메뉴 실제 하위 미연결");

    /// <summary>현재 물리 SID만 확인하며 별도의 상태 필터는 적용하지 않는다.</summary>
    private ReadOnlySpan<byte> Raw(int sid) => sid > 0 && sid < _pool.Capacity ? _pool.Slot(sid) : throw new ArgumentOutOfRangeException(nameof(sid));

    /// <summary>현재 TYPE의 실제 참조를 반환한다.</summary>
    private OriginalTypeRecord Type(uint number) => number < _types.Count ? _types[(int)number] : throw new ArgumentOutOfRangeException(nameof(number));

    /// <summary>정렬되지 않은 슬롯 좌표와 contained kind를 포인터 캐스트 없이 읽는다.</summary>
    private static uint Read(ReadOnlySpan<byte> raw, int offset, int width)
    {
        uint value = 0;
        // width바이트를 리틀 엔디언으로 합쳐 값을 만든다.
        for (int index = 0; index < width; index++) value |= (uint)raw[offset + index] << (index * 8);
        return value;
    }

    /// <summary>원문 signed64 절삭의 하위 DWORD다.</summary>
    private static uint Truncate(float value)
    {
        double wide = value;
        if (!double.IsFinite(wide) || wide < -9223372036854775808.0 || wide >= 9223372036854775808.0) return 0;
        return unchecked((uint)(long)wide);
    }

    /// <summary>원문 DWORD 비트를 signed 비교용 값으로 바꾼다.</summary>
    private static int Signed(uint value) => unchecked((int)value);

    /// <summary>실제 +a8 뒤 TYPE가 바뀌면 마지막 위치 분기도 바뀐다. extra는 맨 처음 한 번만 검사한다.</summary>
    /// <param name="sid">열 대상 객체 SID다.</param>
    /// <param name="input">현재 입력 사건이다. 메뉴 작성 뒤 같은 참조에서 좌표를 읽는다.</param>
    /// <returns>메뉴를 열면 1, extra 거부·제단 위임이면 0 또는 위임값이다.</returns>
    public uint Open(int sid, InputEvent input)
    {
        if ((Raw(sid)[40] & 1) != 0) return 0;
        if ((Type(Raw(sid)[10]).Flags2 & 0x400000u) != 0)
        {
            int altar = Need(_hooks.Altar)(sid);
            if (altar != 0 && altar < _pool.Capacity) return Need(_hooks.Delegate)(altar, input);
        }
        Need(_hooks.BeginFancy)(); Need(_hooks.Summary)(sid); Need(_hooks.Populate)(sid);
        if ((Type(Raw(sid)[10]).Flags2 & 0x30100u) != 0) Position(sid);
        else Need(_hooks.Attach)(sid, input.X, input.Y);
        return 1;
    }

    /// <summary>원문 Factory +ac는 건설 중 거부 뒤 생성·제목·파생 작성·사건 좌표 부착만 수행한다.</summary>
    public uint OpenFactory(int sid, InputEvent input)
    {
        if ((Raw(sid)[40] & 1u) != 0) return 0;
        Need(_hooks.BeginFancy)(); Need(_hooks.Summary)(sid); Need(_hooks.Populate)(sid); Need(_hooks.Attach)(sid, input.X, input.Y); return 1;
    }

    /// <summary>원문 425f90의 현재 객체 투영→첫 Form kind 사정거리→현재 메뉴 폭/화면 폭 signed DWORD 계산이다.</summary>
    public void Position(int sid)
    {
        ReadOnlySpan<byte> raw = Raw(sid);
        // 원문 ProjectCameraView는 정수 화면 좌표를 돌려주며 위치 계산은 그 값을 부호 없는 정수로 쓴다.
        int[] point = Need(_hooks.Project)(BinaryPrimitives.ReadSingleLittleEndian(raw[14..]), BinaryPrimitives.ReadSingleLittleEndian(raw[18..]));
        uint x = unchecked((uint)point[0]);
        int form = Need(_hooks.Content)(sid);
        if (form != 0)
        {
            uint kind = Read(Raw(form), 18, 2); _ = Type(kind);
            uint distance = Truncate(Need(_hooks.Range)(kind)); if (Signed(distance) >= 2) distance = 2;
            uint padding = (distance + 1u) << 4; uint width = Truncate(Need(_hooks.MenuWidth)());
            uint right = width - BitConverter.SingleToUInt32Bits((float)Need(_hooks.ScreenWidth)()) + padding + x;
            if (Signed(right) < 0) right = 0;
            uint left = x - width - padding; uint leftPosition = left;
            if (Signed(left) > 0) left = 0;
            if (Signed(right) < 0) right = 0u - right;
            if (Signed(left) < 0) left = 0u - left;
            x = Signed(right) <= Signed(left) ? x + padding : leftPosition;
        }
        Need(_hooks.Attach)(sid, Signed(x), point[1]);
    }

    /// <summary>실제 가상+ac가 비영일 때만 열기 음향을 한 번 재생하고 원래 반환값을 보존한다.</summary>
    /// <param name="open">현재 객체의 실제 열기다.</param>
    /// <param name="sound">실제 음향 재생이다.</param>
    /// <returns>열기의 원래 반환값이다.</returns>
    public static uint OpenWithSound(Func<uint> open, Action<string> sound)
    {
        ArgumentNullException.ThrowIfNull(open); ArgumentNullException.ThrowIfNull(sound);
        uint accepted = open();
        if (accepted != 0) sound("opengump.wav");
        return accepted;
    }
}
