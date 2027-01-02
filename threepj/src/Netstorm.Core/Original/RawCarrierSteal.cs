using System.Buffers.Binary;

// 크리스탈 크랩의 정지·내용물 포획·후처리·수신을 같은 실제 풀과 전역 상태에 연결한다.
namespace Netstorm.Core.Original;

/// <summary>cpppj/src/o/RawCarrierSteal.cpp가 호출 사이에 다시 읽는 현재 전역 묶음이다.</summary>
/// <remarks>2026-12-18 2.261에서 원본의 const 참조 전역(boss·editor·owner·동맹·운반 TYPE·사제 TYPE·정지 카운터)을
/// C# 값/조회 대리자로 보존하려고 추가했다. 실제 세션은 Shared* 조회를 연결하고 독립 원본 대조는 값을 직접 쓴다.</remarks>
public sealed class CarrierStealState
{
    /// <summary>현재 Client 권한을 조회하는 대리자다. 연결하면 Boss 값 대신 사용한다.</summary>
    public Func<bool>? SharedBoss { get; set; }
    /// <summary>독립 대조용 현재 권한 값이다. cpppj 구조체 기본값처럼 기본은 거짓이다.</summary>
    public bool Boss { get; set; }
    /// <summary>현재 편집 모드를 조회하는 대리자다. 연결하면 Editor 값 대신 사용한다.</summary>
    public Func<uint>? SharedEditor { get; set; }
    /// <summary>독립 대조용 현재 편집 모드 값이다.</summary>
    public uint Editor { get; set; }
    /// <summary>현재 로컬 수신 소유자를 조회하는 대리자다. 연결하면 LocalOwner 값 대신 사용한다.</summary>
    public Func<uint>? SharedLocalOwner { get; set; }
    /// <summary>독립 대조용 현재 로컬 수신 소유자 값이다.</summary>
    public uint LocalOwner { get; set; }
    /// <summary>현재 크리스탈 크랩 TYPE을 조회하는 대리자다. 연결하면 CarrierType 값 대신 사용한다.</summary>
    public Func<uint>? SharedCarrierType { get; set; }
    /// <summary>독립 대조용 현재 크리스탈 크랩 TYPE 값이다.</summary>
    public uint CarrierType { get; set; } = 156;
    /// <summary>현재 사제 TYPE을 조회하는 대리자다. 연결하면 PriestType 값 대신 사용한다.</summary>
    public Func<uint>? SharedPriestType { get; set; }
    /// <summary>독립 대조용 현재 사제 TYPE 값이다.</summary>
    public uint PriestType { get; set; } = 158;
    /// <summary>현재 9×9 방향별 동맹표다. 실제 세션은 같은 배열을 빌리고 원본 대조는 81칸 배열을 준비한다.</summary>
    public IReadOnlyList<uint> Alliances { get; set; } = new uint[81];
    /// <summary>현재 포획 명령 헤더(메시지, 프로토콜, 길이)다. cpppj stealHeader의 기본값과 같다.</summary>
    public FormPacketHeader Header { get; set; } = new(0x60, 1, 10);
    /// <summary>모든 크랩이 공유하는 정지 카운터다. 포획 호출마다 signed 나머지 4로 갱신한다.</summary>
    public uint HaltCounter { get; set; }
    /// <summary>현재 권한을 읽는다. 공유 조회가 없으면 독립 값을 돌려준다.</summary>
    public bool ReadBoss() => SharedBoss?.Invoke() ?? Boss;
    /// <summary>현재 편집 모드를 읽는다. 공유 조회가 없으면 독립 값을 돌려준다.</summary>
    public uint ReadEditor() => SharedEditor?.Invoke() ?? Editor;
    /// <summary>현재 로컬 수신 소유자를 읽는다. 공유 조회가 없으면 독립 값을 돌려준다.</summary>
    public uint ReadLocalOwner() => SharedLocalOwner?.Invoke() ?? LocalOwner;
    /// <summary>현재 크리스탈 크랩 TYPE을 읽는다. 공유 조회가 없으면 독립 값을 돌려준다.</summary>
    public uint ReadCarrierType() => SharedCarrierType?.Invoke() ?? CarrierType;
    /// <summary>현재 사제 TYPE을 읽는다. 공유 조회가 없으면 독립 값을 돌려준다.</summary>
    public uint ReadPriestType() => SharedPriestType?.Invoke() ?? PriestType;
}

/// <summary>크리스탈 크랩 본체가 도달한 위치에서만 요구하는 실제 하위 효과다.</summary>
/// <remarks>2026-12-18 2.261에서 cpppj/src/o/RawCarrierSteal.h의 CarrierStealHooks를 직역해 추가했다.
/// 함수 묶음은 복사하고 현재 전역은 CarrierStealState를 공유한다.</remarks>
public sealed class CarrierStealHooks
{
    /// <summary>찾은 운반체가 없을 때 공통 Carrier 정지를 실행한다.</summary>
    public Func<int, uint>? CommonHalt { get; set; }
    /// <summary>0x492 정기 객체의 실제 할당 성공 여부다.</summary>
    public Func<bool>? AllocateRegular { get; set; }
    /// <summary>확보한 정기 객체를 현재 부모·사건·지연에 연결한다.</summary>
    public Action<int, uint, float>? Regular { get; set; }
    /// <summary>현재 가상 +0xCC 운반체 검사를 실행한다.</summary>
    public Action<int>? Check { get; set; }
    /// <summary>같은 풀의 피해 가능 객체 공통 후처리를 실행한다.</summary>
    public Action<int, uint>? DamageablePostPop { get; set; }
    /// <summary>현재 mask·종류·순번으로 내용물을 조회한다.</summary>
    public Func<int, uint, uint, uint, int>? Find { get; set; }
    /// <summary>현재 가상 +0x48(flags 0)로 내용물을 분리한다.</summary>
    public Action<int, uint>? Detach { get; set; }
    /// <summary>현재 가상 +0x50(parent, flags)으로 내용물을 부착한다.</summary>
    public Action<int, int, uint>? Attach { get; set; }
    /// <summary>새 부모의 0x491 내용물 미리보기를 예약한다.</summary>
    public Action<int>? Preview { get; set; }
    /// <summary>전역 이름·반복·음량·좌우·우선순위·한도로 소리를 재생한다.</summary>
    public Action<string, uint, uint, uint, uint, uint>? Sound { get; set; }
    /// <summary>로컬 수신을 마친 명령 바이트를 송신한다.</summary>
    public Action<ReadOnlyMemory<byte>>? Broadcast { get; set; }
    /// <summary>현재 TYPE의 이동 프로세스 종류를 조회한다.</summary>
    public Func<uint, uint>? MovementType { get; set; }
    /// <summary>기증자 부모에서 현재 이동 종류의 Form을 제거한다.</summary>
    public Action<int, uint>? RemoveMovement { get; set; }
    /// <summary>포획한 내용물 TYPE에 0x8000 비트가 있으면 현재 부모의 귀환을 요청한다.</summary>
    public Action<int>? GoHome { get; set; }
    /// <summary>외부 묶음 교체로 이미 선택한 함수가 바뀌지 않도록 얕은 복사한다.</summary>
    internal CarrierStealHooks Copy() => (CarrierStealHooks)MemberwiseClone();
}

/// <summary>cpppj/src/o/RawCarrierSteal.cpp의 10.78 크랩 정지·포획·후처리·수신 본체다.</summary>
/// <remarks>2026-12-18 2.261에서 2.257/2.259의 부분 이식(후처리·위험 다리 판정)을 하나의 실제 원본 본체로 합쳐
/// Halt·Try·Receive·PostPop 전체를 1,105행 원본 fixture와 대조할 수 있게 추가했다.</remarks>
public sealed class RawCarrierSteal
{
    /// <summary>현재 슬롯을 읽고 쓰는 같은 10.78 50BYTE 풀이다.</summary>
    private readonly RawSidPool _pool;
    /// <summary>내용물 후보의 네 단계 공간을 조회하는 같은 해시다.</summary>
    private readonly RawSquidHash _hash;
    /// <summary>현재 발자국·genus 표다. 내용물 TYPE 범위도 이 표로 확인한다.</summary>
    private readonly IReadOnlyList<OriginalTypeRecord> _types;
    /// <summary>효과 뒤 현재 전역 값을 다시 읽는 공유 상태다.</summary>
    private readonly CarrierStealState _state;
    /// <summary>구성 때 복사한 선택 하위 효과다.</summary>
    private readonly CarrierStealHooks _hooks;

    /// <summary>PATCH 10.78 풀·공간·TYPE·전역 상태와 선택 효과를 빌리며 게임 효과를 실행하지 않는다.</summary>
    /// <param name="pool">크랩·기증자·내용물을 담는 같은 실제 풀이다.</param>
    /// <param name="hash">현재 내용물 후보를 찾는 같은 해시다.</param>
    /// <param name="types">188개 PATCH TYPE 표다.</param>
    /// <param name="state">호출 사이에 다시 읽을 현재 전역 상태다.</param>
    /// <param name="hooks">도달한 위치에서 요구할 실제 효과다.</param>
    public RawCarrierSteal(RawSidPool pool, RawSquidHash hash, IReadOnlyList<OriginalTypeRecord> types, CarrierStealState state, CarrierStealHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool);
        ArgumentNullException.ThrowIfNull(hash);
        ArgumentNullException.ThrowIfNull(types);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(hooks);
        if (pool.Edition != OriginalEdition.Patch1078 || types.Count != 188 || state.Alliances.Count != 81)
            throw new ArgumentException("크리스탈 크랩 포획 판본/현재표 오류");
        _pool = pool;
        _hash = hash;
        _types = types;
        _state = state;
        _hooks = hooks.Copy();
    }

    /// <summary>크랩 본체와 공통 후처리·분배가 같은 풀을 사용하는지 확인한다.</summary>
    public RawSidPool Pool => _pool;

    /// <summary>선택된 하위 효과가 없으면 앞선 효과를 되돌리지 않고 현재 위치에서 실패한다.</summary>
    private static T Need<T>(T? hook) where T : Delegate =>
        hook ?? throw new InvalidOperationException("크리스탈 크랩 포획의 실제 하위 장치 미연결");

    /// <summary>현재 슬롯의 가상표가 두 크랩 후처리 표 중 하나인지 확인한다.</summary>
    /// <param name="parent">검사할 부모 번호다.</param>
    /// <returns>0x503f20 또는 0x503ff0이면 참이다.</returns>
    public bool Handles(int parent)
    {
        uint table = BinaryPrimitives.ReadUInt32LittleEndian(_pool.Slot(parent));
        return table is 0x503f20 or 0x503ff0;
    }

    /// <summary>최초 0x492 예약과 비보스 운반체 검사 뒤 공통 피해 장부를 한 번 실행한다.</summary>
    /// <param name="parent">처리할 크랩·예약 운반체 부모 번호다.</param>
    /// <param name="flags">Pop 호출 플래그다. 비트0이 최초 Pop이다.</param>
    public void PostPop(int parent, uint flags)
    {
        // 최초 Pop이고 아직 내용물이 없을 때만 0x492 정기를 예약한다.
        if ((_pool.Slot(parent)[40] & 9) == 0 && (flags & 1) != 0 && Need(_hooks.AllocateRegular)())
            Need(_hooks.Regular)(parent, 0x492, 1f);
        // 비최초 Pop과 비보스일 때만 현재 운반체 검사를 먼저 실행한다.
        if ((flags & 1) == 0 && !_state.ReadBoss())
            Need(_hooks.Check)(parent);
        Need(_hooks.DamageablePostPop)(parent, flags);
    }

    /// <summary>공유 signed 나머지 4를 갱신하고 0이면 포획, 아니면 공통 정지를 실행한다.</summary>
    /// <param name="parent">정지할 현재 크랩 부모 번호다.</param>
    /// <returns>포획 또는 공통 정지의 원본 반환 값이다.</returns>
    public uint Halt(int parent)
    {
        // 원본 inc/bit_cast 뒤 signed %4의 결과를 unsigned로 보존한다.
        _state.HaltCounter = unchecked((uint)(unchecked((int)(_state.HaltCounter + 1u)) % 4));
        return _state.HaltCounter == 0 ? Try(parent) : Need(_hooks.CommonHalt)(parent);
    }

    /// <summary>8BYTE 이상 명령에서 현재 내용물을 분리·부착·미리보기하고 음향을 실행한다.</summary>
    /// <param name="owner">현재 로컬 소유자다. 원본처럼 이 본체는 인자를 사용하지 않는다.</param>
    /// <param name="flags">현재 호출 플래그다. 원본처럼 이 본체는 인자를 사용하지 않는다.</param>
    /// <param name="packet">부모·내용물 SID를 담은 현재 명령 바이트다. 효과가 같은 배열을 바꾸면 다음 단계에서 다시 읽는다.</param>
    public void Receive(uint owner, uint flags, ReadOnlyMemory<byte> packet)
    {
        _ = owner;
        _ = flags;
        if (packet.Length < 8) throw new ArgumentException("크리스탈 크랩 포획 명령 길이 오류", nameof(packet));
        int content = (int)Read(packet.Span, 6, 2);
        // 내용물과 부모 슬롯이 free이면 어떤 효과도 실행하지 않는다.
        if ((_pool.Slot(content)[11] & 1) != 0 || (_pool.Slot((int)Read(packet.Span, 4, 2))[11] & 1) != 0) return;
        Need(_hooks.Detach)(content, 0);
        Need(_hooks.Attach)(content, (int)Read(packet.Span, 4, 2), 0);
        Need(_hooks.Preview)((int)Read(packet.Span, 4, 2));
        Need(_hooks.Sound)("crabSteal.wav", 0, 0, 0, 1, 0);
    }

    /// <summary>현재 위치의 적대 운반체 내용물을 찾아 로컬 수신·송신·이동 제거 뒤 포획 결과를 반환한다.</summary>
    /// <param name="parent">내용물을 찾을 크리스탈 크랩 부모 번호다.</param>
    /// <returns>포획하면 12, 포획하지 못하면 10이다.</returns>
    public uint Try(int parent)
    {
        // 권한이 없으면 현재 내용물 조회조차 실행하지 않는다.
        if (!_state.ReadBoss()) return 10;
        if (Need(_hooks.Find)(parent, 0x20, 0, 0) != 0) return 10;
        if (_state.ReadEditor() != 0) return 10;
        ReadOnlySpan<byte> raw = _pool.Slot(parent);
        int x = Cell(BitConverter.UInt32BitsToSingle(Read(raw, 14, 4)));
        int y = Cell(BitConverter.UInt32BitsToSingle(Read(raw, 18, 4)));
        var finder = new RawSquidFinder(_pool, _hash, _types);
        // 원본 finder의 현재 체인 순서로 후보를 검사하고 성공하면 다음 후보를 읽지 않는다.
        for (int candidate = finder.Begin(new SquidSearchArea(x, y, x, y)); candidate != 0; candidate = finder.Next())
        {
            uint donorType = _pool.Slot(candidate)[10];
            if (donorType >= (uint)_types.Count) throw new ArgumentOutOfRangeException(nameof(parent), "포획 현재 기증자TYPE 오류");
            if ((_types[(int)donorType].Flags2 & 0x210000u) == 0) continue;
            byte first = _pool.Slot(candidate)[34];
            byte second = _pool.Slot(parent)[34];
            if (first >= 9 || second >= 9) throw new ArgumentOutOfRangeException(nameof(parent), "포획 현재 동맹owner 오류");
            if (_state.Alliances[first * 9 + second] != 0 || donorType == _state.ReadCarrierType()) continue;
            int content = Need(_hooks.Find)(candidate, 0x20, 0, 0);
            if (content == 0) continue;
            ReadOnlySpan<byte> contained = _pool.Slot(content);
            if (Read(contained, 18, 2) == _state.ReadPriestType() && (contained[12] & 0x7f) == _pool.Slot(parent)[34]) continue;
            byte[] packet = new byte[10];
            FormPacketHeader header = _state.Header;
            packet[0] = (byte)(header.Protocol & 0x7f);
            packet[1] = header.Message;
            Put(packet, 2, header.Length, 2);
            Put(packet, 4, (uint)parent, 2);
            Put(packet, 6, (uint)content, 2);
            Put(packet, 8, (uint)candidate, 2);
            Receive(_state.ReadLocalOwner(), 0, packet);
            Need(_hooks.Broadcast)(packet);
            uint movement = Need(_hooks.MovementType)(_pool.Slot(candidate)[10]);
            Need(_hooks.RemoveMovement)(candidate, movement);
            uint kind = Read(_pool.Slot(content), 18, 2);
            if (kind >= (uint)_types.Count) throw new ArgumentOutOfRangeException(nameof(parent), "포획 뒤 현재 내용물TYPE 오류");
            if ((_types[(int)kind].Flags2 & 0x8000u) != 0) Need(_hooks.GoHome)(parent);
            return 12;
        }
        return 10;
    }

    /// <summary>비정렬 WORD/DWORD를 원본 폭만큼 낮은 바이트부터 읽는다.</summary>
    private static uint Read(ReadOnlySpan<byte> raw, int offset, int width = 4)
    {
        uint value = 0;
        // 지정 폭만 조합하고 인접 바이트는 섞지 않는다.
        for (int index = 0; index < width; ++index) value |= (uint)raw[offset + index] << (8 * index);
        return value;
    }

    /// <summary>지정 WORD의 낮은 바이트를 기록한다.</summary>
    private static void Put(Span<byte> raw, int offset, uint value, int width)
    {
        // 지정 폭만 낮은 바이트부터 쓴다.
        for (int index = 0; index < width; ++index) raw[offset + index] = (byte)(value >> (8 * index));
    }

    /// <summary>원본 4202f0의 41d770 signed64 절삭과 하위 signed32를 보존한다.</summary>
    private static int Cell(float value)
    {
        if (!float.IsFinite(value) || Math.Abs((double)value) >= 9223372036854775808.0) return 0;
        return unchecked((int)(uint)(long)value);
    }
}
