// 고정 0x40 운반체 이동 수신을 같은 실제 풀/TYPE/fort에 연결한다.
using Netstorm.Core.Original;
namespace Netstorm.Client.Host;

// 0x40 장치 수명이다. 2026-12-02 H-1f1b21b2에서 추가됐다.
public sealed partial class HostSession
{
    /// <summary>같은 현재 풀/TYPE로 만든 실제 이동 본체다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    private RawCarrierMove? _worldCarrierMove;
    /// <summary>같은 현재 요청 헤더다. 송신 효과가 변경할 수 있다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    private CarrierMoveState? _worldCarrierMoveState;

    /// <summary>실제 선택/경로/후보/전송이 준비된 뒤 수신용 장치를 한 번 연결한다.</summary>
    public void BuildCarrierMoveWorldDevices(IReadOnlyList<OriginalTypeRecord> types, CarrierMoveState state, CarrierMoveHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(types); ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(hooks);
        if (_playerRecordsReleased) throw new ObjectDisposedException(nameof(HostSession), "이동 장치 설치의 Player 뷰가 반납됨");
        if (_worldCarrierMove is not null) throw new InvalidOperationException("이동 수신 장치 중복 연결");
        _worldCarrierMove = new RawCarrierMove(Pool, types, () => OwnerMode.Fort, state, hooks);
        _worldCarrierMoveState = state;
    }

    /// <summary>같은 실제 본체로 고정 0x40 수신을 실행한다.</summary>
    public void ReceiveWorldCarrierMove(uint sender, ReadOnlyMemory<byte> packet)
    {
        if (_playerRecordsReleased) throw new ObjectDisposedException(nameof(HostSession), "이동 수신의 Player 뷰가 반납됨");
        RawCarrierMove body = _worldCarrierMove ?? throw new InvalidOperationException("이동 수신 장치 미연결");
        body.Receive(sender, packet.Span);
    }

    /// <summary>같은 실제 본체로 이동을 요청한다.</summary>
    public void RequestWorldCarrierMove(int parent, RawPathPoint destination, uint sacrifice)
    {
        if (_playerRecordsReleased) throw new ObjectDisposedException(nameof(HostSession), "이동 요청의 Player 뷰가 반납됨");
        RawCarrierMove body = _worldCarrierMove ?? throw new InvalidOperationException("이동 수신 장치 미연결");
        body.Request(new Sid(unchecked((ushort)parent)), destination, sacrifice);
    }

    /// <summary>같은 Session의 내용물 자식보다 먼저 이동 연결을 반납한다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    private void ReleaseCarrierMoveWorld() { _worldCarrierMove = null; _worldCarrierMoveState = null; }
}
