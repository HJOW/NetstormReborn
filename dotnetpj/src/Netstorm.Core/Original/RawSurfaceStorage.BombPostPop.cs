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
    /// <summary>저장소 분배에 설치한 현재 세션의 전용 자산 몸체다. 저장소 분배가 나중에 만들어져도 같은 몸체를 쓴다.</summary>
    private RawAssetPostPop? _sessionAssetPostPop;

    /// <summary>세션의 전용 자산 몸체(바리케이드·애비어리·Gun·Vortex 등)를 저장소 분배에도 설치한다.</summary>
    /// <param name="body">같은 Pool을 쓰는 현재 세션의 자산 몸체다.</param>
    /// <remarks>
    /// 사용법은 세션이 지형 분배에 SetAssetPostPop 한 직후 같은 몸체로 호출한다. cpppj는 World 후처리와 저장소
    /// 후처리가 같은 객체라 따로 할 일이 없지만, 여기서는 저장소 분배가 별도 객체다. 2026-12-23 2.391에서
    /// 데모 임무의 성장형 레인 바리케이드가 저장소 Pop으로 만들어질 때 "선택 몸체 미연결"로 종료되던 것을 고쳤다.
    /// </remarks>
    public void BindSessionAssetPostPop(RawAssetPostPop body)
    {
        ArgumentNullException.ThrowIfNull(body);
        _sessionAssetPostPop = body;
        _postPopExecutor?.SetAssetPostPop(body);
    }

    /// <summary>반납하는 세션의 몸체가 아직 설치돼 있을 때만 저장소 분배에서 뗀다.</summary>
    /// <param name="body">반납하는 세션이 설치했던 몸체다.</param>
    /// <remarks>사용법은 세션 반납에서 호출한다. 같은 저장소를 쓰는 다음 세션의 설치를 지우지 않는다. 2026-12-23 2.391에서 추가했다.</remarks>
    public void ReleaseSessionAssetPostPop(RawAssetPostPop body)
    {
        if (!ReferenceEquals(_sessionAssetPostPop, body)) return;
        _sessionAssetPostPop = null;
        _postPopExecutor?.SetAssetPostPop(null);
    }

    /// <summary>저장소 분배에 없는 전용 몸체를 맡는 현재 세션의 분배다. 저장소 분배가 나중에 만들어져도 같은 분배를 쓴다.</summary>
    private RawPostPop? _sessionPostPop;

    /// <summary>세션의 월드 분배(사제·크랩 등)를 저장소 분배의 대체 처리기로 설치한다.</summary>
    /// <param name="body">같은 Pool과 같은 장부를 쓰는 현재 월드의 분배다.</param>
    /// <remarks>사용법은 세션이 월드 분배를 만든 직후 부른다. 2026-12-25 2.470에서 운반체에 실린 사제의 예고 그림 때문에 종료되던 것을 고치며 추가했다.</remarks>
    public void BindSessionPostPop(RawPostPop body)
    {
        ArgumentNullException.ThrowIfNull(body);
        _sessionPostPop = body;
        _postPopExecutor?.SetSessionPostPop(body);
    }

    /// <summary>반납하는 세션의 분배가 아직 설치돼 있을 때만 저장소 분배에서 뗀다.</summary>
    /// <param name="body">반납하는 세션이 설치했던 분배다.</param>
    /// <remarks>사용법은 세션 반납에서 부른다. 같은 저장소를 쓰는 다음 세션의 설치는 지우지 않는다. 2026-12-25 2.470에서 추가했다.</remarks>
    public void ReleaseSessionPostPop(RawPostPop body)
    {
        if (!ReferenceEquals(_sessionPostPop, body)) return;
        _sessionPostPop = null;
        _postPopExecutor?.SetSessionPostPop(null);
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
