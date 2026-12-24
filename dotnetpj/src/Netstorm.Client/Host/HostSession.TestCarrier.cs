using System.Buffers.Binary;
using Netstorm.Core.Original;

// 검사 전용 시험 준비: 서버 세션에서 소유자 사제 곁에 결정을 실은 벌프를 만든다(elecpj E2930의 시험 준비와 같은 방식).
// 자동 입력(--ui-follow)의 "test-carrier" 동작에서만 부르며 일반 실행 경로에는 연결하지 않는다. (2026-12-24 DN 2.428 DN-CP1522-1-03에서 추가)
namespace Netstorm.Client.Host;

/// <summary>시험용 운반체 준비를 담는 HostSession 부분이다.</summary>
public sealed partial class HostSession
{
    /// <summary>
    /// 소유자 사제의 왼쪽 3칸에 서버 SID 벌프를 만들어 소유자를 주고 월드에 올린 뒤, 채집 결과와 같은 형식(TYPE 154, 인자 0, 플래그 0x20)의 결정 내용물을 붙인다.
    /// 사용법은 LAN 전투의 서버(방장)에서 자동 입력 도구가 부른다. 생성·Pop·부착은 실제 장치를 그대로 써서 참가자에게 통신으로 전파된다.
    /// </summary>
    /// <param name="owner">벌프를 줄 소유자 번호(1..8)다.</param>
    /// <param name="bulfType">벌프 TYPE 번호다.</param>
    /// <param name="isPriest">TYPE 번호가 사제 종류인지 판정한다.</param>
    /// <returns>만든 벌프 SID와 결정 내용물 SID다.</returns>
    /// <remarks>2026-12-24 DN 2.428에서 DN이 서버인 방향의 Drop·Pickup 교차 시험(DN-CP1522-1-03)을 위해 추가했다.</remarks>
    public (int Bulf, int Content) CreateTestCarrier(uint owner, uint bulfType, Func<uint, bool> isPriest)
    {
        int bulf = CreateTestObject(owner, bulfType, isPriest);
        return (bulf, WorldContentCreate.Create(bulf, 154, 0, 0x20, 0, 0));
    }

    /// <summary>소유자 사제의 왼쪽 3칸에 지정 TYPE의 서버 SID 객체를 만들어 소유자를 주고 월드에 올린다.</summary>
    /// <param name="owner">객체를 줄 소유자 번호(1..8)다.</param>
    /// <param name="type">만들 TYPE 번호다.</param>
    /// <param name="isPriest">TYPE 번호가 사제 종류인지 판정한다.</param>
    /// <param name="dx">사제 기준 가로 칸 오프셋이다(기본 -3).</param>
    /// <param name="dy">사제 기준 세로 칸 오프셋이다(기본 0).</param>
    /// <returns>만든 객체 SID다.</returns>
    /// <remarks>사용법은 검사 전용 ui-script "test-object"(비 벌룬·성장형 아이스 타워 등의 정기 처리 관찰)와 <see cref="CreateTestCarrier"/>가 부른다. 2026-12-24 DN 2.431에서 추가했다.</remarks>
    public int CreateTestObject(uint owner, uint type, Func<uint, bool> isPriest, float dx = -3, float dy = 0)
    {
        if (owner is 0 or > 8) throw new ArgumentOutOfRangeException(nameof(owner), "시험 운반체 소유자 범위");
        var factory = _terrainFactory ?? throw new InvalidOperationException("시험 운반체: 실제 객체 공장 없음");
        int priest = 0;
        // 살아 있는 객체 가운데 소유자의 사제를 찾는다.
        for (int sid = RawSidPool.FirstOrdinary; sid < Pool.Capacity && priest == 0; sid++)
        {
            ReadOnlySpan<byte> slot = Pool.Slot(sid);
            if ((slot[11] & (RawSidPool.FreeBit | RawSidPool.VoidBit)) == 0 && slot[34] == owner && isPriest(slot[10])) priest = sid;
        }
        if (priest == 0) throw new InvalidOperationException("시험 운반체: 소유자 사제 없음");
        float x = BinaryPrimitives.ReadSingleLittleEndian(Pool.Slot(priest)[14..]), y = BinaryPrimitives.ReadSingleLittleEndian(Pool.Slot(priest)[18..]);
        int created = factory.Create(type, Netstorm.Core.Simulation.SidAllocation.Server);
        (_surfaceStorage ?? throw new InvalidOperationException("시험 운반체: 실제 표면 없음")).SetAssetOwner(created, owner);
        PopWorldObject(created, x + dx, y + dy, 0);
        return created;
    }
}
