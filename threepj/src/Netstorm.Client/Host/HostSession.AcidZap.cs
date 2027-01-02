// 고정 0x61 애시드 포획 수신을 같은 실제 풀/TYPE/제외 TYPE에 연결한다.
using Netstorm.Core.Original;
// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 HostSession 형식이 있다.
namespace Netstorm.Client.Host;

// 0x61 장치 수명이다. 2026-12-02 H-1f1b21b2에서 추가됐다.
public sealed partial class HostSession
{
    /// <summary>같은 현재 풀/TYPE로 만든 실제 애시드 수신 본체다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    private RawAcidZap? _worldAcidZap;

    /// <summary>실제 소리/분해/가상 삭제가 준비된 뒤 수신용 장치를 한 번 연결한다.</summary>
    /// <param name="types">현재 188 TYPE 표다.</param>
    /// <param name="state">현재 제외 TYPE다.</param>
    /// <param name="header">선언 길이/프로토콜/메시지다.</param>
    /// <param name="hooks">같은 세션의 실제 하위 효과다.</param>
    public void BuildAcidZapWorldDevices(IReadOnlyList<OriginalTypeRecord> types, AcidZapState state, FormPacketHeader header, AcidZapHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(types); ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(hooks);
        if (_playerRecordsReleased) throw new ObjectDisposedException(nameof(HostSession), "애시드 장치 설치의 Player 뷰가 반납됨");
        if (_worldAcidZap is not null) throw new InvalidOperationException("애시드 수신 장치 중복 연결");
        _worldAcidZap = new RawAcidZap(Pool, types, state, header, hooks);
    }

    /// <summary>같은 실제 본체로 고정 0x61 수신을 실행한다.</summary>
    public void ReceiveWorldAcidZap(uint sender, uint flags, ReadOnlyMemory<byte> packet)
    {
        if (_playerRecordsReleased) throw new ObjectDisposedException(nameof(HostSession), "애시드 수신의 Player 뷰가 반납됨");
        RawAcidZap body = _worldAcidZap ?? throw new InvalidOperationException("애시드 수신 장치 미연결");
        body.Receive(sender, flags, packet.Span);
    }

    /// <summary>같은 Session의 내용물 자식보다 먼저 음향 연결을 반납한다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    private void ReleaseAcidZapWorld() => _worldAcidZap = null;
}
