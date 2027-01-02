using System.Buffers.Binary;
using Netstorm.Client.Display;
using Netstorm.Core.Original;

// 원본의 별도 200픽셀 선택 버퍼로 현재 객체의 충돌 픽셀을 확인한다.
namespace Netstorm.Client.Input;

/// <summary>같은 선택 버퍼를 사용하는 원본 프레임·기본·추가 그림 경계다.</summary>
public sealed class ObjectHitHooks
{
    /// <summary>현재 객체의 가상 +78 프레임 조회다.</summary>
    public Func<int, int>? Frame { get; set; }
    /// <summary>현재 TYPE와 물리 프레임의 기본 그림을 선택 버퍼에 그린다.</summary>
    public Action<uint, int, int, int, Memory<byte>>? Plain { get; set; }
    /// <summary>같은 버퍼에 현재 객체의 가상 +a4 추가 그림을 그린다.</summary>
    public Action<int, int, int, Memory<byte>>? Additional { get; set; }
    /// <summary>연결된 함수만 보관하며 그 함수가 조회하는 현재 상태는 복사하지 않는다.</summary>
    internal ObjectHitHooks Copy() => (ObjectHitHooks)MemberwiseClone();
}

/// <summary>원본 00498000의 헤더 선택과 색 255 투명 판정을 수행한다.</summary>
public sealed class RawObjectHit
{
    /// <summary>선택하는 실제 객체의 현재 풀이다.</summary>
    private readonly RawSidPool _pool;
    /// <summary>현재 TYPE별 flags와 기준점이다.</summary>
    private readonly IReadOnlyList<OriginalTypeRecord> _types;
    /// <summary>현재 물리 SHP와 논리 프레임 수다.</summary>
    private readonly IReadOnlyList<SquidDisplayShape> _shapes;
    /// <summary>도달한 위치에서 실행할 실제 그림 장치다.</summary>
    private readonly ObjectHitHooks _hooks;

    /// <summary>10.78의 같은 풀과 188칸 TYPE·SHP 및 그림 경계를 빌린다.</summary>
    public RawObjectHit(RawSidPool pool, IReadOnlyList<OriginalTypeRecord> types, IReadOnlyList<SquidDisplayShape> shapes, ObjectHitHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(types); ArgumentNullException.ThrowIfNull(shapes); ArgumentNullException.ThrowIfNull(hooks);
        if (pool.Edition != OriginalEdition.Patch1078 || types.Count != 188 || shapes.Count != 188) throw new ArgumentException("픽셀 선택의 10.78 TYPE/SHP 계약 오류");
        _pool = pool; _types = types; _shapes = shapes; _hooks = hooks.Copy();
    }
    /// <summary>선택된 하위 장치만 요구하며 앞선 조기 반환을 유지한다.</summary>
    private static T Need<T>(T? callback) where T : class => callback ?? throw new InvalidOperationException("픽셀 선택의 실제 그림 장치 미연결");
    /// <summary>현재 비정렬 DWORD를 읽는다.</summary>
    private static uint Read(ReadOnlySpan<byte> raw, int offset) => BinaryPrimitives.ReadUInt32LittleEndian(raw.Slice(offset, 4));
    /// <summary>원본 x86 뺄셈의 하위 DWORD를 signed로 보존한다.</summary>
    private static int Subtract(int first, int second) => unchecked(first - second);

    /// <summary>현재 프레임과 원문 색 255를 사용해 해당 화면점이 객체에 닿는지 반환한다.</summary>
    /// <param name="sid">현재 실제 객체의 SID다.</param>
    /// <param name="x">현재 논리 화면의 X다.</param>
    /// <param name="y">현재 논리 화면의 Y다.</param>
    /// <param name="camera">현재 픽셀 원점을 읽을 같은 카메라 스냅샷이다.</param>
    public bool Hit(int sid, int x, int y, RawCameraViewState camera)
    {
        ArgumentNullException.ThrowIfNull(camera);
        var raw = _pool.Slot(sid); int type = raw[10];
        if (type >= _types.Count) throw new ArgumentOutOfRangeException(nameof(sid), "픽셀 선택의 현재 TYPE 범위");
        OriginalTypeRecord record = _types[type]; SquidDisplayShape shape = _shapes[type];
        int first = Need(_hooks.Frame)(sid);
        int frame = first == -1 ? unchecked((int)Read(raw, 36)) : Need(_hooks.Frame)(sid);
        long limit = (long)shape.FrameCount * ((record.Flags1 & 0x440000u) != 0 ? 2 : 1);
        if (!shape.Loaded || frame < 0 || frame >= limit || frame >= shape.Frames.Count || unchecked((uint)record.MaxHitPoints) is 0xddddddddu or 0xcdcdcdcdu)
            throw new InvalidOperationException("픽셀 선택의 frameCheck 원본 진단");
        SquidDisplayFrame header = shape.Frames[frame].Clone();
        var point = RawCameraView.Project(camera, BitConverter.UInt32BitsToSingle(Read(raw, 14)), BitConverter.UInt32BitsToSingle(Read(raw, 18)));
        int rx = Subtract(x, Subtract(Subtract(point.X, record.HotspotX), header.HotspotX));
        int ry = Subtract(y, Subtract(Subtract(point.Y, record.HotspotY), header.HotspotY));
        if (rx < 0 || ry < 0) return false;
        if ((record.Flags1 & 0x800000u) != 0) return rx < header.Width && ry < header.Height;
        byte[] pixels = new byte[200 * 200]; Array.Fill(pixels, (byte)255);
        if ((raw[40] & 2) == 0) Need(_hooks.Plain)((uint)type, unchecked((int)Read(raw, 36)), header.HotspotX, header.HotspotY, pixels);
        else
        {
            int main = Need(_hooks.Frame)(sid);
            if (main != -1) Need(_hooks.Plain)((uint)type, main, header.HotspotX, header.HotspotY, pixels);
            Need(_hooks.Additional)(sid, header.HotspotX, header.HotspotY, pixels);
        }
        return rx < 200 && ry < 200 && pixels[ry * 200 + rx] != 255;
    }
}
