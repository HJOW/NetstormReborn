using Netstorm.Core.Original;

// 실제 Game의 Editor 일반 Fort 적재를 같은 Session의 원문 World 부모에 전달한다.
namespace Netstorm.Client.Host;

/// <summary>실제 Object/네 자식/지형/Graph와 Player·CoreData·지역 회복을 잇는 Game 입구다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>현재 Game의 실제 장기 자료와 UI를 사용해 기존 Fort World를 조립한다. 파일 선택과 World 시작은 실행하지 않는다.</summary>
    public RawFortWorldLoad BuildNativeExistingEditorWorld(HostSession session)
    {
        RequireNativeEditorFileSession(session);
        var burning = _missionBurning ?? throw new InvalidOperationException("Fort 적재 전 실제 효과/캡처 없음");
        var map = NativeMapView();
        burning.PrepareFrame(_clientClock.Frame.Value.Game, unchecked((uint)_clientClock.Frame.Value.Number));
        burning.BindCurrentView(new(map.Left, map.Top, map.Right, map.Bottom));
        HostEditorFortObjects objects = BuildNativeEditorFortObjects(session);
        HostExistingFortChildren children = BuildNativeExistingFortChildren(session, objects.Objects);
        return session.BuildExistingEditorWorld(_surfaceGlobals, objects, children, RefreshNativeProduction,
            (level, text) => WriteNativeDiagnosticLog(unchecked((int)level), text));
    }

    /// <summary>현재 실제 UI 트리에 원문 생산 목록 갱신 사건을 즉시 분배한다.</summary>
    private void RefreshNativeProduction() => (_mainMenu ?? throw new InvalidOperationException("Editor 생산 통지의 실제 트리 없음"))
        .Tree.Input.Route(_gameplay.ProductionRefreshCommand.Value, 0, 0, true);

    /// <summary>기존 파일의 World 시작 뒤 Player 생성→현재 CoreData→지역 회복→Fort/Graph→World 종료를 실행한다. 후반 Deck/checkpoint·Source 적재 완료는 후속 부모가 맡는다.</summary>
    public void LoadNativeExistingEditorWorld(HostSession session, int alternate = 0)
    {
        RawFortWorldLoad world = BuildNativeExistingEditorWorld(session);
        session.LoadExistingEditorWorld(world, () =>
        {
            session.PlayerWorld.Create(unchecked((int)session.MissionPlayer.BattleOwner));
            session.ReadExistingFortCoreData(session.MissionPlayer.TemplateOwner, _stateResources.FortCoreSeed, refreshRank: RefreshNativeChatRankPrefix);
            RecoverNativeEditorTerritory(session);
        }, alternate);
    }
}
