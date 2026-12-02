using System.Buffers.Binary;
using System.Runtime.Versioning;
using Netstorm.Assets;
using Netstorm.Client.Display;
using Netstorm.Client.Host;
using Netstorm.Client.Mission;
using Netstorm.Core.Original;

// 네 직접 피해를 실제 Native Session의 현재 피해·공장/Pop·빔/음향과 결합한다.
namespace Netstorm.Client.Tests;

/// <summary>같은 실제 장치의 준비·네 효과·현재 역할/권한·반납을 창 없이 검증한다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>제품의 같은 Native 풀/프레임/Player/표시와 음소거 음향을 소유한다.</summary>
    private sealed class BombStrikeContext : IDisposable
    {
        /// <summary>실제 같은 Native Session이다.</summary>
        public HostSession Session { get; }
        /// <summary>현재 Native TYPE owner다.</summary>
        public IReadOnlyList<OriginalTypeRecord> Types { get; }
        /// <summary>실제 첫 Client 후처리/전송/선택의 장기 owner다.</summary>
        public ClientSurfaceGlobals Surface { get; }
        /// <summary>실제 파일명/위치 음향을 음소거 관문에 연결한다.</summary>
        public HostMissionAudio Audio { get; }
        /// <summary>현재 보호 자산의 실제 선/연소/건설 장치다.</summary>
        public HostMissionBurning Visuals { get; }
        /// <summary>실제8비트 논리 화면이다.</summary>
        public Screen Screen { get; } = new(1024, 768);
        /// <summary>외부 thunderCrack 요청 위치를 관측하며 같은 실제 음향도 실행한다.</summary>
        public List<(float X, float Y)> Sounds { get; } = [];
        /// <summary>선택적 설치로 준비 전 거부도 확인한다. 힐을 지연해 Kernel 뒤 설치 순서를 검사할 수 있고 첫 Host 전에 같은 Source와 사제 안내 장치를 연결한다.</summary>
        [SupportedOSPlatform("windows")]
        public BombStrikeContext(bool prepare = true, bool actualTransmission = false, Action<HostStartupScene, RawPriestWorldEffects>? configurePriestEffects = null, bool deferHealing = false)
        {
            string? data = GameDataLocator.FindDataDirectory(); Assert.NotNull(data); var startup = new HostStartupScene(data); Audio = new(startup, () => 0); Audio.PushMute();
            (Session, Types, Surface) = WorldDeletionRootScene(sharedNative: true, bindPackets: false, actualSelectionRecheck: true, priestEffects: session => { var effects = Audio.BindPriest(session); configurePriestEffects?.Invoke(startup, effects); return effects; },
                firstDevices: owner => owner.BindNativeDamageableDevices(Audio.PlayDamageableSound), actualTransmission: actualTransmission);
            Session.WireTerrainPostPopGraph(); Session.BuildWorldDeletionRootDevices();
            Session.BuildTerrainBinding(Types, Session.TerrainDiagnostics, new() { SetResidenceOwner = Session.SetFortObjectOwner, Assertion = reason => throw new InvalidOperationException($"직접 피해 지형 진단:{reason}") }); Session.BuildRegionOwnershipDevices(Types);
            byte[] shp = startup.Files.ReadAllBytes("d/_shapes.shp"); IReadOnlyList<RiftTypeDefinition> definitions = MissionFortLoad.LoadTypeDefinitions(startup.Files); var logical = new uint[256];
            // 같은 보호 COL로 공통 소유자 색을 구성한다. TYPE/Player/풀을 다시 초기화하지 않는다.
            for (int index = 0; index < logical.Length; index++)
            {
                PaletteColor color = startup.Palette.Color((byte)index); logical[index] = color.Red | ((uint)color.Green << 8) | ((uint)color.Blue << 16);
            }
            var colors = new ClientColorSortInput(); colors.CaptureWithPrimary(logical); colors.OwnerTables.Initialize(colors.Primary, Types.Count, Session.BridgeState.BridgeType, new());
            Visuals = new(Session, startup, Screen, Types, definitions, Surface.Storage.Shapes, shp, Audio, colors.OwnerTables); Screen.SetClip(0, 0, Screen.Width, Screen.Height); Visuals.BindCurrentView(new(0, 0, 1024, 768));
            Session.BuildDudeSpawnTaskDevices(); Session.BuildGunImpactDevices(); Session.BindNativeDamageableWorld(); Session.BuildDamageOwnerWorldDevices((_, _) => throw new InvalidOperationException("직접 피해 검사에서 예상 밖 AI 로그")); Session.BuildPriestDamageWorldDevices();
            Session.BuildGeneralDamageWorldDevices(() => 0, () => throw new InvalidOperationException("예상 밖 경고 제거"), () => throw new InvalidOperationException("예상 밖 경고음"), () => throw new InvalidOperationException("예상 밖 경고문"));
            Session.BuildBombStatusWorldDevices((expression, file, line) => throw new InvalidOperationException($"직접 피해 펜스 진단:{expression} {file}:{line}"));
            Surface.Storage.BindResourceDevices(new()
            {
                Random = () => Session.Game, CarrierCheck = Session.CheckCarrierPostPop, DamageableRegular = Session.HandleDamageableResourceRegular, StartConstruction = Session.StartResourceConstruction,
                Destroy = Session.DestroyResourceObject, CarrierRegular = Session.HandleCarrierResourceRegular, GeyserRegistration = (_, _) => throw new InvalidOperationException("직접 피해의 예상 밖 간헐천 등록"),
            });
            if (!deferHealing) Session.BuildBombHealingWorldDevices(); if (prepare) Prepare();
        }
        /// <summary>실제 같은 음향과 관측을 현재 선택 위치에서 실행한다.</summary>
        public void Prepare() => Session.BuildBombStrikeWorldDevices((x, y) => { Sounds.Add((x, y)); Audio.PlayEffectAt(x, y, "thunderCrack.wav", 0); });
        /// <summary>실제 Host 자식을 외부 팔레트/음향보다 먼저 반납한다.</summary>
        public void Dispose() { Session.ReleasePlayerRecordViews(); Visuals.Dispose(); Audio.Dispose(); }
    }
    /// <summary>실제 생성자 표에서 주문 TYPE를 찾아 같은 Native 공장으로 생성한다.</summary>
    private static int StrikeParent(BombStrikeContext scene, uint table, int qa)
    {
        int type = Enumerable.Range(70, scene.Types.Count - 70).Single(kind => OriginalConstructors.Recipe(scene.Types[kind].ConstructorAddress)?.Vtable == table);
        int parent = scene.Session.BuildPlayerWorldHooks().Create!((uint)type, 2); Span<byte> raw = scene.Session.Pool.AllocatedBytes(parent); raw[34] = 1; BinaryPrimitives.WriteUInt16LittleEndian(raw[12..], (ushort)qa); LightningPosition(scene.Session, parent, 50, 60); Assert.Equal(table, BinaryPrimitives.ReadUInt32LittleEndian(raw)); return parent;
    }
    /// <summary>동일 실제 지면의 건강한 사제와 별도 시전 QA를 준비한다.</summary>
    private static (int Target, int Qa) StrikeActors(BombStrikeContext scene)
    {
        int target = PlacePriest(scene.Session, scene.Types, 0, 9); RawHp(scene.Session, target, 10000); int qa = scene.Session.BuildPlayerWorldHooks().Create!(158, 2); LightningPosition(scene.Session, qa, 50, 60); return (target, qa);
    }
    /// <summary>조립은 현재 Pool/Player/난수/시각/Kernel을 보존하고 장기 역할을 매번 읽는다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeBombStrikePreparationReadsCurrentOwnersWithoutInitialization()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext(false); HostSession session = scene.Session; Assert.Throws<InvalidOperationException>(() => session.ApplyWorldBombStrike(0, 0));
        byte[] players = session.PlayerRecords.ToArray(); uint random = session.Game.State(), free = session.Pool.FreeCount; int kernel = session.Kernel.Size(); double now = session.ProcessTime.Value; scene.Prepare();
        Assert.Equal(players, session.PlayerRecords); Assert.Equal(random, session.Game.State()); Assert.Equal(free, session.Pool.FreeCount); Assert.Equal(kernel, session.Kernel.Size()); Assert.Equal(now, session.ProcessTime.Value); Assert.Same(session.Pool, session.WorldBombStrike.Pool); Assert.Throws<InvalidOperationException>(scene.Prepare);
        session.Gameplay.Authority.Boss = false; session.GameAux.GravityEffectTypeBox.Value = 0xffffffae; session.GameAux.MeteorEffectTypeBox.Value = 0xffffffb1; session.GameAux.WindFlyerTypeBox.Value = 0xffffff8a;
        Assert.Equal(0u, session.WorldBombStrikeState.ReadBoss()); Assert.Equal(0xffffffaeu, session.WorldBombStrikeState.ReadFirstEffectType()); Assert.Equal(0xffffffb1u, session.WorldBombStrikeState.ReadHailEffectType()); Assert.Equal(0xffffff8au, session.WorldBombStrikeState.ReadSpecialType());
    }
    /// <summary>네 원문 VT 모두 실제 HP/표시 또는 Native 버스트/Pop을 선택하고 QA 제외는 아무 효과도 만들지 않는다.</summary>
    [Theory, SupportedOSPlatform("windows")]
    [InlineData(0x502908u)]
    [InlineData(0x5029d0u)]
    [InlineData(0x502aa8u)]
    [InlineData(0x502b70u)]
    public void NativeBombStrikeUsesActualDamageBurstsAndLightning(uint table)
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext(); HostSession session = scene.Session; var actors = StrikeActors(scene); int parent = StrikeParent(scene, table, actors.Qa); scene.Visuals.PrepareFrame(2, 1);
        Assert.Same(session.Pool, session.WorldBombStrike.Pool); session.ApplyWorldBombStrike(parent, actors.Target);
        int hp = BinaryPrimitives.ReadInt32LittleEndian(session.Pool.Slot(actors.Target)[26..]); Assert.InRange(hp, 1, 10000);
        if (table == 0x5029d0) { Assert.Equal(9500, hp); Assert.Equal(1, session.WorldLightning.Size); Assert.Single(scene.Sounds); }
        if (table == 0x502aa8) { Assert.Equal(1, session.WorldLightning.Size); Assert.Single(scene.Sounds); }
        if (table == 0x502908) { Assert.Equal(8000, hp); Assert.Contains(Enumerable.Range(1, session.Pool.Capacity - 1), sid => session.Pool.Slot(sid)[10] == session.GameAux.GravityEffectTypeBox.Value && (session.Pool.Slot(sid)[11] & 7) == 0); }
        byte[] raw = session.Pool.Slot(actors.Target).ToArray(); uint random = session.Game.State(), free = session.Pool.FreeCount; int lights = session.WorldLightning.Size, sounds = scene.Sounds.Count;
        BinaryPrimitives.WriteUInt16LittleEndian(session.Pool.AllocatedBytes(parent)[12..], (ushort)actors.Target); session.ApplyWorldBombStrike(parent, actors.Target); Assert.Equal(raw, session.Pool.Slot(actors.Target).ToArray()); Assert.Equal(random, session.Game.State()); Assert.Equal(free, session.Pool.FreeCount); Assert.Equal(lights, session.WorldLightning.Size); Assert.Equal(sounds, scene.Sounds.Count);
    }
    /// <summary>실제 생성은 현재 바뀐 효과 TYPE를 사용하며 같은 무적·Boss/특별 대상 관문을 읽는다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeBombStrikeCurrentEffectAndAuthorityUseActualWorld()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext(); HostSession session = scene.Session; var actors = StrikeActors(scene); int parent = StrikeParent(scene, 0x502908, actors.Qa);
        session.GameAux.GravityEffectTypeBox.Value = 176; session.GameAux.MissionSettings[2] = 1; session.ApplyWorldBombStrike(parent, actors.Target);
        Assert.Equal(10000, BinaryPrimitives.ReadInt32LittleEndian(session.Pool.Slot(actors.Target)[26..]));
        Assert.Contains(Enumerable.Range(1, session.Pool.Capacity - 1), sid => session.Pool.Slot(sid)[10] == 176 && (session.Pool.Slot(sid)[11] & 7) == 0);
        session.GameAux.MissionSettings[2] = 0; session.GameAux.WindFlyerTypeBox.Value = 158; session.Gameplay.Authority.Boss = false; session.ApplyWorldBombStrike(parent, actors.Target);
        Assert.Equal(10000, BinaryPrimitives.ReadInt32LittleEndian(session.Pool.Slot(actors.Target)[26..])); Assert.Equal(0, session.Pool.Slot(actors.Target)[11] & 3);
        session.GameAux.WindFlyerTypeBox.Value = 138;
    }
    /// <summary>Host/Player 반납 뒤 공개 효과와 보관한 현재 전역 조회가 첫 쓰기/난수 전에 거부된다.</summary>
    [Theory, SupportedOSPlatform("windows")]
    [InlineData(false)]
    [InlineData(true)]
    public void NativeBombStrikeRejectsRetiredWorld(bool players)
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext(); HostSession session = scene.Session; var actors = StrikeActors(scene); int parent = StrikeParent(scene, 0x5029d0, actors.Qa); BombStrikeState state = session.WorldBombStrikeState;
        if (players) session.ReleasePlayerRecordViews(); else session.ReleasePlayerProcesses(); uint random = session.Game.State(); byte[] raw = session.Pool.Slot(actors.Target).ToArray();
        Assert.Throws<ObjectDisposedException>(() => session.ApplyWorldBombStrike(parent, actors.Target)); Assert.Throws<ObjectDisposedException>(() => session.MayTargetWorldBombStrike(parent, actors.Target)); Assert.Throws<ObjectDisposedException>(() => state.ReadBoss()); Assert.Equal(random, session.Game.State()); Assert.Equal(raw, session.Pool.Slot(actors.Target).ToArray());
    }
    /// <summary>실제 COL·SHP·음소거 음향과 고정 pane 타원을 같은 Game 표면에 출력한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeEvilRayUsesActualShapeAudioPaletteAndFixedClip()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext(); HostSession session = scene.Session; using var runtime = HostMissionRuntime.Create(session, scene.Surface.Storage);
        scene.Visuals.SetView(0, 0, new(0, 0, 1024, 768)); int source = session.BuildPlayerWorldHooks().Create!(70, 2); LightningPosition(session, source, 20, 21);
        session.Pool.AllocatedBytes(source)[40] = 0; session.GameAux.ParticleSourceBox.Value = (uint)source; scene.Visuals.PrepareFrame(1, 1);
        EvilRayVisualProcess effect = Assert.IsType<EvilRayVisualProcess>(session.AddWorldEvilRay(source)); effect.RunFrame(); Assert.Equal(1, effect.Fields.Total); Assert.True(session.EvilRayShapeWidth(source) > 0);
        byte[] pixels = scene.Screen.Lock(); try { Array.Fill(pixels, (byte)199); } finally { scene.Screen.Unlock(); }
        scene.Visuals.DrawCollected(effect.Fields.Registration.Token, new(0, 0, 1, 1)); pixels = scene.Screen.Lock(); try { Assert.Contains(pixels, value => value != 199); } finally { scene.Screen.Unlock(); }
        Assert.Equal(new ScreenRect(0, 0, 1024, 768), scene.Screen.Clip);
    }
}
