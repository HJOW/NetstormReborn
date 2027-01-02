using Netstorm.Core.Original;

// 실제 Game의 일반 전투 Login이 같은 Native 전송/공간 부모로 세계를 동기화한다.
namespace Netstorm.Client.Host;

/// <summary>RawCampaignSessionLogin.inc의 실제 World.SynchronizePeer 호출 경계다.</summary>
public sealed partial class HostSession
{
    /// <summary>현재 같은 Native World의 지형/객체/종속을 전송하고 walker를 실제 공간에 재등록한다.</summary>
    /// <param name="owner">원문이 선택한 현재 동기화 대상 Player 번호다.</param>
    public void SynchronizeGeneralBattlePeer(uint owner)
    {
        RequireGeneralBattleTerrainWorld();
        RawSurfaceStorage storage = _surfaceStorage!;
        RawSquidTransmission writer = _worldTransmission ?? throw new InvalidOperationException("일반 세계 동기화의 실제 전송기 미설치");
        if (!ReferenceEquals(writer, storage.TransmissionExecutor()) || !ReferenceEquals(GameAux, storage.GameAux()) || !ReferenceEquals(_terrainPopTypes, storage.Types))
            throw new InvalidOperationException("일반 세계 동기화의 같은 Native writer/전역/TYPE 필요");
        // 실제 Game의 사제/Player 후처리가 등록된 현재 Host 공간 부모와 같은 TYPE/좌표를 사용한다.
        new RawPeerWorldSync(Pool, storage.Types, GameAux.SquidTransmission, writer, new()
        {
            SharedRegularType = () => GameAux.SharedRegularProcessType,
            Unpop = UnpopWorldObject, Repop = RepopWorldObject,
        }).Synchronize(owner);
    }
}
