using System.Buffers.Binary;
using Netstorm.Client.Display;
using Netstorm.Client.Host;
using Netstorm.Client.Mission;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// MetaZone 마커 삭제가 세션 Root 전체 분배를 타는지 검증한다.
// 2026-11-26 1.036에서 WP-3 전체 Native World 자산 가상 삭제 분배용으로 추가했다.
namespace Netstorm.Client.Tests;

/// <summary>Native 장기 장치와 Root 전체 분배 설치를 같은 세션에서 대조한다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>제품 흐름과 같은 순서로 사제·패킷 장치를 연결한 세션을 만든다.</summary>
    /// <param name="transmitted">실제 Native 방송 장치에 도달한 원시 패킷을 복사/관측하는 선택적 검사 장치다.</param>
    /// <param name="bindPackets">거짓이면 적재 전 Editor처럼 패킷 수신기를 아직 설치하지 않는다.</param>
    /// <param name="actualSelectionRecheck">참이면 빈 대체 대신 제품의 실제 현재 선택 재판정 부모를 빌린다.</param>
    /// <param name="firstDevices">첫 Session 전에 실제 장기 장치를 추가로 설치하는 선택 경계다.</param>
    /// <param name="actualTransmission">참이면 관측 방송 대신 같은 실제 Client 연결표/Source 장치를 첫 Host 전에 설치한다.</param>
    private static (HostSession Session, IReadOnlyList<OriginalTypeRecord> Types, ClientSurfaceGlobals Surface) WorldDeletionRootScene(bool sharedNative = false, Action<ReadOnlyMemory<byte>>? transmitted = null, bool bindPackets = true, Func<HostSession, RawPriestWorldEffects>? priestEffects = null, bool actualSelectionRecheck = false, Action<ClientSurfaceGlobals>? firstDevices = null, bool actualTransmission = false, ClientKencloudGlobals? cloud = null)
    {
        // 전체 Native 자산 가상 삭제는 Native 전송·선택 계약을 요구한다. typed 경로의 DefaultProcessAssetHooks는 거부한다.
        // 근거: RawSurfaceStorage.EmitDefaultAssetEffect의 UsesNativeTransmissionDevices 관문과
        // CurrentProcessSelection의 선택 장치 관문이다. 설치 순서(전송·선택→Host)는 제품과 같다.
        var game = new ClientGameplayGlobals();
        game.Authority.Server = true;
        var local = new ClientLocalStateGlobals(game, new());
        var connections = actualTransmission ? new ClientConnectionGlobals(local) : null;
        var clock = new ClientClockGlobals(local);
        var kernel = new Kernel();
        var templates = sharedNative ? new CampaignTemplateStorage() : null;
        var sp = sharedNative ? new ClientSpGlobals(new GameRandom(17), new UIntBox { Value = 1 }, new UIntBox(), () => 1760000000) : null;
        sp?.Store.Initialize();
        var surface = new ClientSurfaceGlobals(game, clock, kernel, () => 0, installDevices: owner =>
        {
            if (templates is not null) owner.Storage.BindSerializationGlobals(templates.SerializationGlobals);
            if (templates is not null) { owner.Storage.EnablePatchDestroyDiagnostics(); owner.Storage.BindGraphTrace((_, _) => { }); }
            if (connections is not null) owner.BindNativeTransmission(connections, owner.RecheckCurrentSelection);
            else owner.Storage.BindTransmissionDevices(new RawSurfaceTransmissionDevices { Broadcast = packet => transmitted?.Invoke(packet), Connected = _ => false, Send = (_, _) => { } });
            if (templates is not null && connections is null) owner.Storage.BindGumpType(game.GumpFormTypeBox);
            if (connections is null) owner.Storage.BindProcessDevices(new RawSurfaceProcessDevices { Selected = () => 0, ClearSelection = () => { } });
            if (templates is not null) owner.Storage.BindDisplayDevices(new() { View = () => new() { Zoom = 65536 }, Suppressed = () => false, Invalidate = (_, _) => { } });
            if (templates is not null)
            {
                owner.Storage.BindRewardDevices(new() { Sp = sp!.Store, Editor = game.World.EditorBox, RefreshSp = () => { }, CreditWallet = (_, _) => { } });
                // 제품의 공통 삭제 경계를 준비하고 검사에서 예상하지 않은 UI·소리 효과는 거부한다.
                owner.Storage.BindDeletionDevices(new() { RememberPlacement = (_, _, _) => throw new InvalidOperationException("예상 밖 배치 기억"), UnitLost = _ => throw new InvalidOperationException("예상 밖 손실 소리") });
                owner.Storage.BindPostPopDevices(new() { AiNotice = (who, sid, added) => owner.NotifyAiObject(who, sid, added), LocalOwner = () => game.Player.BattleOwner, RecheckSelection = () => { if (actualSelectionRecheck) owner.RecheckCurrentSelection(); else throw new InvalidOperationException("예상 밖 선택 갱신"); } });
                owner.BindPlayerRecords(game.PlayerRecords);
                owner.Storage.BindContentDevices(new() { Cursor = game.Cursor.PreviewBox, LocalOwner = game.Player.BattleOwnerBox, ContentType = game.ContentFormTypeBox,
                    Effects = new() { CancelCursor = () => game.Cursor.Preview = 0, LocalNotice = _ => { }, RemoteNotice = _ => { }, Sound = (_, _) => { } } });
            }
            // Native 사제가 빌리는 장기 삭제 부모도 제품과 같은 실제 장치를 먼저 보유한다.
            if (templates is not null && firstDevices is null) owner.BindNativeDamageableDevices(_ => throw new InvalidOperationException("이 삭제 검사에서 선택되지 않아야 하는 실제 음향"));
            firstDevices?.Invoke(owner);
        }, worldRedraw: cloud?.WorldRedrawBox);
        var (session, types) = Scene(surface, initializeSurfaceAssets: true, sharedTemplates: templates, sharedConnections: connections);
        // 실제 음향이 필요한 장면은 사제 본체의 첫 설치에 같은 제품 효과를 제공한다.
        session.BuildPriestWorldDevices(priestEffects?.Invoke(session));
        surface.Storage.BindDisplayDiagnostics(new(), (text, file, line) => throw new InvalidOperationException($"객체 패킷 진단:{text} {file}:{line:x}"));
        session.BuildIslandPostPopDevices(types, session.WorldFrames);
        if (bindPackets) session.BindSquidPacketDevices(surface.Storage, SquidPacketNames(session, types), new() { FormPacket = _ => { } });
        return (session, types, surface);
    }

    /// <summary>Native World 적재 전에는 패킷 수신기 없이도 같은 실제 Surface의 Form 가상 삭제를 수행한다.</summary>
    [Fact]
    public void NativeWorldDeletionRootWorksBeforePacketReceivers()
    {
        var (session, _, surface) = WorldDeletionRootScene(sharedNative: true, bindPackets: false);
        try
        {
            RawSquidFormDispatch dispatch = session.BuildWorldDeletionRootDevices();
            Assert.Same(surface.Storage.Pool, dispatch.Pool);
            int parent = session.BuildPlayerWorldHooks().Create!(152, 2), calls = 0;
            var observed = new ObservedWorldDeletionProcess(_ => calls++);
            session.PlayerProcesses.Attach(observed, 10, parent, 0x50);
            int form = observed.Form(); session.DestroyWorldObject(form, 0);
            Assert.Equal(1, calls); Assert.NotEqual(0, session.Pool.Slot(form)[11] & RawSidPool.FreeBit);
        }
        finally { session.ReleasePlayerRecordViews(); }
    }

    /// <summary>좌표·타입·소유자·가상표를 직접 채운 원시 슬롯을 만든다.</summary>
    private static int MakeWorldDeletionSlot(HostSession session, uint type, float x, float y, uint owner, uint vtable)
    {
        int sid = session.Pool.Allocate(SidAllocation.Client);
        Span<byte> raw = session.Pool.AllocatedBytes(sid);
        raw.Clear();
        BinaryPrimitives.WriteUInt32LittleEndian(raw, vtable);
        raw[RawSidPool.TypeOffset] = unchecked((byte)type);
        BinaryPrimitives.WriteSingleLittleEndian(raw.Slice(14, 4), x);
        BinaryPrimitives.WriteSingleLittleEndian(raw.Slice(18, 4), y);
        raw[34] = unchecked((byte)owner);
        return sid;
    }

    /// <summary>Root 전체 분배를 설치하고 중복·미설치를 거부한다.</summary>
    [Fact]
    public void WorldDeletionRootInstallsFullDispatch()
    {
        var (session, _, _) = WorldDeletionRootScene();
        RawSquidFormDispatch dispatch = session.BuildWorldDeletionRootDevices();
        Assert.NotNull(dispatch);
        Assert.Throws<InvalidOperationException>(() => session.BuildWorldDeletionRootDevices());
        session.ReleasePlayerProcesses();
        var bare = new HostSession(new Kernel(), new GameRandom(1u), new CrtRandom());
        Assert.Throws<InvalidOperationException>(() => bare.BuildWorldDeletionRootDevices());
        Assert.Throws<InvalidOperationException>(() => bare.DestroyResourceObject(1, 0));
        bare.ReleasePlayerRecordViews();
    }

    /// <summary>세션 Root 전체 분배가 MetaZone과 같은 실제 Form 가상 삭제를 수행한다.</summary>
    [Fact]
    public void WorldDeletionRootDestroysFormThroughFullDispatch()
    {
        var (session, _, _) = WorldDeletionRootScene();
        RawSquidFormDispatch dispatch = session.BuildWorldDeletionRootDevices();
        Assert.NotNull(dispatch);
        int parent = session.BuildPlayerWorldHooks().Create!(152, 2);
        int calls = 0;
        var observed = new ObservedWorldDeletionProcess(_ => calls++);
        Assert.Same(observed, session.PlayerProcesses.Attach(observed, 10, parent, 0x50));
        int form = observed.Form();
        Assert.Equal(0, session.Pool.Slot(form)[11] & RawSidPool.VoidBit);
        // MetaZone 마커 삭제와 같은 실제 전체 분배 경로로 지운다. 일반 Pre/Post로 대신하지 않는다.
        session.DestroyWorldObject(form, 0);
        Assert.Equal(1, calls);
        Assert.NotEqual(0, session.Pool.Slot(form)[11] & 1);
        int secondParent = session.BuildPlayerWorldHooks().Create!(152, 2);
        var second = new ObservedWorldDeletionProcess(_ => calls++);
        Assert.Same(second, session.PlayerProcesses.Attach(second, 11, secondParent, 0x50));
        int secondForm = second.Form();
        Assert.True(session.DestroyResourceObject(secondForm, 0));
        Assert.Equal(2, calls); Assert.NotEqual(0, session.Pool.Slot(secondForm)[11] & 1);
        session.ReleasePlayerProcesses();
    }

    /// <summary>제품처럼 장기 Surface를 공유하면 같은 삭제 깊이의 GumpForm도 실제 분배를 통과한다.</summary>
    [Fact]
    public void WorldDeletionRootSharesNativeGumpFormAndDestroyDepth()
    {
        var (session, _, surface) = WorldDeletionRootScene(sharedNative: true);
        Assert.Same(surface.Storage.BaseDestroy(), session.PlayerProcesses.Destroy());
        Assert.True(surface.Storage.BaseDestroy().HasPatchDiagnostics);
        session.BuildWorldDeletionRootDevices(); var forms = surface.Storage.GumpForms();
        surface.Storage.Types[4].ConstructorAddress = OriginalConstructors.Address(3);
        session.Gameplay.GumpFormTypeBox.Value = 4;
        int form = forms.Create(); Assert.True(forms.IsGumpForm(form)); Assert.Equal(4, session.Pool.Slot(form)[10]);
        Assert.True(session.DestroyResourceObject(form, 0)); Assert.NotEqual(0, session.Pool.Slot(form)[11] & 1);
        int content = surface.Storage.FactoryExecutor().CreateContained(2); session.Gameplay.Cursor.Preview = (uint)content;
        Assert.True(session.DestroyResourceObject(content, 0)); Assert.Equal(0u, session.Gameplay.Cursor.Preview); Assert.NotEqual(0, session.Pool.Slot(content)[11] & 1);
        Assert.Equal(0u, surface.Storage.BaseDestroy().PreDepth); Assert.Equal(0u, surface.Storage.BaseDestroy().PostDepth);
        session.ReleasePlayerProcesses();
    }

    /// <summary>실제 Form 가상 통지만 관찰하는 프로세스다.</summary>
    private sealed class ObservedWorldDeletionProcess(Action<uint> destroyed) : SquidProcess
    {
        /// <summary>실제 가상 소멸 통지의 관측 장치다.</summary>
        private readonly Action<uint> _destroyed = destroyed;

        /// <summary>풀 반납은 실제 Host에 맡기고 원문 가상 통지 시점만 기록한다.</summary>
        /// <param name="flags">삭제 플래그다.</param>
        public override void OnFormDestroy(uint flags) => _destroyed(flags);
    }

    /// <summary>메타 그림 세 TYPE이 공통 VT 0x50c9f0의 Pre/Post 삭제와 SID 반납을 실제 분배로 수행한다.</summary>
    /// <remarks>2026-12-18 2.265에서 DN-CP1447-2의 메타 TYPE108/109/161·VT50c9f0 삭제 경로를 실제 세션 장치로 확인하려고 추가했다.</remarks>
    [Theory]
    [InlineData(108)]
    [InlineData(109)]
    [InlineData(161)]
    public void WorldDeletionRootDestroysMetaGraphicsThroughCommonAssetPath(int type)
    {
        var (session, _, surface) = WorldDeletionRootScene(sharedNative: true);
        try
        {
            RawSquidFormDispatch dispatch = session.BuildWorldDeletionRootDevices();
            Assert.NotNull(dispatch);
            // 원문 생성자 00479180의 VT 0050c9f0과 같은 메타 TYPE 슬롯을 만든다.
            int sid = MakeWorldDeletionSlot(session, (uint)type, 240, 240, 1, 0x0050c9f0u);
            // 실제 메타 그래픽처럼 공간에 속하지 않는 빈 슬롯임을 표시해 Unpop 공간 관문을 지난다.
            session.Pool.AllocatedBytes(sid)[11] |= (byte)RawSidPool.VoidBit;
            session.DestroyWorldObject(sid, 0);
            Assert.NotEqual(0, session.Pool.Slot(sid)[11] & RawSidPool.FreeBit);
            Assert.Equal(0u, surface.Storage.BaseDestroy().PreDepth);
            Assert.Equal(0u, surface.Storage.BaseDestroy().PostDepth);
            // 같은 TYPE이라도 미복원 가상표는 공통 자산 분배로 대신하지 않는다.
            int rejected = MakeWorldDeletionSlot(session, (uint)type, 240, 240, 1, 0xDEADBEEFu);
            Assert.Contains("미지 VT", Assert.Throws<InvalidOperationException>(() => session.DestroyWorldObject(rejected, 0)).Message);
        }
        finally { session.ReleasePlayerProcesses(); }
    }

    /// <summary>원문 83개 가상표 밖에 있는 자산은 명시 거부한다.</summary>
    [Fact]
    public void WorldDeletionRootRejectsUnknownVtable()
    {
        var (session, _, _) = WorldDeletionRootScene();
        RawSquidFormDispatch dispatch = session.BuildWorldDeletionRootDevices();
        Assert.NotNull(dispatch);
        // 타입은 자산 범위(158)이지만 가상표는 원문 83개 어디에도 없다.
        int sid = MakeWorldDeletionSlot(session, 158, 50, 60, 1, 0xDEADBEEFu);
        var failure = Assert.Throws<InvalidOperationException>(() => session.DestroyWorldObject(sid, 0));
        Assert.Contains("미복원 가상표", failure.Message);
        Assert.Contains("미복원 가상표", Assert.Throws<InvalidOperationException>(() => session.DestroyResourceObject(sid, 0)).Message);
        session.ReleasePlayerProcesses();
    }
}
