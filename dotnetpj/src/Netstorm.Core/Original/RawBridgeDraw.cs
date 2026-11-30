using System.Buffers.Binary;

// 다리 캡처의 현재 프레임과 개발용 추가 그림 관문을 복원한다.
namespace Netstorm.Core.Original;

/// <summary>RawBridgeDraw.h의 실제4222f0/4223c0 본체다.</summary>
public sealed class RawBridgeDraw
{
    /// <summary>같은 원문 다리의 실제 가상 표다.</summary>
    public const uint Vtable = 0x5034c8;
    /// <summary>현재50BYTE 슬롯을 빌리는 같은 실제 풀이다.</summary>
    private readonly RawSidPool _pool;
    /// <summary>같은 현재005453ac의 다리 수명 숫자 표시다.</summary>
    private readonly Func<uint> _lifeNumbers;
    /// <summary>10.78의 현재 풀과 실제 표시 전역을 빌리며 프레임을 캐시하지 않는다.</summary>
    public RawBridgeDraw(RawSidPool pool, Func<uint> lifeNumbers)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(lifeNumbers);
        if (pool.Edition != OriginalEdition.Patch1078) throw new ArgumentException("다리 캡처 가상 그림 판본 오류", nameof(pool));
        _pool = pool; _lifeNumbers = lifeNumbers;
    }
    /// <summary>실제 다리의 현재+36 DWORD를 signed 프레임으로 반환한다.</summary>
    public int MainFrame(int sid)
    {
        ReadOnlySpan<byte> raw = _pool.Slot(sid);
        if (BinaryPrimitives.ReadUInt32LittleEndian(raw) != Vtable) throw new InvalidOperationException("다리 기본 그림의 다른 가상 표");
        return BinaryPrimitives.ReadInt32LittleEndian(raw[36..]);
    }
    /// <summary>기본0이면 SID/좌표를 읽기 전에 반환한다. 미복원 개발용 숫자는 명시 거부한다.</summary>
    public void Additional(int sid, int x, int y)
    {
        if (_lifeNumbers() != 0) throw new InvalidOperationException("개발용 다리 수명 숫자 표시 미복원");
    }
}
