using System.Runtime.Versioning;
using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 HostPriestWorldLiveTests 형식이 있다.
namespace Netstorm.Client.Tests;

// H-1f3a4a2 빈 목록 설치 확인: 4a1 식별 결과가 없으므로 원문 순서 설치와 1.855 실패 접두 유지를 검사한다.
// 2026-12-07 1.862에서 H-1f3a4a2용으로 추가했다.
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>같은 세션에 원본 순서대로 열한 장치를 설치하고 실패 접두 뒤 같은 순서로 다시 준비한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void DevastationDevicesInstallInOriginalOrderWithRetryIntact()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext(prepare: false, deferHealing: true);
        HostSession session = scene.Session;
        var definitions = Assert.IsAssignableFrom<IRawSurfaceSpellAssetSource>(scene.Surface.Storage.Source()).Definitions;
        // 한 번만 준비하는土台다. 재시도 때는 Devastation 갈고리만 다시 설치한다(1.855 실패 접두와 같은 범위).
        PrepareFlyerWorld(scene);
        PrepareDudeMotion(scene);
        session.BuildBridgeEventWorldDevices();
        scene.Surface.BindNativeSurfaceLifetime(scene.Audio.PlayEffectAt);
        scene.Surface.BindNativeBombDevices();
        _ = PrepareGemReward(scene);
        session.BuildKernelWorldDevices((_, _) => { });

        // 원문 ConnectDevastation 순서다: 효과표→상태→소환→트리즌→힐→직접 피해→대상→활성화→정기→효과→Meltdown.
        // 상태는 장면이 원문 순서의 선행 위치에 미리 설치한다.
        var trace = new List<string>();
        session.PrepareBombEffectTypes(definitions, _ => 0u);
        trace.Add("types");
        Assert.NotNull(session.WorldBombStatusState);
        trace.Add("status");
        InstallDevastationDevices(scene, session, definitions, trace);
        string[] expected = ["types", "status", "summons", "treason", "heal", "strike", "targets", "activation", "regular", "effect", "meltdown"];
        Assert.Equal(expected, trace);
        // 설치 뒤 같은 세션의 전체 본체가 연결된다.
        Assert.NotNull(session.WorldWindSpell);
        Assert.NotNull(session.WorldManoSpell);
        Assert.NotNull(session.WorldBombTreason);
        Assert.NotNull(session.WorldBombStrike);
        Assert.NotNull(session.WorldBombTargets);
        Assert.NotNull(session.WorldBombBlast);
        Assert.NotNull(session.WorldBombRegular);
        Assert.NotNull(session.WorldBombEffect);
        Assert.NotNull(session.WorldMeltdown);
        // 같은 단계 재설치는 원본 중복 설치로 거부된다.
        Assert.Throws<InvalidOperationException>(session.BuildBombTreasonWorldDevices);
        Assert.Throws<InvalidOperationException>(session.BuildBombActivationWorldDevices);
        // 실패 접두: 전체 반납 뒤 같은 순서로 다시 준비된다.
        session.ReleaseNativeDevastationWorld();
        Assert.Throws<InvalidOperationException>(() => session.WorldBombStatusState);
        var retry = new List<string>();
        session.PrepareBombEffectTypes(definitions, _ => 0u);
        retry.Add("types");
        session.BuildBombStatusWorldDevices((_, _, _) => { });
        retry.Add("status");
        InstallDevastationDevices(scene, session, definitions, retry);
        Assert.Equal(trace, retry);
        Assert.NotNull(session.WorldBombEffect);
        Assert.NotNull(session.WorldMeltdown);
    }

    /// <summary>원문 순서의 Devastation 장치 일곱 종을 같은 세션에 설치한다.</summary>
    private static void InstallDevastationDevices(BombStrikeContext scene, HostSession session, IReadOnlyList<RiftTypeDefinition> definitions, List<string> trace)
    {
        scene.Audio.BindBombSummons(session);
        trace.Add("summons");
        session.BuildBombTreasonWorldDevices();
        trace.Add("treason");
        session.BuildBombHealingWorldDevices();
        trace.Add("heal");
        scene.Prepare();
        trace.Add("strike");
        session.BuildBombTargetWorldDevices();
        trace.Add("targets");
        session.BuildBombActivationWorldDevices();
        trace.Add("activation");
        session.BuildBombRegularWorldDevices();
        trace.Add("regular");
        session.BuildBombEffectWorldDevices(definitions, _ => 0u, (_, _, _, _, _, _) => { });
        trace.Add("effect");
        session.BuildMeltdownWorldDevices(_ => { });
        trace.Add("meltdown");
    }

    /// <summary>상태 주문 본체 없이 트리즌·힐·효과를 먼저 올리면 원문 순서 위반으로 거부된다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void DevastationOutOfOrderBuildIsRejected()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStatusContext(prepare: false);
        HostSession session = scene.Session;
        Assert.Throws<InvalidOperationException>(() => session.BuildBombTreasonWorldDevices());
        Assert.Throws<InvalidOperationException>(() => session.BuildBombHealingWorldDevices());
        var definitions = Assert.IsAssignableFrom<IRawSurfaceSpellAssetSource>(scene.Surface.Storage.Source()).Definitions;
        Assert.Throws<InvalidOperationException>(() => session.BuildBombEffectWorldDevices(definitions, _ => 0u, (_, _, _, _, _, _) => { }));
    }
}
