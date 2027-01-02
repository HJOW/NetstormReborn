// Editor 마지막 처리의 현재 Pool·캡처 객체·표와 실제 하위 효과를 연결한다.
namespace Netstorm.Core.Original;

/// <summary>현재 raw50BYTE 배열과 원본 DWORD 주소 산술/유효 관문의 Pool 뷰다.</summary>
/// <param name="Bytes">현재 물리 배열이다. 이미 캡처한 객체의 수명도 호출자가 보장한다.</param>
/// <param name="Address">현재 Pool의32비트 기준 주소 표현이다.</param>
/// <param name="Capacity">현재 슬롯 수다. 최초 free-skip 상한과 별도로 다시 읽는다.</param>
public readonly record struct EditorWorldFinishPool(ReadOnlyMemory<byte> Bytes, uint Address, uint Capacity);

/// <summary>후보 선택 때 고정한 같은 물리 객체다. 현재 Pool이 바뀌어도 재조회하지 않는다.</summary>
/// <param name="Bytes">캡처한 raw50BYTE다.</param><param name="Address">캡처 당시 원본 주소 표현이다.</param>
public readonly record struct EditorWorldFinishForm(ReadOnlyMemory<byte> Bytes, uint Address);

/// <summary>같은 실제 Finder의 현재 조회와 다음 진행이다. 섬을 찾아도 끝까지 소비한다.</summary>
/// <param name="Current">현재 후보 DWORD 조회다.</param><param name="Next">같은 Finder의 다음 후보 효과다.</param>
public readonly record struct EditorWorldFinishCursor(Func<uint>? Current, Action? Next);

/// <summary>원문 직접 BYTE/WORD 쓰기에 현재 물리 표를 복제 없이 빌린다.</summary>
public delegate Span<byte> EditorWorldFinishBytes();

/// <summary>0046e980의 순회/조건/쓰기와 구별한 현재 저장소·실제 외부 효과다.</summary>
public sealed class EditorWorldFinishHooks
{
    /// <summary>현재 Pool 뷰다. 조회로 상태를 갱신하지 않는다.</summary>
    public Func<EditorWorldFinishPool>? Pool { get; set; }
    /// <summary>005412cc의 전체 noIsland TYPE DWORD다.</summary>
    public Func<uint>? NoIslandType { get; set; }
    /// <summary>005411d0의 전체 island TYPE DWORD다.</summary>
    public Func<uint>? IslandType { get; set; }
    /// <summary>엄격한 좌표 범위 검사에서 한 번 float32로 읽는 보드 폭이다.</summary>
    public Func<int>? BoardSize { get; set; }
    /// <summary>캡처 객체와 정수 점(x,y,x,y)으로 실제 Finder를 시작한다.</summary>
    public Func<EditorWorldFinishForm, int, int, int, int, EditorWorldFinishCursor>? Begin { get; set; }
    /// <summary>쓰기 시점의 현재 WORD 표를 BYTE 뷰로 빌린다.</summary>
    public EditorWorldFinishBytes? Surfaces { get; set; }
    /// <summary>Unpop 뒤 쓰기 시점의 현재 spot BYTE 표다.</summary>
    public EditorWorldFinishBytes? Spots { get; set; }
    /// <summary>캡처 객체의 실제 가상+48(0)이다. Release와 구별한다.</summary>
    public Action<EditorWorldFinishForm, uint>? Unpop { get; set; }
    /// <summary>Unpop 뒤 현재 Pool 기준으로 다시 계산한 signed SID를 반납한다.</summary>
    public Action<int>? Release { get; set; }
    /// <summary>모든 순회 뒤00463110(0)의 실제 Graph 재구성이다.</summary>
    public Action<uint>? Graph { get; set; }
}

/// <summary>cpppj/o/RawEditorWorldFinish의 주소·캐시·float32 저장·부분 효과 순서다.</summary>
public static class RawEditorWorldFinish
{
    /// <summary>10.78 raw 슬롯 폭과 TYPE/state/X/Y 바이트 위치다.</summary>
    private const uint Stride = 50, Type = 10, State = 11, X = 14, Y = 18;
    /// <summary>원문 __ftol의 signed64 불확정값 경계다.</summary>
    private const double Int64Boundary = 9223372036854775808.0;
    /// <summary>실제로 도달한 장치만 요구한다. 누락이나 실패를 빈 성공으로 바꾸지 않는다.</summary>
    private static T Need<T>(T? effect) where T : class => effect ?? throw new InvalidOperationException("Editor 마지막 처리의 실제 경계 미연결");
    /// <summary>지정 폭 전체의 물리 범위를 확인한 뒤 호스트 정수 인덱스를 얻는다.</summary>
    private static int Offset(int length, uint at, uint width)
    {
        if (at > (uint)length || width > (uint)length - at) throw new ArgumentOutOfRangeException(nameof(at), "Editor 마지막 처리 물리 범위");
        return (int)at;
    }
    /// <summary>현재 raw 필드의 지정 BYTE만 little endian으로 읽는다.</summary>
    private static uint Read(ReadOnlySpan<byte> bytes, uint at, uint width = 4)
    {
        int offset = Offset(bytes.Length, at, width); uint result = 0;
        // 지정 필드의 폭만 조합하고 이웃 바이트를 읽지 않는다.
        for (uint index = 0; index < width; index++) result |= (uint)bytes[offset + (int)index] << ((int)index * 8);
        return result;
    }
    /// <summary>현재 표의 지정 BYTE/WORD만 쓰며 물리 끝 거부에서 선행 효과를 보존한다.</summary>
    private static void Put(Span<byte> bytes, uint at, uint width, uint value)
    {
        int offset = Offset(bytes.Length, at, width);
        // 실제 필드 폭 밖은 변경하지 않는다.
        for (uint index = 0; index < width; index++) bytes[offset + (int)index] = unchecked((byte)(value >> ((int)index * 8)));
    }
    /// <summary>float32를 signed64로 절삭해 하위 DWORD를 반환한다. 비정상/범위 밖의 EAX는0이다.</summary>
    private static int Truncate(float input)
    {
        double value = input;
        return !double.IsFinite(value) || value >= Int64Boundary || value < -Int64Boundary ? 0 : unchecked((int)(uint)(ulong)(long)value);
    }
    /// <summary>실제 캡처 raw 좌표를 float32로 읽는다.</summary>
    private static float Coordinate(EditorWorldFinishForm form, uint at) => BitConverter.UInt32BitsToSingle(Read(form.Bytes.Span, at));
    /// <summary>같은 물리50BYTE와 그 원본 주소를 고정한다. 유효 관문과 구별한다.</summary>
    private static EditorWorldFinishForm Form(EditorWorldFinishPool pool, uint offset) => new(pool.Bytes.Slice(Offset(pool.Bytes.Length, offset, Stride), (int)Stride), unchecked(pool.Address + offset));
    /// <summary>먼저 증가한 뒤 최초 캐시 상한 안에서 현재 공급 Pool의 free bit0만 건너뛴다.</summary>
    private static void Advance(ref int index, int cachedEnd, EditorWorldFinishPool pool)
    {
        index = unchecked(index + 1);
        // 캐시 상한을 현재 capacity로 바꾸지 않으며 상한 밖 free 슬롯을 추가로 생략하지 않는다.
        while (index < cachedEnd)
        {
            if ((Read(pool.Bytes.Span, unchecked((uint)index * Stride + State), 1) & 1) == 0) break;
            index = unchecked(index + 1);
        }
    }
    /// <summary>SID2부터 noIsland를 검사하고 원문 표 쓰기/Unpop/Release 순서 뒤 Graph(0)를 실행한다.</summary>
    public static void Finish(EditorWorldFinishHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(hooks);
        EditorWorldFinishPool initial = Need(hooks.Pool)(); int cachedEnd = unchecked((int)initial.Capacity), index = 1;
        Advance(ref index, cachedEnd, initial);
        // 후보마다 현재 Pool/유효 관문을 다시 읽되 캡처 객체와 최초 free-skip 상한은 유지한다.
        for (;;)
        {
            EditorWorldFinishPool pool = Need(hooks.Pool)(); uint offset = unchecked((uint)index * Stride), address = unchecked(pool.Address + offset);
            uint capacity = Need(hooks.Pool)().Capacity;
            if (address < unchecked(pool.Address + Stride) || address >= unchecked(pool.Address + capacity * Stride)) { Need(hooks.Graph)(0); return; }
            EditorWorldFinishForm form = Form(pool, unchecked((uint)(unchecked((int)offset) / (int)Stride) * Stride));
            Advance(ref index, cachedEnd, pool);
            if (Read(form.Bytes.Span, Type, 1) != Need(hooks.NoIslandType)()) continue;
            float roundedX = Truncate(Coordinate(form, X)), roundedY = Truncate(Coordinate(form, Y));
            int x = Truncate(roundedX), y = Truncate(roundedY);
            EditorWorldFinishCursor cursor = Need(hooks.Begin)(form, x, y, x, y); bool island = false;
            // 첫 섬을 찾은 뒤에도 모든 후보의 현재 TYPE/Pool과 Next 효과를 소비한다.
            for (;;)
            {
                uint candidate = Need(cursor.Current)(); if (candidate == 0) break;
                EditorWorldFinishPool currentPool = Need(hooks.Pool)();
                if (Read(currentPool.Bytes.Span, unchecked(candidate * Stride + Type), 1) == Need(hooks.IslandType)()) island = true;
                Need(cursor.Next)();
            }
            bool keep = false;
            if (island)
            {
                float currentX = Coordinate(form, X), currentY = Coordinate(form, Y);
                if (currentX > 0) { float bound = Need(hooks.BoardSize)(); keep = currentX < bound && currentY > 0 && currentY < bound; }
            }
            if (keep) continue;
            int deleteX = Truncate(Coordinate(form, X)), deleteY = Truncate(Coordinate(form, Y));
            uint cell = unchecked(((uint)deleteY << 8) + (uint)deleteX), wordOffset = unchecked(cell << 1);
            int temporarySid = unchecked((int)(form.Address - Need(hooks.Pool)().Address)) / (int)Stride;
            Put(Need(hooks.Surfaces)(), wordOffset, 2, unchecked((uint)temporarySid));
            Need(hooks.Unpop)(form, 0);
            Put(Need(hooks.Spots)(), cell, 1, 0);
            int releaseSid = unchecked((int)(form.Address - Need(hooks.Pool)().Address)) / (int)Stride;
            Need(hooks.Release)(releaseSid);
            Put(Need(hooks.Surfaces)(), wordOffset, 2, 0);
        }
    }
}
