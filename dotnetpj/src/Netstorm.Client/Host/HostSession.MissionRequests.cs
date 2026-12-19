using Netstorm.Net;

// 단일 미션의 서버 채널(9) 요청을 로컬 서버가 다음 프레임에 처리하도록 잇는다.
namespace Netstorm.Client.Host;

/// <summary>단일 미션의 채널9 요청 큐다.</summary>
/// <remarks>
/// cpppj는 미션도 내부 루프백 연결(LocalMissionTransport)로 요청을 보내 서버(같은 Client)가 다음 수신에서 처리한다.
/// DN의 메뉴 미션은 로그인 8단계에서 멈춰 아직 그 연결이 없어 요청이 모두 버려졌다(건설 배치·AI 이동·회수·연구·업그레이드 등).
/// 로그인 자연 진행을 잇기 전까지는 같은 수송의 분배기에 다음 프레임에 넣는 로컬 큐로 대신한다.
/// 2026-12-19 2.287에서 추가했다.
/// </remarks>
public sealed partial class HostSession
{
    /// <summary>원본 서버 채널 번호다.</summary>
    private const int ServerChannel = 9;
    /// <summary>아직 분배하지 않은 로컬 요청 원문이다. 보낸 순서대로 처리한다.</summary>
    private readonly Queue<byte[]> _localMissionRequests = new();

    /// <summary>분배를 기다리는 로컬 요청 수다.</summary>
    public int PendingLocalMissionRequests => _localMissionRequests.Count;

    /// <summary>요청을 실제 연결에 보내고, 상대가 없는 단일 미션의 서버 요청은 다음 프레임의 로컬 분배에 넣는다.</summary>
    /// <param name="target">원본 송신 대상이다. 서버 요청은 9다.</param>
    /// <param name="packet">원문 헤더를 가진 요청 패킷이다. 큐에는 사본을 보관한다.</param>
    /// <returns>실제 송신했거나 로컬 큐에 넣었으면 참이다.</returns>
    public bool SendMissionRequest(int target, Memory<byte> packet)
    {
        if (_campaignTransport is { } transport)
        {
            if (transport.SendMutable(target, packet)) return true;
            if (target == ServerChannel && WorldGlobals.MissionPost)
            {
                _localMissionRequests.Enqueue(packet.ToArray());
                return true;
            }

            return false;
        }

        return Connections.Registry.SendMutableNative(target, packet, Gameplay.PlayerRecords.Records,
            (_surfaceStorage ?? throw new InvalidOperationException("미션 요청의 실제 표면 저장소 없음")).AssertDisplay);
    }

    /// <summary>지금까지 쌓인 로컬 요청을 같은 수송의 분배기에 전달한다. 처리 중 생긴 요청은 다음 프레임으로 넘긴다.</summary>
    /// <returns>전달한 요청 수다.</returns>
    public int DeliverLocalMissionRequests()
    {
        if (_localMissionRequests.Count == 0 || _campaignTransport is not { } transport) return 0;
        int count = _localMissionRequests.Count;
        // 이번 프레임 시작에 있던 요청만 처리해 원본의 다음 수신 처리와 같은 지연을 지킨다.
        for (int index = 0; index < count; index++)
        {
            byte[] packet = _localMissionRequests.Dequeue();
            var local = new PacketConnection { Sender = MissionPlayer.BattleOwner };
            _ = transport.Dispatch.Dispatch(local, packet);
        }

        return count;
    }
}
