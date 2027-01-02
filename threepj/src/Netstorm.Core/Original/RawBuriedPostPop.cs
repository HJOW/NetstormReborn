using System.Buffers.Binary;

// cpppj/o/RawBuriedPostPop.cpp의 PATCH00462170 전체 몸체를 같은 raw 풀에서 실행한다.
namespace Netstorm.Core.Original;

/// <summary>buried 최초 보상 선택·개별 예약·공통 후처리의 실제 외부 효과다.</summary>
public sealed class BuriedPostPopHooks
{
    /// <summary>선택된 권한/비로딩 분기의 실제 보상 타입 선택이다.</summary>
    public Func<uint, uint>? ChooseType { get; set; }
    /// <summary>두 new(0x28)의 성공을 각각 조회한다.</summary>
    public Func<bool>? ReserveRegular { get; set; }
    /// <summary>같은 SID에 사건0/0초·사건1/0.01초를 부착한다.</summary>
    public Action<int, uint, float>? AddRegular { get; set; }
    /// <summary>명시 사전 검사에서 같은 공통 장부에 projected 좌표를 전달한다.</summary>
    public Action<int, uint, PopProjection>? ValidateBase { get; set; }
    /// <summary>원문 비가상 공통 몸체를 한 번 실행한다.</summary>
    public Action<int, uint>? Base { get; set; }
    /// <summary>QA 저장 뒤 현재 TYPE가 현재 Bridge인 경우의 실제 표면 통지다.</summary>
    public Action<int>? NotifySurface { get; set; }
    /// <summary>생성 시 함수 값만 복사하고 함수가 빌리는 현재 owner는 공유한다.</summary>
    internal BuriedPostPopHooks Copy() => (BuriedPostPopHooks)MemberwiseClone();
}

/// <summary>현재 boss/로딩/Bridge 주소를 빌리며 효과를 선택된 원문 순서로 실행한다.</summary>
public sealed class RawBuriedPostPop
{
    /// <summary>QA WORD가 있는 같은 실제 풀이다.</summary>
    public RawSidPool Pool { get; }
    /// <summary>현재 권한 getter다.</summary>
    private readonly Func<bool> _boss;
    /// <summary>현재 실제 중첩 로딩 깊이 getter다.</summary>
    private readonly Func<uint> _loading;
    /// <summary>QA 저장 직후 읽는 현재 Bridge DWORD다.</summary>
    private readonly Func<uint> _bridgeType;
    /// <summary>값 복사한 실제 선택 장치다.</summary>
    private readonly BuriedPostPopHooks _hooks;
    /// <summary>PATCH만 허용하며 현재 공유 getter를 초기 값으로 고정하지 않는다.</summary>
    public RawBuriedPostPop(RawSidPool pool, Func<bool> boss, Func<uint> loading, BuriedPostPopHooks hooks, Func<uint>? bridgeType = null)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(boss); ArgumentNullException.ThrowIfNull(loading); ArgumentNullException.ThrowIfNull(hooks);
        if (pool.Edition != OriginalEdition.Patch1078) throw new ArgumentException("buried 후처리는 PATCH10.78만 복원", nameof(pool));
        Pool = pool; _boss = boss; _loading = loading; _hooks = hooks.Copy(); _bridgeType = bridgeType ?? (() => 82u);
    }
    /// <summary>선택된 하위만 필수로 확인하고 이전 효과를 되돌리지 않는다.</summary>
    private static T Need<T>(T? callback) where T : Delegate => callback ?? throw new InvalidOperationException("buried PostPop의 실제 하위 소비자 미연결");
    /// <summary>현재 실제 가상표 DWORD만 판정한다.</summary>
    public bool Handles(int sid) => BinaryPrimitives.ReadUInt32LittleEndian(Pool.Slot(sid)) == 0x50a748;
    /// <summary>명시 검사는 실제 가상표를 확인하고 같은 공통 장부를 빌린다.</summary>
    public void Validate(int sid, uint flags, in PopProjection projection = default)
    {
        if (!Handles(sid)) throw new ArgumentException("buried PostPop 실제 가상표 불일치", nameof(sid));
        _hooks.ValidateBase?.Invoke(sid, flags, projection);
    }
    /// <summary>보상 선택·현재 QA 저장/통지·독립 두 예약·공통 몸체를 원문 순서로 실행한다.</summary>
    public void PostPop(int sid, uint flags)
    {
        if ((flags & 1) != 0 && _boss() && _loading() == 0)
        {
            uint type = Need(_hooks.ChooseType)(5);
            BinaryPrimitives.WriteUInt16LittleEndian(Pool.RawSlot(sid)[12..], unchecked((ushort)type));
            if (Pool.Slot(sid)[10] == _bridgeType()) Need(_hooks.NotifySurface)(sid);
        }
        if ((flags & 1) != 0)
        {
            if (Need(_hooks.ReserveRegular)()) Need(_hooks.AddRegular)(sid, 0, 0);
            if (Need(_hooks.ReserveRegular)()) Need(_hooks.AddRegular)(sid, 1, BitConverter.UInt32BitsToSingle(0x3c23d70a));
        }
        _ = BinaryPrimitives.ReadUInt16LittleEndian(Pool.Slot(sid)[12..]);
        Need(_hooks.Base)(sid, flags);
    }
}
