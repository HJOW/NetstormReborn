using System.Buffers.Binary;

// RawSurfaceBomb.cpp의 최초 예약과 RawSurfaceStorage.cpp의 세 선택 분기를 연결한다.
namespace Netstorm.Core.Original;

/// <summary>같은 Native Host/난수·공통 후처리의 장기 주문 효과 접두다.</summary>
public sealed partial class RawSurfaceStorage
{
    /// <summary>World/Session 교체에서 버리지 않는 실제 예약 접두 본체다.</summary>
    private RawBombPostPop? _bombPostPop;
    /// <summary>실제 Native PATCH와 최초 같은 게임 난수를 확인하고 유일한 본체를 지연 구성한다.</summary>
    public RawBombPostPop BombPostPop()
    {
        if (!UsesNativeTransmissionDevices() || Pool.Edition != OriginalEdition.Patch1078) throw new InvalidOperationException("주문 최초 후처리의 실제 PATCH 장치 미연결");
        if (_bombPostPop is null)
        {
            var random = _resourceDevices.Random ?? throw new InvalidOperationException("주문 최초 후처리의 같은 게임 난수 미연결");
            _bombPostPop = new(Pool, random(), new()
            {
                HasRegular = (parent, ev) => Processes().Host().FindEvent(parent, ev) is not null,
                ReserveRegular = AllocateResourceRegular, AddRegular = ConstructResourceRegular,
            });
        }
        return _bombPostPop;
    }
    /// <summary>현재 Native 자산 분배의 세 효과 접두 뒤 공통 깊이를 한 번 줄인다. 나머지 분기는 미연결이다.</summary>
    private void DispatchNativeResourcePostPop(int sid, uint flags)
    {
        uint table = BinaryPrimitives.ReadUInt32LittleEndian(Pool.Slot(sid));
        if (table is 0x502c38 or 0x502cf0 or 0x502db0) { BombPostPop().Prefix(sid, flags); PostPopExecutor().PostPopBase(sid, flags); return; }
        throw new InvalidOperationException("Native 자산 전용 후처리의 선택 몸체 미연결");
    }
}
