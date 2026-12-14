// 원문 우클릭 월드 객체 메뉴 관문을 실제 Game 장치에 연결한다.
using Netstorm.Client.Display;
using Netstorm.Client.Input;
using Netstorm.Core.Original;

namespace Netstorm.Client.Host;

// 실제 월드 우클릭 Pick 관문이다. 2026-12-14 R6-G5c1에서 추가했다.
public sealed partial class ClientHostGame
{
    /// <summary>오른쪽 누름을 원문 순서대로 분배하고 메뉴용 SID를 조회한다.</summary>
    /// <param name="input">공통 GUI와 활성 커서가 소비하지 않은 현재 입력이다.</param>
    /// <returns>우클릭을 소비했으면 참이다.</returns>
    /// <remarks>사용법은 활성 커서 내려놓기 뒤·저장 카메라 앞에 호출한다. 근거: cpppj src/client/UserInput.cpp 28~33행(뗌·정지·활성 커서 선행)과 64~70행(오른쪽 갈래)이다. 입력 모드가 0이 아니면 강조 초기화와 선택 초기화를 수행한다. 취득이 있으면 편집 모드에서만 선택과 따라가기를 수행하고 SID를 돌려준다. 비어 있으면 도전이 아니거나 PlayerKnown이 0일 때 선택을 초기화한다. 객체 메뉴 열기 자체는 R6-G5c2에서 잇는다.</remarks>
    private bool HandleNativeWorldObjectMenu(InputEvent input)
    {
        if (!RawWorldRightClick.IsRightPress(input)) return false;
        HostSession? session = _missionSession;
        if (session is null || session.PlayerRecordViewsReleased || session.OwnerMode.Challenge) return false;
        if (_nativeLoadingActive) return false;
        if (!session.NativeLoaded && (_missionRuntime is null || _missionRuntime.Released || !ReferenceEquals(_missionRuntime.Session, session))) return false;
        var tree = (_mainMenu ?? throw new InvalidOperationException("월드 우클릭의 실제 Gump 트리 없음")).Tree;
        var menus = _htmlMenus ?? throw new InvalidOperationException("월드 우클릭의 실제 메뉴 없음");
        if (tree.LifeState.CurrentDialog != 0 || tree.LifeState.Focus != 0 || menus.State.Instances != 0
            || NativeArrowHelpOpen() || (_nativeChatGeometry?.InputVisible() ?? 0) != 0) return false;
        if (_clientClock.Clock.IsPaused()) return true;
        var storage = _surfaceGlobals.Storage;
        if (!session.HasActiveSelection) _ = EnsureNativeUserSelection(session, storage.Types, storage);
        var highlight = _nativeUserHighlight ?? throw new InvalidOperationException("월드 우클릭의 실제 선택 강조 없음");
        var hooks = new RawWorldRightClickHooks
        {
            InputMode = () => session.Gameplay.Selection.Mode.Value,
            Special = () => session.Gameplay.Player.Special,
            Editor = () => session.Gameplay.World.Editor,
            Challenge = () => session.OwnerMode.Challenge ? 1u : 0u,
            PlayerKnown = () => session.MissionPlayer.PlayerKnown,
            Pick = (x, y, force) => unchecked((uint)PickNativeMissionWorldObject(x, y, force)),
            Highlight = mode => highlight.Highlight(mode),
            Select = (sid, force, activate) => session.SelectViaActiveSelection(sid, force, activate),
            Follow = sid => session.FollowObjectOwner(sid),
        };
        uint picked = RawWorldRightClick.Dispatch(input, hooks);
        // 객체 메뉴 열기(R6-G5c2) 전까지는 SID를 소비만 하고 메뉴를 열지 않는다.
        _ = picked;
        return true;
    }

    /// <summary>현재 미션 지도 안의 화면점에 있는 객체를 원본 후보 순서와 픽셀 판정으로 고른다.</summary>
    /// <param name="x">현재 논리 화면의 가로 좌표다.</param>
    /// <param name="y">현재 논리 화면의 세로 좌표다.</param>
    /// <param name="force">원본의 비선택·추상 관문 우회 값이다.</param>
    /// <returns>실제 현재 객체 SID 또는 0이다.</returns>
    /// <remarks>사용법은 메뉴 경로 미션의 우클릭 관문에서 호출한다. 원문 GameWorld::Pick와 같은 finder·투명 픽셀·현재 카메라를 사용한다. 근거: cpppj src/client/GameWorld.cpp 480행의 Pick다. 편집 Pick(공개 NativeLoaded)과 달리 메뉴 미션은 현재 Runtime 공개를 요구한다. 2026-12-14 R6-G5c1에서 추가했다.</remarks>
    public int PickNativeMissionWorldObject(int x, int y, uint force = 0)
    {
        HostSession session = _missionSession ?? throw new InvalidOperationException("미션 화면 선택의 실제 Session 없음");
        if (!ReferenceEquals(session, _gameplay.RequireSession())) throw new InvalidOperationException("미션 화면 선택의 실제 현재 Runtime 미공개");
        if (session.OwnerMode.Challenge) throw new InvalidOperationException("미션 화면 선택의 도전 모드 거부");
        using var pin = _gameplay.PinCurrentRuntime(session);
        ScreenRect view = NativeMapView();
        if (x < view.Left || y < view.Top || x >= view.Right || y >= view.Bottom) return 0;
        var storage = _surfaceGlobals.Storage;
        var renderer = _worldSprites ?? throw new InvalidOperationException("미션 화면 선택의 실제 월드 출력기 없음");
        if (!ReferenceEquals(session.Pool, storage.Pool) || !storage.UsesNativeTransmissionDevices())
            throw new InvalidOperationException("미션 화면 선택의 같은 실제 Native 풀 필요");
        var finder = new RawSquidFinder(session.Pool, storage.Hash, storage.Types);
        var neighbors = new RawSquidNeighbors(session.Pool, storage.Hash, storage.Spots, storage.Types, new RiftFrameCodeTables(session.WorldFrames));
        neighbors.BindCurrentTypes(storage.Types);
        var hooks = new UserPickHooks
        {
            Paused = () => _clientClock.Clock.IsPaused() ? 1u : 0,
            LocalOwner = () => session.MissionPlayer.BattleOwner,
            Metamap = () => storage.OwnerMode.Challenge ? 1u : 0,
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
