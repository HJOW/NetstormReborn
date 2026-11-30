using System.Buffers.Binary;

// 일반 운반체4f 요청·서버 객체→내용물 변환·첫 주문 Discard의 현재 재조회를 복원한다.
namespace Netstorm.Core.Original;

/// <summary>효과 뒤 현재 값으로 다시 읽는 요청 헤더·명령·특정 타입과 제품 방어 스위치다.</summary>
public sealed class CarrierPickupState
{
    /// <summary>40a9a0의 현재 BYTE/BYTE/WORD 요청 헤더다.</summary>
    public FormPacketHeader Request { get; set; } = new(0x4f, 1, 9);
    /// <summary>5429b8의 현재 입력 큐 명령이다.</summary>
    public uint Command { get; set; } = 0x030000b1;
    /// <summary>삭제 후 전역 보충을 생략할 현재 내용물 타입이다.</summary>
    public uint SilentType { get; set; } = 168;
    /// <summary>NB18 제품 방어다. 기본false는 원문을 유지하며 실제 세션만 운반물 보유 중 사제 집기를 거부한다.</summary>
    public bool RefuseHeldPriest { get; set; }
}
/// <summary>선택 위치에서만 요구하는 현재 큰 게임 효과와 장치 경계다.</summary>
public sealed class CarrierPickupHooks
{
    /// <summary>현재 위치의 실제426900 후보이며 두 번째 bool로 프로토콜을 바꾸지 않는다.</summary>
    public Func<int, float, float, (int Sid, bool Found)>? Candidate { get; set; }
    /// <summary>서버9로 실제 요청을 보내며 요청에서 로컬 수신을 대신하지 않는다.</summary>
    public Action<int, ReadOnlyMemory<byte>>? Send { get; set; }
    /// <summary>20c 권한 진단이며 정상 복귀 후 현재 boss를 다시 읽는다.</summary>
    public Action<uint>? Assertion { get; set; }
    /// <summary>오벨리스크의 실제4620c0 보상 객체 변환이다.</summary>
    public Func<int, int>? Reveal { get; set; }
    /// <summary>현재 명령·현재 대상·호출자 패킷의 부모WORD를 실제 큐에 전달한다.</summary>
    public Action<uint, int, int>? Queue { get; set; }
    /// <summary>실제 현재 내용물 검색이며 NB18은mask20·Discard는mask1이다.</summary>
    public Func<int, uint, uint, uint, int>? Find { get; set; }
    /// <summary>원문485e40의 인자 없는 전역 보충 부모다.</summary>
    public Action? AfterDiscard { get; set; }
    /// <summary>같은 실제 내용물 Form 생성·부착이다.</summary>
    public Func<int, uint, uint, uint, uint, uint, int>? Create { get; set; }
    /// <summary>현재 가상+10을flags0으로 호출한다.</summary>
    public Action<int, uint>? Destroy { get; set; }
    /// <summary>현재 종속의 가상+48을flags0으로 호출한다.</summary>
    public Action<int, uint>? Detach { get; set; }
    /// <summary>종속의 현재 가상+50(newContent,0)이다.</summary>
    public Action<int, int, uint>? Attach { get; set; }
    /// <summary>함수 묶음은 값 복사하고 현재 실제 소유자/상태는 공유한다.</summary>
    internal CarrierPickupHooks Copy() => (CarrierPickupHooks)MemberwiseClone();
}
/// <summary>같은 PATCH 풀·TYPE·내용물 전역과 현재 권한/미션을 공유하는 일반 집기 본체다.</summary>
public sealed class RawCarrierPickup
{
    /// <summary>지도 객체와 내용물의 동일50BYTE 물리다.</summary>
    public RawSidPool Pool { get; }
    /// <summary>효과 뒤 현재 BYTE TYPE의 genus를 조회한다.</summary>
    private readonly IReadOnlyList<OriginalTypeRecord> _types;
    /// <summary>서버 종속 이동에 같은 현재 finder 상태를 사용한다.</summary>
    private readonly ContainedFinderState _contained;
    /// <summary>요청/수신의 현재 실제 권한을 읽는다.</summary>
    private readonly Func<bool> _boss;
    /// <summary>Editor와 구별되는 현재 단독 미션 모드다.</summary>
    private readonly Func<bool> _single;
    /// <summary>외부 효과 뒤 현재 명령/헤더/특정 타입을 다시 읽는 동일 상태다.</summary>
    private readonly CarrierPickupState _state;
    /// <summary>선택된 큰 하위의 함수 사본이다.</summary>
    private readonly CarrierPickupHooks _hooks;
    /// <summary>장기 참조만 빌리고 현재 bool을 초기 사본으로 고정하거나 게임 함수를 실행하지 않는다.</summary>
    public RawCarrierPickup(RawSidPool pool, IReadOnlyList<OriginalTypeRecord> types, ContainedFinderState contained, Func<bool> boss, Func<bool> single, CarrierPickupState state, CarrierPickupHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(types); ArgumentNullException.ThrowIfNull(contained); ArgumentNullException.ThrowIfNull(boss); ArgumentNullException.ThrowIfNull(single); ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(hooks);
        if (pool.Edition != OriginalEdition.Patch1078 || types.Count != 188) throw new ArgumentException("일반 운반체 집기의 판본/TYPE 오류");
        Pool = pool; _types = types; _contained = contained; _boss = boss; _single = single; _state = state; _hooks = hooks.Copy();
    }
    /// <summary>선택된 실제 경계 누락을 빈 동작으로 바꾸지 않는다.</summary>
    private static T Need<T>(T? hook) where T : Delegate => hook ?? throw new InvalidOperationException("일반 운반체 집기의 실제 하위 미연결");
    /// <summary>현재 BYTE 타입의 물리 범위를 확인하고 현재 genus를 읽는다.</summary>
    private uint Genus(int sid) { uint type = Pool.Slot(sid)[10]; return type < _types.Count ? _types[(int)type].Flags2 : throw new ArgumentOutOfRangeException(nameof(sid), "집기 현재 TYPE 범위 오류"); }
    /// <summary>NB18 스위치가 켜진 사제 대상에만 실제 운반물mask20 보유를 확인한다.</summary>
    private bool RefusesHeldPriest(int parent, int target) => _state.RefuseHeldPriest && (Genus(target) & 0x200000) != 0 && Need(_hooks.Find)(parent, 0x20, 0, 0) != 0;
    /// <summary>생성 효과가 free/void를 바꿔도 현재 물리BYTE의dead bit2만 바꾼다.</summary>
    private void Dead(int sid, bool value) { Span<byte> raw = Pool.RawSlot(sid); raw[11] = (byte)(value ? raw[11] | 2 : raw[11] & ~2); }
    /// <summary>권한 전 후보를 조회하고 현재 헤더/대상 BYTE로 서버 요청만 송신한다.</summary>
    public void Request(int parent)
    {
        ReadOnlySpan<byte> raw = Pool.Slot(parent); int found = Need(_hooks.Candidate)(parent, BinaryPrimitives.ReadSingleLittleEndian(raw[14..]), BinaryPrimitives.ReadSingleLittleEndian(raw[18..])).Sid;
        if (found == 0 || !_boss()) return;
        if (RefusesHeldPriest(parent, found)) return;
        ReadOnlySpan<byte> target = Pool.Slot(found); if (!_single()) _ = Genus(found); if (!_boss()) return;
        byte[] packet = new byte[9]; packet[0] = (byte)(_state.Request.Protocol & 0x7f); packet[1] = _state.Request.Message; BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(2), _state.Request.Length);
        BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(4), unchecked((ushort)parent)); BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(6), unchecked((ushort)found)); packet[8] = target[10]; Need(_hooks.Send)(9, packet);
    }
    /// <summary>현재 첫mask1 종류는 보관하고 삭제 효과 뒤 현재 특정 타입과 비교해 전역 보충한다.</summary>
    public void Discard(int parent)
    {
        int old = Need(_hooks.Find)(parent, 1, 0, 0); if (old == 0) return;
        uint kind = BinaryPrimitives.ReadUInt16LittleEndian(Pool.Slot(old)[18..]); Need(_hooks.Destroy)(old, 0); if (kind != _state.SilentType) Need(_hooks.AfterDiscard)();
    }
    /// <summary>임시dead로 부모 통지를 억제하고 다음 종속을 먼저 읽어 실제 객체→내용물 변환을 수행한다.</summary>
    public void Receive(uint owner, uint flags, ReadOnlySpan<byte> packet)
    {
        if (packet.Length < 9) throw new ArgumentException("집기 요청 packet 길이 오류", nameof(packet));
        int parent = BinaryPrimitives.ReadUInt16LittleEndian(packet[4..]), target = BinaryPrimitives.ReadUInt16LittleEndian(packet[6..]);
        if (!_boss()) { Need(_hooks.Assertion)(0x20c); if (!_boss()) return; }
        if ((Pool.Slot(target)[11] & 3) != 0 || (Pool.Slot(parent)[11] & 3) != 0 || Pool.Slot(target)[10] != packet[8]) return;
        if (RefusesHeldPriest(parent, target)) return;
        if ((Genus(target) & 0x2000) != 0) target = Need(_hooks.Reveal)(target);
        Need(_hooks.Queue)(_state.Command, target, BinaryPrimitives.ReadUInt16LittleEndian(packet[4..]));
        if ((Genus(target) & 0x2100) != 0) Discard(parent);
        ReadOnlySpan<byte> raw = Pool.Slot(target); uint argument = BinaryPrimitives.ReadUInt16LittleEndian(raw[12..]), kind = raw[10]; Dead(target, true);
        int created = Need(_hooks.Create)(parent, kind, argument, (Genus(target) & 0x100) != 0 ? 1u : 0x20u, 0, 0); Dead(target, false);
        var finder = new RawContainedFinder(Pool, _contained); int current = finder.Begin(target);
        // 다음 후보/next를 먼저 보존해 현재 종속의 Unpop/부모 통지로 순서가 바뀌지 않게 한다.
        while (current != 0) { int saved = current; current = finder.Next(); Need(_hooks.Detach)(saved, 0); Need(_hooks.Attach)(saved, created, 0); }
        Need(_hooks.Destroy)(target, 0);
    }
}
