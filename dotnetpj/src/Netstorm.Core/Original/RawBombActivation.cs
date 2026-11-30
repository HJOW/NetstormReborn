using System.Buffers.Binary;

// 실제41e860/5c 명령의 원격 비용·현재 genus·공유 Regular 예약을 복원한다.
namespace Netstorm.Core.Original;

/// <summary>선택된 실제 경제/진단/확보/예약 경계다. 미도달 장치는 요구하지 않는다.</summary>
public sealed class BombActivationHooks
{
    /// <summary>현재 TYPE의 복호화된 signed 비용 단위다.</summary>
    public Func<uint, int>? Cost { get; set; }
    /// <summary>처음 읽은 원격 owner의 실제 SP 증감이다.</summary>
    public Action<uint, float>? Subtract { get; set; }
    /// <summary>Bomb.cpp206의 복귀 가능한 genus 진단이다.</summary>
    public Action<uint>? Assertion { get; set; }
    /// <summary>new40의 실제 확보 성공 여부다. 실패는 예약을 생략한다.</summary>
    public Func<uint, bool>? Allocate { get; set; }
    /// <summary>같은 확보 메모리에 event0/parent/0.1f를 생성하는 실제 예약이다.</summary>
    public Action<uint, int, float>? Construct { get; set; }
}

/// <summary>RawBombActivation.cpp의 현재 소유자·원격 비용과 Regular 생성 순서다.</summary>
public sealed class RawBombActivation
{
    /// <summary>같은 실제 주문 부모의50BYTE 풀이다.</summary>
    private readonly RawSidPool _pool;
    /// <summary>외부 효과 뒤 다시 읽는188TYPE의 실제 genus 자료다.</summary>
    private readonly IReadOnlyList<OriginalTypeRecord> _types;
    /// <summary>같은 원문540c70 전체 DWORD를 소비할 때 읽는 조회기다.</summary>
    private readonly Func<uint> _localOwner;
    /// <summary>선택된 실제 경제/예약 장치다.</summary>
    private readonly BombActivationHooks _hooks;
    /// <summary>같은10.78 풀·TYPE·현재 소유자와 장치를 빌리며 효과/초기화를 실행하지 않는다.</summary>
    public RawBombActivation(RawSidPool pool, IReadOnlyList<OriginalTypeRecord> types, Func<uint> localOwner, BombActivationHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(types); ArgumentNullException.ThrowIfNull(localOwner); ArgumentNullException.ThrowIfNull(hooks);
        if (pool.Edition != OriginalEdition.Patch1078 || types.Count != 188) throw new ArgumentException("주문 활성화 판본/TYPE 오류");
        _pool = pool; _types = types; _localOwner = localOwner; _hooks = hooks;
    }
    /// <summary>어댑터가 다른 Session의 모듈을 섞지 않도록 실제 풀을 확인한다.</summary>
    public RawSidPool Pool => _pool;
    /// <summary>선택된 하위 누락을 빈 성공으로 바꾸지 않는다.</summary>
    private static T Need<T>(T? hook) where T : Delegate => hook ?? throw new InvalidOperationException("주문 활성화 실제 하위 미연결");
    /// <summary>패킷 부모 WORD가 살아 있으면 원격 비용 뒤 현재 TYPE를 재조회하고 확보 성공 때만 예약한다.</summary>
    public void Receive(ReadOnlySpan<byte> packet)
    {
        if (packet.Length < 6) throw new ArgumentException("주문 활성화 패킷 길이 부족", nameof(packet));
        int parent = BinaryPrimitives.ReadUInt16LittleEndian(packet[4..]);
        if ((_pool.Slot(parent)[11] & 3) != 0) return;
        uint owner = _pool.Slot(parent)[34];
        if (owner != _localOwner())
        {
            int cost = Need(_hooks.Cost)(_pool.Slot(parent)[10]);
            int negative = unchecked(-cost);
            Need(_hooks.Subtract)(owner, (float)negative);
        }
        int type = _pool.Slot(parent)[10];
        if (type >= _types.Count) throw new ArgumentOutOfRangeException(nameof(parent), "주문 활성화 현재TYPE 범위");
        if ((_types[type].Flags2 & 0x100) == 0) Need(_hooks.Assertion)(0x206);
        if (Need(_hooks.Allocate)(40)) Need(_hooks.Construct)(0, parent, .1f);
    }
}
