using Netstorm.Client.Display;
using Netstorm.Client.Input;
using Netstorm.Core.Original;

// 현재 월드의 해시·카메라·실제 픽셀로 원본 화면 후보를 조회한다.
namespace Netstorm.Client.Host;

/// <summary>현재 Game의 실제 화면 객체 선택을 제공한다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>현재 지도 안의 화면점에 있는 객체를 원본 후보 순서와 픽셀 판정으로 고른다.</summary>
    /// <param name="x">현재 논리 화면의 가로 좌표다.</param>
    /// <param name="y">현재 논리 화면의 세로 좌표다.</param>
    /// <param name="force">원본의 비선택·추상 관문 우회 값이다.</param>
    /// <returns>실제 현재 객체 SID 또는 0이다.</returns>
    /// <remarks>호출자는 완전히 공개된 같은 Session에서 사용한다. 조회 중 Runtime을 빌리고 지도 밖은 검색하지 않는다.</remarks>
    public int PickNativeWorldObject(int x, int y, uint force = 0)
    {
        HostSession session = _missionSession ?? throw new InvalidOperationException("화면 선택의 실제 Session 없음");
        if (!session.NativeLoaded) throw new InvalidOperationException("화면 선택의 공개된 실제 Session 필요");
        using var pin = _gameplay.PinCurrentRuntime(session);
        ScreenRect view = NativeMapView();
        if (x < view.Left || y < view.Top || x >= view.Right || y >= view.Bottom) return 0;
        var storage = _surfaceGlobals.Storage;
        var renderer = _worldSprites ?? throw new InvalidOperationException("화면 선택의 실제 월드 출력기 없음");
        if (!ReferenceEquals(session.Pool, storage.Pool) || !storage.UsesNativeTransmissionDevices())
            throw new InvalidOperationException("화면 선택의 같은 실제 Native 풀 필요");
        var finder = new RawSquidFinder(session.Pool, storage.Hash, storage.Types);
        var neighbors = new RawSquidNeighbors(session.Pool, storage.Hash, storage.Spots, storage.Types, new RiftFrameCodeTables(session.WorldFrames));
        neighbors.BindCurrentTypes(storage.Types);
        var aim = new WorldAim(this, session, storage.Types, x, y);
        var hooks = new UserPickHooks
        {
            Paused = () => _clientClock.Clock.IsPaused() ? 1u : 0,
            LocalOwner = () => session.MissionPlayer.BattleOwner,
            Metamap = () => storage.OwnerMode.Challenge ? 1u : 0,
            HideBuildings = () => session.Gameplay.HideBuildings.Value,
            Project = (screenX, screenY) =>
            {
                if (aim.Point is { } middle) return new(middle.X, middle.Y);
                var point = RawCameraView.ScreenToWorld(session.Gameplay.Camera.Snapshot, screenX, screenY);
                return new(point.X, point.Y);
            },
            Begin = (point, radiusX, radiusY) =>
            {
                var snapped = RawCarrierDropPoint.Snap((point.X, point.Y));
                int centerX = unchecked((int)snapped.X), centerY = unchecked((int)snapped.Y);
                return unchecked((uint)finder.Begin(new(unchecked(centerX - radiusX), unchecked(centerY - radiusY),
                    unchecked(centerX + radiusX), unchecked(centerY + radiusY))));
            },
            Next = () => unchecked((uint)finder.Next()),
            Center = sid => { float[] center = neighbors.Center(sid); return new(center[0], center[1]); },
            Hit = (sid, screenX, screenY) => aim.Active ? aim.Hits(sid) : renderer.Hit(sid, screenX, screenY, session.Gameplay.Camera.Snapshot, session.MissionPlayer.BattleOwner),
        };
        return new RawUserPick(session.Pool, storage.Types, hooks).Pick(x, y, force);
    }
}
