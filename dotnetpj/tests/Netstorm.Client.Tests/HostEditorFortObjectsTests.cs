using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 기존 Editor Object 조립이 실제 Native 장기 모드/직렬화/공통 생성·Pop을 쓰는지 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>같은 실제 Native 장면에서 Editor 객체 부모의 무초기화 조립과 기존 완료 몸체 연결을 확인한다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>실제 Fort prefix의 모드 입력만 준비하며 World 적재/완료와 시계·난수는 변경하지 않는다.</summary>
    private static void EditorObjectModes(HostSession session)
    {
        session.OwnerMode.Fort = true; session.OwnerMode.Battle = false; session.OwnerMode.Challenge = false;
        session.BridgeState.Battle = false; session.BridgeState.Mission = false;
        session.WorldGlobals.Editor = 1; session.WorldGlobals.MissionPost = true;
        session.MissionPlayer.FortMode = true; session.MissionPlayer.TemplateOwner = 1;
        session.Gameplay.FullDeckBox.Value = 1; session.Gameplay.FortKeepGenus.Value = uint.MaxValue;
    }

    /// <summary>장기 직렬화 값을 유지하고 동일 실제 모드/빈 Fort 후처리를 사용하며 별도 미션 로더를 바꾸지 않는다.</summary>
    [Fact]
    public void EditorObjectsSharePreparedSerializationAndActualFinishOwner()
    {
        var (session, _, surface) = WorldDeletionRootScene(sharedNative: true);
        try
        {
            EditorObjectModes(session); var serial = session.Templates.SerializationGlobals;
            serial.Version = 17; serial.LoadingDepth = 19; serial.Scope = 23; serial.OwnerSavedMask = 29; serial.BattleSavedMask = 31;
            uint random = session.Game.State(), crt = session.Crt.State();
            var actual = session.BuildEditorFortObjects(surface);
            Assert.Same(session.Pool, actual.Objects.Pool());
            Assert.Equal((17u, 19u, 23u, 29u, 31u), (actual.State.Version, actual.State.LoadingDepth, actual.State.Scope, actual.State.OwnerSavedMask, actual.State.BattleSavedMask));
            Assert.True(actual.State.Special); Assert.False(actual.State.Mission); Assert.True(actual.State.Fort); Assert.True(actual.State.ChaffMode);
            Assert.True(surface.IslandModes.Special); Assert.True(surface.IslandModes.Fort); Assert.True(surface.IslandModes.ChaffMode);
            Assert.Equal(random, session.Game.State()); Assert.Equal(crt, session.Crt.State()); Assert.False(session.NativeLoaded);
            // 없는 실제 Terr/Chaff는 버전 쓰기만 수행하고 Editor의 원문 FinishOwner는 자연 반환한다.
            var fort = new FortTemplate(); fort.Territories[0] = new() { Version = 2 };
            actual.Objects.Load(fort, 1, 0, 1);
            Assert.Equal(0u, serial.Version); Assert.Equal(19u, serial.LoadingDepth); Assert.Equal(23u, serial.Scope);
            Assert.Equal(random, session.Game.State()); Assert.Equal(crt, session.Crt.State()); Assert.False(session.NativeLoaded);
            session.Gameplay.FullDeckBox.Value = 0; session.Gameplay.FortKeepGenus.Value = 37;
            Assert.False(actual.State.IsFortDestroyBlocked()); Assert.Equal(37u, actual.State.FortKeepGenus());
            session.ReleasePlayerRecordViews();
            Assert.Throws<InvalidOperationException>(() => session.BuildEditorFortObjects(surface));
        }
        finally { session.ReleasePlayerRecordViews(); }
    }

    /// <summary>실제 사제를 같은 Factory/Owner/HP와 전체 Pop에 보내 목록·좌표·장기 깊이에 반영한다.</summary>
    [Fact]
    public void EditorObjectCreatesPriestThroughActualNativeDevices()
    {
        List<byte[]> sent = [];
        var (session, types, surface) = WorldDeletionRootScene(sharedNative: true, transmitted: packet => sent.Add(packet.ToArray()));
        try
        {
            EditorObjectModes(session); session.Templates.SerializationGlobals.Version = 2; session.SetWorldLoadingDepth(1);
            TerrainStampHooks stamp = session.BuildTerrainStampHooks(types);
            int ground = stamp.Create!(97, 1); stamp.Pop!(ground, 50, 60, 0x02000061);
            var actual = session.BuildEditorFortObjects(surface);
            var record = new FortObject
            {
                StoredType = 158, Type = 158, Position = 0, Owner = 1, Frame = 0, QuantityByte = 0, QuantityWord = 0,
                BridgeFrame = 0, LegacyState = 0, FactoryState = 0, Contents = new(),
            };
            int sid = actual.Objects.Object(record, 50, 60, 1);
            Assert.Equal(158, session.Pool.Slot(sid)[10]); Assert.Equal(1, session.Pool.Slot(sid)[34]);
            Assert.Contains((uint)sid, session.SidLists.Priests.Items().ToArray());
            Assert.Contains(sent, packet => packet.Length >= 6 && BitConverter.ToUInt16(packet, 4) == sid);
            Assert.Equal(50f, BitConverter.ToSingle(session.Pool.Slot(sid).Slice(14, 4)));
            Assert.Equal(60f, BitConverter.ToSingle(session.Pool.Slot(sid).Slice(18, 4)));
            Assert.Equal(1u, actual.State.LoadingDepth); Assert.Equal(1u, surface.Storage.LoadingDepth);
            session.SetWorldLoadingDepth(0); Assert.Equal(0u, actual.State.LoadingDepth); Assert.False(session.NativeLoaded);
        }
        finally { session.ReleasePlayerRecordViews(); }
    }

    /// <summary>독립/다른 Surface와 미준비 모드는 직렬화·섬 모드 쓰기 전에 거부한다.</summary>
    [Fact]
    public void EditorObjectsRejectUnpreparedModeAndDifferentOwnerBeforeWrites()
    {
        var (session, _, surface) = WorldDeletionRootScene(sharedNative: true);
        try
        {
            session.OwnerMode.Fort = false; surface.IslandModes.Special = false;
            session.Templates.SerializationGlobals.Version = 17;
            Assert.Throws<InvalidOperationException>(() => session.BuildEditorFortObjects(surface));
            Assert.Equal(17u, session.Templates.SerializationGlobals.Version); Assert.False(surface.IslandModes.Special);
            var game = new ClientGameplayGlobals(); var local = new ClientLocalStateGlobals(game, new());
            var other = new ClientSurfaceGlobals(game, new(local), new(), () => 0);
            Assert.Throws<ArgumentException>(() => session.BuildEditorFortObjects(other));
            Assert.Throws<ArgumentNullException>(() => session.BuildEditorFortObjects(null!));
            Assert.False(surface.IslandModes.Special); Assert.False(session.NativeLoaded);
        }
        finally { session.ReleasePlayerRecordViews(); }
    }
}
