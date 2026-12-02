using System.Runtime.Versioning;
using Netstorm.Client.Host;

// 실제 게임 준비가 DI-3 커서 호출자와 같은 장치로 커서를 잇는지 검증한다.
namespace Netstorm.Client.Tests;

// H-1f1b23b Cursor 준비를 검사한다. 2026-12-02 H-1f1b23에서 추가됐다.
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>게임이 넘기는 저장소 TYPE 표가 지형 Pop 장치와 같은 인스턴스라 실제 커서 본체가 묶인다. 2026-12-02 H-1f1b23에서 추가됐다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeCursorPreparationUsesSameGameTypesAsTerrainPop()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext();
        HostSession session = scene.Session;
        session.BuildPlayerWorldHooks();
        Assert.Throws<InvalidOperationException>(() => session.CursorLifecycle);
        Assert.Throws<InvalidOperationException>(() => session.CursorPlacement);
        // 게임 준비와 같은 호출(저장소 TYPE 표 그대로)로 실제 수명·배치 본체가 묶인다.
        session.BuildCursorDevices(scene.Surface.Storage.Types);
        Assert.Same(session.Pool, session.CursorLifecycle.Pool);
        Assert.Same(session.Pool, session.CursorPlacement.Pool);
        Assert.Throws<InvalidOperationException>(() => session.BuildCursorDevices(scene.Surface.Storage.Types));
    }
}
