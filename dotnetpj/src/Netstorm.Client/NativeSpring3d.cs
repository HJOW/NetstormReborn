using System.Buffers.Binary;

// cpppj/src/client/NativeSpring3d.cpp의 현재 필드와 시계로 메타 이동을 계산한다.
namespace Netstorm.Client;

/// <summary>Rig 또는 카메라의 실제 0x5c바이트 Spring 필드를 동기 갱신한다.</summary>
public sealed class NativeSpring3d
{
    /// <summary>원본의 배정밀도 30분의 1초다.</summary>
    private const double Step = 1.0 / 30.0;
    /// <summary>수평 목표에 도착한 것으로 보는 원본 거리다.</summary>
    private const float Near = 0.1818181872367859f;
    /// <summary>수평 이동 완료 비트다.</summary>
    private const uint HorizontalDone = 0x40000000;
    /// <summary>높이 이동 완료 비트다.</summary>
    private const uint HeightDone = 0x20000000;
    /// <summary>실제 소유자의 원본 필드다.</summary>
    private readonly Memory<byte> _fields;
    /// <summary>현재 게임 시각 조회다.</summary>
    private readonly Func<double> _now;
    /// <summary>현재 고속 이동 선택 조회다.</summary>
    private readonly Func<uint> _fast;
    /// <summary>현재 카메라 높이 조회다.</summary>
    private readonly Func<float> _cameraHeight;

    /// <summary>현재 바이트와 장기 전역 조회를 빌린다. 필드는 자동 초기화하지 않는다.</summary>
    public NativeSpring3d(Memory<byte> fields, Func<double> now, Func<uint> fast, Func<float> cameraHeight)
    {
        if (fields.Length < 0x5c) throw new ArgumentException("Spring의 실제 필드 범위 부족", nameof(fields));
        _fields = fields; _now = now ?? throw new ArgumentNullException(nameof(now));
        _fast = fast ?? throw new ArgumentNullException(nameof(fast)); _cameraHeight = cameraHeight ?? throw new ArgumentNullException(nameof(cameraHeight));
    }

    /// <summary>현재 비정렬 DWORD를 읽는다.</summary>
    private uint Read(int offset) => BinaryPrimitives.ReadUInt32LittleEndian(_fields.Span.Slice(offset, 4));
    /// <summary>현재 비정렬 DWORD만 쓴다.</summary>
    private void Put(int offset, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(_fields.Span.Slice(offset, 4), value);
    /// <summary>현재 저장된 단정도 비트를 읽는다.</summary>
    private float Float(int offset) => BitConverter.UInt32BitsToSingle(Read(offset));
    /// <summary>지정 단정도 비트를 같은 필드에 쓴다.</summary>
    private void Float(int offset, float value) => Put(offset, BitConverter.SingleToUInt32Bits(value));
    /// <summary>현재 저장된 배정밀도 시각을 읽는다.</summary>
    private double Time() => BinaryPrimitives.ReadDoubleLittleEndian(_fields.Span.Slice(0x50, 8));
    /// <summary>배정밀도 시각만 쓴다.</summary>
    private void Time(double value) => BinaryPrimitives.WriteDoubleLittleEndian(_fields.Span.Slice(0x50, 8), value);
    /// <summary>단정도 입력의 차이와 제곱합을 배정밀도로 계산한다.</summary>
    private static double Distance(float x, float y, float targetX = 0, float targetY = 0)
    {
        double dx = (double)x - targetX, dy = (double)y - targetY;
        return Math.Sqrt(dx * dx + dy * dy);
    }

    /// <summary>원문 생성자의 선택된 필드만 쓰고 나머지 패딩을 보존한다.</summary>
    public void Initialize()
    {
        Time(0); Float(0x2c, 8); Float(0x20, 8); Put(0xc, 0); Put(0, 0); Float(0x48, .5f); Float(0x1c, 16); Float(0x24, 4);
        Put(0x10, 0); Put(4, 0); Put(0x14, 0); Put(8, 0); Time(_now()); Put(0x18, HorizontalDone | HeightDone);
        Put(0x44, 0); Put(0x40, 0); Put(0x3c, 0); Put(0x38, 0); Put(0x34, 0); Put(0x30, 0); Put(0x28, 0); Put(0x58, 0);
    }

    /// <summary>선택된 목표 축과 높이 속도를 쓰고 현재 시각부터 이동을 시작한다.</summary>
    public void Target(float x, float y, float z, uint flags)
    {
        flags = ((Read(0x18) ^ flags) & (HorizontalDone | HeightDone)) ^ flags; Put(0x18, flags);
        if ((flags & 4) != 0) { Float(0, x); Float(4, y); Put(0x18, flags & ~HorizontalDone); }
        if ((Read(0x18) & 8) != 0)
        {
            Float(8, z); Float(0x48, _fast() != 0 ? 12 : .5f);
            if (z < Float(0x14)) Float(0x48, -Float(0x48));
            Put(0x18, Read(0x18) & ~HeightDone);
        }
        Time(_now());
    }

    /// <summary>경과 시간이 한 간격을 초과하는 동안 원문 고정 간격으로 좌표와 속도를 진행한다.</summary>
    public bool Advance()
    {
        float y = Float(0x10), z = Float(0x14); Put(0x58, unchecked(Read(0x58) + 1));
        double remaining = _now() - Time(); float x = Float(0xc); bool advanced = false;
        // 정확히 한 간격일 때는 진행하지 않고, 각 반복의 원문 저장 폭을 유지한다.
        while (Step < remaining)
        {
            advanced = true; uint flags = Read(0x18);
            if ((flags & HeightDone) == 0) Put(0x38, Read(0x48)); else { Put(0x38, 0); Put(0x44, 0); }
            if ((flags & HorizontalDone) != 0) { Put(0x40, 0); Put(0x3c, 0); Put(0x34, 0); Put(0x30, 0); }
            x = (float)((double)Float(0x3c) * Step + x); y = (float)((double)Float(0x40) * Step + y); z = (float)((double)Float(0x44) * Step + z);
            if ((flags & 0x10) != 0) z = _cameraHeight();
            float distance = (float)Distance(x, y, Float(0), Float(4));
            if ((Read(0x18) & HorizontalDone) == 0 && distance < Near) { x = Float(0); y = Float(4); Put(0x18, Read(0x18) | HorizontalDone); }
            if ((Read(0x18) & HeightDone) == 0 && ((Float(0x38) < 0 && z <= Float(8)) || (Float(0x38) > 0 && z >= Float(8)) || Float(0x38) == 0))
            { z = Float(8); Put(0x18, Read(0x18) | HeightDone); }
            if ((Read(0x18) & HorizontalDone) == 0)
            {
                double vx = (double)Float(0x30) * Step + Float(0x3c), vy = (double)Float(0x34) * Step + Float(0x40);
                Float(0x3c, (float)vx); Float(0x40, (float)vy);
                if (Float(0x20) < double.Hypot(vx, vy))
                {
                    float nx = Float(0x3c), ny = Float(0x40); double length = Distance(nx, ny);
                    if (length != 0) { double inverse = 1.0 / length; nx = (float)(nx * inverse); ny = (float)(ny * inverse); }
                    Float(0x3c, (float)((double)Float(0x20) * nx)); Float(0x40, (float)((double)Float(0x20) * ny));
                }
                double inverseDistance = 1.0 / distance;
                float dx = (float)(((double)Float(0) - x) * inverseDistance), dy = (float)(((double)Float(4) - y) * inverseDistance);
                float currentX = Float(0x3c), currentY = Float(0x40); Float(0x28, Float(0x1c));
                double pull = (double)Float(0x1c) / Float(0x24); float ax = (float)(dx * pull), ay = (float)(dy * pull);
                double currentLength = Distance(currentX, currentY), normalizedY = currentY;
                if (currentLength != 0) { double scale = 1.0 / currentLength; currentX = (float)(currentX * scale); normalizedY = currentY * scale; }
                double damping = (double)Float(0x2c) / Float(0x24);
                currentX = (float)-(currentX * damping); currentY = -(float)(normalizedY * damping);
                Float(0x30, (float)((double)currentX + ax)); Float(0x34, (float)((double)currentY + ay));
            }
            if ((Read(0x18) & HeightDone) == 0) Float(0x44, (float)((double)Float(0x38) * Step + Float(0x44)));
            remaining -= Step; Time(Time() + Step);
        }
        Float(0xc, x); Float(0x10, y); Float(0x14, z); return advanced;
    }
}
