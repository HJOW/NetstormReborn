// 애시드 145의 11바이트 포획 명령 생성과 48bfe0 로컬/원격 수신을 복원한다.
using System.Buffers.Binary;

// 원본 게임의 규칙과 상태를 옮긴 코드의 네임스페이스다. 이 파일에는 AcidZapState, AcidZapHooks, RawAcidZap 형식이 있다.
namespace Netstorm.Core.Original;

// 애시드 포획 모듈을 담는 네임스페이스다. 2026-12-02 H-1f1b21b2에서 추가됐다.

// 수신 시점마다 읽는 원본 두 TYPE 전역이다. 2026-12-02 H-1f1b21b2에서 추가됐다.
public sealed class AcidZapState
{
    /// <summary>5412e8의 포획 제외 제단이다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    public uint Altar { get; set; } = 164u;
    /// <summary>5412b0의 포획 제외 성장 중 아이스 타워다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    public uint GrowingIceTower { get; set; } = 150u;
    /// <summary>같은 장기 제단 주소다. 있으면 값을 대신 읽는다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    public UIntBox? SharedAltar { get; set; }
    /// <summary>같은 장기 성장형 주소다. 있으면 값을 대신 읽는다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    public UIntBox? SharedGrowingIce { get; set; }
    /// <summary>수신 시점의 같은 현재 제단 번호다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    public uint AltarType() => SharedAltar is not null ? SharedAltar.Value : Altar;
    /// <summary>수신 효과 전의 현재 성장형 번호다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    public uint GrowingIceType() => SharedGrowingIce is not null ? SharedGrowingIce.Value : GrowingIceTower;
}

// 실제 소리/캡처18/가상 삭제는 같은 월드에 연결한다. 2026-12-02 H-1f1b21b2에서 추가됐다.
public sealed class AcidZapHooks
{
    /// <summary>4a9d70의 현재 좌표/이름/반복0이다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    public Action<float, float, string, uint>? Sound { get; set; }
    /// <summary>450510은 signed 방향과 현재 패킷 WORD 세 개를 읽는다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    public Action<Sid, Sid, Sid, sbyte>? Dissolve { get; set; }
    /// <summary>현재 대상의 가상10이며 원소유자 플래그를 보존한다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    public Action<Sid, uint>? Destroy { get; set; }
}

// 원본은 송신 owner/flags를 사용하지 않으며 첫 폴의 dead는 제외하지 않는다. 2026-12-02 H-1f1b21b2에서 추가됐다.
public sealed class RawAcidZap
{
    /// <summary>사제 제외 genus다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    private const uint PriestGenus = 0x200000u;
    /// <summary>원본 포획 삭제 플래그다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    private const uint DestroyFlags = 0x400048u;
    /// <summary>처음 읽은 표적과 첫 폴은 효과 중 패킷이 변해도 유지한다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    private readonly RawSidPool _pool;
    /// <summary>현재 대상의 genus를 읽는 실제 메타다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    private readonly IReadOnlyList<OriginalTypeRecord> _types;
    /// <summary>현재 제단/성장 중 아이스 타워의 수신 제외 TYPE다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    private readonly AcidZapState _state;
    /// <summary>선언 길이/프로토콜/메시지는 매 작성마다 다시 읽는다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    private readonly FormPacketHeader _header;
    /// <summary>같은 세션의 실제 하위 효과다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    private readonly AcidZapHooks _hooks;

    /// <summary>같은 10.78 raw/TYPE/현재 전역을 빌린다.</summary>
    /// <param name="pool">같은 실제 풀이다.</param>
    /// <param name="types">현재 188 TYPE 표다.</param>
    /// <param name="state">현재 제외 TYPE다.</param>
    /// <param name="header">선언 길이/프로토콜/메시지다.</param>
    /// <param name="hooks">같은 세션의 실제 하위 효과다.</param>
    public RawAcidZap(RawSidPool pool, IReadOnlyList<OriginalTypeRecord> types, AcidZapState state, FormPacketHeader header, AcidZapHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(types); ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(hooks);
        if (pool.Edition != OriginalEdition.Patch1078 || types.Count != OriginalConstructors.TypeCount || hooks.Sound is null || hooks.Dissolve is null || hooks.Destroy is null)
            throw new ArgumentException("애시드 수신 판본/실제 하위 경계 누락", nameof(hooks));
        _pool = pool; _types = types; _state = state; _header = header; _hooks = hooks;
    }

    /// <summary>wire는 protocol/message 순서이며 등록 표의 message/protocol 저장 순서와 구분한다.</summary>
    public byte[] Build(Sid victim, Sid first, Sid second, sbyte orientation)
    {
        byte[] packet = new byte[11];
        packet[0] = (byte)(_header.Protocol & 0x7f); packet[1] = _header.Message;
        BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(2, 2), _header.Length);
        BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(4, 2), victim.Value);
        BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(6, 2), first.Value);
        BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(8, 2), second.Value);
        packet[10] = unchecked((byte)orientation);
        return packet;
    }

    /// <summary>소리→분해 생성→현재 가상 삭제의 순서다.</summary>
    public void Receive(uint owner, uint flags, ReadOnlySpan<byte> packet)
    {
        _ = owner; _ = flags;
        if (packet.Length < 11) throw new ArgumentOutOfRangeException(nameof(packet), "애시드 포획 명령 길이 오류");
        Sid victim = new(BinaryPrimitives.ReadUInt16LittleEndian(packet.Slice(4, 2)));
        Sid first = new(BinaryPrimitives.ReadUInt16LittleEndian(packet.Slice(6, 2)));
        ReadOnlySpan<byte> raw = _pool.Slot(victim.Value);
        if ((raw[11] & 3) != 0 || (_pool.Slot(first.Value)[11] & 1) != 0 || raw[10] == _state.AltarType() || raw[10] == _state.GrowingIceType()) return;
        if (raw[10] >= _types.Count) throw new ArgumentOutOfRangeException(nameof(packet), "애시드 대상 TYPE 범위");
        if ((_types[raw[10]].Flags2 & PriestGenus) != 0) return;
        _hooks.Sound!(BitConverter.UInt32BitsToSingle(BinaryPrimitives.ReadUInt32LittleEndian(raw.Slice(14, 4))), BitConverter.UInt32BitsToSingle(BinaryPrimitives.ReadUInt32LittleEndian(raw.Slice(18, 4))), "dissolve.wav", 0);
        _hooks.Dissolve!(victim, first, new(BinaryPrimitives.ReadUInt16LittleEndian(packet.Slice(8, 2))), unchecked((sbyte)packet[10]));
        _hooks.Destroy!(victim, (BinaryPrimitives.ReadUInt32LittleEndian(_pool.Slot(first.Value).Slice(34, 4)) << 16) | DestroyFlags);
    }
}
