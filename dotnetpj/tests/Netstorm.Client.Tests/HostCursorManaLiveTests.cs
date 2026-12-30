// 실제 세션의 마나 표시 논리·프로세스·게임 시계 결선을 검증한다.
using System.Buffers.Binary;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Core.Original;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 HostPriestWorldLiveTests 형식이 있다.
namespace Netstorm.Client.Tests;

// H-1f1b21c2 마나 표시 결선을 검사한다. 2026-12-02 H-1f1b21c2에서 추가됐다.
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>중복 설치·미설치·Form WORD 범위를 먼저 거부한다.</summary>
    [Fact]
    public void CursorManaWorldNeedsSingleInstallAndWordForm()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext();
        HostSession session = scene.Session;
        using var runtime = HostMissionRuntime.Create(session, scene.Surface.Storage);
        Assert.Throws<InvalidOperationException>(() => session.ShowCursorMana(50, 0));
        session.BuildCursorManaWorldDevices();
        Assert.Same(session.WorldCursorMana, session.WorldCursorMana);
        Assert.Throws<InvalidOperationException>(() => session.BuildCursorManaWorldDevices());
        Assert.Throws<ArgumentOutOfRangeException>(() => session.ShowCursorMana(50, 0x10000u));
    }

    /// <summary>실제 Game UI 경로의 선택이 마나 표시를 만들고 시계·idle·반납을 원문 순서로 돈다.</summary>
    [Fact]
    public void CursorManaShowsMovesIdlesAndRetiresOnActualPaths()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext();
        HostSession session = scene.Session;
        using var runtime = HostMissionRuntime.Create(session, scene.Surface.Storage);
        PrepareBombTargets(scene);
        var definitions = Assert.IsAssignableFrom<IRawSurfaceSpellAssetSource>(scene.Surface.Storage.Source()).Definitions;
        session.BuildGunTargetWorldDevices(definitions);
        session.BuildCursorManaWorldDevices();
        int priest = PlacePriest(session, scene.Types);
        // 마나 표시의 원문 조건(Flags1 0x10000000)을 실제 TYPE에 둔다.
        scene.Types[158].Flags1 |= 0x10000000u;
        CursorManaProcess shown = session.ShowCursorMana(priest, 0);
        Assert.Equal(priest, shown.Parent());
        Assert.Equal(50u, session.WorldCursorMana.ProcessType);
        // 생성 직후 8개 원형 표시가 살아 있다.
        List<int> markers = Markers(shown);
        Assert.Equal(8, markers.Count);
        // 한 프레임 뒤 반경이 커지고 표시가 이동한다.
        float before = BitConverter.ToSingle(shown.Fields.Bytes, 0x90);
        session.ProcessTime.Value += .125;
        session.Kernel.RunFrame();
        float grown = BitConverter.ToSingle(shown.Fields.Bytes, 0x90);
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

    /// <summary>현재 필드 목록의 살아 있는 표시 SID를 순서대로 읽는다.</summary>
    private static List<int> Markers(CursorManaProcess shown)
    {
        // 0이 아닌 목록 항목만 실제 표시로 센다.
        var result = new List<int>();
        // 표시 객체의 필드 목록 8칸을 돌며 살아 있는 표시 SID를 모은다.
        for (int index = 0; index < 8; index++)
        {
            int sid = unchecked((int)BinaryPrimitives.ReadUInt32LittleEndian(shown.Fields.Bytes.AsSpan(12 + 4 * index, 4)));
            if (sid != 0) result.Add(sid);
        }
        return result;
    }
}
