using System.Buffers.Binary;
using System.Text;
using Netstorm.Assets;
using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 신규 자료의 실제 파일/현재 Player/SP/Core와 부분 실패를 검증한다.
namespace Netstorm.Client.Tests;

/// <summary>신규 Fort 부모가 원래 장기 저장소와 난수를 공유하는지 검사한다.</summary>
public sealed partial class HostSessionNewFortTests
{
    /// <summary>보호 자산은 읽기만 하고 새 manager·파일은 임시 작업 경로에 설치한다.</summary>
    private sealed class Scene : IDisposable
    {
        /// <summary>검사 작업본 경로의 수명이다.</summary>
        public readonly EditorTempRoot Temp = new();
        /// <summary>같은 실제 이관 완료 장부/작업 namespace다.</summary>
        public readonly EditorCatalogWorkspace Workspace;
        /// <summary>같은 실제 장기 SP와 게임 난수다.</summary>
        public readonly ClientSpGlobals Sp;
        /// <summary>검사 대상의 실제 Session이다.</summary>
        public readonly HostSession Session;
        /// <summary>같은 실제 표면과 Template의 저장자다.</summary>
        public readonly NativeFortSnapshot Snapshot;
        /// <summary>신규 seed의 상위 WORD 보존 입력이다.</summary>
        public readonly UIntBox Seed = new() { Value = 0xface0099 };
        /// <summary>실제 설정과 등록을 공유한다.</summary>
        public readonly ConfigInterface Config = new(null);
        /// <summary>생성을 선택하지 않는 실제 등록 설정이다.</summary>
        public readonly FortSubscriberLoadHooks Registration;
        /// <summary>실제 작업본 이름이다.</summary>
        public readonly string Path;
        /// <summary>제목 호출의 관측 횟수다.</summary>
        public int Titles;
        /// <summary>실제 자산/Pool/표/보상/SP와 빈 새 manager를 준비한다. World 적재를 합성하지 않는다.</summary>
        public Scene(bool editor, bool manager = true)
        {
            string? data = GameDataLocator.FindDataDirectory(); Assert.NotNull(data);
            var startup = new HostStartupScene(data); var game = new ClientGameplayGlobals(new());
            var local = new ClientLocalStateGlobals(game, new()); var kernel = new Kernel();
            var templates = new CampaignTemplateStorage(); var crt = new UIntBox { Value = 1 };
            Sp = new(new(17), crt, new(), () => 1760000000); Sp.Store.Initialize();
            var surface = new ClientSurfaceGlobals(game, new(local), kernel, () => 0,
                installDevices: owner => owner.Storage.BindSerializationGlobals(templates.SerializationGlobals));
            surface.Storage.Links.Mission = false;
            var assets = new HostAssetTables(startup, surface.Storage);
            Session = new(kernel, Sp.Random, CrtRandom.Borrow(crt), sharedSp: Sp.Store, sharedCrtBox: crt,
                sharedGameplay: game, pool: surface.Storage.Pool, sharedLocal: local, sharedTemplates: templates,
                sharedWorldFrames: assets.Frames, sharedSurface: surface);
            Session.BindSpReseed(Sp.Reseed); Session.BuildTerrainPopDevices(surface.Storage.Types, assets.Shapes);
            Session.BuildFortObjectDevices(surface.Storage.Types, assets.Frames);
            Session.MissionPlayer.TemplateOwner = 1; Session.MissionPlayer.BattleOwner = 1; Session.MissionPlayer.PlayerKnown = 1;
            game.World.Editor = editor ? 1u : 0u; game.World.MissionPost = editor; game.CoreData.Select(game.Player, 0, 1, 1);
            game.CoreData.Current.Span.Fill(0xdd); Session.Sp.Set(1, BitConverter.SingleToUInt32Bits(750f));
            Directory.CreateDirectory(Temp.Work);
            Directory.CreateDirectory(Temp.Source);
            Workspace = new(new GameFileSystem(Temp.Source, []), Temp.Work, [Temp.Source]);
            EditorFiles files = Workspace.Files; Path = files.ResolvePath("new.fort");
            if (manager) NewFortManagerDevices.CreateNewEditorFortManager(templates, files, 1, Path, 0);
            Session.BindTemplateAllocationBytes((_, bytes) => bytes.Clear()); Session.BuildTemplateSaveDevices(surface.Storage.Types, files.Writer());
            Snapshot = new(surface, templates, _ => 0); Config.Set("registeredSubId", "731");
            Registration = ClientFortSubscriberRegistration.Build(Config, new(), Session.Crt,
                () => throw new IOException("설정 ID에서는 시각 미선택"), () => throw new IOException("설정 ID에서는 clock 미선택"),
                (_, _) => throw new IOException("설정 ID에서는 생성 로그 미선택"));
        }
        /// <summary>실제 현재 제목 변경을 관측한다.</summary>
        public void Title() => Titles++;
        /// <summary>검사 대상 전체 신규 자료 호출이다.</summary>
        public void Create(Func<string, string>? translate = null, Action? title = null) => Session.CreateEditorFortData(Snapshot, Sp, Seed,
            Registration, translate ?? (key => key), (key, value) => Config.Set(key, value), title ?? Title);
        /// <summary>제품 stream의 실제 현재 섹션 바이트다.</summary>
        public byte[] Section(string name) => Session.Templates.Template(1).Section(name).ToArray();
        /// <summary>실제 Player/프로세스 뷰를 반납한 뒤 작업 디렉토리를 제거한다.</summary>
        public void Dispose() { Session.ReleasePlayerRecordViews(); Workspace.Dispose(); Temp.Dispose(); }
    }

    /// <summary>편집/일반 신규 자료가 현재 SP를 비우고 같은 Core·ID·120BYTE·Money/State를 기록한다.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void NewFortWritesActualSharedSectionsAndPlayerState(bool editor)
    {
        using var scene = new Scene(editor); Memory<byte> core = scene.Session.Gameplay.CoreData.Current;
        scene.Create(_ => "New handle");
        Assert.Equal(731u, scene.Session.WorldGlobals.MySubscriber); Assert.Equal("New handle", scene.Config.Configuration.Get("fort.mySubHandle"));
        Assert.Equal(2, scene.Titles); Assert.Equal(0f, BitConverter.UInt32BitsToSingle(scene.Session.Sp.Get(1)));
        Assert.Equal(1u, scene.Session.Gameplay.CoreData.Active); Assert.True(core.Equals(scene.Session.Gameplay.CoreData.Current));
        Assert.Equal(new byte[10], core.ToArray()); Assert.Equal(0xface0000u, scene.Seed.Value & 0xffff0000u); Assert.NotEqual(0u, scene.Seed.Value & 0xffffu);
        byte[] subscriber = scene.Section("Subscriber"); Assert.Equal(731u, BinaryPrimitives.ReadUInt32LittleEndian(subscriber));
        Assert.Equal(10, BinaryPrimitives.ReadInt16LittleEndian(subscriber.AsSpan(4))); Assert.Equal("New handle", Encoding.Latin1.GetString(subscriber.AsSpan(6)));
        byte[] territory = scene.Section("Territory"); Assert.Equal(120, territory.Length);
        if (editor) Assert.Equal(new byte[120], territory);
        else { Assert.Equal(new byte[] { 7, 1, 17 }, territory[..3]); Assert.InRange(territory[3], (byte)1, (byte)254); Assert.Equal(new byte[116], territory[4..]); }
        Assert.Equal(4, scene.Section("Money").Length); Assert.Equal(editor ? 0 : 276, scene.Section("CoreData").Length);
        Assert.Equal(editor ? 2 : 0, scene.Session.CurrentPlayerTemplateState(1).Span[17]);
        Assert.True(File.Exists(scene.Path)); Assert.NotEmpty(File.ReadAllBytes(scene.Path));
        Assert.False(scene.Session.NativeLoaded); Assert.False(scene.Session.Gameplay.Borrowed());
    }

    /// <summary>번역 실패 이전 Subscriber=-1만 쓰며 기존 이름/ID섹션·SP·Core·난수는 보존한다.</summary>
    [Fact]
    public void TranslationFailurePreservesEarlierSubscriberWriteOnly()
    {
        using var scene = new Scene(true); scene.Session.WorldGlobals.MySubscriber = 100;
        byte[] handle = scene.Session.HandleBuffer.ToArray(), core = scene.Session.Gameplay.CoreData.Current.ToArray();
        uint random = scene.Sp.Random.State(), crt = scene.Session.Crt.State();
        Assert.Throws<IOException>(() => scene.Create(_ => throw new IOException("번역 중단")));
        Assert.Equal(uint.MaxValue, scene.Session.WorldGlobals.MySubscriber); Assert.Equal(handle, scene.Session.HandleBuffer);
        Assert.Equal(core, scene.Session.Gameplay.CoreData.Current.ToArray()); Assert.Equal(random, scene.Sp.Random.State()); Assert.Equal(crt, scene.Session.Crt.State());
        Assert.Equal(750f, BitConverter.UInt32BitsToSingle(scene.Session.Sp.Get(1))); Assert.Empty(scene.Section("Subscriber")); Assert.Equal(0, scene.Titles);
    }

    /// <summary>두 번째 제목 실패는 앞서 저장한 ID/Core/seed/SP를 보존하고 Territory/Money/최종 State를 실행하지 않는다.</summary>
    [Fact]
    public void LateTitleFailureKeepsWrittenSubscriberWithoutCompletingTail()
    {
        using var scene = new Scene(true); int titles = 0;
        Assert.Throws<IOException>(() => scene.Create(title: () => { if (++titles == 2) throw new IOException("후반 제목 중단"); }));
        Assert.Equal(731u, BinaryPrimitives.ReadUInt32LittleEndian(scene.Section("Subscriber"))); Assert.Equal(2, titles);
        Assert.Equal(0f, BitConverter.UInt32BitsToSingle(scene.Session.Sp.Get(1))); Assert.NotEqual(0u, scene.Seed.Value & 0xffffu);
        Assert.Empty(scene.Section("Territory")); Assert.Empty(scene.Section("Money")); Assert.Equal(0, scene.Session.CurrentPlayerTemplateState(1).Span[17]);
        Assert.Empty(scene.Session.PlayerTemplateMarks); Assert.False(scene.Session.NativeLoaded);
    }

    /// <summary>다른 저장소는 효과 전에 거부하고 반납한 Session의 장기 자료 재사용도 허용하지 않는다.</summary>
    [Fact]
    public void ForeignStoreAndReleasedSessionAreRejectedBeforeEffects()
    {
        using var scene = new Scene(true); uint id = scene.Session.WorldGlobals.MySubscriber;
        var foreign = new ClientSpGlobals(scene.Sp.Random, new(), new(), () => 0);
        Assert.Throws<ArgumentException>(() => scene.Session.CreateEditorFortData(scene.Snapshot, foreign, scene.Seed, scene.Registration, key => key, (_, _) => { }, () => { }));
        Assert.Equal(id, scene.Session.WorldGlobals.MySubscriber); Assert.Equal(0, scene.Titles);
        scene.Session.ReleasePlayerRecordViews(); Assert.Throws<InvalidOperationException>(() => scene.Create());
        Assert.Equal(id, scene.Session.WorldGlobals.MySubscriber);
    }

    /// <summary>Notify가 조립 당시 적재기 값 대신 호출 시점의 실제 Client 미션 모드를 읽는다.</summary>
    [Fact]
    public void TemplateNotifyRechecksCurrentNativeMissionMode()
    {
        using var scene = new Scene(true); scene.Session.CurrentPlayerTemplateState(1);
        scene.Snapshot.Surface.Storage.Links.Mission = true;
        Assert.Throws<InvalidOperationException>(() => scene.Session.NotifyPlayerTemplateState(1));
        Assert.False(File.Exists(scene.Path)); Assert.Empty(scene.Session.PlayerTemplateMarks);
        scene.Snapshot.Surface.Storage.Links.Mission = false; scene.Session.NotifyPlayerTemplateState(1);
        Assert.True(File.Exists(scene.Path)); Assert.Equal(new uint[] { 1 }, scene.Session.PlayerTemplateMarks);
    }
}
