// 실제 메타 Session의 화면 수집과 객체 표시기를 같은 Game 자산에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>메타 World가 빌리는 현재 화면의 수집·표시 경계다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>현재 메타 Session의 카메라와 실제 자산으로 World 수집 및 표시 장치를 준비한다.</summary>
    /// <param name="session">현재 Game이 소유하는 실제 메타 Session이다.</param>
    public void PrepareNativeMetaWorldDrawing(HostSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (!ReferenceEquals(_missionSession, session) || !_surfaceGlobals.Storage.OwnerMode.Challenge)
            throw new InvalidOperationException("메타 월드 표시의 현재 Session·모드 필요");
        if (_worldPrelude is not null || _worldShapesDb is not null || _worldSprites is not null)
            throw new InvalidOperationException("메타 월드 표시 중복 설치");
        if (!ColorSortInput.OwnerTables.Ready || !ColorSortInput.MapsReady)
            throw new InvalidOperationException("메타 월드 표시의 실제 색표 미준비");
        ConfigureMissionCameraViewport(session);
        var storage = _surfaceGlobals.Storage; var assets = AssetTables;
        session.BuildWorldDrawingDevices(storage.Hash, storage.Pool, storage.Types, storage.Shapes,
            NativeMapView, _driver.Screen.Width, _driver.Screen.Height);
        BindMissionWorldDrawing(assets.ShapeImage, session, assets.Definitions);
    }
}
