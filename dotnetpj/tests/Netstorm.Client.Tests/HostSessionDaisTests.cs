using System.Buffers.Binary;
using Netstorm.Assets;
using Netstorm.Client.Host;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 HostSessionDaisTests 형식이 있다.
namespace Netstorm.Client.Tests;

// Dais 정기 세션 분배를 검사하는 클래스다. 2026-11-23 0.895에서 R4-4 Dais 정기용으로 추가했다.
// 근거: cpppj client/RawCampaignSession.cpp 1766행의 typed 경로 Dais 분기다.
public sealed class HostSessionDaisTests
{
    /// <summary>실제 자료로 Dais 장면을 만든다. 지형·요새·운반체·지역·Dais를 같은 인스턴스로 연결한다.</summary>
    /// <returns>세션과 같은 실제 TYPE 표다.</returns>
    private static (HostSession Session, IReadOnlyList<OriginalTypeRecord> Types) BuildDaisScene()
    {
        string? data = GameDataLocator.FindDataDirectory();
        Assert.NotNull(data);
        var startup = new HostStartupScene(data);
        var session = new HostSession(new Kernel(), new GameRandom(1u), new CrtRandom());
        IReadOnlyList<RiftTypeDefinition> definitions = MissionFortLoad.LoadTypeDefinitions(startup.Files);
        session.FillWorldFrames(definitions);
        RiftTypeTable table = MissionFortLoad.LoadTypeTable(startup.Files);
        byte[] shpRaw = startup.Files.ReadAllBytes("d/_shapes.shp");
        var shapes = TerrainDisplayShapes.Build(definitions, new ShapeDatabase(shpRaw));
        session.BuildTerrainPopDevices(table.Types, shapes);
        session.BuildFortObjectDevices(table.Types, session.WorldFrames);
        session.BuildIslandPostPopDevices(table.Types, session.WorldFrames);
        session.BuildPlayerWorldHooks();
        session.BuildTerrainBinding(table.Types, session.TerrainDiagnostics, new IslandRuntimeHooks
        {
            SetResidenceOwner = (_, _) => { },
            Assertion = _ => { },
        });
        session.BuildRegionOwnershipDevices(table.Types, () => 1u);
        return (session, table.Types);
    }

    /// <summary>사제 참여·사망 판정이 빌리는 최소 표면 공유 세션이다. 지형 장치 없이 Player 기록·사제 상태를 읽는 진입점만 확인한다.</summary>
    /// <returns>표면을 빌리는 세션이다.</returns>
    private static HostSession BuildSurfaceSession()
    {
        var gameplay = new ClientGameplayGlobals();
        var local = new ClientLocalStateGlobals(gameplay, new());
        var templates = new CampaignTemplateStorage();
        var surface = new ClientSurfaceGlobals(gameplay, new(local), new(), static () => 1000, installDevices: owner => owner.Storage.BindSerializationGlobals(templates.SerializationGlobals));
        return new(surface.Kernel, new GameRandom(1u), new CrtRandom(), sharedSurface: surface, sharedTemplates: templates);
    }

    /// <summary>값을 리틀 엔디언으로 슬롯에 쓴다. 0.895에서 추가했다.</summary>
    /// <param name="bytes">대상 슬롯 바이트다.</param>
    /// <param name="offset">쓰기 시작 위치다.</param>
    /// <param name="value">쓸 값이다.</param>
    private static void Put(Span<byte> bytes, int offset, uint value)
    {
        // 낮은 바이트부터 네 바이트를 쓰는 반복문이다.
        for (int index = 0; index < 4; index++)
        {
            bytes[offset + index] = (byte)(value >> (8 * index));
        }
    }

    /// <summary>Dais 부모 슬롯을 할당하고 가상표·타입을 채운다. 0.895에서 추가했다.</summary>
    /// <param name="session">Dais 장치가 연결된 세션이다.</param>
    /// <returns>채운 Dais 부모 번호다.</returns>
    private static int PrepareDaisSid(HostSession session)
    {
        int sid = session.Pool.Allocate(SidAllocation.Client);
        Span<byte> raw = session.Pool.AllocatedBytes(sid);
        raw.Fill(0);
        Put(raw, 0, 0x00507950u);
        raw[RawSidPool.TypeOffset] = 165;
        return sid;
    }

    /// <summary>신전 부모 슬롯을 할당하고 가상표·타입·중앙 좌표를 채운다. 2.022에서 추가했다.</summary>
    /// <param name="session">Dais 장치가 연결된 세션이다.</param>
    /// <returns>채운 신전 부모 번호다.</returns>
    private static int PrepareTempleSid(HostSession session)
    {
        int sid = session.Pool.Allocate(SidAllocation.Client);
        Span<byte> raw = session.Pool.AllocatedBytes(sid);
        raw.Fill(0);
        Put(raw, 0, 0x005076B8u);
        raw[RawSidPool.TypeOffset] = 165;
        BinaryPrimitives.WriteSingleLittleEndian(raw[14..], 128f);
        BinaryPrimitives.WriteSingleLittleEndian(raw[18..], 128f);
        return sid;
    }

    /// <summary>룬 부모 슬롯을 할당하고 가상표·타입을 채운다. 2.039에서 추가했다.</summary>
    /// <param name="session">룬 장치가 연결된 세션이다.</param>
    /// <returns>채운 룬 부모 번호다.</returns>
    private static int PrepareRuneSid(HostSession session)
    {
        int sid = session.Pool.Allocate(SidAllocation.Client);
        Span<byte> raw = session.Pool.AllocatedBytes(sid);
        raw.Fill(0);
        Put(raw, 0, 0x005075d8u);
        raw[RawSidPool.TypeOffset] = 166;
        return sid;
    }

    /// <summary>사제 부모 슬롯을 할당하고 가상표·타입·소유자를 채운다. 2.041에서 추가했다.</summary>
    /// <param name="session">사제 장치가 연결된 세션이다.</param>
    /// <param name="owner">사제 소유자 번호(1..8)다.</param>
    /// <returns>채운 사제 부모 번호다.</returns>
    private static int PreparePriestSid(HostSession session, uint owner)
    {
        int sid = session.Pool.Allocate(SidAllocation.Client);
        Span<byte> raw = session.Pool.AllocatedBytes(sid);
        raw.Fill(0);
        Put(raw, 0, 0x0050f210u);
        raw[RawSidPool.TypeOffset] = 158;
        raw[34] = (byte)owner;
        BinaryPrimitives.WriteUInt16LittleEndian(raw[12..], (ushort)owner);
        BinaryPrimitives.WriteSingleLittleEndian(raw[14..], 128f);
        BinaryPrimitives.WriteSingleLittleEndian(raw[18..], 128f);
        return sid;
    }

    /// <summary>Dais 비정기 사건을 세션 처리기로 보내면 그대로 돌려준다.</summary>
    [Fact]
    public void DaisRegularRoutesNonRitualEventThroughSession()
    {
        (HostSession session, _) = BuildDaisScene();
        int sid = PrepareDaisSid(session);
        RegularHandler? handler = session.PlayerProcesses.Regular();
        Assert.NotNull(handler);
        Assert.Equal(0.7f, handler(sid, 9, 0, 0.7f));
    }

    /// <summary>Dais 원문 진단 실행은 같은 세션 AI 진단 기록에 남긴다.</summary>
    /// <remarks>2026-12-13 2.018에서 R4-4남음2 Dais 진단 분배 결선용으로 추가했다.
    /// 근거: cpppj src/client/RawCampaignRitual.inc 102행의 dais assertion 조립이다.
    /// 세션 진입점이 같은 AI 진단 기록에 "dais:줄:식"으로 남김을 고정한다.</remarks>
    [Fact]
    public void DaisAssertionRecordsSessionDiagnostics()
    {
        (HostSession session, _) = BuildDaisScene();
        Assert.Empty(session.AiRuntimeDiagnostics);
        session.RecordDaisAssertion("altarSid", ".\\Dais.cpp", 0x2ba);
        Assert.Equal(["dais:698:altarSid"], session.AiRuntimeDiagnostics);
    }

    /// <summary>Dais 가상표가 아니면 세션 Dais 분배가 이전 처리기로 넘긴다.</summary>
    [Fact]
    public void DaisRegularFallsBackForOtherSids()
    {
        (HostSession session, _) = BuildDaisScene();
        int sid = PrepareDaisSid(session);
        Put(session.Pool.AllocatedBytes(sid), 0, 0x0050da88u);
        RegularHandler? handler = session.PlayerProcesses.Regular();
        Assert.NotNull(handler);
        Assert.Equal(0.7f, handler(sid, 9, 0, 0.7f));
    }

    /// <summary>Dais 희생 안내 바인딩은 빈 값과 중복을 거부한다.</summary>
    /// <remarks>2026-12-13 2.013에서 R4-4남음2 Dais 희생 안내 결선용으로 추가했다.
    /// 근거: cpppj src/client/RawCampaignRitual.inc 130행의 dais chat 조립이다.
    /// 같은 세션 Dais 희생 안내 바인딩 계약을 고정한다.</remarks>
    [Fact]
    public void DaisChatNoticeBindRejectsNullAndDuplicate()
    {
        (HostSession session, _) = BuildDaisScene();
        Assert.Throws<ArgumentNullException>(() => session.BindDaisChatNotice(null!));
        session.BindDaisChatNotice(_ => { });
        Assert.Throws<InvalidOperationException>(() => session.BindDaisChatNotice(_ => { }));
    }

    /// <summary>Dais 희생 안내 실행은 바인딩 전에는 멈추고 바인딩 뒤에는 같은 안내로 넘어간다.</summary>
    /// <remarks>2026-12-13 2.013에서 R4-4남음2 Dais 희생 안내 결선용으로 추가했다.
    /// 근거: cpppj src/client/RawCampaignRitual.inc 130행의 dais chat 조립이다.
    /// Dais 정기 갈고리와 같은 세션 진입점을 공유하므로 정기 본체 없이 직접 고정한다.</remarks>
    [Fact]
    public void DaisChatNoticeUsesBoundDevice()
    {
        (HostSession session, _) = BuildDaisScene();
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => session.NotifyDaisChat(new DaisChat { Kind = DaisChatKind.Stormpower }));
        Assert.Contains("희생 채팅", error.Message);
        DaisChatKind actualKind = DaisChatKind.Stormpower;
        session.BindDaisChatNotice(notice => { actualKind = notice.Kind; });
        session.NotifyDaisChat(new DaisChat { Kind = DaisChatKind.Upgrade });
        Assert.Equal(DaisChatKind.Upgrade, actualKind);
    }

    /// <summary>Dais 로컬 기술 획득 바인딩은 빈 값과 중복을 거부한다.</summary>
    /// <remarks>2026-12-13 2.014에서 R4-4남음2 Dais 로컬 후처리 결선용으로 추가했다.
    /// 근거: cpppj src/client/RawCampaignRitual.inc 134행의 dais localType 조립이다.
    /// 같은 세션 Dais 로컬 후처리 바인딩 계약을 고정한다.</remarks>
    [Fact]
    public void DaisLocalTypeBindRejectsNullAndDuplicate()
    {
        (HostSession session, _) = BuildDaisScene();
        Assert.Throws<ArgumentNullException>(() => session.BindDaisLocalType(null!));
        session.BindDaisLocalType(_ => { });
        Assert.Throws<InvalidOperationException>(() => session.BindDaisLocalType(_ => { }));
    }

    /// <summary>Dais 로컬 기술 획득은 바인딩 전에는 멈추고 바인딩 뒤에는 같은 번호로 넘어간다.</summary>
    /// <remarks>2026-12-13 2.014에서 R4-4남음2 Dais 로컬 후처리 결선용으로 추가했다.
    /// 근거: cpppj src/client/RawCampaignRitual.inc 134행의 dais localType 조립이다.
    /// Dais 정기 갈고리와 같은 세션 진입점을 공유하므로 정기 본체 없이 직접 고정한다.</remarks>
    [Fact]
    public void DaisLocalTypeUsesBoundDevice()
    {
        (HostSession session, _) = BuildDaisScene();
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => session.LearnDaisLocalType(100u));
        Assert.Contains("로컬 기술", error.Message);
        uint actualType = 0;
        session.BindDaisLocalType(type => { actualType = type; });
        session.LearnDaisLocalType(100u);
        Assert.Equal(100u, actualType);
    }

    /// <summary>Dais 의식 뒤 갱신 바인딩은 빈 값과 중복을 거부한다.</summary>
    /// <remarks>2026-12-13 2.014에서 R4-4남음2 Dais 로컬 후처리 결선용으로 추가했다.
    /// 근거: cpppj src/client/RawCampaignRitual.inc 135행의 dais refreshLocal 조립이다.
    /// 같은 세션 Dais 로컬 후처리 바인딩 계약을 고정한다.</remarks>
    [Fact]
    public void DaisRefreshLocalBindRejectsNullAndDuplicate()
    {
        (HostSession session, _) = BuildDaisScene();
        Assert.Throws<ArgumentNullException>(() => session.BindDaisRefreshLocal(null!));
        session.BindDaisRefreshLocal(() => { });
        Assert.Throws<InvalidOperationException>(() => session.BindDaisRefreshLocal(() => { }));
    }

    /// <summary>Dais 의식 뒤 갱신 실행은 바인딩 전에는 멈추고 바인딩 뒤에는 같은 장치에 넘어간다.</summary>
    /// <remarks>2026-12-13 2.014에서 R4-4남음2 Dais 로컬 후처리 결선용으로 추가했다.
    /// 근거: cpppj src/client/RawCampaignRitual.inc 135행의 dais refreshLocal 조립이다.
    /// Dais 정기 갈고리와 같은 세션 진입점을 공유하므로 정기 본체 없이 직접 고정한다.</remarks>
    [Fact]
    public void DaisRefreshLocalUsesBoundDevice()
    {
        (HostSession session, _) = BuildDaisScene();
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => session.RefreshDaisLocal());
        Assert.Contains("의식 뒤 갱신", error.Message);
        int refreshed = 0;
        session.BindDaisRefreshLocal(() => { refreshed++; });
        session.RefreshDaisLocal();
        Assert.Equal(1, refreshed);
    }

    /// <summary>Dais 의식 예약 바인딩은 빈 값과 중복을 거부한다.</summary>
    /// <remarks>2026-12-13 2.015에서 R4-4남음2 Dais 의식 Runtime 결선용으로 추가했다.
    /// 근거: cpppj src/client/RawCampaignRitual.inc 92행의 rune reserveRegular·addRegular 조립이다.
    /// 같은 세션 Dais 의식 바인딩 계약을 고정한다.</remarks>
    [Fact]
    public void DaisRitualReserveBindRejectsNullAndDuplicate()
    {
        (HostSession session, _) = BuildDaisScene();
        Assert.Throws<ArgumentNullException>(() => session.BindDaisRitualReserve(null!));
        session.BindDaisRitualReserve(() => true);
        Assert.Throws<InvalidOperationException>(() => session.BindDaisRitualReserve(() => true));
    }

    /// <summary>Dais 의식 예약 확인은 바인딩 전에는 멈추고 바인딩 뒤에는 같은 값을 돌려준다.</summary>
    /// <remarks>2026-12-13 2.015에서 R4-4남음2 Dais 의식 Runtime 결선용으로 추가했다.
    /// 근거: cpppj src/client/RawCampaignRitual.inc 92행의 rune reserveRegular·addRegular 조립이다.
    /// Dais 정기 갈고리와 같은 세션 진입점을 공유하므로 정기 본체 없이 직접 고정한다.</remarks>
    [Fact]
    public void DaisRitualReserveUsesBoundDevice()
    {
        (HostSession session, _) = BuildDaisScene();
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => session.ReserveDaisRitual());
        Assert.Contains("604 예약", error.Message);
        session.BindDaisRitualReserve(() => false);
        Assert.False(session.ReserveDaisRitual());
    }

    /// <summary>Dais 의식 부착 바인딩은 빈 값과 중복을 거부한다.</summary>
    /// <remarks>2026-12-13 2.015에서 R4-4남음2 Dais 의식 Runtime 결선용으로 추가했다.
    /// 근거: cpppj src/client/RawCampaignRitual.inc 92행의 rune reserveRegular·addRegular 조립이다.
    /// 같은 세션 Dais 의식 바인딩 계약을 고정한다.</remarks>
    [Fact]
    public void DaisRitualAddBindRejectsNullAndDuplicate()
    {
        (HostSession session, _) = BuildDaisScene();
        Assert.Throws<ArgumentNullException>(() => session.BindDaisRitualAdd(null!));
        session.BindDaisRitualAdd((_, _, _) => { });
        Assert.Throws<InvalidOperationException>(() => session.BindDaisRitualAdd((_, _, _) => { }));
    }

    /// <summary>Dais 의식 부착은 바인딩 전에는 멈추고 바인딩 뒤에는 같은 값으로 넘어간다.</summary>
    /// <remarks>2026-12-13 2.015에서 R4-4남음2 Dais 의식 Runtime 결선용으로 추가했다.
    /// 근거: cpppj src/client/RawCampaignRitual.inc 92행의 rune reserveRegular·addRegular 조립이다.
    /// Dais 정기 갈고리와 같은 세션 진입점을 공유하므로 정기 본체 없이 직접 고정한다.</remarks>
    [Fact]
    public void DaisRitualAddUsesBoundDevice()
    {
        (HostSession session, _) = BuildDaisScene();
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => session.AddDaisRitual(7, 61u, 1.5f));
        Assert.Contains("604 부착", error.Message);
        int actualSid = 0;
        uint actualEvent = 0;
        float actualPayload = 0;
        session.BindDaisRitualAdd((sid, @event, payload) => { actualSid = sid; actualEvent = @event; actualPayload = payload; });
        session.AddDaisRitual(7, 61u, 1.5f);
        Assert.Equal(7, actualSid);
        Assert.Equal(61u, actualEvent);
        Assert.Equal(1.5f, actualPayload);
    }

    /// <summary>Dais 비로컬 SP 변환 바인딩은 빈 값과 중복을 거부한다.</summary>
    /// <remarks>2026-12-13 2.015에서 R4-4남음2 Dais 비로컬 획득 결선용으로 추가했다.
    /// 근거: cpppj src/client/RawCampaignRitual.inc 136행의 dais normalizeForeignSp 조립이다.
    /// 같은 세션 Dais 비로컬 획득 바인딩 계약을 고정한다.</remarks>
    [Fact]
    public void DaisNormalizeForeignSpBindRejectsNullAndDuplicate()
    {
        (HostSession session, _) = BuildDaisScene();
        Assert.Throws<ArgumentNullException>(() => session.BindDaisNormalizeForeignSp(null!));
        session.BindDaisNormalizeForeignSp(_ => { });
        Assert.Throws<InvalidOperationException>(() => session.BindDaisNormalizeForeignSp(_ => { }));
    }

    /// <summary>Dais 비로컬 SP 변환은 바인딩 전에는 멈추고 바인딩 뒤에는 같은 소유자로 넘어간다.</summary>
    /// <remarks>2026-12-13 2.015에서 R4-4남음2 Dais 비로컬 획득 결선용으로 추가했다.
    /// 근거: cpppj src/client/RawCampaignRitual.inc 136행의 dais normalizeForeignSp 조립이다.
    /// Dais 정기 갈고리와 같은 세션 진입점을 공유하므로 정기 본체 없이 직접 고정한다.</remarks>
    [Fact]
    public void DaisNormalizeForeignSpUsesBoundDevice()
    {
        (HostSession session, _) = BuildDaisScene();
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => session.NormalizeDaisForeignSp(2u));
        Assert.Contains("다른 SP 변환", error.Message);
        uint actualOwner = 0;
        session.BindDaisNormalizeForeignSp(owner => { actualOwner = owner; });
        session.NormalizeDaisForeignSp(2u);
        Assert.Equal(2u, actualOwner);
    }

    /// <summary>Dais 비로컬 타입 획득 바인딩은 빈 값과 중복을 거부한다.</summary>
    /// <remarks>2026-12-13 2.015에서 R4-4남음2 Dais 비로컬 획득 결선용으로 추가했다.
    /// 근거: cpppj src/client/RawCampaignRitual.inc 141행의 dais grantForeignType 조립이다.
    /// 같은 세션 Dais 비로컬 획득 바인딩 계약을 고정한다.</remarks>
    [Fact]
    public void DaisGrantForeignTypeBindRejectsNullAndDuplicate()
    {
        (HostSession session, _) = BuildDaisScene();
        Assert.Throws<ArgumentNullException>(() => session.BindDaisGrantForeignType(null!));
        session.BindDaisGrantForeignType((_, _) => { });
        Assert.Throws<InvalidOperationException>(() => session.BindDaisGrantForeignType((_, _) => { }));
    }

    /// <summary>Dais 비로컬 타입 획득은 바인딩 전에는 멈추고 바인딩 뒤에는 같은 값으로 넘어간다.</summary>
    /// <remarks>2026-12-13 2.015에서 R4-4남음2 Dais 비로컬 획득 결선용으로 추가했다.
    /// 근거: cpppj src/client/RawCampaignRitual.inc 141행의 dais grantForeignType 조립이다.
    /// Dais 정기 갈고리와 같은 세션 진입점을 공유하므로 정기 본체 없이 직접 고정한다.</remarks>
    [Fact]
    public void DaisGrantForeignTypeUsesBoundDevice()
    {
        (HostSession session, _) = BuildDaisScene();
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => session.GrantDaisForeignType(2u, 100u));
        Assert.Contains("다른 타입 획득", error.Message);
        uint actualOwner = 0, actualType = 0;
        session.BindDaisGrantForeignType((owner, type) => { actualOwner = owner; actualType = type; });
        session.GrantDaisForeignType(2u, 100u);
        Assert.Equal(2u, actualOwner);
        Assert.Equal(100u, actualType);
    }

    /// <summary>Dais 경로 종류 조회 바인딩은 빈 값과 중복을 거부한다.</summary>
    /// <remarks>2026-12-13 2.016에서 R4-4남음2 Dais 경로 조회 결선용으로 추가했다.
    /// 근거: cpppj src/client/RawCampaignRitual.inc 114행의 dais processType 조립이다.
    /// 같은 세션 Dais 경로 조회 바인딩 계약을 고정한다.</remarks>
    [Fact]
    public void DaisProcessTypeBindRejectsNullAndDuplicate()
    {
        (HostSession session, _) = BuildDaisScene();
        Assert.Throws<ArgumentNullException>(() => session.BindDaisProcessType(null!));
        session.BindDaisProcessType(_ => 0u);
        Assert.Throws<InvalidOperationException>(() => session.BindDaisProcessType(_ => 0u));
    }

    /// <summary>Dais 경로 종류 조회는 바인딩 전에는 멈추고 바인딩 뒤에는 같은 값을 돌려준다.</summary>
    /// <remarks>2026-12-13 2.016에서 R4-4남음2 Dais 경로 조회 결선용으로 추가했다.
    /// 근거: cpppj src/client/RawCampaignRitual.inc 114행의 dais processType 조립이다.
    /// Dais 정기 갈고리와 같은 세션 진입점을 공유하므로 정기 본체 없이 직접 고정한다.</remarks>
    [Fact]
    public void DaisProcessTypeUsesBoundDevice()
    {
        (HostSession session, _) = BuildDaisScene();
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => session.FindDaisProcessType(60u));
        Assert.Contains("Path 조회", error.Message);
        uint actualType = 0;
        session.BindDaisProcessType(type => { actualType = type; return 7u; });
        Assert.Equal(7u, session.FindDaisProcessType(60u));
        Assert.Equal(60u, actualType);
    }

    /// <summary>Dais 경로 메타 조회 바인딩은 빈 값과 중복을 거부한다.</summary>
    /// <remarks>2026-12-13 2.016에서 R4-4남음2 Dais 경로 조회 결선용으로 추가했다.
    /// 근거: cpppj src/client/RawCampaignRitual.inc 115행의 dais pathMetadata 조립이다.
    /// 같은 세션 Dais 경로 조회 바인딩 계약을 고정한다.</remarks>
    [Fact]
    public void DaisPathMetadataBindRejectsNullAndDuplicate()
    {
        (HostSession session, _) = BuildDaisScene();
        Assert.Throws<ArgumentNullException>(() => session.BindDaisPathMetadata(null!));
        session.BindDaisPathMetadata(_ => new RawPathStartType(0f, 0f, 0));
        Assert.Throws<InvalidOperationException>(() => session.BindDaisPathMetadata(_ => new RawPathStartType(0f, 0f, 0)));
    }

    /// <summary>Dais 경로 메타 조회는 바인딩 전에는 멈추고 바인딩 뒤에는 같은 값으로 넘어간다.</summary>
    /// <remarks>2026-12-13 2.016에서 R4-4남음2 Dais 경로 조회 결선용으로 추가했다.
    /// 근거: cpppj src/client/RawCampaignRitual.inc 115행의 dais pathMetadata 조립이다.
    /// Dais 정기 갈고리와 같은 세션 진입점을 공유하므로 정기 본체 없이 직접 고정한다.</remarks>
    [Fact]
    public void DaisPathMetadataUsesBoundDevice()
    {
        (HostSession session, _) = BuildDaisScene();
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => session.FindDaisPathMetadata(7));
        Assert.Contains("Path 메타", error.Message);
        int actualSid = 0;
        var expected = new RawPathStartType(10f, 20f, 3);
        session.BindDaisPathMetadata(sid => { actualSid = sid; return expected; });
        Assert.Equal(expected, session.FindDaisPathMetadata(7));
        Assert.Equal(7, actualSid);
    }

    /// <summary>Dais 위치 음향 바인딩은 빈 값과 중복을 거부한다.</summary>
    /// <remarks>2026-12-13 2.010에서 R4-4남음2 Dais 위치 음향 결선용으로 추가했다.
    /// 근거: cpppj src/client/RawCampaignSession.cpp 3772행의 hooks playAt 조립이다.
    /// 같은 세션 Dais 사운드 바인딩 계약을 고정한다.</remarks>
    [Fact]
    public void DaisSoundAtBindRejectsNullAndDuplicate()
    {
        (HostSession session, _) = BuildDaisScene();
        Assert.Throws<ArgumentNullException>(() => session.BindDaisSoundAt(null!));
        session.BindDaisSoundAt((_, _, _, _) => { });
        Assert.Throws<InvalidOperationException>(() => session.BindDaisSoundAt((_, _, _, _) => { }));
    }

    /// <summary>Dais 위치 음향 재생은 바인딩 전에는 멈추고 바인딩 뒤에는 같은 위치·이름으로 넘어간다.</summary>
    /// <remarks>2026-12-13 2.010에서 R4-4남음2 Dais 위치 음향 결선용으로 추가했다.
    /// 근거: cpppj src/client/RawCampaignSession.cpp 3772행의 hooks playAt 조립이다.
    /// Dais 정기 갈고리와 같은 세션 진입점을 공유하므로 정기 본체 없이 직접 고정한다.</remarks>
    [Fact]
    public void DaisSoundAtUsesBoundDevice()
    {
        (HostSession session, _) = BuildDaisScene();
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => session.PlayDaisSoundAt(11f, 12f, "itIsDone2.wav", 0));
        Assert.Contains("위치 음향", error.Message);
        float actualX = 0f, actualY = 0f;
        string actualName = string.Empty;
        uint actualLoop = 0;
        session.BindDaisSoundAt((x, y, name, loop) => { actualX = x; actualY = y; actualName = name; actualLoop = loop; });
        session.PlayDaisSoundAt(11f, 12f, "itIsDone2.wav", 0);
        Assert.Equal(11f, actualX);
        Assert.Equal(12f, actualY);
        Assert.Equal("itIsDone2.wav", actualName);
        Assert.Equal(0u, actualLoop);
    }

    /// <summary>Dais 희생 종료 음성 바인딩은 빈 값과 중복을 거부한다.</summary>
    /// <remarks>2026-12-13 2.011에서 R4-4남음2 Dais 희생 종료 음성 결선용으로 추가했다.
    /// 근거: cpppj src/client/RawCampaignRitual.inc 126행의 dais stopVoice 조립이다.
    /// 같은 세션 Dais 음성 바인딩 계약을 고정한다.</remarks>
    [Fact]
    public void DaisStopVoiceBindRejectsNullAndDuplicate()
    {
        (HostSession session, _) = BuildDaisScene();
        Assert.Throws<ArgumentNullException>(() => session.BindDaisStopVoice(null!));
        session.BindDaisStopVoice((_, _, _) => { });
        Assert.Throws<InvalidOperationException>(() => session.BindDaisStopVoice((_, _, _) => { }));
    }

    /// <summary>Dais 희생 종료 음성 정지는 바인딩 전에는 멈추고 바인딩 뒤에는 같은 cue로 넘어간다.</summary>
    /// <remarks>2026-12-13 2.011에서 R4-4남음2 Dais 희생 종료 음성 결선용으로 추가했다.
    /// 근거: cpppj src/client/RawCampaignRitual.inc 126행의 dais stopVoice 조립이다.
    /// Dais 정기 갈고리와 같은 세션 진입점을 공유하므로 정기 본체 없이 직접 고정한다.</remarks>
    [Fact]
    public void DaisStopVoiceUsesBoundDevice()
    {
        (HostSession session, _) = BuildDaisScene();
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => session.StopDaisVoice(0x020000df, 0, 0));
        Assert.Contains("희생 종료", error.Message);
        uint actualCue = 0, actualFirst = 0, actualSecond = 0;
        session.BindDaisStopVoice((cue, first, second) => { actualCue = cue; actualFirst = first; actualSecond = second; });
        session.StopDaisVoice(0x020000df, 0, 0);
        Assert.Equal(0x020000dfu, actualCue);
        Assert.Equal(0u, actualFirst);
        Assert.Equal(0u, actualSecond);
    }

    /// <summary>Dais 지연 소리 예약 바인딩은 빈 값과 중복을 거부한다.</summary>
    /// <remarks>2026-12-13 2.012에서 R4-4남음2 Dais 지연 소리 결선용으로 추가했다.
    /// 근거: cpppj src/client/RawCampaignRitual.inc 101행의 DaisRegularHooks dais 조립이다.
    /// 같은 세션 Dais 사운드 바인딩 계약을 고정한다.</remarks>
    [Fact]
    public void DaisReserveSoundBindRejectsNullAndDuplicate()
    {
        (HostSession session, _) = BuildDaisScene();
        Assert.Throws<ArgumentNullException>(() => session.BindDaisReserveSound(null!));
        session.BindDaisReserveSound(() => true);
        Assert.Throws<InvalidOperationException>(() => session.BindDaisReserveSound(() => true));
    }

    /// <summary>Dais 지연 소리 예약 확인은 바인딩 전에는 멈추고 바인딩 뒤에는 같은 값을 돌려준다.</summary>
    /// <remarks>2026-12-13 2.012에서 R4-4남음2 Dais 지연 소리 결선용으로 추가했다.
    /// 근거: cpppj src/client/RawCampaignRitual.inc 101행의 DaisRegularHooks dais 조립이다.
    /// Dais 정기 갈고리와 같은 세션 진입점을 공유하므로 정기 본체 없이 직접 고정한다.</remarks>
    [Fact]
    public void DaisReserveSoundUsesBoundDevice()
    {
        (HostSession session, _) = BuildDaisScene();
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => session.ReserveDaisSound());
        Assert.Contains("지연 소리 확보", error.Message);
        session.BindDaisReserveSound(() => false);
        Assert.False(session.ReserveDaisSound());
    }

    /// <summary>Dais 지연 소리 조회 바인딩은 빈 값과 중복을 거부한다.</summary>
    /// <remarks>2026-12-13 2.012에서 R4-4남음2 Dais 지연 소리 결선용으로 추가했다.
    /// 근거: cpppj src/client/RawCampaignRitual.inc 101행의 DaisRegularHooks dais 조립이다.
    /// 같은 세션 Dais 사운드 바인딩 계약을 고정한다.</remarks>
    [Fact]
    public void DaisLoadSoundBindRejectsNullAndDuplicate()
    {
        (HostSession session, _) = BuildDaisScene();
        Assert.Throws<ArgumentNullException>(() => session.BindDaisLoadSound(null!));
        session.BindDaisLoadSound((_, _, _) => 0u);
        Assert.Throws<InvalidOperationException>(() => session.BindDaisLoadSound((_, _, _) => 0u));
    }

    /// <summary>Dais 지연 소리 조회는 바인딩 전에는 멈추고 바인딩 뒤에는 같은 번호를 돌려준다.</summary>
    /// <remarks>2026-12-13 2.012에서 R4-4남음2 Dais 지연 소리 결선용으로 추가했다.
    /// 근거: cpppj src/client/RawCampaignRitual.inc 101행의 DaisRegularHooks dais 조립이다.
    /// Dais 정기 갈고리와 같은 세션 진입점을 공유하므로 정기 본체 없이 직접 고정한다.</remarks>
    [Fact]
    public void DaisLoadSoundUsesBoundDevice()
    {
        (HostSession session, _) = BuildDaisScene();
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => session.LoadDaisSound("itIsDone2.wav", 0, 0x0c));
        Assert.Contains("지연 소리 조회", error.Message);
        string actualName = string.Empty;
        session.BindDaisLoadSound((name, _, _) => { actualName = name; return 70u; });
        Assert.Equal(70u, session.LoadDaisSound("itIsDone2.wav", 0, 0x0c));
        Assert.Equal("itIsDone2.wav", actualName);
    }

    /// <summary>Dais 지연 소리 부착 바인딩은 빈 값과 중복을 거부한다.</summary>
    /// <remarks>2026-12-13 2.012에서 R4-4남음2 Dais 지연 소리 결선용으로 추가했다.
    /// 근거: cpppj src/client/RawCampaignRitual.inc 101행의 DaisRegularHooks dais 조립이다.
    /// 같은 세션 Dais 사운드 바인딩 계약을 고정한다.</remarks>
    [Fact]
    public void DaisAttachSoundBindRejectsNullAndDuplicate()
    {
        (HostSession session, _) = BuildDaisScene();
        Assert.Throws<ArgumentNullException>(() => session.BindDaisAttachSound(null!));
        session.BindDaisAttachSound((_, _, _, _) => 0ul);
        Assert.Throws<InvalidOperationException>(() => session.BindDaisAttachSound((_, _, _, _) => 0ul));
    }

    /// <summary>Dais 지연 소리 부착은 바인딩 전에는 멈추고 바인딩 뒤에는 같은 번호를 돌려준다.</summary>
    /// <remarks>2026-12-13 2.012에서 R4-4남음2 Dais 지연 소리 결선용으로 추가했다.
    /// 근거: cpppj src/client/RawCampaignRitual.inc 101행의 DaisRegularHooks dais 조립이다.
    /// Dais 정기 갈고리와 같은 세션 진입점을 공유하므로 정기 본체 없이 직접 고정한다.</remarks>
    [Fact]
    public void DaisAttachSoundUsesBoundDevice()
    {
        (HostSession session, _) = BuildDaisScene();
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => session.AttachDaisSound(7, 70u, 0, 0x0c));
        Assert.Contains("지연 소리 부착", error.Message);
        int actualDais = 0;
        session.BindDaisAttachSound((dais, _, _, _) => { actualDais = dais; return 9ul; });
        Assert.Equal(9ul, session.AttachDaisSound(7, 70u, 0, 0x0c));
        Assert.Equal(7, actualDais);
    }

    /// <summary>Dais 지연 시각 바인딩은 빈 값과 중복을 거부한다.</summary>
    /// <remarks>2026-12-13 2.012에서 R4-4남음2 Dais 지연 소리 결선용으로 추가했다.
    /// 근거: cpppj src/client/RawCampaignRitual.inc 101행의 DaisRegularHooks dais 조립이다.
    /// 같은 세션 Dais 사운드 바인딩 계약을 고정한다.</remarks>
    [Fact]
    public void DaisSetSoundStartBindRejectsNullAndDuplicate()
    {
        (HostSession session, _) = BuildDaisScene();
        Assert.Throws<ArgumentNullException>(() => session.BindDaisSetSoundStart(null!));
        session.BindDaisSetSoundStart((_, _) => { });
        Assert.Throws<InvalidOperationException>(() => session.BindDaisSetSoundStart((_, _) => { }));
    }

    /// <summary>Dais 지연 시각 쓰기는 바인딩 전에는 멈추고 바인딩 뒤에는 같은 값으로 넘어간다.</summary>
    /// <remarks>2026-12-13 2.012에서 R4-4남음2 Dais 지연 소리 결선용으로 추가했다.
    /// 근거: cpppj src/client/RawCampaignRitual.inc 101행의 DaisRegularHooks dais 조립이다.
    /// Dais 정기 갈고리와 같은 세션 진입점을 공유하므로 정기 본체 없이 직접 고정한다.</remarks>
    [Fact]
    public void DaisSetSoundStartUsesBoundDevice()
    {
        (HostSession session, _) = BuildDaisScene();
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => session.SetDaisSoundStart(9ul, 1.5));
        Assert.Contains("지연 시각", error.Message);
        ulong actualProcess = 0;
        double actualTime = 0;
        session.BindDaisSetSoundStart((process, time) => { actualProcess = process; actualTime = time; });
        session.SetDaisSoundStart(9ul, 1.5);
        Assert.Equal(9ul, actualProcess);
        Assert.Equal(1.5, actualTime);
    }

    /// <summary>Dais 벽시계 바인딩은 빈 값과 중복을 거부한다.</summary>
    /// <remarks>2026-12-13 2.012에서 R4-4남음2 Dais 지연 소리 결선용으로 추가했다.
    /// 근거: cpppj src/client/RawCampaignRitual.inc 101행의 DaisRegularHooks dais 조립이다.
    /// 같은 세션 Dais 사운드 바인딩 계약을 고정한다.</remarks>
    [Fact]
    public void DaisWallSecondsBindRejectsNullAndDuplicate()
    {
        (HostSession session, _) = BuildDaisScene();
        Assert.Throws<ArgumentNullException>(() => session.BindDaisWallSeconds(null!));
        session.BindDaisWallSeconds(() => 0);
        Assert.Throws<InvalidOperationException>(() => session.BindDaisWallSeconds(() => 0));
    }

    /// <summary>Dais 벽시계 읽기는 바인딩 전에는 멈추고 바인딩 뒤에는 같은 값을 돌려준다.</summary>
    /// <remarks>2026-12-13 2.012에서 R4-4남음2 Dais 지연 소리 결선용으로 추가했다.
    /// 근거: cpppj src/client/RawCampaignRitual.inc 101행의 DaisRegularHooks dais 조립이다.
    /// Dais 정기 갈고리와 같은 세션 진입점을 공유하므로 정기 본체 없이 직접 고정한다.</remarks>
    [Fact]
    public void DaisWallSecondsUsesBoundDevice()
    {
        (HostSession session, _) = BuildDaisScene();
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => session.ReadDaisWallSeconds());
        Assert.Contains("벽시계", error.Message);
        session.BindDaisWallSeconds(() => 3.25);
        Assert.Equal(3.25, session.ReadDaisWallSeconds());
    }

    /// <summary>Dais 경로 막힘 정리 바인딩은 빈 값과 중복을 거부한다.</summary>
    /// <remarks>2026-12-13 2.019에서 R4-4남음2 Dais 경로 막힘 정리 결선용으로 추가했다.
    /// 근거: cpppj src/client/RawCampaignSession.cpp 3824~3825행의 startBlocked·arrivalBlocked 겹침 정리(Displace) 조립이다.
    /// 같은 세션 Dais 경로 막힘 정리 바인딩 계약을 고정한다.</remarks>
    [Fact]
    public void DaisClearBlockedBindRejectsNullAndDuplicate()
    {
        (HostSession session, _) = BuildDaisScene();
        Assert.Throws<ArgumentNullException>(() => session.BindDaisClearBlocked(null!));
        session.BindDaisClearBlocked((_, _, _) => { });
        Assert.Throws<InvalidOperationException>(() => session.BindDaisClearBlocked((_, _, _) => { }));
    }

    /// <summary>Dais 경로 막힘 정리는 바인딩 전에는 멈추고 바인딩 뒤에는 같은 값으로 넘어간다.</summary>
    /// <remarks>2026-12-13 2.019에서 R4-4남음2 Dais 경로 막힘 정리 결선용으로 추가했다.
    /// 근거: cpppj src/client/RawCampaignSession.cpp 3824~3825행의 startBlocked·arrivalBlocked 겹침 정리(Displace) 조립이다.
    /// Dais 경로 갈고리와 같은 세션 진입점을 공유하므로 정기 본체 없이 직접 고정한다.</remarks>
    [Fact]
    public void DaisClearBlockedUsesBoundDevice()
    {
        (HostSession session, _) = BuildDaisScene();
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => session.ClearDaisBlocked(new RawPathPoint(1f, 2f), 60u, 1u));
        Assert.Contains("막힘 정리", error.Message);
        RawPathPoint actualPoint = new(0f, 0f);
        uint actualType = 0, actualOwner = 0;
        session.BindDaisClearBlocked((point, type, owner) => { actualPoint = point; actualType = type; actualOwner = owner; });
        session.ClearDaisBlocked(new RawPathPoint(1f, 2f), 60u, 1u);
        Assert.Equal(1f, actualPoint.X);
        Assert.Equal(2f, actualPoint.Y);
        Assert.Equal(60u, actualType);
        Assert.Equal(1u, actualOwner);
    }

    /// <summary>Dais 의식 본체 연결은 같은 pending 슬롯에서 예약·부착하고 중첩·누락을 거부한다.</summary>
    /// <remarks>2026-12-13 2.021에서 R4-4남음2 Dais 의식 Runtime 본체 연결용으로 추가했다.
    /// 근거: cpppj src/client/RawCampaignRitual.inc 7~20행의 ReserveRitualRegular·AddRitualRegular 조립이다.
    /// 실제 Host 부착까지 같은 세션 진입점으로 이어짐을 고정한다.</remarks>
    [Fact]
    public void DaisRitualBodiesConnectReserveAndAttach()
    {
        (HostSession session, _) = BuildDaisScene();
        int sid = PrepareDaisSid(session);
        session.ConnectDaisRitualBodies();
        Assert.True(session.ReserveDaisRitual());
        InvalidOperationException nested = Assert.Throws<InvalidOperationException>(() => session.ReserveDaisRitual());
        Assert.Contains("중첩 예약", nested.Message);
        Assert.Null(session.PlayerProcesses.FindEvent(sid, 0x306));
        session.AddDaisRitual(sid, 0x306, 1.5f);
        Assert.NotNull(session.PlayerProcesses.FindEvent(sid, 0x306));
        InvalidOperationException missing = Assert.Throws<InvalidOperationException>(() => session.AddDaisRitual(sid, 0x306, 1.5f));
        Assert.Contains("예약 누락", missing.Message);
    }

    /// <summary>Dais 의식 본체 연결은 이미 바인딩된 검사 더블을 유지한다.</summary>
    /// <remarks>2026-12-13 2.021에서 R4-4남음2 Dais 의식 Runtime 본체 연결용으로 추가했다.
    /// 근거: cpppj src/client/RawCampaignRitual.inc 2행의 ConnectRitual 조립이다.
    /// 생산 결선이 검사 갈고리를 덮어쓰지 않음을 고정한다.</remarks>
    [Fact]
    public void DaisRitualBodiesConnectKeepsPreboundDevices()
    {
        (HostSession session, _) = BuildDaisScene();
        session.BindDaisRitualReserve(() => false);
        bool attached = false;
        session.BindDaisRitualAdd((_, _, _) => { attached = true; });
        session.ConnectDaisRitualBodies();
        Assert.False(session.ReserveDaisRitual());
        session.AddDaisRitual(7, 61u, 1.5f);
        Assert.True(attached);
    }

    /// <summary>Dais 의식 본체 연결은 같은 세션에서 두 번 이어도 같은 본체를 유지한다.</summary>
    /// <remarks>2026-12-13 2.021에서 R4-4남음2 Dais 의식 Runtime 본체 연결용으로 추가했다.
    /// 근거: cpppj src/client/RawCampaignRitual.inc 2행의 ConnectRitual 조립이다.
    /// 생산 결선의 멱등성을 고정한다.</remarks>
    [Fact]
    public void DaisRitualBodiesConnectIsIdempotent()
    {
        (HostSession session, _) = BuildDaisScene();
        int sid = PrepareDaisSid(session);
        session.ConnectDaisRitualBodies();
        session.ConnectDaisRitualBodies();
        Assert.True(session.ReserveDaisRitual());
        session.AddDaisRitual(sid, 0x305, 0.7f);
        Assert.NotNull(session.PlayerProcesses.FindEvent(sid, 0x305));
    }

    /// <summary>신전 룬 생성은 실제 공장·HP·소유자·배치·후처리를 이어 추상 룬을 남긴다.</summary>
    /// <remarks>2026-12-13 2.022에서 R4-4남음2 Dais 제단 합성용으로 추가하고 2.026에서 룬 가상 후처리 몸체 복원으로 종단을 이었다.
    /// 근거: cpppj src/client/RawCampaignRitual.inc 20~30행의 temple 생성·HP·owner·Pop 조립이다.
    /// 세션 신전 본체의 생성·HP·소유자·배치 갈고리와 룬 후처리 등록이 같은 실제 장치로 이어짐을 고정한다.</remarks>
    [Fact]
    public void TempleSpawnRuneLeavesAbstractRune()
    {
        (HostSession session, _) = BuildDaisScene();
        int temple = PrepareTempleSid(session);
        Assert.False(session.TempleRitual.HasAbstractRune(temple));
        session.TempleRitual.SpawnRune(temple);
        Assert.True(session.TempleRitual.HasAbstractRune(temple));
    }

    /// <summary>신전 0단계 의식은 사제 Pop 분배까지 도달하고 낙하 관문에서 멈춘다.</summary>
    /// <remarks>2026-12-13 2.022에서 R4-4남음2 Dais 제단 합성용으로 추가하고 2.027에서 Unpop 표시 검증, 2.029에서 사제 Pop 분배까지 이었다.
    /// 근거: cpppj src/client/RawCampaignRitual.inc 20~30행의 temple 0단계 의식 조립이다.
    /// 사제 후처리 몸체(접두·Carrier·상태·후반)의 실제 분배로 이어짐을 고정한다.
    /// 2026-12-13 2.041에서 Dais 후반 낙하를 같은 사제 월드에 이어 낙하 관문이 사제 월드 관문으로 이동했다.</remarks>
    [Fact]
    public void TempleRitualModeZeroReachesPriestFallGate()
    {
        (HostSession session, _) = BuildDaisScene();
        session.ConnectDaisRitualBodies();
        int temple = PrepareTempleSid(session);
        uint stage = session.TempleRitual.Stage(temple);
        TempleRitualPoint point = session.TempleRitual.StagePoint(temple, stage);
        int priest = session.Pool.Allocate(SidAllocation.Client);
        Span<byte> raw = session.Pool.AllocatedBytes(priest);
        raw.Fill(0);
        Put(raw, 0, 0x0050F210u);
        raw[RawSidPool.TypeOffset] = 158;
        BinaryPrimitives.WriteSingleLittleEndian(raw[14..], point.X);
        BinaryPrimitives.WriteSingleLittleEndian(raw[18..], point.Y);
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => session.TempleRitual.Ritual(temple, priest, 0));
        Assert.Contains("사제 월드", error.Message);
    }

    /// <summary>Dais Damageable 일반 사건은 자산 본체를 거쳐 payload를 돌려준다.</summary>
    /// <remarks>2026-12-13 2.025에서 R4-4 잔여 연결 Dais Damageable 결선용으로 추가했다.
    /// 근거: cpppj src/client/RawCampaignRitual.inc 116행의 dais damageable 조립이다.
    /// 세션 자산 정기 본체의 Damageable 분배로 이어짐을 고정한다.</remarks>
    [Fact]
    public void DaisDamageableOrdinaryEventReturnsPayload()
    {
        (HostSession session, _) = BuildDaisScene();
        int sid = PrepareDaisSid(session);
        RegularHandler? handler = session.PlayerProcesses.Regular();
        Assert.NotNull(handler);
        Assert.Equal(0.3f, handler(sid, 42, 0, 0.3f));
    }

    /// <summary>Dais Damageable 피해 사건은 지면 충돌 본체를 거쳐 피해 분배 본체에서 멈춘다.</summary>
    /// <remarks>2026-12-13 2.025에서 R4-4 잔여 연결 Dais Damageable 결선용으로 추가하고 2.034에서 지면 충돌 본체 결선으로, 2.037에서 HP 분배 결선으로 전진했다.
    /// 근거: cpppj src/client/RawCampaignRitual.inc 116행의 dais damageable 조립과 RawCampaignSession.cpp 1557행·1558~31행의 지면·HP 조립이다.
    /// 피해 연쇄가 지면 충돌 본체와 HP 분배 갈고리를 지나 실제 피해 분배 본체 관문에 도달함을 고정한다.</remarks>
    [Fact]
    public void DaisDamageableDamageEventNeedsDamageBindings()
    {
        (HostSession session, _) = BuildDaisScene();
        session.BuildGunImpactDevices((_, _) => { });
        int sid = PrepareDaisSid(session);
        RegularHandler? handler = session.PlayerProcesses.Regular();
        Assert.NotNull(handler);
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => handler(sid, 6699, 0, 0.7f));
        Assert.Contains("피해 분배", error.Message);
    }

    /// <summary>Dais Damageable 건설 사건은 abstract 표시가 없으면 0을 돌려준다.</summary>
    /// <remarks>2026-12-13 2.025에서 R4-4 잔여 연결 Dais Damageable 결선용으로 추가했다.
    /// 근거: cpppj src/client/RawCampaignRitual.inc 116행의 dais damageable 조립이다.
    /// 건설 재시도 분기가 같은 세션 자산 본체로 이어짐을 고정한다. abstract 표시가 있으면 부착 조회 뒤 건설 진행 본체로 이어진다.</remarks>
    [Fact]
    public void DaisDamageableConstructionEventWithoutAbstractReturnsZero()
    {
        (HostSession session, _) = BuildDaisScene();
        int sid = PrepareDaisSid(session);
        RegularHandler? handler = session.PlayerProcesses.Regular();
        Assert.NotNull(handler);
        Assert.Equal(0.0f, handler(sid, 6700, 0, 0.7f));
    }

    /// <summary>Dais Damageable 건설 사건은 abstract 표시가 있으면 건설 진행 본체에서 멈춘다.</summary>
    /// <remarks>2026-12-13 2.038에서 R4-4 잔여 연결 Dais 자산 부착 조회·건설 시작 결선용으로 추가했다.
    /// 근거: cpppj src/client/RawCampaignAssetBindings.cpp 169행의 findAttached 조립과 RawCampaignSession.cpp 33~35행의 startConstruction 조립이다.
    /// 부착 조회(내용물 종속 사슬)가 비어 건설 시작까지 이어지고 진행 본체 관문에서 멈춤을 고정한다.</remarks>
    [Fact]
    public void DaisDamageableConstructionEventNeedsConstructionProgress()
    {
        (HostSession session, _) = BuildDaisScene();
        int sid = PrepareDaisSid(session);
        int extra = session.Pool.Edition == OriginalEdition.Patch1078 ? 40 : 35;
        session.Pool.AllocatedBytes(sid)[extra] |= 1;
        RegularHandler? handler = session.PlayerProcesses.Regular();
        Assert.NotNull(handler);
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => handler(sid, 6700, 0, 0.7f));
        Assert.Contains("건설 진행", error.Message);
    }

    /// <summary>룬 의식 바인딩은 빈 값과 중복을 거부한다.</summary>
    /// <remarks>2026-12-13 2.030에서 R4-4 잔여 연결 룬 type 46 경로용으로 추가했다.
    /// 근거: cpppj src/client/RawCampaignRitual.inc 92행의 rune reserveRegular·addRegular 조립이다.
    /// 같은 세션 룬 의식 바인딩 계약을 고정한다.</remarks>
    [Fact]
    public void RuneRitualBindRejectsNullAndDuplicate()
    {
        (HostSession session, _) = BuildDaisScene();
        Assert.Throws<ArgumentNullException>(() => session.BindRuneRitualReserve(null!));
        Assert.Throws<ArgumentNullException>(() => session.BindRuneRitualAdd(null!));
        session.BindRuneRitualReserve(() => true);
        session.BindRuneRitualAdd((_, _, _) => { });
        Assert.Throws<InvalidOperationException>(() => session.BindRuneRitualReserve(() => true));
        Assert.Throws<InvalidOperationException>(() => session.BindRuneRitualAdd((_, _, _) => { }));
    }

    /// <summary>룬 의식 본체 연결은 같은 pending 슬롯에서 예약·부착하고 type 46으로 붙인다.</summary>
    /// <remarks>2026-12-13 2.030에서 R4-4 잔여 연결 룬 type 46 경로용으로 추가했다.
    /// 근거: cpppj src/client/RawCampaignRitual.inc 7~20행의 ReserveRitualRegular·AddRitualRegular(type 46) 조립이다.
    /// 실제 Host 부착까지 같은 세션 진입점으로 이어짐을 고정한다.</remarks>
    [Fact]
    public void RuneRitualBodiesConnectReserveAndAttach()
    {
        (HostSession session, _) = BuildDaisScene();
        int sid = PrepareDaisSid(session);
        Assert.Throws<InvalidOperationException>(() => session.ReserveRuneRegular());
        Assert.Throws<InvalidOperationException>(() => session.AddRuneRegular(sid, 0x304, 0.5f));
        session.ConnectRuneRegularBodies();
        Assert.True(session.ReserveRuneRegular());
        session.AddRuneRegular(sid, 0x304, 1.5f);
        RegularProcess? attached = session.PlayerProcesses.FindEvent(sid, 0x304);
        Assert.NotNull(attached);
        Assert.False(attached.Shared());
    }

    /// <summary>룬과 Dais 의식 진입점은 같은 pending 슬롯을 공유한다.</summary>
    /// <remarks>2026-12-13 2.030에서 R4-4 잔여 연결 룬 type 46 경로용으로 추가했다.
    /// 근거: cpppj src/client/RawCampaignRitual.inc 7~12행의 단일 pendingRitualRegular 조립이다.
    /// 갈래가 달라도 중첩 예약을 거부하고 소진 뒤에는 다시 쓸 수 있음을 고정한다.</remarks>
    [Fact]
    public void RuneRitualSharesSlotWithDaisEntries()
    {
        (HostSession session, _) = BuildDaisScene();
        int sid = PrepareDaisSid(session);
        session.ConnectDaisRitualBodies();
        session.ConnectRuneRegularBodies();
        Assert.True(session.ReserveDaisRitual());
        InvalidOperationException nested = Assert.Throws<InvalidOperationException>(() => session.ReserveRuneRegular());
        Assert.Contains("중첩 예약", nested.Message);
        session.AddDaisRitual(sid, 0x305, 0.7f);
        Assert.NotNull(session.PlayerProcesses.FindEvent(sid, 0x305));
        Assert.True(session.ReserveRuneRegular());
        session.AddRuneRegular(sid, 0x304, 1.5f);
        RegularProcess? attached = session.PlayerProcesses.FindEvent(sid, 0x304);
        Assert.NotNull(attached);
        Assert.False(attached.Shared());
    }

    /// <summary>룬 의식 본체 연결은 이미 바인딩된 검사 더블을 유지한다.</summary>
    /// <remarks>2026-12-13 2.030에서 R4-4 잔여 연결 룬 type 46 경로용으로 추가했다.
    /// 근거: cpppj src/client/RawCampaignRitual.inc 2행의 ConnectRitual 조립이다.
    /// 생산 결선이 검사 갈고리를 덮어쓰지 않음을 고정한다.</remarks>
    [Fact]
    public void RuneRitualBodiesConnectKeepsPreboundDevices()
    {
        (HostSession session, _) = BuildDaisScene();
        int sid = PrepareDaisSid(session);
        session.BindRuneRitualReserve(() => false);
        bool attached = false;
        session.BindRuneRitualAdd((_, _, _) => { attached = true; });
        session.ConnectRuneRegularBodies();
        session.ConnectRuneRegularBodies();
        Assert.False(session.ReserveRuneRegular());
        session.AddRuneRegular(sid, 0x304, 1.5f);
        Assert.True(attached);
        Assert.Null(session.PlayerProcesses.FindEvent(sid, 0x304));
    }

    /// <summary>Dais 사제 조회는 hook명과 달리 실제 사망 여부를 돌려준다.</summary>
    /// <remarks>2026-12-13 2.033에서 R4-4 잔여 연결 Dais 사제 조회 결선용으로 추가했다.
    /// 근거: cpppj src/client/RawCampaignRitual.inc 129행의 dais priestExists 조립이다.
    /// 표면 공유 세션에서 확인한다. 로그인 전(비활성 플래그)에는 모두 사망으로 보고 활성·생존 owner는 살아있으므로 원본 호출부의 부정을 유지한다.</remarks>
    [Fact]
    public void DaisPriestExistsUsesMissionDead()
    {
        HostSession session = BuildSurfaceSession();
        // 플레이어 번호 0~8 모두 처음에는 사제가 죽은 상태로 판정되는지 확인한다.
        for (uint owner = 0; owner <= 8; owner++)
        {
            Assert.True(session.MissionPriestDead(owner));
        }
        session.PlayerRecords[180 + 0x50] |= 0x22;
        session.PriestState.Priests.GetOwnerState()[1] = 0;
        Assert.False(session.MissionPriestDead(1));
    }

    /// <summary>룬 후처리는 같은 owner Dais를 찾으면 건설 진행 본체에서 멈춘다.</summary>
    /// <remarks>2026-12-13 2.039에서 R4-4 잔여 연결 룬 건설 시작 결선용으로 추가했다.
    /// 근거: cpppj src/client/RawCampaignRitual.inc 93행의 rune startConstruction 조립이다.
    /// flags 2의 룬 후처리 가상 분배가 소유 Dais 조회·건설 시간(제단 없어 10초)을 거쳐 진행 본체 관문에서 멈춤을 고정한다.
    /// Dais는 후처리 분배 대상이 아니라 Pop으로 등록할 수 없으므로, 찾기가 읽는 공간 해시에만 RawSquidPopParent.Run의 버킷 연결과 같은 방식으로 직접 등록한다.</remarks>
    [Fact]
    public void DaisRunePostPopNeedsConstructionProgress()
    {
        (HostSession session, _) = BuildDaisScene();
        int dais = PrepareDaisSid(session);
        Span<byte> draw = session.Pool.AllocatedBytes(dais);
        BinaryPrimitives.WriteSingleLittleEndian(draw[14..], 128f);
        BinaryPrimitives.WriteSingleLittleEndian(draw[18..], 128f);
        ref ushort head = ref session.TerrainPopHash!.Bucket(0, 128f, 128f);
        BinaryPrimitives.WriteUInt16LittleEndian(draw[4..], head);
        head = unchecked((ushort)dais);
        int rune = PrepareRuneSid(session);
        Span<byte> rraw = session.Pool.AllocatedBytes(rune);
        BinaryPrimitives.WriteSingleLittleEndian(rraw[14..], 128f);
        BinaryPrimitives.WriteSingleLittleEndian(rraw[18..], 128f);
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => session.TerrainPostPop.PostPopVirtual(rune, 2));
        Assert.Contains("건설 진행", error.Message);
    }

    /// <summary>Dais 사제 후처리는 이동 가능 사제의 보호막 해제를 같은 사제 월드에 잇는다.</summary>
    /// <remarks>2026-12-13 2.041에서 R4-4 잔여 연결 Dais 사제 보호막 해제 결선용으로 추가했다.
    /// 근거: cpppj src/client/RawPriestWorldBindings.cpp 131~132행의 tail 조립이다.
    /// HP가 충분하고 지면 받침이 있는 사제는 이동 가능 판정을 받아 보호막 해제 갈고리까지 이어지고 사제 월드 관문에서 멈춤을 고정한다.</remarks>
    [Fact]
    public void DaisPriestTailClearsShieldWithoutWorld()
    {
        (HostSession session, _) = BuildDaisScene();
        int priest = PreparePriestSid(session, 1);
        Span<byte> raw = session.Pool.AllocatedBytes(priest);
        BinaryPrimitives.WriteInt32LittleEndian(raw[26..], 1000000);
        session.TerrainPopSpots![128 * 256 + 128] |= 6;
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => session.TerrainPostPop.PostPopVirtual(priest, 1));
        Assert.Contains("사제 월드", error.Message);
    }

    /// <summary>Dais 사제 후처리는 이동 불가 사제의 보호막 확보를 같은 사제 월드에 잇는다.</summary>
    /// <remarks>2026-12-13 2.041에서 R4-4 잔여 연결 Dais 사제 보호막 확보 결선용으로 추가했다.
    /// 근거: cpppj src/client/RawPriestWorldBindings.cpp 131~132행의 tail 조립이다.
    /// 0x800 flags는 낙하 분기를 건너뛰고 보호막 확보 갈고리로 이어져 사제 월드 관문에서 멈춤을 고정한다.</remarks>
    [Fact]
    public void DaisPriestTailEnsuresShieldWithoutWorld()
    {
        (HostSession session, _) = BuildDaisScene();
        int priest = PreparePriestSid(session, 1);
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => session.TerrainPostPop.PostPopVirtual(priest, 0x801));
        Assert.Contains("사제 월드", error.Message);
    }

    /// <summary>Dais 사제 후처리는 구멍 위 사제의 낙하를 같은 사제 월드에 잇는다.</summary>
    /// <remarks>2026-12-13 2.041에서 R4-4 잔여 연결 Dais 사제 낙하 결선용으로 추가했다.
    /// 근거: cpppj src/client/RawPriestWorldBindings.cpp 131~132행의 tail 조립이다.
    /// 빈 지형의 사제는 낙하 갈고리까지 이어져 사제 월드 관문에서 멈춤을 고정한다. 방향 9(착지 진행 중)에서는 낙하를 건너뛰고 보호막 확보로 이어진다.</remarks>
    [Fact]
    public void DaisPriestTailFallsWithoutWorld()
    {
        (HostSession session, _) = BuildDaisScene();
        int priest = PreparePriestSid(session, 1);
        Assert.NotEqual(9, RawPathAnimation.Direction(session.WorldFrames[158], 0));
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => session.TerrainPostPop.PostPopVirtual(priest, 1));
        Assert.Contains("사제 월드", error.Message);
    }
}
