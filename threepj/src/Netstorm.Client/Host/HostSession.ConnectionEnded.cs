using System.Buffers.Binary;

// cpppj RawCampaignSession::SaveServerFailure·BroadcastConnectionPlayer다. 상대나 서버 연결이 끊겼을 때의 처리다.
namespace Netstorm.Client.Host;

/// <summary>연결 종료 처리 부분이다. 2026-12-20 2.345에서 추가했다. 그전에는 상대가 나가면 남은 쪽이 종료했다.</summary>
public sealed partial class HostSession
{
    /// <summary>서버(9번) 연결이 끊기면 접속 표시를 정리하고 재접속 자료를 저장한다.</summary>
    /// <param name="saveReconnect">같은 Client의 저장 상태 작성자다. 미션 뒤이거나 플레이어를 모르면 부르지 않는다.</param>
    public void SaveServerFailure(Action saveReconnect)
    {
        ArgumentNullException.ThrowIfNull(saveReconnect);
        // 참가 중(비트 3)인 소유자 1~8의 접속·준비 비트를 내리고 끊김 비트를 올린다.
        for (int owner = 1; owner < 9; ++owner)
        {
            Span<byte> flags = PlayerRecords.AsSpan(owner * 180 + 0x50, 4);
            uint value = BinaryPrimitives.ReadUInt32LittleEndian(flags);
            if ((value & 8) != 0) BinaryPrimitives.WriteUInt32LittleEndian(flags, (value & 0xffffffbeu) | 0x100u);
        }

        if (Gameplay.World.MissionPost || MissionPlayer.PlayerKnown == 0) return;
        saveReconnect();
    }

    /// <summary>서버가 끊긴 참가자의 상태를 현재 접속자에게 알린다.</summary>
    /// <param name="owner">끊긴 소유자 번호다.</param>
    public void BroadcastConnectionPlayer(uint owner)
    {
        HostGeneralBattlePacketWriters writers = GeneralBattlePacketWriters;
        // 각 송신 뒤 다음 현재 접속 비트를 다시 읽는다.
        for (int target = 1; target < 9; ++target)
            if ((PlayerRecords[target * 180 + 0x50] & 1) != 0) writers.Metadata.SendPlayer(owner, target);
    }
}
