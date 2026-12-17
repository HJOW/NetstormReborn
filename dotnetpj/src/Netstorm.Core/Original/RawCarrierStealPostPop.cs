using System.Buffers.Binary;

// 크리스탈 크랩 전용 최초 예약과 피해 가능 객체의 공통 후처리 순서를 보존한다.
namespace Netstorm.Core.Original;

/// <summary>크랩 후처리가 실제로 선택한 정기 예약·운반체 검사·공통 장부 장치다.</summary>
public sealed class CarrierStealPostPopHooks
{
    /// <summary>정기 객체의 실제 예약 성공을 조회한다.</summary>
    public Func<bool>? ReserveRegular { get; set; }
    /// <summary>확보한 정기 객체를 현재 부모와 사건·지연에 연결한다.</summary>
    public Action<int, uint, float>? AddRegular { get; set; }
    /// <summary>현재 가상 운반체 검사를 실행한다.</summary>
    public Action<int>? CarrierCheck { get; set; }
    /// <summary>같은 풀의 피해 가능 객체 공통 후처리를 실행한다.</summary>
    public Action<int, uint>? Damageable { get; set; }
    /// <summary>외부 묶음 교체로 이미 선택한 함수가 바뀌지 않도록 복사한다.</summary>
    internal CarrierStealPostPopHooks Copy() => (CarrierStealPostPopHooks)MemberwiseClone();
}

/// <summary>10.78 크랩과 예약 운반체의 0042abb0 후처리 부분이다.</summary>
public sealed class RawCarrierStealPostPop
{
    /// <summary>현재 부모 바이트를 읽는 같은 풀이다.</summary>
    private readonly RawSidPool _pool;
    /// <summary>비최초 분기에서만 현재 권한을 다시 조회한다.</summary>
    private readonly Func<bool> _boss;
    /// <summary>선택된 효과 함수의 사본이다.</summary>
    private readonly CarrierStealPostPopHooks _hooks;

    /// <summary>PATCH 풀과 현재 권한·효과 장치만 빌리며 생성 시 효과를 실행하지 않는다.</summary>
    public RawCarrierStealPostPop(RawSidPool pool, Func<bool> boss, CarrierStealPostPopHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool);
        ArgumentNullException.ThrowIfNull(boss);
        ArgumentNullException.ThrowIfNull(hooks);
        if (pool.Edition != OriginalEdition.Patch1078) throw new ArgumentException("크랩 후처리는 10.78 전용이다", nameof(pool));
        _pool = pool;
        _boss = boss;
        _hooks = hooks.Copy();
    }

    /// <summary>실제 분배기가 동일한 풀을 검사할 때 사용한다.</summary>
    public RawSidPool Pool => _pool;

    /// <summary>현재 가상표가 같은 크랩 후처리를 선택하는지 확인한다.</summary>
    public bool Handles(int sid)
    {
        uint table = BinaryPrimitives.ReadUInt32LittleEndian(_pool.Slot(sid));
        return table is 0x503f20 or 0x503ff0;
    }

    /// <summary>선택한 하위 장치가 없으면 앞선 효과를 보존하고 실패한다.</summary>
    private static T Need<T>(T? hook) where T : Delegate =>
        hook ?? throw new InvalidOperationException("크랩 후처리의 실제 하위 장치 미연결");

    /// <summary>최초 예약 또는 비보스 검사를 실행한 뒤 공통 피해 장부를 한 번 실행한다.</summary>
    public void PostPop(int parent, uint flags)
    {
        if ((_pool.Slot(parent)[40] & 9) == 0 && (flags & 1) != 0 && Need(_hooks.ReserveRegular)())
            Need(_hooks.AddRegular)(parent, 0x492, 1f);
        if ((flags & 1) == 0 && !_boss()) Need(_hooks.CarrierCheck)(parent);
        Need(_hooks.Damageable)(parent, flags);
    }
}
