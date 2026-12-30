using System.Buffers.Binary;
using Netstorm.Client.Display;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Core.Original;

// 실제 세션의 사정거리 표시 논리·프로세스·게임 시계 결선과 Game 선택 연결을 검증한다.
namespace Netstorm.Client.Tests;

// H-1f1b21c2b 사정거리 표시 결선을 검사한다. 2026-12-02 H-1f1b21c2b에서 추가됐다.
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>중복 설치·미설치·Form WORD 범위를 먼저 거부한다. 2026-12-02 H-1f1b21c2b에서 추가됐다.</summary>
    [Fact]
    public void CursorRangeWorldNeedsSingleInstallAndForm()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext();
        HostSession session = scene.Session;
        using var runtime = HostMissionRuntime.Create(session, scene.Surface.Storage);
        Assert.Throws<InvalidOperationException>(() => session.ShowCursorRange(50, 0));
        var definitions = Assert.IsAssignableFrom<IRawSurfaceSpellAssetSource>(scene.Surface.Storage.Source()).Definitions;
        session.BuildGunTargetWorldDevices(definitions);
        session.BuildCursorRangeWorldDevices((_, _) => { });
        Assert.Same(session.WorldCursorRange, session.WorldCursorRange);
        Assert.Throws<InvalidOperationException>(() => session.BuildCursorRangeWorldDevices((_, _) => { }));
        Assert.Throws<ArgumentOutOfRangeException>(() => session.ShowCursorRange(50, 0x10000u));
    }

    /// <summary>실제 Game UI 경로의 선택이 사정거리 표시를 만들고 시계·idle·반납을 원문 순서로 돈다. 2026-12-02 H-1f1b21c2b에서 추가됐다.</summary>
    [Fact]
    public void CursorRangeShowsMovesIdlesAndRetiresOnActualPaths()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext();
        HostSession session = scene.Session;
        using var runtime = HostMissionRuntime.Create(session, scene.Surface.Storage);
        PrepareBombTargets(scene);
        // 원형 표시로 고정한다. 0군은 사정거리 사용·원형 분기이며 반경 20으로 성장한다.
        scene.Types[158].Group = 0;
        scene.Types[158].Range = 20f;
        scene.Types[158].Flags2 &= ~0x30000u;
        var definitions = Assert.IsAssignableFrom<IRawSurfaceSpellAssetSource>(scene.Surface.Storage.Source()).Definitions;
        session.BuildGunTargetWorldDevices(definitions);
        session.BuildCursorRangeWorldDevices((_, _) => { });
        int priest = PlacePriest(session, scene.Types);
        CursorRangeProcess shown = session.ShowCursorRange(priest, 0);
        Assert.Equal(priest, shown.Parent());
        Assert.Equal(51u, session.WorldCursorRange.ProcessType);
        // 생성 직후 8개 원형 표시가 살아 있다.
        List<int> markers = RangeMarkers(shown);
        Assert.Equal(8, markers.Count);
        // 한 프레임 뒤 반경이 커지고 표시가 이동한다.
        float before = BitConverter.ToSingle(shown.Fields.Bytes, 0x1b4);
        session.ProcessTime.Value += .125;
        session.Kernel.RunFrame();
        float grown = BitConverter.ToSingle(shown.Fields.Bytes, 0x1b4);
        Assert.True(grown > before);
        // idle 사건(3) 뒤 축소·종료하고 반납하면 표시가 죽고 base 표식으로 돌아간다.
        shown.Notify(3, 0, 0);
        // 마나 표시가 죽어 기본 표식으로 돌아갈 때까지 최대 10번 시간을 1초씩 진행한다.
        for (int step = 0; step < 10 && BinaryPrimitives.ReadUInt32LittleEndian(shown.Fields.Bytes.AsSpan(0, 4)) != 0x5019ecu; step++)
        {
            session.ProcessTime.Value += 1.0;
            session.Kernel.RunFrame();
        }
        Assert.Equal(0x5019ecu, BinaryPrimitives.ReadUInt32LittleEndian(shown.Fields.Bytes.AsSpan(0, 4)));
        // 이전에 표시하던 객체가 모두 비활성 상태가 되었는지 확인한다.
        foreach (int sid in markers)
            Assert.NotEqual(0, session.Pool.Slot(sid)[11] & 3);
    }

    /// <summary>현재 필드 목록의 살아 있는 표시 SID를 순서대로 읽는다. 2026-12-02 H-1f1b21c2b에서 추가됐다.</summary>
    private static List<int> RangeMarkers(CursorRangeProcess shown)
    {
        // 0이 아닌 목록 항목만 실제 표시로 센다.
        var result = new List<int>();
        // 사거리 표시 필드 목록 8칸을 돌며 0이 아닌 SID를 모은다.
        for (int index = 0; index < 8; index++)
        {
            int sid = unchecked((int)BinaryPrimitives.ReadUInt32LittleEndian(shown.Fields.Bytes.AsSpan(20 + 4 * index, 4)));
            if (sid != 0) result.Add(sid);
        }
        return result;
    }

    /// <summary>실제 Game UI 경로의 선택이 사정거리 표시 R6 거부 없이 끝나고 표시가 생긴다. 2026-12-02 H-1f1b21c2b에서 추가됐다.</summary>
    [Fact]
    public void ProductUserSelectionCreatesRangeDisplayOnActualPath()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext();
        HostSession session = scene.Session;
        using var runtime = HostMissionRuntime.Create(session, scene.Surface.Storage);
        PrepareBombTargets(scene);
        // 원형 표시로 고정한다. 0군은 사정거리 사용·원형 분기이며 반경 20으로 성장한다.
        scene.Types[158].Group = 0;
        scene.Types[158].Range = 20f;
        scene.Types[158].Flags2 &= ~0x30000u;
        var definitions = Assert.IsAssignableFrom<IRawSurfaceSpellAssetSource>(scene.Surface.Storage.Source()).Definitions;
        session.BuildGunTargetWorldDevices(definitions);
        session.BuildCursorManaWorldDevices();
        session.BuildCursorRangeWorldDevices((_, _) => { });
        int priest = PlacePriest(session, scene.Types);
        var screen = new Screen(4, 2);
        var driver = new HostFrameDriver(screen, new InputQueue());
        using var game = new ClientHostGame(driver, HostOptions.Parse([]));
        // 실제 진단을 별도 스트림에 보관해 검사 실행기의 표준 출력 JSON과 섞이지 않게 한다.
        using var diagnostic = new MemoryStream(); game.NativeOptions.Trace.Log.Stream = diagnostic;
        // 만들기 전에는 선택 수명 경계에서 명시 실패한다.
        Assert.False(session.HasActiveSelection);
        Assert.Throws<InvalidOperationException>(() => session.SelectViaActiveSelection((uint)priest, 0, 0));
        // Game 소유 선택의 실제 UI 경로는 사정거리 표시를 만든 뒤 끝까지 간다.
        _ = game.EnsureNativeUserSelection(session, scene.Types, scene.Surface.Storage);
        var failure = Assert.Throws<InvalidOperationException>(() => session.SelectViaActiveSelection((uint)priest, 0, 0));
        Assert.DoesNotContain("사정거리", failure.Message);
        Assert.Contains("SID " + priest, System.Text.Encoding.Latin1.GetString(diagnostic.ToArray()));
        // 같은 실제 풀에 사정거리 표시 객체가 살아 있다.
        Assert.Contains(Enumerable.Range(5, session.Pool.Capacity - 5),
            sid => session.Pool.Slot(sid)[10] == 104 && (session.Pool.Slot(sid)[11] & 3) == 0);
    }
}
