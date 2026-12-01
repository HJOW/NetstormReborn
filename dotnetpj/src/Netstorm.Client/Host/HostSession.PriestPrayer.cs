// 고정 0x6d 사제 기도 수신을 같은 실제 풀/TYPE/권한에 연결한다.
using Netstorm.Core.Original;
namespace Netstorm.Client.Host;

// 0x6d 장치 수명이다. 2026-12-02 H-1f1b21b2에서 추가됐다.
public sealed partial class HostSession
{
    /// <summary>같은 현재 풀/TYPE로 만든 실제 기도 본체다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    private RawPriestPrayer? _worldPriestPrayer;

    /// <summary>실제 전송/이동/공유예약/의식/내용물이 준비된 뒤 수신용 장치를 한 번 연결한다.</summary>
    public void BuildPriestPrayerWorldDevices(IReadOnlyList<PriestPrayerType> types, PriestPrayerHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(types); ArgumentNullException.ThrowIfNull(hooks);
        if (_playerRecordsReleased) throw new ObjectDisposedException(nameof(HostSession), "기도 장치 설치의 Player 뷰가 반납됨");
        if (_worldPriestPrayer is not null) throw new InvalidOperationException("기도 수신 장치 중복 연결");
        _worldPriestPrayer = new RawPriestPrayer(Pool, types, () => Gameplay.Authority.Boss, hooks);
    }

    /// <summary>같은 실제 본체로 고정 0x6d 수신을 실행한다.</summary>
    public void ReceiveWorldPriestPrayer(ReadOnlyMemory<byte> packet)
    {
        if (_playerRecordsReleased) throw new ObjectDisposedException(nameof(HostSession), "기도 수신의 Player 뷰가 반납됨");
        RawPriestPrayer body = _worldPriestPrayer ?? throw new InvalidOperationException("기도 수신 장치 미연결");
        body.Receive(packet.ToArray());
    }

    /// <summary>같은 실제 본체로 기도 명령을 실행한다.</summary>
    public uint CommandWorldPriestPrayer(int parent, uint code, uint parameter)
    {
        if (_playerRecordsReleased) throw new ObjectDisposedException(nameof(HostSession), "기도 명령의 Player 뷰가 반납됨");
        RawPriestPrayer body = _worldPriestPrayer ?? throw new InvalidOperationException("기도 수신 장치 미연결");
        return body.Command(parent, code, parameter);
    }

    /// <summary>같은 Session의 내용물 자식보다 먼저 기도 연결을 반납한다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    private void ReleasePriestPrayerWorld() => _worldPriestPrayer = null;
}
