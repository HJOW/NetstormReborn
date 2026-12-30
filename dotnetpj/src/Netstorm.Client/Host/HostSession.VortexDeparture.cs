// 고정 0x51 신전 상승 수신을 같은 실제 풀/해시/TYPE/섬/리비전에 연결한다.
using Netstorm.Core.Original;
// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 HostSession 형식이 있다.
namespace Netstorm.Client.Host;

// 0x51 장치 수명이다. 2026-12-02 H-1f1b21b2에서 추가됐다.
public sealed partial class HostSession
{
    /// <summary>같은 현재 월드로 만든 실제 상승 본체다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    private RawVortexDeparture? _worldVortexDeparture;

    /// <summary>실제 섬/표면/삭제/음향이 준비된 뒤 수신용 장치를 한 번 연결한다.</summary>
    /// <param name="types">현재 188 TYPE 표다.</param>
    /// <param name="islands">같은 풀/기록의 실제 섬 목록이다.</param>
    /// <param name="hooks">실제 섬/표면/삭제/음향 효과다.</param>
    public void BuildVortexDepartureWorldDevices(IReadOnlyList<OriginalTypeRecord> types, RawIslandRuntime islands, VortexDepartureHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(types); ArgumentNullException.ThrowIfNull(islands); ArgumentNullException.ThrowIfNull(hooks);
        if (_playerRecordsReleased) throw new ObjectDisposedException(nameof(HostSession), "상승 장치 설치의 Player 뷰가 반납됨");
        if (_worldVortexDeparture is not null) throw new InvalidOperationException("상승 수신 장치 중복 연결");
        _worldVortexDeparture = new RawVortexDeparture(Pool, IslandHash, types, World, islands, () => MissionPlayer.BattleOwner, () => Gameplay.Authority.Server, Gameplay.MapRevision, hooks);
    }

    /// <summary>같은 실제 본체로 고정 0x51 수신을 실행한다.</summary>
    public void ReceiveWorldVortexDeparture(int sender, ReadOnlyMemory<byte> packet)
    {
        if (_playerRecordsReleased) throw new ObjectDisposedException(nameof(HostSession), "상승 수신의 Player 뷰가 반납됨");
        // 상승을 명령하지 않은 참가자는 수신이 첫 사용이므로 연결된 게임 장치로 여기서 만든다(2026-12-23 DN 2.400 LAN 확인).
        if (_worldVortexDeparture is null && _vortexWorldHooks is not null) EnsureVortexWorld();
        RawVortexDeparture body = _worldVortexDeparture ?? throw new InvalidOperationException("상승 수신 장치 미연결");
        body.Receive(sender, packet.Span);
    }

    /// <summary>같은 Session의 내용물 자식보다 먼저 상승 연결을 반납한다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    private void ReleaseVortexDepartureWorld() => _worldVortexDeparture = null;
}
