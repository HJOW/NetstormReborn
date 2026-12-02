using System.Runtime.Versioning;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Core.Original;

// 활성 커서의 회전 입력과 기존 UI 우선순위를 검증한다.
namespace Netstorm.Client.Tests;

/// <summary>현재 Session 회전과 실제 입력 분배기 결선이다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>오른쪽 버튼과 좌우 키는 현재 모드로 회전하고 잠금·뗌은 소비하지 않는다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void ActiveCursorRotationUsesCurrentSessionAndMode()
    {
        using var scene = new BombStrikeContext(); var session = scene.Session;
        var definitions = Assert.IsAssignableFrom<IRawSurfaceSpellAssetSource>(scene.Surface.Storage.Source()).Definitions;
        session.BuildGunTargetWorldDevices(definitions); session.BuildCursorRangeWorldDevices((_, _) => { });
        int sounds = 0; var effects = new CursorLifecycleHooks { PrepareCursor = () => { }, SelectCursor = _ => { }, CreatePreviews = () => { }, Sound = _ => sounds++ };
        session.BuildCursorDevices(scene.Types, effects); var cursor = session.Gameplay.Cursor; cursor.LockDepth = 0; cursor.Type = 0;
        session.Gameplay.CursorGlobals.Lifecycle.AbstractType = (uint)Enumerable.Range(0, scene.Types.Count).First(i => scene.Types[i].Group != 1);
        Assert.True(session.TryRotateCursor(new(InputCode.RightButton, 0, 0))); Assert.Equal(2u, cursor.Direction);
        session.Gameplay.CursorGlobals.RotationMode.Value = 1;
        Assert.True(session.TryRotateCursor(new(InputCode.RightButton, 0, 0))); Assert.Equal(0u, cursor.Direction);
        Assert.True(session.TryRotateCursor(new(0x250000, 0, 0))); Assert.Equal(6u, cursor.Direction);
        Assert.True(session.TryRotateCursor(new(0x270000 | InputCode.Outside, 0, 0))); Assert.Equal(0u, cursor.Direction);
        Assert.False(session.TryRotateCursor(new(InputCode.RightButton | InputCode.Release, 0, 0))); cursor.LockDepth = 1;
        Assert.False(session.TryRotateCursor(new(0x250000, 0, 0))); Assert.Equal(4, sounds);
    }
    /// <summary>입력 분배는 소비한 회전을 저장 카메라보다 먼저 처리한다.</summary>
    [Fact]
    public void CursorRotationInputPrecedesSavedCamera()
    {
        var (_, _, router, changes) = CursorInputMenuScene(); int calls = 0, saved = 0;
        router.CursorRotate = input => { calls++; return input.Code == 0x250000; };
        router.SavedCameraKey = _ => { saved++; return true; };
        int before = changes(); Assert.False(router.Dispatch(new(0x250000, 0, 0))); Assert.Equal(1, calls); Assert.Equal(0, saved); Assert.True(changes() > before);
        Assert.False(router.Dispatch(new(0x260000, 0, 0))); Assert.Equal(2, calls); Assert.Equal(1, saved);
    }
}
