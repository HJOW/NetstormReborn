// 고정 0x54 회수 수신을 같은 실제 풀/TYPE/전역에 연결한다.
using Netstorm.Core.Original;
namespace Netstorm.Client.Host;

// 0x54 장치 수명이다. 2026-12-02 H-1f1b21b2에서 추가됐다.
public sealed partial class HostSession
{
    /// <summary>같은 현재 풀/TYPE/전역으로 만든 실제 회수 본체다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    private RawSalvageCommand? _worldSalvageCommand;

    /// <summary>실제 다이스/안내/송신/환불/삭제가 준비된 뒤 수신용 장치를 한 번 연결한다.</summary>
    public void BuildSalvageCommandWorldDevices(IReadOnlyList<OriginalTypeRecord> types, SalvageCommandState state, SalvageCommandHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(types); ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(hooks);
        if (_playerRecordsReleased) throw new ObjectDisposedException(nameof(HostSession), "회수 장치 설치의 Player 뷰가 반납됨");
        if (_worldSalvageCommand is not null) throw new InvalidOperationException("회수 수신 장치 중복 연결");
        _worldSalvageCommand = new RawSalvageCommand(Pool, types, state, hooks);
    }

    /// <summary>같은 실제 본체로 고정 0x54 수신을 실행한다.</summary>
    public void ReceiveWorldSalvage(uint sender, ReadOnlyMemory<byte> packet)
    {
        if (_playerRecordsReleased) throw new ObjectDisposedException(nameof(HostSession), "회수 수신의 Player 뷰가 반납됨");
        RawSalvageCommand body = _worldSalvageCommand ?? throw new InvalidOperationException("회수 수신 장치 미연결");
        body.Receive(sender, packet.Span);
    }

    /// <summary>같은 실제 본체로 회수를 요청한다.</summary>
    public void RequestWorldSalvage(uint sid)
    {
        if (_playerRecordsReleased) throw new ObjectDisposedException(nameof(HostSession), "회수 요청의 Player 뷰가 반납됨");
        RawSalvageCommand body = _worldSalvageCommand ?? throw new InvalidOperationException("회수 수신 장치 미연결");
        body.Request(sid);
    }

    /// <summary>같은 Session의 내용물 자식보다 먼저 회수 연결을 반납한다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    private void ReleaseSalvageCommandWorld() => _worldSalvageCommand = null;
}
