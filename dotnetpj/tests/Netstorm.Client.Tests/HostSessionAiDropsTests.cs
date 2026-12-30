using System.Buffers.Binary;
using Netstorm.Assets;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Client.Host;
using Netstorm.Core.Display;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 HostSessionAiDropsTests 형식이 있다.
namespace Netstorm.Client.Tests;

// R6-live2 배치 본체 결선을 검사하는 클래스다.
// 2026-12-10 1.963에서 추가했다. 근거: cpppj src/client/RawCampaignSession.cpp 2985~2998행의 선택·스캔·배치 조립이다.
public sealed class HostSessionAiDropsTests
{
    /// <summary>실제 자료로 장면을 만든다. 배치 판정·에너지 결선까지 조립한다.</summary>
    /// <returns>세션과 같은 실제 TYPE 표다.</returns>
    private static (HostSession Session, IReadOnlyList<OriginalTypeRecord> Types) BuildScene()
    {
        string? data = GameDataLocator.FindDataDirectory();
        Assert.NotNull(data);
        var startup = new HostStartupScene(data);
        var session = new HostSession(new Kernel(), new GameRandom(1u), new CrtRandom());
        IReadOnlyList<RiftTypeDefinition> definitions = MissionFortLoad.LoadTypeDefinitions(startup.Files);
        session.FillWorldFrames(definitions);
        RiftTypeTable table = MissionFortLoad.LoadTypeTable(startup.Files);
        byte[] shpRaw = startup.Files.ReadAllBytes("d/_shapes.shp");
        var shapes = TerrainDisplayShapes.Build(definitions, new Netstorm.Assets.ShapeDatabase(shpRaw));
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
        session.BuildWorldGraphDevices(table.Types);
        session.BuildMissionFortPlacementDevices(table.Types, definitions, shapes);
        return (session, table.Types);
    }

    /// <summary>값을 리틀 엔디언으로 바이트에 쓴다.</summary>
    /// <param name="bytes">쓸 바이트 범위다.</param>
    /// <param name="offset">쓸 위치다.</param>
    /// <param name="value">쓸 값이다.</param>
    private static void Put(Span<byte> bytes, int offset, uint value) =>
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.Slice(offset, 4), value);

    /// <summary>AI 본체를 세션 메모리에 확보하고 소유자에 등록한다.</summary>
    /// <param name="session">검사 대상 세션이다.</param>
    /// <param name="owner">등록할 소유자 번호다.</param>
    /// <returns>확보한 본체 토큰이다.</returns>
    private static uint PrepareBrain(HostSession session, uint owner)
    {
        uint brain = session.AiBrainMemory.Allocate(RawAiBrainConstructor.BytesCount);
        session.AiBrains[owner] = brain;
        Put(session.AiBrainMemory.Bytes(brain), 0x260, owner);
        Put(session.PlayerRecords, ((int)owner * 180) + 0xb0, brain); // 제품처럼 플레이어 기록에도 본체를 등록한다(2.474).
        return brain;
    }

    /// <summary>실제 풀에 빈 슬롯을 만든다.</summary>
    /// <param name="session">검사 대상 세션이다.</param>
    /// <param name="type">쓸 TYPE 번호다.</param>
    /// <returns>만든 슬롯 번호다.</returns>
    private static int EmptySlot(HostSession session, byte type)
    {
        int sid = session.Pool.Allocate(SidAllocation.Client);
        session.Pool.AllocatedBytes(sid).Clear();
        session.Pool.AllocatedBytes(sid)[10] = type;
        return sid;
    }

    /// <summary>배치 본체·선택·스캔·전개·탐색·표적·평가·가짜가 모두 연결된다.</summary>
    [Fact]
    public void AiDropsDevicesAreBuilt()
    {
        (HostSession session, _) = BuildScene();
        Assert.NotNull(session.AiDrops);
        Assert.NotNull(session.AiDropSelection);
        Assert.NotNull(session.AiDropScan);
        Assert.NotNull(session.AiDeployment);
        Assert.NotNull(session.AiBuildSearch);
        Assert.NotNull(session.AiDropTargets);
        Assert.NotNull(session.AiDropEvaluation);
        Assert.NotNull(session.AiDryGeometry);
        Assert.NotNull(session.AiFakeDrySpots);
    }

    /// <summary>스캔 빈자리 검사는 실제 배치 탐색에 위임하고 명시 거부 없이 결과를 돌려준다.</summary>
    [Fact]
    public void DropScanFreeDelegatesToBuildSearch()
    {
        (HostSession session, IReadOnlyList<OriginalTypeRecord> types) = BuildScene();
        uint zeroType = 0u;
        // 점유 크기가 0x0인 타입 번호를 찾는다.
        for (uint candidate = 0; candidate < (uint)types.Count; candidate++)
        {
            if (types[(int)candidate].FootX == 0 && types[(int)candidate].FootY == 0)
            {
                zeroType = candidate;
                break;
            }
        }

        Assert.True(session.AiBuildSearch.FreeFootprint(zeroType, 10, 10));
        Assert.Empty(session.AiRuntimeDiagnostics);
    }

    /// <summary>스캔 후보 평가는 실제 배치 평가에 위임하고 배치 불가 좌표에서 거짓으로 끝난다.</summary>
    /// <remarks>2026-12-10 1.968에서 R6-live4c2 스캔 후보 평가 결선용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSession.cpp</c> 2985행의 스캔 <c>consider</c>가 평가 <c>ConsiderStored</c>를 부른다.
    /// 화면 밖 좌표는 실제 배치 파이프라인이 거부하므로 평가·공급·부족 좌표를 호출하지 않고 거짓을 돌려준다.</remarks>
    [Fact]
    public void DropScanConsiderDelegatesToEvaluation()
    {
        (HostSession session, IReadOnlyList<OriginalTypeRecord> types) = BuildScene();
        uint brain = PrepareBrain(session, 1);
        uint supplyType = 0u;
        // 점유 크기가 0x0인 타입 번호를 찾는다.
        for (uint candidate = 0; candidate < (uint)types.Count; candidate++)
        {
            if ((types[(int)candidate].Flags2 & 0x800u) != 0)
            {
                supplyType = candidate;
                break;
            }
        }

        Assert.NotEqual(0u, supplyType);
        // 화면 밖 좌표는 실제 배치 파이프라인이 거부하므로 저장 점수 갈래도 거짓으로 끝난다.
        byte[] body = session.AiBrainMemory.Bytes(brain);
        Put(body, 0x260, 1u);
        Put(body, 0x3e8, 0u);
        var storedBest = new RawPathPoint();
        var storedTarget = new Sid(0);
        Assert.False(session.AiDropEvaluation.ConsiderStored(brain, supplyType, new RawPathPoint(-10000f, -10000f), 0, ref storedBest, ref storedTarget));
        Assert.Empty(session.AiRuntimeDiagnostics);
    }

    /// <summary>기술 내용물이 없으면 선택에서 종류를 지우고 성공으로 끝난다.</summary>
    [Fact]
    public void DropsSelectionGateClearsTypeWithoutContents()
    {
        (HostSession session, _) = BuildScene();
        uint brain = PrepareBrain(session, 1);
        session.MissionPlayer.PlayerKnown = 1u;
        session.MissionPlayer.BattleOwner = 1u;
        session.AiDrops.Run(brain);
        Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(session.AiBrainMemory.Bytes(brain).AsSpan(0x3e0, 4)));
        Assert.Equal(1u, BinaryPrimitives.ReadUInt32LittleEndian(session.AiBrainMemory.Bytes(brain).AsSpan(0x3f0, 4)));
        Assert.Empty(session.AiRuntimeDiagnostics);
    }

    /// <summary>후보 없는 공급 본체는 가짜 부족 갱신을 거쳐 성공으로 끝난다.</summary>
    /// <remarks>2026-12-10 1.969에서 R6-live4c3 가짜 부족 결선용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSession.cpp</c> 2997행의 배치 <c>fake</c>가 가짜 부족 <c>Extend</c>를 부른다.
    /// 신전이 없어 조기 복귀하므로 표식 월드 수명을 호출하지 않고 명시 거부 없이 0x3f0을 세운다.</remarks>
    [Fact]
    public void DropsFakeWithEmptyCandidatesReachesRealExtend()
    {
        (HostSession session, IReadOnlyList<OriginalTypeRecord> types) = BuildScene();
        session.MissionPlayer.PlayerKnown = 1u;
        session.MissionPlayer.BattleOwner = 1u;
        uint supplyType = 0u;
        // 점유 크기가 0x0인 타입 번호를 찾는다.
        for (uint candidate = 0; candidate < (uint)types.Count; candidate++)
        {
            if ((types[(int)candidate].Flags2 & 0x800u) != 0)
            {
                supplyType = candidate;
                break;
            }
        }

        Assert.NotEqual(0u, supplyType);
        uint brain = PrepareBrain(session, 1);
        byte[] body = session.AiBrainMemory.Bytes(brain);
        int technology = EmptySlot(session, 0);
        int contained = new RawSquidFactory(session.Pool, types).CreateContained(2u);
        Span<byte> raw = session.Pool.AllocatedBytes(contained);
        raw[18] = (byte)supplyType;
        raw[20] = 8;
        BinaryPrimitives.WriteUInt16LittleEndian(session.Pool.AllocatedBytes(technology).Slice(6, 2), (ushort)contained);
        Put(session.PlayerRecords, 1 * 180 + 0x9c, (uint)technology);
        Put(body, 0x260, 1u);
        Put(body, 0x3e0, supplyType);
        Put(body, 0x280, supplyType);
        Put(body, 0x2d8, 1000000u);
        Put(body, 0x570, 0u);
        Put(body, 0x3ec, 1u);
        Put(body, 0xb00, 1u);
        Put(body, 0x3f0, 0u);
        Put(body, 0xadc, 10u);
        Put(body, 0xae0, 0u);
        Put(body, 0x2fc, 0u);
        Put(body, 0x294, 0u);
        session.AiDrops.Run(brain);
        Assert.Equal(1u, BinaryPrimitives.ReadUInt32LittleEndian(body.AsSpan(0x3f0, 4)));
        Assert.Empty(session.AiRuntimeDiagnostics);
    }

    /// <summary>전개 요청은 생산·파괴·생성·예약을 거쳐 송신·로컬 갈래에서 명시 중단한다.</summary>
    /// <remarks>생산물이 없어 생성 갈래를 타지 않으므로 기술 부모·내용물 준비가 필요 없다. 권한에 따라 R11 송신 또는 R6 로컬 갈래에서 멈춤을 고정한다.</remarks>
    [Fact]
    public void DeploymentPlaceReachesSendOrLocalGate()
    {
        (HostSession session, IReadOnlyList<OriginalTypeRecord> types) = BuildScene();
        session.MissionPlayer.PlayerKnown = 1u;
        session.MissionPlayer.BattleOwner = 1u;
        uint brain = PrepareBrain(session, 1);
        Put(session.AiBrainMemory.Bytes(brain), 0x260, 1u);
        Put(session.AiBrainMemory.Bytes(brain), 0x2d8, 1000000u); // 자금 관문을 지나 배치 갈래에 닿게 한다(2.474).
        uint safeType = 0u;
        // 배치를 막는 Flags2 비트가 없는 첫 타입 번호를 찾는다.
        for (uint candidate = 1; candidate < (uint)types.Count; candidate++)
        {
            if ((types[(int)candidate].Flags2 & 0x74A00u) == 0)
            {
                safeType = candidate;
                break;
            }
        }

        Assert.NotEqual(0u, safeType);
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => session.AiDeployment.Place(brain, safeType, 11f, 12f, 0, 2));
        Assert.True(error.Message.Contains("미연결(R6)") || error.Message.Contains("미연결(R11)"), error.Message);
    }

    /// <summary>공급 부족 후보는 배치하지 않고 압축 뒤 다음 탐색으로 넘어간다.</summary>
    /// <remarks>공급 장부를 비워 두어 최종 재검사가 거부되게 한다. 배치·비용 차감 없이 후보만 소진됨을 고정한다.</remarks>
    [Fact]
    public void DropsDeniesPlacementWithoutEnergyAndCompresses()
    {
        (HostSession session, IReadOnlyList<OriginalTypeRecord> types) = BuildScene();
        session.MissionPlayer.PlayerKnown = 1u;
        session.MissionPlayer.BattleOwner = 1u;
        // 배치 판정을 강제 허용으로 고정해 에너지 재검사 갈래만 격리한다(원문 강제 배치 관문과 같다).
        session.GameAux.MissionSettings[1] = 1u;
        uint brain = PrepareBrain(session, 1);
        byte[] body = session.AiBrainMemory.Bytes(brain);
        // 기술 부모에 배치 후보 TYPE과 같은 내용물을 둔다.
        int technology = EmptySlot(session, 0);
        int contained = new RawSquidFactory(session.Pool, types).CreateContained(2u);
        Span<byte> raw = session.Pool.AllocatedBytes(contained);
        raw[18] = 128;
        raw[20] = 8;
        BinaryPrimitives.WriteUInt16LittleEndian(session.Pool.AllocatedBytes(technology).Slice(6, 2), (ushort)contained);
        Put(session.PlayerRecords, 1 * 180 + 0x9c, (uint)technology);
        // 표적 슬롯을 둔다.
        int target = EmptySlot(session, 150);
        Put(session.Pool.AllocatedBytes(target), 14, BitConverter.SingleToUInt32Bits(71.8f));
        Put(session.Pool.AllocatedBytes(target), 18, BitConverter.SingleToUInt32Bits(82.7f));
        Put(body, 0x3e0, 128u);
        Put(body, 0x2d8, 1000000u);
        Put(body, 0x570, 1u);
        Put(body, 0x3ec, 1u);
        Put(body, 0xb00, 1u);
        Put(body, 0x408, BitConverter.SingleToUInt32Bits(11f));
        Put(body, 0x40c, BitConverter.SingleToUInt32Bits(12f));
        Put(body, 0x4f8, (uint)target);
        session.AiDrops.Run(brain);
        Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(body.AsSpan(0x570, 4)));
        Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(body.AsSpan(0x3f4, 4)));
        Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(body.AsSpan(0x3fc, 4)));
        Assert.Equal(1u, BinaryPrimitives.ReadUInt32LittleEndian(body.AsSpan(0x3f0, 4)));
        Assert.Empty(session.AiRuntimeDiagnostics);
        // 승인·표적을 거쳐 최종 재검사에서 거부됐으므로 배치 성공 기록이 없다.
        Assert.Contains(session.AiRuntimeLogs, text => text.Contains(":drop:Target:150"));
    }

    /// <summary>배치에 성공하면 건설 요청을 보내고 다음 생각 기한을 미룬다. 기한이 없으면 AI가 쉬지 않고 짓는다.</summary>
    /// <remarks>2026-12-25 2.469에서 추가했다. 근거: cpppj RawCampaignSession.cpp 3107행의 drops.deploy(DeployWithNotice)다.</remarks>
    [Fact]
    public void DropsPlacementDelaysNextAiAction()
    {
        (HostSession session, IReadOnlyList<OriginalTypeRecord> types) = BuildScene();
        session.MissionPlayer.PlayerKnown = 1u;
        session.MissionPlayer.BattleOwner = 2u; // 로컬 소리 갈래를 피해 기한만 본다.
        session.GameAux.MissionSettings[1] = 1u;
        // 에너지 요구가 없는 후보를 고른다. 생산품·다리 갈래에 걸리지 않는 첫 TYPE이다.
        uint type = (uint)Enumerable.Range(128, types.Count - 128).First(kind => (types[kind].Flags2 & 0x74A00u) == 0
            && session.EnergySupply.Evaluate(11f, 12f, (uint)kind, 1u, out _) != 0);
        uint brain = PrepareBrain(session, 1);
        byte[] body = session.AiBrainMemory.Bytes(brain);
        int technology = EmptySlot(session, 0);
        Put(session.Pool.AllocatedBytes(technology), 0, 0x0050ee08u); // 기술을 담는 부모는 Player 가상표다.
        // 기술 목록의 첫 칸은 다른 종류의 내용물이고 둘째 칸이 쓸 수 있는 생산품이다. 배치는 생산품을 지우고 새 대기 조각을 첫 칸 앞에 붙인다.
        int head = session.WorldContentCreate.Create(technology, 157u, 0, 0x20, 0x10, 0);
        int product = new RawSquidFactory(session.Pool, types).CreateContained(2u);
        Span<byte> raw = session.Pool.AllocatedBytes(product);
        raw[18] = (byte)type;
        raw[20] = 8;
        BinaryPrimitives.WriteUInt16LittleEndian(session.Pool.AllocatedBytes(head).Slice(4, 2), (ushort)product);
        Put(session.PlayerRecords, 1 * 180 + 0x9c, (uint)technology);
        int target = EmptySlot(session, 150);
        Put(body, 0x260, 1u);
        Put(body, 0x228, BitConverter.SingleToUInt32Bits(4f));
        Put(body, 0x3e0, type);
        Put(body, 0x2d8, 1000000u);
        Put(body, 0x570, 1u);
        Put(body, 0x3ec, 1u);
        Put(body, 0x408, BitConverter.SingleToUInt32Bits(11f));
        Put(body, 0x40c, BitConverter.SingleToUInt32Bits(12f));
        Put(body, 0x4f8, (uint)target);
        var sent = new List<ConstructionConfirmRequest>();
        session.BindAiDeploySendRequest(sent.Add);
        double now = session.ProcessTime.Value;
        session.AiDrops.Run(brain);
        Assert.Equal(type, Assert.Single(sent).Type);
        Assert.Equal(1u, BinaryPrimitives.ReadUInt32LittleEndian(body.AsSpan(0x3f4, 4)));
        // 원본의 두 생각 기한은 각각 지금+성격 간격과 그 1초 뒤다.
        Assert.Equal(now + 4.0, BinaryPrimitives.ReadDoubleLittleEndian(body.AsSpan(0x5a8, 8)));
        Assert.Equal(now + 5.0, BinaryPrimitives.ReadDoubleLittleEndian(body.AsSpan(0x5b0, 8)));
    }

    /// <summary>표식된 가짜 부족 좌표를 센다. 2.042에서 추가했다.</summary>
    /// <param name="session">가짜 부족 장치가 연결된 세션이다.</param>
    /// <returns>살아 있는 104번 표식 수다.</returns>
    private static int CountDryMarkers(HostSession session)
    {
        int found = 0;
        // 객체 풀을 훑어 소유 값 93인 104번 타입 표식의 수를 센다.
        for (int sid = 1; sid < session.Pool.Capacity; sid++)
        {
            ReadOnlySpan<byte> raw = session.Pool.Slot(sid);
            if ((raw[RawSidPool.StateOffset] & RawSidPool.FreeBit) == 0 && raw[RawSidPool.TypeOffset] == 104
                && (raw[12] | (raw[13] << 8)) == 93)
            {
                found++;
            }
        }

        return found;
    }

    /// <summary>가짜 부족 표식은 실제 생성·WORD·Pop으로 공간에 남는다.</summary>
    /// <remarks>2026-12-13 2.042에서 R4-4 잔여 연결 가짜 표식 월드 수명 결선용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSession.cpp</c> 2992~2993행의 탐색·가짜 조립이다.
    /// 디버그 29와 무관한 Mark 직접 호출이 생성·WORD·Pop을 거쳐 풀에 표식을 남김을 고정한다.
    /// 삭제는 실제 가상 삭제 분배가 필요하므로 이 검사에서 다루지 않는다.</remarks>
    [Fact]
    public void FakeDryMarkCreatesPopsAndWordsMarker()
    {
        (HostSession session, _) = BuildScene();
        Assert.Equal(0, CountDryMarkers(session));
        session.AiDryGeometry.Mark(new RawPathPoint(128f, 128f));
        Assert.Equal(1, CountDryMarkers(session));
    }

    /// <summary>서버 권한의 전개는 요청 송신 갈래에 닿는다. 단일 미션 서버에서 비서버 갈래에 닿지 않음을 고정한다.</summary>
    /// <remarks>2026-12-13 R6-G3 tick 부착 선행 재판정용으로 추가했다.
    /// 근거: cpppj <c>src/o/RawAiDeployment.cpp</c> 62~64행의 권한 분기다.
    /// 단위 장면은 배치 송신이 미연결이므로 요청문 앞에서 멈추며, R11 수송 본문에는 닿지 않는다.</remarks>
    [Fact]
    public void DeploymentPlaceServerReachesRequestGate()
    {
        (HostSession session, IReadOnlyList<OriginalTypeRecord> types) = BuildScene();
        Assert.True(session.Gameplay.Authority.Server);
        session.MissionPlayer.PlayerKnown = 1u;
        session.MissionPlayer.BattleOwner = 1u;
        uint brain = PrepareBrain(session, 1);
        Put(session.AiBrainMemory.Bytes(brain), 0x260, 1u);
        Put(session.AiBrainMemory.Bytes(brain), 0x2d8, 1000000u); // 자금 관문을 지나 배치 갈래에 닿게 한다(2.474).
        uint safeType = 0u;
        // 배치를 막는 Flags2 비트가 없는 첫 타입 번호를 찾는다.
        for (uint candidate = 1; candidate < (uint)types.Count; candidate++)
        {
            if ((types[(int)candidate].Flags2 & 0x74A00u) == 0)
            {
                safeType = candidate;
                break;
            }
        }

        Assert.NotEqual(0u, safeType);
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => session.AiDeployment.Place(brain, safeType, 11f, 12f, 0, 2));
        Assert.Equal("AI 배치 송신 미연결(R11)", error.Message);
    }

    /// <summary>비서버 권한의 전개는 로컬 예측 갈래에 닿는다. 단일 미션 서버 권한에서는 도달하지 않는다.</summary>
    /// <remarks>2026-12-13 R6-G3 tick 부착 선행 재판정용으로 추가했다.
    /// 근거: cpppj <c>src/o/RawAiDeployment.cpp</c> 64행의 비서버 갈래와 RawCampaignSession.cpp 2889행의 localPlace(0x4433b0 커서) 조립이다.
    /// 단위 장면은 커서 로컬 건설이 미설치이므로 로컬문 앞에서 멈추며, 요청 본문에는 닿지 않는다.</remarks>
    [Fact]
    public void DeploymentPlaceNonServerReachesLocalGate()
    {
        (HostSession session, IReadOnlyList<OriginalTypeRecord> types) = BuildScene();
        session.MissionPlayer.PlayerKnown = 1u;
        session.MissionPlayer.BattleOwner = 1u;
        session.Gameplay.Authority.Server = false;
        uint brain = PrepareBrain(session, 1);
        Put(session.AiBrainMemory.Bytes(brain), 0x260, 1u);
        Put(session.AiBrainMemory.Bytes(brain), 0x2d8, 1000000u); // 자금 관문을 지나 배치 갈래에 닿게 한다(2.474).
        int technology = EmptySlot(session, 0);
        Put(session.PlayerRecords, 1 * 180 + 0x9c, (uint)technology);
        uint safeType = 0u;
        // 배치를 막는 Flags2 비트가 없는 첫 타입 번호를 찾는다.
        for (uint candidate = 1; candidate < (uint)types.Count; candidate++)
        {
            if ((types[(int)candidate].Flags2 & 0x74A00u) == 0)
            {
                safeType = candidate;
                break;
            }
        }

        Assert.NotEqual(0u, safeType);
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => session.AiDeployment.Place(brain, safeType, 11f, 12f, 0, 2));
        Assert.Contains("커서 로컬 건설", error.Message);
        Assert.DoesNotContain("AI 배치 송신", error.Message);
    }

    /// <summary>요청 상태 새로고침은 건설 요청 본체가 없으면 같은 명시 실패를 유지한다.</summary>
    /// <remarks>2026-12-13 R6-G3 배치 건설 본체용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSession.cpp</c> 2889행의 배치 직전 PrepareConstruction 호출이다.
    /// 단위 장면은 확정·요청 본체가 없으므로 요청과 같은 관문에서 멈춘다.</remarks>
    [Fact]
    public void PrepareConstructionRequestRequiresRequestWorld()
    {
        (HostSession session, _) = BuildScene();
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => session.PrepareWorldConstructionRequest());
        Assert.Contains("미설치", error.Message);
    }

    /// <summary>블로커 우선 표식(+404)이 서 있으면 선택은 기술 내용물에서 블로커 생산 조각(genus 0x4000000)을 찾아 블로커 TYPE가 나올 때까지 순환한다.</summary>
    /// <remarks>2026-12-24에 추가했다. 세션 결선이 블로커 조회 genus를 0x400000(다이스)으로 넘겨 조각을 늘 못 찾고 표식만 지우던 것을 고정한다.
    /// 근거: cpppj <c>src/client/RawCampaignSession.cpp</c>의 <c>selection.blocker = FindContainedGenus(…, 8, 0x4000000, 0)</c>이다.</remarks>
    [Fact]
    public void BlockerPriorityFindsBlockerProductByGenus()
    {
        (HostSession session, IReadOnlyList<OriginalTypeRecord> types) = BuildScene();
        session.MissionPlayer.PlayerKnown = 1u;
        session.MissionPlayer.BattleOwner = 1u;
        uint blockerType = 0u;
        var plainTypes = new List<uint>();
        // 블로커 TYPE 하나와, 블로커·운반체·공급·다이스가 아닌 사격 시설 TYPE 둘을 실제 표에서 고른다.
        for (uint candidate = 70; candidate < (uint)types.Count; candidate++)
        {
            uint flags = types[(int)candidate].Flags2;
            if ((flags & 0x4000000u) != 0)
            {
                if (blockerType == 0) blockerType = candidate;
            }
            else if ((flags & 0x8000000u) != 0 && (flags & 0x430800u) == 0 && plainTypes.Count < 2)
            {
                plainTypes.Add(candidate);
            }
        }

        Assert.NotEqual(0u, blockerType);
        Assert.Equal(2, plainTypes.Count);
        uint brain = PrepareBrain(session, 1);
        byte[] body = session.AiBrainMemory.Bytes(brain);
        int technology = EmptySlot(session, 0);
        var factory = new RawSquidFactory(session.Pool, types);
        int previous = technology;
        // 기술 부모의 종속 체인에 사격 시설 둘, 블로커 하나를 이 순서로 건다(생산 mask 8).
        foreach (uint type in new[] { plainTypes[0], plainTypes[1], blockerType })
        {
            int contained = factory.CreateContained(2u);
            Span<byte> raw = session.Pool.AllocatedBytes(contained);
            raw[18] = (byte)type;
            raw[20] = 8;
            BinaryPrimitives.WriteUInt16LittleEndian(session.Pool.AllocatedBytes(previous).Slice(previous == technology ? 6 : 4, 2), (ushort)contained);
            previous = contained;
        }

        Put(session.PlayerRecords, 1 * 180 + 0x9c, (uint)technology);
        Put(body, 0x260, 1u);
        Put(body, 0x3e0, plainTypes[0]);
        Put(body, 0x3dc, 0u);
        Put(body, 0x404, 1u);
        session.AiDropSelection.Select(brain);
        // 다음 순번(둘째 사격 시설)에서 멈추지 않고 블로커까지 순환한 뒤 표식을 지운다.
        Assert.Equal(blockerType, BinaryPrimitives.ReadUInt32LittleEndian(body.AsSpan(0x3e0, 4)));
        Assert.Equal(2u, BinaryPrimitives.ReadUInt32LittleEndian(body.AsSpan(0x3dc, 4)));
        Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(body.AsSpan(0x404, 4)));
        Assert.Empty(session.AiRuntimeDiagnostics);
    }
}
