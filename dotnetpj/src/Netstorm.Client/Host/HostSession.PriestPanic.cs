// cpppj/src/client/RawCampaignPanic.inc의 사제 대피 조립이다.
using Netstorm.Core.Original;

// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 HostSession 형식이 있다.
namespace Netstorm.Client.Host;

/// <summary>중립 사제 대피(기도 중 대피 명령·중립 회복·중립 도착)를 같은 월드의 실제 장치에 잇는다.</summary>
/// <remarks>2026-12-19 2.303에서 추가했다. 본체 <see cref="RawPriestPanic"/>는 이식돼 있었지만 세 호출 경로가 모두 "미연결" 예외라
/// 그 상황이 되면 게임이 종료됐다.</remarks>
public sealed partial class HostSession
{
    /// <summary>첫 호출에 조립하는 같은 월드의 대피 본체다.</summary>
    private RawPriestPanic? _worldPriestPanic;

    /// <summary>주인 신전으로 빠르게 돌아가거나 가까운 지면의 임의 위치로 대피시킨다.</summary>
    /// <param name="priest">대피할 사제 번호다.</param>
    public void RunWorldPriestPanic(int priest)
    {
        RequireWorldEffectLifetime();
        DudeNoticeTypeData[] speeds = _worldDudeSpeeds ?? throw new InvalidOperationException("사제 대피의 실제 속도 표 미설치");
        _worldPriestPanic ??= new RawPriestPanic(Pool, speeds, new PriestPanicHooks
        {
            Temple = (x, y) => PathPriestArrival.TempleAt(x, y),
            Maximum = sid => Reward.MaxHitPoints(sid),
            Land = (x, y) =>
            {
                int cellX = (int)x, cellY = (int)y;
                if (cellX < 0 || cellY < 0 || cellX >= 256 || cellY >= 256) return false;
                // 칸의 첫 객체가 섬 지형일 때만 지면이다.
                int surface = _terrainHash!.BorrowEntries(0)[cellY * 256 + cellX];
                return surface != 0 && Pool.Slot(surface)[10] == TerrainGlobals.IslandType;
            },
            Region = (x, y) => unchecked((uint)FortPriestRegion(x, y)),
            Random = (low, high) => Game.Next(65536) / 65536.0 * Math.Abs((double)high - low) + low,
            Target = (sid, temple) => AiCarrierTarget.StartTarget(new Sid(unchecked((ushort)sid)), new Sid(unchecked((ushort)temple)), 0, 0),
            Point = (sid, x, y) => StartAiMotionPath(new(sid, new(x, y), 0, 0, 0, 0, 0)),
        });
        _worldPriestPanic.Run(priest);
    }
}
