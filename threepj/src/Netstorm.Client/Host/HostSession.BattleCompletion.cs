using System.Buffers.Binary;
using Netstorm.Core.Original;

// cpppj UberGump::PollBattleCompletion과 RawCampaignSession::RejectDraw의 Session 쪽 조립이다. 2026-12-23 DN 2.394
namespace Netstorm.Client.Host;

/// <summary>네트워크 전투의 승리·패배·무승부 마감을 매 프레임 판정한다. 2026-12-23 DN 2.394에서 추가했다.</summary>
public sealed partial class HostSession
{
    /// <summary>원문 0044ac30의 전투 종료 프레임을 현재 Player·연결·시계로 한 번 실행한다.</summary>
    /// <param name="captureEnd">현재 포획 안내 기한이다.</param>
    /// <param name="settleFrames">종료 판정 전에 기다리는 프레임 수다. 판정기가 직접 늘리고 지운다.</param>
    /// <param name="result">전투 결과를 적는 자리다. State6의 BattleOver 안내가 읽는다.</param>
    /// <param name="hooks">벽시각·현재 창·저장 삭제·메뉴 복귀 예약 장치다.</param>
    /// <remarks>
    /// 사용법: 제품 프레임이 Kernel 뒤에 한 번 부른다. 전투·서버 연결·State14가 아니면 판정기가 자연 반환한다.
    /// 2026-12-23 DN 2.394에서 추가했다. 그전에는 부르는 곳이 없어 네트워크 전투가 끝나지 않았다.
    /// </remarks>
    public void RunBattleCompletionFrame(DoubleBox captureEnd, UIntBox settleFrames, UIntBox result, BattleCompletionFrameHooks hooks)
    {
        CurrentBattleCompletion().Frame(new BattleCompletionFrameGlobals
        {
            Players = PlayerRecords,
            Server = () => Gameplay.Authority.Server,
            Phase = () => BinaryPrimitives.ReadUInt32LittleEndian(LocalState.State.Phase.Span),
            LocalOwner = () => MissionPlayer.BattleOwner,
            CaptureEnd = captureEnd,
            DrawDeadline = new AuxDrawDeadline(GameAux),
            SettleFrames = settleFrames,
            Result = result,
            GameSeconds = () => ProcessTime.Value,
        }, hooks);
    }

    /// <summary>무승부 기한이 지나면 방장이 거절 패킷(6fh, 마지막 값 0)을 자기에게 적용하고 방송한다.</summary>
    /// <remarks>cpppj RawCampaignSession::RejectDraw와 같다. 2026-12-23 DN 2.394에서 추가했다.</remarks>
    public void RejectDraw()
    {
        byte[] packet = [1, 0x6f, 6, 0, 0, 0];
        ReceiveFixedAllianceNegotiation(0x004900e0, packet);
        FixedPacketNeed(_fixedAllianceEffects).Broadcast!(packet);
    }

    /// <summary>게임 보조 전역의 무승부 기한(00595358)을 판정기가 읽고 쓰는 상자로 연결한다.</summary>
    private sealed class AuxDrawDeadline(RawGameAuxState aux) : DoubleBox
    {
        /// <summary>현재 전역 값을 그대로 읽고 쓴다.</summary>
        public override double Value { get => aux.ScheduledDrawDeadline; set => aux.ScheduledDrawDeadline = value; }
    }
}
