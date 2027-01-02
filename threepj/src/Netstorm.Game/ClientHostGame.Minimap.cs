using System.Buffers.Binary;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Client.Input;
using Netstorm.Core.Original;

// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 ClientHostGame 형식이 있다.
namespace Netstorm.Client.Host;

// RU-4a 실제 Root 미니맵 설치다. 같은 지도 getter와 미니맵 전역을 공유한다. 0.991에서 추가됐다.
public sealed partial class ClientHostGame
{
    /// <summary>같은 실제 트리에 설치한 장기 미니맵 소유자다. 미션보다 오래 산다.</summary>
    private RawMinimapControls? _nativeMinimap;
    /// <summary>같은 실제 공유 bitmap과 큐다. 미션 교체 뒤에도 유지한다.</summary>
    private readonly MetadisplayDirtyState _minimapState = new();
    /// <summary>같은 실제 전용 팔레트와 현재 토큰과 serial이다. 미션 교체 뒤에도 유지한다.</summary>
    private readonly RawMinimapGlobals _minimapGlobals = new();

    /// <summary>같은 실제 메뉴/장기 저장소/미니맵 전역 소유자다. 초기 미니맵 공장은 Open이 아닌 Construct를 쓴다.</summary>
    public RawMinimapControls NativeMinimap => _nativeMinimap ?? throw new InvalidOperationException("실제 미니맵 공장 미설치");
    /// <summary>미니맵에서 누른 칸으로 지금 선택한 유닛을 보낸다.</summary>
    /// <param name="x">누른 월드 칸 X다.</param>
    /// <param name="y">누른 월드 칸 Y다.</param>
    /// <remarks>근거: cpppj GameWorld.cpp의 MoveFromMinimap(Carrier Commit 뒤 Highlight(0))이다. 2026-12-23 DN 2.389에서
    /// 배포 ZIP이 유닛을 고른 채 미니맵을 누르면 종료되던 결함(DN-ZIP-02)으로 이었다.</remarks>
    private void MoveNativeFromMinimap(float x, float y)
    {
        HostSession session = _missionSession ?? throw new InvalidOperationException("미니맵 이동의 현재 미션 없음");
        var storage = _surfaceGlobals.Storage;
        if (!session.HasActiveSelection) _ = EnsureNativeUserSelection(session, storage.Types, storage);
        EnsureNativeCarrierInput(session);
        session.WorldCarrierInput.Commit(session.Gameplay.Selection.Selected.Value, new RawPathPoint(x, y));
        (_nativeUserHighlight ?? throw new InvalidOperationException("미니맵 이동의 실제 선택 강조 없음")).Highlight(0);
        _menuDirty = true;
    }

    /// <summary>실제 메뉴 트리와 장기 저장소로 미니맵을 만들고 현재 bitmap 폭으로 생성한다. 전체 viewport로 지도 영역을 대신하지 않는다.</summary>
    /// <remarks>2026-11-25 0.991에서 RU-4a용으로 추가했다. 근거: cpppj RawButtonControls.cpp의 초기 미니맵 공장(Construct)과 0.822의 공유 MapRevision 공급. 1.118에서 일반 중심 이동·현재 선택 모드·포인터 폴링을 연결했다. 선택 유닛 이동은 2.389에서 이었다.</remarks>
    private void InitializeNativeMinimap()
    {
        if (_nativeMinimap is not null) throw new InvalidOperationException("미니맵 공장 중복 설치");
        var menu = _mainMenu ?? throw new InvalidOperationException("미니맵 공장의 실제 공통 트리 없음");
        var baseHandle = menu.Tree.EventHooks.Handle;
        var minimap = new RawMinimapControls(menu.Tree, _surfaceGlobals.Storage, _minimapState, _minimapGlobals, _gameplay.MapRevision, new()
        {
            // 원본 미니맵 기하는 화면 픽셀이 아닌 카메라의 월드 좌표와 현재 칸 배율을 사용한다.
            View = () => new MinimapGeometryView(
                _gameplay.Camera.Snapshot.WorldBits[0],
                _gameplay.Camera.Snapshot.WorldBits[1],
                menu.CurrentMapView,
                _gameplay.Camera.Snapshot.CellPixels[0],
                _gameplay.Camera.Snapshot.CellPixels[1]),
            Center = (x, y) => (_missionSession ?? throw new InvalidOperationException("미니맵 중심의 현재 미션 없음"))
                .RequestMinimapCenter(x, y, _driver.Screen.Width, _driver.Screen.Height),
            Move = MoveNativeFromMinimap,
            InputMode = () => _gameplay.Selection.Mode.Value,
            Poll = () => Poll(0xffff),
            BaseHandle = (token, code, first, second) => (baseHandle ?? throw new InvalidOperationException("미니맵 실제 기본 입력 미설치"))(token, code, first, second),
            Invalidate = (_, _) => _menuDirty = true,
            Changed = () => _menuDirty = true,
        });
        minimap.Construct();
        minimap.SetPalette(_driver.Screen.Colors());
        _nativeMinimap = minimap;
    }

    /// <summary>미션 진입에 미니맵을 실제 HUD 왼쪽 아래에 부착하고 현재 지형으로 갱신해 그린다.</summary>
    /// <remarks>2026-11-26 1.080에서 R5-4c3용으로 추가했다. 근거: cpppj RawMinimapControls.cpp의 Open 뒤 80×75 부착과 HudDock.cpp의 왼쪽 아래 도킹이다. 처음 부착은 Push 없이 Attach하며(Construct 직후 void), 이후 크기 변경은 Resize(Push→부착)를 쓴다. 시작 덤프에는 닿지 않는다. 2026-12-14 DN-DECK-VISUAL-1에서 전체 HUD의 첫 도킹(모드3)을 추가했다. 근거: cpppj UberHud.inc InstallHud의 첫 World 대여 `0x0200003d, 3`이며, 빠지면 State 정리가 새로 만든 HUD의 구분선이 y=400에 남는다.</remarks>
    private void EnsureMissionMinimap()
    {
        var minimap = _nativeMinimap ?? throw new InvalidOperationException("미션 미니맵의 실제 공장 없음");
        minimap.SetPalette(_driver.Screen.Colors());
        if (CurrentNativeMissionHud() is { } native)
        {
            // 별도로 닫은 미니맵은 CurrentRoot의 원문 관문을 따르고 다시 열지 않는다.
            if (minimap.RootToken != 0)
            {
                var tree = (_mainMenu ?? throw new InvalidOperationException("미니맵 실제 트리 없음")).Tree;
                HostUberRoot.RequireChild(tree, native, native.Minimap, minimap.RootToken, minimap);
                // 이 미션 World의 첫 대여다. 생성 직후의 구분선을 왼쪽 80·아래 80으로 도킹하고 편집 모드는 그대로 둔다.
                if (_gameplay.World.Editor == 0)
                    _ = NativeUberRoot.Handle(tree.Create.Entries[0], 0x0200003d, 3, 0);
            }
            minimap.Refresh();
            _menuDirty = true;
            return;
        }
        minimap.AttachToMissionHud(_driver.Screen.Height);
        _menuDirty = true;
    }
}
