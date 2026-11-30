using System.Buffers.Binary;
using System.Runtime.Versioning;
using Netstorm.Client.Host;

// 공통 객체 명령을 실제 Native 현재 소유권/가상98·삭제와 준비/반납에 대조한다.
namespace Netstorm.Client.Tests;

/// <summary>창 없는 같은 실제 Session의 공통 명령 결합 검사다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>준비는 현재 게임값을 유지하고 상태 getter가 다음 변경을 읽으며 반납 뒤 재대여를 거부한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeObjectCommandPreparationSharesCurrentStateAndLifetime()
    {
        using var scene = new BombStrikeContext(); HostSession session = scene.Session; Assert.Throws<InvalidOperationException>(() => session.WorldObjectCommand); uint random = session.Game.State(), free = session.Pool.FreeCount; byte[] players = session.PlayerRecords.ToArray(); int count = session.Kernel.Size();
        session.BuildObjectCommandWorldDevices(); Assert.Same(session.Pool, session.WorldObjectCommand.Pool); Assert.Equal(random, session.Game.State()); Assert.Equal(free, session.Pool.FreeCount); Assert.Equal(players, session.PlayerRecords); Assert.Equal(count, session.Kernel.Size()); Assert.Throws<InvalidOperationException>(session.BuildObjectCommandWorldDevices);
        session.Gameplay.Player.BattleOwner = 4; session.WorldGlobals.Editor = 3; session.WorldGlobals.MissionPost = false; Assert.Equal(4u, session.WorldObjectCommandState.LocalOwner!()); Assert.True(session.WorldObjectCommandState.Editor!()); Assert.False(session.WorldObjectCommandState.Mission!()); session.WorldGlobals.Editor = 0; session.WorldGlobals.MissionPost = true; Assert.False(session.WorldObjectCommandState.Editor!()); Assert.True(session.WorldObjectCommandState.Mission!());
        Assert.Equal(0u, session.WorldObjectCommand.Command(0, uint.MaxValue)); session.ReleasePlayerRecordViews(); Assert.Throws<ObjectDisposedException>(() => session.WorldObjectCommand);
    }
    /// <summary>현재 로컬 소유자 변경은 기존 실제 가상 소유권 분배로 도달한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeObjectCommandOwnerUsesActualCurrentOwnership()
    {
        using var scene = new BombStrikeContext(); var session = scene.Session; session.BuildObjectCommandWorldDevices(); using var runtime = HostMissionRuntime.Create(session, scene.Surface.Storage); int parent = ActivationParent(scene, 0x502370);
        session.Gameplay.Player.BattleOwner = 4; Assert.Equal(1u, session.WorldObjectCommand.Command(parent, 0x030000af)); Assert.Equal(4, session.Pool.Slot(parent)[34]); session.Gameplay.Player.BattleOwner = 2; Assert.Equal(1u, session.WorldObjectCommand.Command(parent, 0xff0000af)); Assert.Equal(2, session.Pool.Slot(parent)[34]); Assert.False(session.Gameplay.RuntimeCallActive(session));
    }
    /// <summary>일반 모드 Hurt는 처리만 하고 현재 Editor를 켜면 실제 사제98 피해로 HP1을 남긴다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeObjectCommandHurtUsesCurrentModeAndActualPriestDamage()
    {
        var tells = new List<string>();
        using var scene = new BombStrikeContext(configurePriestEffects: (startup, effects) =>
        {
            effects.Shield.Translate = source =>
            {
                string language = startup.Configuration.Configuration.Get("currentLanguage") ?? "english"; byte[]? bytes = startup.Files.TryReadAllBytes("d/xlat." + language); var table = bytes is null ? null : Netstorm.Assets.XlatTable.FromFileBytes(bytes);
                return System.Text.Encoding.Latin1.GetString(Netstorm.Core.Original.ExtendedText.EncodeDisplayText(table?.Translate(source) ?? source));
            };
            // 실제 Tell 설정/본문 판독을 실행하고 창 출력 경계에서 본문을 기록한다.
            effects.Shield.Tell = target => { var result = startup.ShowTell(target, 0, null, (body, _, _, _) => { tells.Add(body); return (uint)tells.Count; }); Assert.True(result.Found); };
        });
        var session = scene.Session; session.BuildObjectCommandWorldDevices(); using var runtime = HostMissionRuntime.Create(session, scene.Surface.Storage); int priest = PlacePriest(session, scene.Types, 0, 9); RawHp(session, priest, 10000); session.WorldGlobals.Editor = 0; session.WorldGlobals.MissionPost = false;
        Assert.Equal(1u, session.WorldObjectCommand.Command(priest, 0x030000e2)); Assert.Equal(10000, BinaryPrimitives.ReadInt32LittleEndian(session.Pool.Slot(priest)[26..])); session.WorldGlobals.Editor = 1; Assert.Equal(1u, session.WorldObjectCommand.Command(priest, 0x030000e2)); Assert.Equal(1, BinaryPrimitives.ReadInt32LittleEndian(session.Pool.Slot(priest)[26..])); Assert.NotEmpty(Assert.Single(tells)); Assert.False(session.Gameplay.RuntimeCallActive(session));
    }
    /// <summary>삭제는 기존 실제 루트 가상 삭제를 사용하고 개발용 진단은 일반 메뉴로 대체하지 않는다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeObjectCommandDestroysThroughActualRootAndKeepsDiagnosticFailure()
    {
        using var scene = new BombStrikeContext(); var session = scene.Session; session.BuildObjectCommandWorldDevices(); using var runtime = HostMissionRuntime.Create(session, scene.Surface.Storage); int parent = scene.Surface.Storage.CreateAsset(152, 2); Assert.Equal(0, session.Pool.Slot(parent)[11] & 3); Assert.Equal(1u, session.WorldObjectCommand.Command(parent, 0x03000015)); Assert.NotEqual(0, session.Pool.Slot(parent)[11] & 3);
        Assert.Throws<InvalidOperationException>(() => session.WorldObjectCommand.Command(0, 0x0300006e)); Assert.False(session.Gameplay.RuntimeCallActive(session));
    }
}
