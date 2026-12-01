using System.Buffers.Binary;

// 실제 서버 건설 요청25BYTE와 수신의 현재 패킷 재조회를 복원한다.
namespace Netstorm.Core.Original;

/// <summary>원문 요청 생성자의 현재 메시지/프로토콜/선언 길이다.</summary>
public sealed class ConstructionCommandHeader
{
    /// <summary>서버 건설 요청 메시지 번호다.</summary>
    public byte Message { get; set; } = 0x3e;
    /// <summary>송신 시 상위 비트만 제거하는 프로토콜 BYTE다.</summary>
    public byte Protocol { get; set; } = 1;
    /// <summary>호출자가 정한 선언 WORD이며 실제 저장 폭25와 구별한다.</summary>
    public ushort Length { get; set; } = 25;
}

/// <summary>서버 수신이 원문 소비 위치에서 읽는 차단·비용·로컬 owner다.</summary>
public sealed class ConstructionCommandState
{
    /// <summary>비영이면 패킷 물리를 읽기 전에 반환하는 독립 DWORD다.</summary>
    public uint Blocked { get; set; }
    /// <summary>비용 선검사를 생략하는 독립 입력이다.</summary>
    public bool ChargeBlocked { get; set; }
    /// <summary>전체 sender DWORD와 비교하는 독립 로컬 번호다.</summary>
    public uint LocalPlayer { get; set; } = 1;
    /// <summary>TYPE 검사 뒤·로컬 sender 비교 전에 읽는 현재 비용 관문이다.</summary>
    public Func<bool>? ChargeBlockedRead { get; set; }
    /// <summary>실제00558e74의 같은 장기 owner를 빌린다.</summary>
    public UIntBox? SharedBlocked { get; set; }
    /// <summary>비용 관문 뒤 현재 로컬 번호를 읽는다.</summary>
    public Func<uint>? SharedLocalPlayer { get; set; }
    /// <summary>패킷 길이보다 먼저 현재 차단 DWORD를 읽는다.</summary>
    public uint CurrentBlocked() => SharedBlocked?.Value ?? Blocked;
    /// <summary>BYTE로 줄이지 않는 현재 로컬 번호다.</summary>
    public uint CurrentLocalPlayer() => SharedLocalPlayer?.Invoke() ?? LocalPlayer;
}

/// <summary>같은 실제 잔액/비용 부족/전체 Request/환불 장치다.</summary>
public sealed record ConstructionCommandHooks
{
    /// <summary>전체 sender 번호의 현재 SP를 조회한다.</summary>
    public Func<uint, float>? Money { get; init; }
    /// <summary>현재 패킷 인자로 비용 부족 처리를 수행한다.</summary>
    public Action<ConstructionConfirmRequest>? Shortfall { get; init; }
    /// <summary>전체 MayPlace/충돌/확정을 시도한다.</summary>
    public Func<ConstructionConfirmRequest, bool>? Request { get; init; }
    /// <summary>실패 뒤 다시 읽은 패킷 인자로 환불/취소한다.</summary>
    public Action<ConstructionConfirmRequest>? Reject { get; init; }
}

/// <summary>원문40a7c0/4433b0의 송신과444af0의 비용 선검사→요청→실패 환불을 복원한다.</summary>
public sealed class RawConstructionCommand
{
    /// <summary>실제 송신 저장 폭이다.</summary>
    private const int CommandBytes = 25;
    /// <summary>직접 수신이 읽는 마지막 품질 BYTE까지의 최소 폭이다.</summary>
    private const int ReadBytes = 17;
    /// <summary>Money 효과 뒤 비용을 다시 읽는 같은 PATCH188개 TYPE 표다.</summary>
    private readonly IReadOnlyList<OriginalTypeRecord> _types;
    /// <summary>준비 시점 사본으로 고정하지 않는 현재 관문이다.</summary>
    private readonly ConstructionCommandState _state;
    /// <summary>생성 시 함수 값으로 복사한 실제 하위 효과다.</summary>
    private readonly ConstructionCommandHooks _hooks;
    /// <summary>PATCH TYPE 물리와 모든 필수 효과를 첫 수신 전에 확인한다.</summary>
    public RawConstructionCommand(IReadOnlyList<OriginalTypeRecord> types, ConstructionCommandState state, ConstructionCommandHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(types); ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(hooks);
        if (types.Count != 188 || hooks.Money is null || hooks.Shortfall is null || hooks.Request is null || hooks.Reject is null) throw new ArgumentException("실제 건설 요청 수신 연결 오류");
        _types = types; _state = state; _hooks = hooks with { };
    }

    /// <summary>원문 필드 순서로25BYTE만 쓰고 호출자 뒤 버퍼를 보존한다.</summary>
    public static int Write(ConstructionLocalMessage message, Span<byte> packet, ConstructionCommandHeader? header = null)
    {
        if (packet.Length < CommandBytes) throw new ArgumentOutOfRangeException(nameof(packet), "건설 요청25BYTE 저장소 부족");
        header ??= new(); packet[0] = (byte)(header.Protocol & 0x7f); packet[1] = header.Message; BinaryPrimitives.WriteUInt16LittleEndian(packet[2..], header.Length); packet[4] = message.Type;
        BinaryPrimitives.WriteSingleLittleEndian(packet[5..], message.X); BinaryPrimitives.WriteSingleLittleEndian(packet[9..], message.Y); BinaryPrimitives.WriteUInt16LittleEndian(packet[13..], message.Argument); packet[15] = message.Direction; packet[16] = message.Quality;
        BinaryPrimitives.WriteUInt32LittleEndian(packet[17..], message.TimeLow); BinaryPrimitives.WriteUInt32LittleEndian(packet[21..], message.TimeHigh); return CommandBytes;
    }

    /// <summary>현재 패킷에서 전체 sender/WORD 인자/BYTE 품질을 읽되 시각8BYTE는 읽지 않는다.</summary>
    private static ConstructionConfirmRequest Read(uint sender, ReadOnlyMemory<byte> packet)
    {
        ReadOnlySpan<byte> raw = packet.Span;
        return new(raw[4], BinaryPrimitives.ReadSingleLittleEndian(raw[5..]), BinaryPrimitives.ReadSingleLittleEndian(raw[9..]), sender, BinaryPrimitives.ReadUInt16LittleEndian(raw[13..]), raw[15], 0, 0, 0, raw[16]);
    }

    /// <summary>NaN은 ordered less에서 부족으로 보지 않으며 하위 효과 뒤에는 현재 패킷을 다시 읽는다.</summary>
    public void Receive(uint sender, ReadOnlyMemory<byte> packet)
    {
        if (_state.CurrentBlocked() != 0) return;
        if (packet.Length < ReadBytes) throw new ArgumentOutOfRangeException(nameof(packet), "건설 요청 수신 본문 부족");
        uint type = packet.Span[4];
        if (type >= _types.Count) throw new ArgumentOutOfRangeException(nameof(packet), "건설 요청 현재 TYPE 범위");
        if (!(_state.ChargeBlockedRead?.Invoke() ?? _state.ChargeBlocked) && sender != _state.CurrentLocalPlayer())
        {
            float money = _hooks.Money!(sender);
            if (money < _types[(int)type].Cost) { _hooks.Shortfall!(Read(sender, packet)); return; }
        }
        if (!_hooks.Request!(Read(sender, packet))) _hooks.Reject!(Read(sender, packet));
    }
}
