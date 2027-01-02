using Netstorm.Assets;
using Netstorm.Client.Gump;
using Netstorm.Client.Input;
using Netstorm.Core.Original;
using ShapeDatabase = Netstorm.Client.Display.ShapeDatabase;

// 편집 모드의 "Add Island" 명령을 섬 추가 창과 현재 세션에 연결한다. 2026-12-19 2.326에서 추가했다.
// 새 맵은 섬이 없어 편집 설치 뒤 원문이 이 명령을 자동으로 넣는데, 받는 곳이 없어 빈 하늘만 보였다.
namespace Netstorm.Client.Host;

/// <summary>편집기 섬 추가 창의 게임 쪽 조립이다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>현재 창이다. 편집 화면을 벗어나면 닫는다.</summary>
    private HostEditorIslandWindow? _editorIslands;
    /// <summary>창을 만든 편집 세션이다.</summary>
    private HostSession? _editorIslandSession;
    /// <summary>섬 그림에 쓰는 타입 목록과 SHP 해독기다.</summary>
    private TypeCatalog? _editorIslandTypes;
    /// <summary>섬 그림에 쓰는 SHP 해독기다.</summary>
    private ShapeDatabase? _editorIslandShapes;

    /// <summary>편집 중일 때 Add Island 명령을 받아 창을 연다.</summary>
    /// <returns>명령을 소비했으면 참이다.</returns>
    private bool DispatchNativeEditorAddIsland(InputEvent input)
    {
        if ((input.Code & 0x03ffffffu) != _localState.AddIslandCommand.Value) return false;
        if (_missionSession is not { NativeLoaded: true } session || _gameplay.World.Editor == 0) return false;
        if ((input.Code & InputCode.Release) != 0) return true;
        CloseNativeEditorIslandWindow();
        var menu = _mainMenu ?? throw new InvalidOperationException("섬 추가 창의 실제 메뉴 없음");
        var text = _htmlText ?? throw new InvalidOperationException("섬 추가 창의 실제 본문 장치 없음");
        _editorIslandSession = session;
        _editorIslands = new HostEditorIslandWindow(menu, text, _driver.Screen, NativeEditorIslandDevices(session));
        _editorIslands.Open();
        _menuDirty = true;
        return true;
    }

    /// <summary>창이 열려 있으면 입력을 먼저 넘긴다.</summary>
    private bool DispatchNativeEditorIslandInput(InputEvent input) => _editorIslands?.Handle(input) == true;

    /// <summary>편집 화면을 벗어났으면 창을 닫고, 섬을 끌고 있으면 화면을 계속 갱신한다.</summary>
    private void UpdateNativeEditorIslandWindow()
    {
        if (_editorIslands is null) return;
        if (!ReferenceEquals(_missionSession, _editorIslandSession) || _gameplay.World.Editor == 0 || !_editorIslands.IsOpen)
        {
            CloseNativeEditorIslandWindow();
            return;
        }

        if (_editorIslands.IsDragging) _menuDirty = true;
    }

    /// <summary>창을 반납한다.</summary>
    private void CloseNativeEditorIslandWindow()
    {
        _editorIslands?.Dispose();
        _editorIslands = null;
        _editorIslandSession = null;
    }

    /// <summary>현재 편집 세션의 지도·후보·배치 동작을 창에 공급한다.</summary>
    private HostEditorIslandDevices NativeEditorIslandDevices(HostSession session)
    {
        var startup = _startup ?? throw new InvalidOperationException("섬 추가 창의 실제 시작 자산 없음");
        _editorIslandTypes ??= new TypeCatalog(startup.Files);
        _editorIslandShapes ??= new ShapeDatabase(AssetTables.ShapeImage);
        // 현재 템플릿 소유자 번호를 돌려준다.
        uint Owner() => _gameplay.Player.TemplateOwner;
        // 섬 그림에 쓸 녹색의 팔레트 값을 돌려준다.
        uint Green() => _driver.Screen.Colors().Basic[2];
        // 지정한 지도와 소유자의 편집기 섬 그림을 만든다.
        TerrainBitmapImage Render(ChunkMap map, uint owner) => session.BuildEditorIslandImage(map, owner, _editorIslandTypes, _editorIslandShapes, Green);
        return new HostEditorIslandDevices
        {
            Map = () =>
            {
                var map = new ChunkMap(HostSession.EditorIslandMapSide, HostSession.EditorIslandMapSide);
                return session.BuildEditorIslandMap(Owner(), map) ? (map, Render(map, Owner())) : null;
            },
            Seed = choices => session.SeedEditorIslandChoices(choices),
            Choice = record => Render(session.BuildEditorIslandChoiceMap(record), 0),
            CanPlace = (preview, record) => session.CanPlaceEditorIsland(Owner(), preview, record),
            Drop = (preview, record) =>
            {
                bool dropped = session.DropEditorIsland(Owner(), preview, record, _surfaceGlobals,
                    owner => CreateNativeFortSnapshot().Territory(owner, session.Game), RefreshNativeProduction,
                    (level, message) => WriteNativeDiagnosticLog(unchecked((int)level), message));
                if (!dropped) return false;
                _gameplay.MapRevision.Value = unchecked(_gameplay.MapRevision.Value + 1);
                // 원문은 새 지도의 가운데로 카메라를 옮긴다.
                float center = HostSession.EditorIslandMapSide * 16 * 0.5f;
                session.Gameplay.Camera.RequestCenter(center, center, _driver.Screen.Width, _driver.Screen.Height, session.LocalState.MetaRebuild);
                NativeRenderer.InvalidateAll();
                return true;
            },
            Help = () =>
            {
                string body = TellSection.FindInConfig(startup.TellState, "PlacingIslands", startup.Configuration, null)
                    ?? "{Text}\nLeft click an island below, then click again on the map to drop it.";
                return HostSaveFortDialog.DisplayLatin1(startup.Configuration.SubstituteLocal(body)); // 한글은 표시 바이트로 바꾼다(2026-12-27 2.485). {Text} 같은 글자 명령 이름을 현재 설정 값으로 바꾼다. 2026-12-25 DN 2.464
            },
            Translate = TranslateNativeChatText, // 창이 Latin1로 옮기므로 한글을 표시 바이트로 바꿔 넘긴다. 2026-12-27 2.485
            Pointer = () => { InputEvent pointer = Poll(0xffff); return new(pointer.X, pointer.Y); },
            Changed = () => _menuDirty = true,
        };
    }
}
