using System.Buffers.Binary;

// 실제41e6a0의 시전 시간 비교·대상 패킷·재진입/해제 순서를 복원한다.
namespace Netstorm.Core.Original;

/// <summary>같은 TYPE의 첫 A 프레임과 signed 시전 시간이다.</summary>
/// <param name="FirstFrame">TYPE+130의 첫 프레임이다.</param>
/// <param name="CastTime">TYPE+1b8의 signed 시전 시간이다.</param>
public readonly record struct BombRegularType(int FirstFrame, int CastTime);

/// <summary>효과 뒤 현재 권한/소유자/패킷 헤더를 다시 읽는 원문 전역이다.</summary>
public sealed class BombRegularState
{
    /// <summary>독립 입력의 비영 Boss DWORD다.</summary>
    public uint Boss { get; set; }
    /// <summary>독립 입력의 전체 Player 소유자 DWORD다.</summary>
    public uint LocalOwner { get; set; } = 1;
    /// <summary>현재5f 메시지의 가변 헤더다.</summary>
    public FormPacketHeader Effect { get; set; } = new(0x5f, 1, 10);
    /// <summary>Native의 같은 실제 권한을 소비 위치에서 조회한다.</summary>
    public Func<bool>? CurrentBoss { get; init; }
    /// <summary>배포 뒤 현재 전체 소유자를 조회한다.</summary>
    public Func<uint>? CurrentLocalOwner { get; init; }
    /// <summary>현재 권한을 읽으며 독립 입력의 비영 의미도 유지한다.</summary>
    public bool ReadBoss() => CurrentBoss?.Invoke() ?? Boss != 0;
    /// <summary>현재 선택한 소유자 조회기를 호출 종료까지 보유한다.</summary>
    public uint ReadLocalOwner() { var read = CurrentLocalOwner; return read is null ? LocalOwner : read(); }
}

/// <summary>방금 확보한 실제100DWORD 배열에 원문 대상 순서를 쓴다.</summary>
public delegate uint BombRegularTargets(int parent, Span<uint> targets);

/// <summary>순수 Regular가 선택한 실제 통지·프레임·대상/송수신·메모리 경계다.</summary>
public sealed class BombRegularHooks
{
    /// <summary>현재 QA에6/casttime*2를 전달하는 실제 통지다.</summary>
    public Action<int, uint, uint>? Notice { get; set; }
    /// <summary>현재 first/0의 실제 프레임 설정이다.</summary>
    public Action<int, uint, uint>? Frame { get; set; }
    /// <summary>반복 중 실제1/0 프레임 애니메이션이다.</summary>
    public Action<int, uint, uint>? Animate { get; set; }
    /// <summary>new400의 실제 성공 여부다.</summary>
    public Func<uint, bool>? Allocate { get; set; }
    /// <summary>현재 대상 검색이며100개를 넘는 반환은 거부한다.</summary>
    public BombRegularTargets? Targets { get; set; }
    /// <summary>210BYTE 가변 버퍼를 실제 배포하며 변경도 허용한다.</summary>
    public Action<Memory<byte>>? Broadcast { get; set; }
    /// <summary>배포 뒤 현재 owner/0/같은 패킷을 받는 실제 로컬 수신이다.</summary>
    public Action<uint, uint, ReadOnlyMemory<byte>>? Receive { get; set; }
    /// <summary>확보된400BYTE 대상 배열의 실제 반납이다.</summary>
    public Action<uint>? Release { get; set; }
    /// <summary>Native는 방금 확보한 실제100DWORD를 반환한다. 독립 입력만 지역 배열을 쓴다.</summary>
    public Func<Memory<uint>>? TargetBuffer { get; set; }
}

/// <summary>RawBombRegular.cpp의 count0 초기화→권한/시간→배포/로컬 수신→상태 캡처/해제 본체다.</summary>
public sealed class RawBombRegular
{
    /// <summary>원문 new400의 DWORD100개다.</summary>
    private const int TargetCount = 100;
    /// <summary>원문 스택 패킷의 전체 BYTE 수다.</summary>
    private const int PacketSize = 210;
    /// <summary>같은 실제 주문 부모의50BYTE 풀이다.</summary>
    private readonly RawSidPool _pool;
    /// <summary>독립 입력만 빌리는188TYPE 표다.</summary>
    private readonly IReadOnlyList<BombRegularType>? _types;
    /// <summary>Native의 실제 현재 TYPE 조회기다.</summary>
    private readonly Func<uint, BombRegularType>? _currentType;
    /// <summary>같은 현재 권한/소유자/헤더 owner다.</summary>
    private readonly BombRegularState _state;
    /// <summary>도달한 큰 하위만 요구하는 실제 효과다.</summary>
    private readonly BombRegularHooks _hooks;

    /// <summary>독립10.78 풀과188TYPE/현재 전역을 같은 수명으로 빌린다.</summary>
    public RawBombRegular(RawSidPool pool, IReadOnlyList<BombRegularType> types, BombRegularState state, BombRegularHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(types); ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(hooks);
        if (pool.Edition != OriginalEdition.Patch1078 || types.Count != 188) throw new ArgumentException("Bomb Regular 판본/TYPE 오류");
        _pool = pool; _types = types; _state = state; _hooks = hooks;
    }
    /// <summary>Native는 미사용 TYPE 사본 없이 같은 실제 현재 reader만 보유한다.</summary>
    public RawBombRegular(RawSidPool pool, BombRegularState state, BombRegularHooks hooks, Func<uint, BombRegularType> currentType)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(hooks); ArgumentNullException.ThrowIfNull(currentType);
        if (pool.Edition != OriginalEdition.Patch1078) throw new ArgumentException("Bomb Native 판본/실제 현재 TYPE reader 계약");
        _pool = pool; _state = state; _hooks = hooks; _currentType = currentType;
    }
    /// <summary>연결 어댑터가 같은 실제 풀인지 확인한다.</summary>
    public RawSidPool Pool => _pool;
    /// <summary>선택된 하위 누락을 빈 성공으로 바꾸지 않는다.</summary>
    private static T Need<T>(T? hook) where T : Delegate => hook ?? throw new InvalidOperationException("Bomb Regular 실제 하위 미연결");
    /// <summary>효과 뒤 현재 raw TYPE와 현재 reader를 다시 읽는다.</summary>
    private BombRegularType Type(int parent)
    {
        uint type = _pool.Slot(parent)[10]; var read = _currentType;
        if (type >= (uint)(read is null ? _types!.Count : 188)) throw new ArgumentOutOfRangeException(nameof(parent), "Bomb Regular 현재TYPE 범위");
        return read is null ? _types![(int)type] : read(type);
    }
    /// <summary>event는 원문 기본 반환처럼 읽지 않으며 시전 임계는 signed count 곱의 float 저장 뒤 비교한다.</summary>
    public float Handle(int parent, uint @event, uint count, float payload)
    {
        if (count == 0)
        {
            uint carrier = BinaryPrimitives.ReadUInt16LittleEndian(_pool.Slot(parent)[12..]);
            if (carrier != 0) Need(_hooks.Notice)((int)carrier, 6, unchecked((uint)Type(parent).CastTime * 2u));
            Need(_hooks.Frame)(parent, unchecked((uint)Type(parent).FirstFrame), 0);
        }
        else Need(_hooks.Animate)(parent, 1, 0);
        if (!_state.ReadBoss()) return payload;
        float elapsed = (float)((double)unchecked((int)count) * payload);
        if (!((double)Type(parent).CastTime < elapsed)) return payload;
        if (!Need(_hooks.Allocate)(400)) throw new OutOfMemoryException("Bomb Regular 실제 대상400BYTE 확보 실패");
        try
        {
            byte[] packet = new byte[PacketSize];
            var buffer = _hooks.TargetBuffer; Memory<uint> targets = buffer is null ? new uint[TargetCount] : buffer();
            if (targets.Length != TargetCount) throw new InvalidOperationException("Bomb Regular 실제 확보 대상 배열 크기 오류");
            uint targetCount = Need(_hooks.Targets)(parent, targets.Span);
            if (targetCount > TargetCount) throw new ArgumentOutOfRangeException(nameof(targetCount), "Bomb Regular 대상100개 초과");
            Array.Fill(packet, (byte)255);
            packet[0] = (byte)(_state.Effect.Protocol & 0x7f); packet[1] = _state.Effect.Message;
            BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(2), Math.Max((ushort)4, _state.Effect.Length));
            BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(4), unchecked((ushort)parent));
            BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(6), targetCount);
            // 실제40ace0처럼 각 대상 DWORD의 낮은 WORD만 현재 순서로 복사한다.
            for (int index = 0; index < targetCount; index++) BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(10 + index * 2), unchecked((ushort)targets.Span[index]));
            Need(_hooks.Broadcast)(packet);
            Need(_hooks.Receive)(_state.ReadLocalOwner(), 0, packet);
        }
        catch { Need(_hooks.Release)(400); throw; }
        bool stopped = (_pool.Slot(parent)[11] & 7) != 0;
        Need(_hooks.Release)(400);
        return stopped ? -1f : 0f;
    }
}
