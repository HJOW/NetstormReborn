// 회수 요청 44c420·일반 삭제 송신 4437c0·54h 수신 4436f0의 순서를 보존한다.
using System.Buffers.Binary;

// 원본 게임의 규칙과 상태를 옮긴 코드의 네임스페이스다. 이 파일에는 SalvageCommandState, SalvageCommandHooks, RawSalvageCommand 형식이 있다.
namespace Netstorm.Core.Original;

// 회수 명령 모듈을 담는 네임스페이스다. 2026-12-02 H-1f1b21b2에서 추가됐다.

// 현재 미션/Player/제단 전역은 복제하지 않고 같은 저장소를 계속 참조한다. 2026-12-02 H-1f1b21b2에서 추가됐다.
public sealed class SalvageCommandState
{
    /// <summary>540c70의 전체 DWORD 로컬 번호다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    public Func<uint>? LocalOwner { get; set; }
    /// <summary>595078의 현재 회수 금지 값이다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    public Func<int>? DenySalvage { get; set; }
    /// <summary>5e4794의 비용 일치 진단이다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    public RawCheckingFlag? Checking { get; set; }
    /// <summary>594fa4가 비영이면 서버의 소유자 비교를 생략한다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    public Func<bool>? Mission { get; set; }
    /// <summary>540bc4의 현재 서버 권한이며 진단 뒤 다시 읽는다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    public Func<bool>? Boss { get; set; }
    /// <summary>5412e8의 현재 제단 타입이다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    public Func<uint>? AltarType { get; set; }
    /// <summary>5412ec의 현재 다이스 타입이다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    public Func<uint>? DaisType { get; set; }
    /// <summary>5412c0의 회수 금지 예외 종류다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    public Func<uint>? NuggetType { get; set; }
    /// <summary>호출마다 읽는 BYTE/BYTE/WORD 머리다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    public FormPacketHeader Request = new(0x54, 1, 8);
}

// 이미 복원한 세계/환불/전송과 현재 가상 삭제만 연결한다. 2026-12-02 H-1f1b21b2에서 추가됐다.
public sealed class SalvageCommandHooks
{
    /// <summary>448bb0: 제단과 같은 위치의 실제 다이스다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    public Func<Sid, Sid>? DaisAt { get; set; }
    /// <summary>4cf960의 DenySalvage 안내다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    public Action<string>? Tell { get; set; }
    /// <summary>비용 295/서버 권한 563 원본 진단의 행 번호다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    public Action<uint>? Assertion { get; set; }
    /// <summary>4e2dc0(9, 8바이트) 전송 요청이다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    public Action<int, byte[]>? Send { get; set; }
    /// <summary>44c2f0(sid, 현재 owner, 1)의 실제 환불이다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    public Action<Sid, uint, bool>? Refund { get; set; }
    /// <summary>환불 뒤의 현재 VT+10과 보관한 flags를 사용한다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    public Action<Sid, uint>? Destroy { get; set; }
}

// 요청에서 세계를 삭제하지 않고 실제 서버 수신에서 환불과 삭제를 실행한다. 2026-12-02 H-1f1b21b2에서 추가됐다.
public sealed class RawSalvageCommand
{
    /// <summary>같은 10.78 풀/타입/전역을 빌린다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    private readonly RawSidPool _pool;
    /// <summary>비용 진단이 현재 읽는 188개 타입이다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    private readonly IReadOnlyList<OriginalTypeRecord> _types;
    /// <summary>값형 헤더와 실제 전역 참조를 함께 보유한다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    private readonly SalvageCommandState _state;
    /// <summary>도달한 실제 경계만 호출하며 누락은 예외로 거부한다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    private readonly SalvageCommandHooks _hooks;

    /// <summary>같은 10.78 풀/타입/전역을 빌린다.</summary>
    public RawSalvageCommand(RawSidPool pool, IReadOnlyList<OriginalTypeRecord> types, SalvageCommandState state, SalvageCommandHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(types); ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(hooks);
        if (pool.Edition != OriginalEdition.Patch1078 || types.Count != OriginalConstructors.TypeCount)
            throw new ArgumentException("회수 명령의 10.78 풀/타입 계약 오류", nameof(types));
        _pool = pool; _types = types; _state = state; _hooks = hooks;
    }

    /// <summary>44c420: 제단 반복 조회와 현재 회수 금지 조건이다.</summary>
    public void Request(uint number)
    {
        // SID를 따라 회수 요청을 차례로 처리하며 삭제 중인 객체에서 멈춘다.
        while (number != 0)
        {
            if (number >= (uint)_pool.Capacity || number > 65535) throw new ArgumentOutOfRangeException(nameof(number), "회수 요청 SID 물리 범위");
            Sid sid = new((ushort)number);
            if ((_pool.Slot((int)number)[11] & 3u) != 0) return;
            if (_state.Checking is not null && _state.Checking)
            {
                uint altar = (_state.AltarType ?? throw new InvalidOperationException("실제 회수 명령 하위 미연결"))();
                uint dais = (_state.DaisType ?? throw new InvalidOperationException("실제 회수 명령 하위 미연결"))();
                if (altar >= (uint)_types.Count || dais >= (uint)_types.Count) throw new ArgumentOutOfRangeException(nameof(number), "회수 비용 진단 TYPE 범위");
                if (_types[(int)altar].Cost != _types[(int)dais].Cost) Need(_hooks.Assertion)(0x295);
            }
            uint altarType = (_state.AltarType ?? throw new InvalidOperationException("실제 회수 명령 하위 미연결"))();
            if (_pool.Slot((int)number)[10] == altarType) { number = Need(_hooks.DaisAt)(sid).Value; continue; }
            ReadOnlySpan<byte> raw = _pool.Slot((int)number);
            uint kind = raw[10] < 70 ? BinaryPrimitives.ReadUInt16LittleEndian(raw.Slice(18, 2)) : raw[10];
            uint local = (_state.LocalOwner ?? throw new InvalidOperationException("실제 회수 명령 하위 미연결"))();
            int deny = (_state.DenySalvage ?? throw new InvalidOperationException("실제 회수 명령 하위 미연결"))();
            uint nugget = (_state.NuggetType ?? throw new InvalidOperationException("실제 회수 명령 하위 미연결"))();
            if (BinaryPrimitives.ReadUInt32LittleEndian(raw.Slice(34, 4)) == local && deny != 0 && kind != nugget)
            {
                Need(_hooks.Tell)("DenySalvage"); return;
            }
            Send(number, 0x200000u); return;
        }
    }

    /// <summary>4437c0: SID 하위 WORD/flags 상위 WORD를 직렬화한다.</summary>
    public void Send(uint sid, uint flags)
    {
        byte[] packet = [(byte)(_state.Request.Protocol & 0x7f), _state.Request.Message, 0, 0, 0, 0, 0, 0];
        BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(2, 2), _state.Request.Length);
        BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(4, 2), (ushort)sid);
        BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(6, 2), (ushort)(flags >> 16));
        Need(_hooks.Send)(9, packet);
    }

    /// <summary>4436f0: 미션/소유자/권한 뒤 환불과 가상 삭제다.</summary>
    public void Receive(uint sender, ReadOnlySpan<byte> packet)
    {
        if (packet.Length < 8) throw new ArgumentOutOfRangeException(nameof(packet), "회수 54h 패킷 길이 오류");
        Sid sid = new(BinaryPrimitives.ReadUInt16LittleEndian(packet.Slice(4, 2)));
        if (sid.Value == 0 || sid.Value >= (uint)_pool.Capacity || ((_pool.Slot(sid.Value)[11] & 1u) != 0)) return;
        bool mission = (_state.Mission ?? throw new InvalidOperationException("실제 회수 명령 하위 미연결"))();
        if (!mission && _pool.Slot(sid.Value)[34] != sender) return;
        Func<bool> boss = _state.Boss ?? throw new InvalidOperationException("실제 회수 명령 하위 미연결");
        if (!boss()) { Need(_hooks.Assertion)(0x563); if (!boss()) return; }
        uint flags = (uint)BinaryPrimitives.ReadUInt16LittleEndian(packet.Slice(6, 2)) << 16;
        if (_pool.Slot(sid.Value)[10] >= 70 && (flags & 0x200000u) != 0) Need(_hooks.Refund)(sid, _pool.Slot(sid.Value)[34], true);
        Need(_hooks.Destroy)(sid, flags);
    }

    /// <summary>선택된 실제 하위만 요구한다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    private static T Need<T>(T? callback) where T : class => callback ?? throw new InvalidOperationException("실제 회수 명령 하위 미연결");
}
