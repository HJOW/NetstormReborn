using System.Runtime.Versioning;
using Netstorm.Core.Original;

// 총 표적과 주문 힐이 같은 현재 상태를 설치 순서와 무관하게 공유한다.
namespace Netstorm.Client.Tests;

/// <summary>월드 적재 전 총 표적과 후단 주문의 원문 순서를 검증한다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>총 표적을 먼저 조립해도 나중의 힐이 같은 상태와 현재 값을 보존한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void GunTargetCanPrecedeHealingAndSharesCurrentState()
    {
        if (!OperatingSystem.IsWindows()) return;
        var (session, _, surface) = WorldDeletionRootScene(sharedNative: true, bindPackets: false);
        try
        {
            var source = Assert.IsAssignableFrom<IRawSurfaceSpellAssetSource>(surface.Storage.Source());
            session.BuildGunTargetWorldDevices(source.Definitions); var state = session.WorldGunTargetState; state.SunFenceType = 151;
            session.BuildFlareWorldDevices((_, _, _, _) => throw new InvalidOperationException("예상 밖 플레어 음향"));
            session.BuildBombStatusWorldDevices((expression, file, line) => throw new InvalidOperationException($"주문 진단 {expression} {file}:{line}"));
            surface.Storage.BindResourceDevices(new()
            {
                Random = () => session.Game, CarrierCheck = session.CheckCarrierPostPop, DamageableRegular = session.HandleDamageableResourceRegular, StartConstruction = session.StartResourceConstruction,
                Destroy = session.DestroyResourceObject, CarrierRegular = session.HandleCarrierResourceRegular, GeyserRegistration = (_, _) => throw new InvalidOperationException("예상 밖 간헐천 등록"),
            });
            session.BuildBombHealingWorldDevices();
            Assert.Same(state, session.WorldGunTargetState); Assert.Equal(151u, session.WorldGunTargetState.SunFenceType);
        }
        finally { session.ReleasePlayerRecordViews(); }
    }
}
