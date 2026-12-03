using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 현재 실제 Session의 메타 카메라 고향과 즉시 화면 적용을 연결한다.
namespace Netstorm.Client;

/// <summary>현재 메타 장면의 카메라 초기화 경계다.</summary>
public static class ClientMetaCameraReset
{
    /// <summary>같은 현재 Session·Pool·구역과 다시 그리기 전역으로 원본 카메라 고향을 실행한다.</summary>
    public static void Reset(ClientSurfaceGlobals surface, ClientChallengeGlobals challenge, int width, int height, Action? commit)
    {
        ArgumentNullException.ThrowIfNull(surface);
        ArgumentNullException.ThrowIfNull(challenge);
        HostSession session = surface.Gameplay.RequireSession();
        using IDisposable pin = surface.Gameplay.PinCurrentRuntime(session);
        if (!ReferenceEquals(session.Pool, surface.Storage.Pool) || !ReferenceEquals(session.LocalState, surface.Clock.LocalState))
            throw new InvalidOperationException("메타 카메라의 현재 Session·Client 불일치");
        var target = surface.Gameplay.Camera.Target;
        var modes = surface.Storage.OwnerMode;
        var state = new CameraHomeState
        {
            LocalPlayer = surface.Gameplay.Player.BattleOwner,
            Fort = modes.Fort, Battle = modes.Battle, Challenge = modes.Challenge,
            ChallengeType = challenge.ParticipantType, Width = width, Height = height,
            WorldWidth = target.Limits[0], WorldHeight = target.Limits[1],
        };
        var home = new RawCameraHome(surface.Storage.Pool, surface.Storage.Types, state,
            (x, y) => surface.Gameplay.Camera.CenterImmediately(x, y, width, height, surface.WorldRedraw, session.LocalState.MetaRebuild, commit),
            new CameraHomeHooks { SuppressionDepth = () => surface.Storage.LoadingDepth, SetSuppressionDepth = session.SetWorldLoadingDepth });
        home.Reset();
    }
}
