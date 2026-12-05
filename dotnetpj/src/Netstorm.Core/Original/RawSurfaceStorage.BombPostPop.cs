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
    /// <summary>월드 공통 Pop도 같은 Native 자원 전용 후처리(Balloon 등)를 쓰게 한다.</summary>
    /// <param name="post">같은 Session이 조립한 실제 월드 공통 후처리다.</param>
    /// <remarks>
    /// 사용법은 월드 공통 RawPostPop 조립 뒤 한 번 호출한다. 2026-12-05 1.798에서
    /// Editor Fort 적재의 Balloon(TYPE111, 0x5040c0)이 기본 자원 분배 없이 실패하던 것을 이었다.
    /// </remarks>
    public void BindNativeDefaultResourcePostPop(RawPostPop post)
    {
        ArgumentNullException.ThrowIfNull(post);
        if (!UsesNativeTransmissionDevices()) throw new InvalidOperationException("월드 공통 자원 후처리의 실제 Native 장치 미연결");
        post.BindDefaultResourcePostPop(DispatchNativeResourcePostPop);
    }
    /// <summary>현재 Native 가상표의 실제 자원 몸체를 선택하며 접두만 있는 몸체 뒤 공통 깊이는 한 번 줄인다.</summary>
    private void DispatchNativeResourcePostPop(int sid, uint flags)    {
        uint table = BinaryPrimitives.ReadUInt32LittleEndian(Pool.Slot(sid));
        if (table is 0x509148 or 0x509210) { FactoryPostPop().PostPop(sid, flags); return; }
        if (table is 0x503d80 or 0x503e50 or 0x50e568) { ResourceCarrierPostPop().PostPop(sid, flags); return; }
        if (table is 0x5040c0 or 0x504198) { BalloonBody().PostPop(sid, flags); return; }
        if (table is 0x50a820 or 0x50a8e8) { ResourceCarrierPostPop().DamageablePostPop(sid, flags); return; }
        if (table == 0x50a748) { BuriedPostPop().PostPop(sid, flags); return; }
        if (table == 0x50e888) { IceTower().PostPop(sid, flags); return; }
        if (table == 0x509470) { FencePostPop().PostPop(sid, flags); return; }
        if (table == 0x50dc30) { ResourceNuggetPostPop().PostPop(sid, flags); return; }
        if (table == 0x508cc8) { DudePostPop().PostPop(sid, flags); return; }
        if (table is 0x502c38 or 0x502cf0 or 0x502db0) { BombPostPop().Prefix(sid, flags); PostPopExecutor().PostPopBase(sid, flags); return; }
        if (table == 0x50f540 && (flags & 1) == 0) { PostPopExecutor().PostPopBase(sid, flags); return; }
        if (table == 0x50da88) { ResourceAssetPostPop().GeyserPostPop(sid, flags); return; }
        if (table is 0x501ea0 or 0x50b570 or 0x50e668 or 0x50e738) { ResourceAssetPostPop().PostPop(sid, flags); return; }
        if (table == 0x507770) { ForcefieldPostPop().Prefix(sid, flags); PostPopExecutor().PostPopBase(sid, flags); return; }
        throw new InvalidOperationException("Native 자산 전용 후처리의 선택 몸체 미연결");
    }
}
