using System.Buffers.Binary;

// 세 주문 효과의 최초 Regular 접두와 같은 게임 난수/float 저장 경계를 복원한다.
namespace Netstorm.Core.Original;

/// <summary>선택된 원문 위치에서 요구하는 실제 예약 조회/확보/구성이다.</summary>
public sealed class BombPostPopHooks
{
    /// <summary>004afb40(parent,1)의 현재 예약 조회다.</summary>
    public Func<int, uint, bool>? HasRegular { get; set; }
    /// <summary>new0x28의 실제 확보 성공 여부다.</summary>
    public Func<bool>? ReserveRegular { get; set; }
    /// <summary>같은 확보 메모리에 event1/부모/지연을 구성하고 실제 Host에 붙인다.</summary>
    public Action<int, uint, float>? AddRegular { get; set; }
}

/// <summary>41f870/41f920/41fab0의 접두이며 공통 장부는 상위 분배가 한 번 실행한다.</summary>
public sealed class RawBombPostPop
{
    /// <summary>실제 그라비테이션 효과 가상 표다.</summary>
    private const uint Gravity = 0x502c38;
    /// <summary>실제 힐 효과 가상 표다.</summary>
    private const uint Heal = 0x502cf0;
    /// <summary>실제 미티어 효과 가상 표다.</summary>
    private const uint Meteor = 0x502db0;
    /// <summary>현재 실제 가상 표를 읽는 같은50BYTE 풀이다.</summary>
    public RawSidPool Pool { get; }
    /// <summary>다른 현재 소비자와 공유하는 단일 게임 난수다.</summary>
    private readonly GameRandom _random;
    /// <summary>도달한 실제 예약 경계다.</summary>
    private readonly BombPostPopHooks _hooks;
    /// <summary>같은 PATCH 물리/장기 난수를 빌리며 상태/예약을 만들지 않는다.</summary>
    public RawBombPostPop(RawSidPool pool, GameRandom random, BombPostPopHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(random); ArgumentNullException.ThrowIfNull(hooks);
        if (pool.Edition != OriginalEdition.Patch1078) throw new ArgumentException("주문 효과 Pop은10.78 전용", nameof(pool)); Pool = pool; _random = random; _hooks = hooks;
    }
    /// <summary>선택된 장치 누락을 앞선 효과 뒤 명시 실패로 남긴다.</summary>
    private static T Need<T>(T? hook) where T : Delegate => hook ?? throw new InvalidOperationException("주문 효과 Pop의 선택 장치 미연결");
    /// <summary>TYPE/상태의 추가 제약 없이 현재 가상 표만 읽는다.</summary>
    private uint Table(int parent) => BinaryPrimitives.ReadUInt32LittleEndian(Pool.Slot(parent));
    /// <summary>표시 TYPE 대신 실제 세 가상 표만 선택한다.</summary>
    public bool Handles(int parent) => Table(parent) is Gravity or Heal or Meteor;
    /// <summary>최초·중복 없음·확보 성공 뒤에만 현재 난수/예약을 실행한다.</summary>
    public void Prefix(int parent, uint flags)
    {
        uint table = Table(parent); if (table is not (Gravity or Heal or Meteor)) throw new InvalidOperationException("미지원 주문 효과 Pop 가상 표");
        if ((flags & 1) == 0 || Need(_hooks.HasRegular)(parent, 1) || !Need(_hooks.ReserveRegular)()) return;
        float delay = .05f;
        if (table != Gravity)
        {
            float low = table == Heal ? 0f : .01f, high = .05f; double selected = (double)_random.Next(65536) * (1.0 / 65536.0) * Math.Abs((double)high - low) + low;
            delay = (float)(selected + (table == Heal ? .05 : 0.0));
        }
        Need(_hooks.AddRegular)(parent, 1, delay);
    }
}
