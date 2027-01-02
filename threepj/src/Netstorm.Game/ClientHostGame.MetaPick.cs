using Netstorm.Client.Display;
using Netstorm.Client.Input;
using Netstorm.Core.Original;

// 현재 메타 지도의 해시·카메라·실제 픽셀로 원본 화면 후보를 조회한다.
namespace Netstorm.Client.Host;

/// <summary>같은 실제 메타 Session의 화면 객체 선택을 제공한다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>현재 메타 지도 안의 화면점에 있는 객체를 원문 후보 순서와 픽셀 판정으로 고른다.</summary>
    /// <param name="x">현재 논리 화면의 가로 좌표다.</param>
    /// <param name="y">현재 논리 화면의 세로 좌표다.</param>
    /// <param name="force">원문의 비선택·추상 관문 우회 값이다.</param>
    /// <returns>실제 현재 객체 SID 또는 0이다.</returns>
    /// <remarks>사용법은 메타 포인터가 객체를 고를 때 호출한다. 원문 `ClientMetaPointerInput::Pick`와 같은 finder·투명 픽셀·현재 메타 배율을 사용한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public int PickNativeMetaWorldObject(int x, int y, uint force = 0)
    {
        HostSession session = _missionSession ?? throw new InvalidOperationException("메타 화면 선택의 실제 Session 없음");
        if (!ReferenceEquals(session, _gameplay.RequireSession()) || !_surfaceGlobals.Storage.OwnerMode.Challenge)
            throw new InvalidOperationException("메타 화면 선택의 실제 현재 메타 Session 필요");
        using var pin = _gameplay.PinCurrentRuntime(session);
        ScreenRect view = NativeMapView();
        if (x < view.Left || y < view.Top || x >= view.Right || y >= view.Bottom) return 0;
        var storage = _surfaceGlobals.Storage;
        var renderer = _worldSprites ?? throw new InvalidOperationException("메타 화면 선택의 실제 월드 출력기 없음");
        if (!ReferenceEquals(session.Pool, storage.Pool) || !storage.UsesNativeTransmissionDevices())
            throw new InvalidOperationException("메타 화면 선택의 같은 실제 Native 풀 필요");
        var finder = new RawSquidFinder(session.Pool, storage.Hash, storage.Types);
        var neighbors = new RawSquidNeighbors(session.Pool, storage.Hash, storage.Spots, storage.Types, new RiftFrameCodeTables(session.WorldFrames));
        neighbors.BindCurrentTypes(storage.Types);
        var hooks = new UserPickHooks
        {
            Paused = () => _clientClock.Clock.IsPaused() ? 1u : 0u,
            LocalOwner = () => session.MissionPlayer.BattleOwner,
            Metamap = () => storage.OwnerMode.Challenge ? 1u : 0u,
            HideBuildings = () => session.Gameplay.HideBuildings.Value,
            Project = (screenX, screenY) =>
            {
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
            Hit = (sid, screenX, screenY) => renderer.Hit(sid, screenX, screenY, session.Gameplay.Camera.Snapshot, session.MissionPlayer.BattleOwner),
        };
        return new RawUserPick(session.Pool, storage.Types, hooks).Pick(x, y, force);
    }
}
