// 20차 개선 AI(CP-AI20)의 세션 결선이다. token별 전략 판본·계획(AiImprovedDirector)을 세션이 소유하고,
// 전략 판본 선택·읽기 전용 월드 스냅샷·배치 뒤 예정 화력 기록·관측 한 줄을 같은 세션 저장소에서 공급한다.
// 근거: cpppj src/client/RawCampaignSession.cpp의 AiPolicyFor·AiImprovedSnapshot·AiImprovedAfterDrops·AiImprovedObservation과 ConnectAi의 AiImprovedDirectorHooks 조립이다.
// 기존 전략(Legacy1078)으로 등록된 AI에는 이 파일의 어떤 계산도 닿지 않는다(추가 난수 소비·필드 쓰기 없음).
// (2026-12-24 신규: AGENTS.md 20차 목표의 dotnetpj 이식)
using System.Buffers.Binary;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 HostSession 형식이 있다.
namespace Netstorm.Client.Host;

// 개선 AI 전략 계층을 실제 세션 장치에 연결한다.
public sealed partial class HostSession
{
    /// <summary>20차 개선 AI: token별 전략 판본과 계획이다. 원본 0xb08 본체와 별도로 세션이 소유하며 저장하지 않는다.</summary>
    /// <remarks>2026-12-24 추가. cpppj는 ConnectAi에서 항상 만들고, DN은 AI 생성·프레임 결선이 처음 읽을 때 만든다(만드는 것만으로는 게임 상태를 읽거나 바꾸지 않는다).</remarks>
    private AiImprovedDirector? _aiImproved;

    /// <summary>같은 세션의 개선 AI 연결 계층을 빌려준다. 처음 읽을 때 한 번 만든다.</summary>
    /// <remarks>2026-12-24 추가. 사용법: AI 생성 직후 Register, 소멸 직전 Forget, 프레임 준비 뒤 Update, 다리 단계에서 Bridges를 부른다.</remarks>
    public AiImprovedDirector AiImproved => _aiImproved ??= BuildAiImprovedDirector();

    /// <summary>현재 미션이 편집 모드의 Test Battle이면 참이다. 미션 조립 때 Game이 Guide의 편집 시험 표식에서 넣는다.</summary>
    /// <remarks>2026-12-24 추가. cpppj의 <c>services.installMode==ExistingEditor</c>에 해당한다. 세션의 Editor 전역(편집 화면)과 함께 편집 판정에 쓴다.</remarks>
    public bool AiPolicyEditing { get; set; }

    /// <summary>시험 전용: 값이 있으면 로컬/동맹 AI의 전략 판본을 이 값으로 고정한다(--test-ally-policy). 일반 실행에서는 null이다.</summary>
    /// <remarks>2026-12-24 추가. 근거: cpppj CampaignTestPlayOptions::allyPolicy다.</remarks>
    public AiPolicy? TestAllyPolicy { get; set; }

    /// <summary>시험 전용: 값이 있으면 적 AI의 전략 판본을 이 값으로 고정한다(--test-enemy-policy). 일반 실행에서는 null이다.</summary>
    /// <remarks>2026-12-24 추가. 근거: cpppj CampaignTestPlayOptions::enemyPolicy다.</remarks>
    public AiPolicy? TestEnemyPolicy { get; set; }

    /// <summary>시험 전용 실행 옵션(--test-*)이 하나라도 켜져 있으면 참이다. 상태 덤프가 aiplan 행을 덧붙일지 정한다.</summary>
    /// <remarks>2026-12-24 추가. 근거: cpppj SessionStateDump.cpp의 <c>ConfiguredCampaignTestPlay().Active()</c> 관문이다. 일반 실행의 덤프 바이트는 바뀌지 않는다.</remarks>
    public bool TestPlayActive { get; set; }

    /// <summary>AI 본체의 DWORD 하나를 읽는다.</summary>
    /// <param name="raw">읽을 바이트다.</param><param name="at">읽을 위치다.</param>
    /// <returns>리틀 엔디언 DWORD다.</returns>
    private static uint AiImprovedRead(ReadOnlySpan<byte> raw, int at) => BinaryPrimitives.ReadUInt32LittleEndian(raw.Slice(at, 4));

    /// <summary>AI 본체의 DWORD 하나를 쓴다.</summary>
    /// <param name="raw">쓸 바이트다.</param><param name="at">쓸 위치다.</param><param name="value">쓸 값이다.</param>
    private static void AiImprovedPut(Span<byte> raw, int at, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(raw.Slice(at, 4), value);

    /// <summary>같은 세션의 시각·본체·다리 전략에 개선 AI 연결 계층을 조립한다. 스냅샷은 읽기 전용이고 다리 진행은 기존 Advance를 그대로 쓴다.</summary>
    /// <returns>새 연결 계층이다.</returns>
    /// <remarks>2026-12-24 추가. 근거: cpppj RawCampaignSession.cpp ConnectAi의 <c>AiImprovedDirectorHooks improved</c> 조립이다.
    /// 지도 상한은 DN의 다른 AI 장치와 같은 독립 기본값 256을 쓴다(cpppj는 cursorManaGlobals.mapLimit).</remarks>
    private AiImprovedDirector BuildAiImprovedDirector() => new(
        () => ProcessTime.Value,
        new AiImprovedDirectorHooks
        {
            World = token => AiImprovedSnapshot(token),
            Advance = (token, x, y) => AiBridgeStrategies.Foothold(token, new RawPathPoint(x, y)),
            ResetPath = token =>
            {
                // 원본 SelectGoal의 목표 변경 초기화와 같은 다섯 필드다.
                Span<byte> raw = AiBrainMemory.Bytes(token);
                AiImprovedPut(raw, 0x3cc, 0);
                AiImprovedPut(raw, 0x3d4, 0xc61c4000u);
                AiImprovedPut(raw, 0x3d0, 0xc61c4000u);
                AiImprovedPut(raw, 0x3d8, 1);
                AiImprovedPut(raw, 0x5f0, 0);
            },
            PathPoint = (uint token, out float x, out float y) =>
            {
                ReadOnlySpan<byte> raw = AiBrainMemory.Bytes(token);
                x = BitConverter.UInt32BitsToSingle(AiImprovedRead(raw, 0x3d0));
                y = BitConverter.UInt32BitsToSingle(AiImprovedRead(raw, 0x3d4));
                // 유효한 지도 좌표로 보는 상한이다.
                const float limit = 256f;
                return x > 0 && x < limit && y > 0 && y < limit;
            },
            Log = (token, text) =>
            {
                // 원본 AI 로그와 같은 +b00 관문·종류 29 장치를 쓴다.
                ReadOnlySpan<byte> raw = AiBrainMemory.Bytes(token);
                if (AiImprovedRead(raw, 0xb00) == 0)
                {
                    return;
                }

                _aiRuntimeLogs.Add("29:AI" + unchecked((int)AiImprovedRead(raw, 0x260)) + ": " + text);
            },
        });

    /// <summary>20차 개선 AI: 생성 직전의 설정으로 이 AI의 전략 판본을 정한다. 데모·편집·LAN/메타는 기존 전략이고, 테스트 자동 플레이의 로컬/동맹 AI는 개선,
    /// 그 밖에는 적 AI의 유효 난이도가 어려움/아주 어려움일 때만 개선이다. 테스트 명시 지정(--test-ally-policy/--test-enemy-policy)이 있으면 그 값이 우선한다.</summary>
    /// <param name="owner">AI 소유자 번호다.</param>
    /// <param name="settings">생성자에 넘기는 현재 600바이트 설정이다. 생성자가 동맹을 기록하기 전의 설정으로 적/아군을 판정한다(11차와 같은 판정).</param>
    /// <param name="difficulty">11차 난이도 조회다. null이면 보통이다.</param>
    /// <returns>이 AI가 쓸 전략 판본이다.</returns>
    /// <remarks>2026-12-24 추가. 근거: cpppj RawCampaignSession.cpp의 AiPolicyFor다. 편집·LAN·메타는 미션 서비스(데모/난이도)를 읽지 않고 기존 전략으로 둔다.
    /// DN의 --test-ally-ai에는 난이도 값이 없으므로 "켜져 있으면 테스트 아군"으로만 본다.</remarks>
    public AiPolicy AiPolicyFor(uint owner, ReadOnlyMemory<byte> settings, Func<uint, ReadOnlyMemory<byte>, uint>? difficulty)
    {
        var query = new AiPolicyQuery
        {
            Editor = WorldGlobals.Editor != 0 || AiPolicyEditing,
            Multiplayer = OwnerMode.Challenge || _generalBattleRequest is not null,
        };
        if (query.Editor || query.Multiplayer)
        {
            return AiPolicy.Legacy1078;
        }

        query.Demo = _aiDemo() != 0;
        uint local = MissionPlayer.BattleOwner;
        if (owner < 1 || owner >= 9 || local < 1 || local >= 9)
        {
            return AiPolicy.Legacy1078; // 범위 밖 소유자는 동맹표를 읽지 않고 기존 전략으로 둔다.
        }

        uint localAllies = AiImprovedRead(PlayerRecords, checked((int)local * PlayerParticipation.PlayerStride + PlayerParticipation.AllyMaskOffset));
        query.EnemyOfLocal = AiAllianceSide.IsAiEnemyOfLocal(owner, local, localAllies, settings.Span);
        // 동맹 AI는 적용할 난이도를 따로 묻는다(적 AI용 조회는 동맹에게 보통을 준다). 2026-12-27 2.487
        query.Level = query.EnemyOfLocal ? AiDifficulty.FromValue(difficulty is null ? 0u : difficulty(owner, settings)) : AllyDifficultyFor(owner);
        // 테스트 설정은 캠페인/일반 미션과 스커미시에만 적용한다.
        bool testActive = (TestAllyAi || TestAllyPolicy.HasValue || TestEnemyPolicy.HasValue) && !query.Demo && !query.Editor && !query.Multiplayer;
        if (testActive)
        {
            query.TestAlly = TestAllyAi && !query.EnemyOfLocal;
            query.Forced = query.EnemyOfLocal ? TestEnemyPolicy : TestAllyPolicy;
        }

        return AiImprovedStrategy.SelectAiPolicy(query);
    }

    /// <summary>20차 개선 AI: token의 AI 시점에서 현재 월드를 요약한다. 풀·Player·동맹·TYPE를 읽기만 하며 게임 상태·난수·AI 목록을 바꾸지 않는다.</summary>
    /// <param name="token">AI 본체 토큰이다.</param>
    /// <returns>전략 계산의 입력이다.</returns>
    /// <exception cref="ArgumentOutOfRangeException">본체의 owner/주 적이 범위 밖이다.</exception>
    /// <exception cref="InvalidOperationException">AI 런타임 장치(TYPE·섬·지형·화신·내용물 조회)가 미연결이다.</exception>
    /// <remarks>2026-12-24 추가. 근거: cpppj RawCampaignSession.cpp의 AiImprovedSnapshot이다. 지도 위에 실제로 놓인 객체(상태 바이트 하위 4비트 0, TYPE 70 이상)만 번호 순서로 읽고,
    /// 자기 다리는 다리 출발점 표본(anchor)으로, 자기 사격 시설과 적 표적만 전략 계산에 넘긴다.
    /// 연결 표적(LinkTarget·LinkX/Y·Linked)은 cpppj 연결 거점(마무리 단계)의 같은 규칙으로 채운다.
    /// 유닛·자기 다리의 좌표는 원본 배치·사격이 쓰는 발자국 중심(004adea0, 본진과 같은 AiFootCenter)이다. 슬롯 좌표는 발자국의 먼 쪽 모서리라 그대로 쓰면 큰 건물이 어긋난다(cpppj 수정 반영).</remarks>
    public AiImprovedWorld AiImprovedSnapshot(uint token)
    {
        ReadOnlySpan<byte> raw = AiBrainMemory.Bytes(token);
        var result = new AiImprovedWorld { Owner = AiImprovedRead(raw, 0x260), Enemy = AiImprovedRead(raw, 0x264) };
        if (result.Owner < 1 || result.Owner >= 9 || result.Enemy >= 9)
        {
            throw new ArgumentOutOfRangeException(nameof(token), "개선 AI 스냅샷의 현재 owner/적 범위");
        }

        IReadOnlyList<OriginalTypeRecord> types = _terrainPopTypes ?? throw new InvalidOperationException("개선 AI 스냅샷 TYPE 미연결");
        RawIslandRuntime islands = _aiIslands ?? throw new InvalidOperationException("개선 AI 스냅샷 섬 런타임 미연결");
        byte[] spots = _terrainSpots ?? throw new InvalidOperationException("개선 AI 스냅샷 지형 spots 미연결");
        ushort[] surfaces = (_terrainHash ?? throw new InvalidOperationException("개선 AI 스냅샷 지형 해시 미연결")).BorrowEntries(0);
        RawPlayerWorld player = _livePlayerWorld ?? throw new InvalidOperationException("개선 AI 스냅샷 화신 미연결");
        ContainedFinderState finder = _aiFinderState ?? throw new InvalidOperationException("개선 AI 스냅샷 내용물 조회 미연결");
        // 소유자 1..8의 적대 여부(방향별 동맹표의 자기 행)와 신전 생존을 읽는다.
        for (uint other = 1; other < 9; ++other)
        {
            result.Hostile[other] = other != result.Owner && Alliances[result.Owner * 9 + other] == 0;
            int region = unchecked((int)AiImprovedRead(PlayerRecords, (int)other * PlayerRecordStride + PlayerFirstRegionOffset));
            result.TempleAlive[other] = region != TerrainGlobals.NoRegion && islands.Temple(region) != 0;
        }

        // 신전이 없을 때의 자기 지역 중심이다.
        result.HomeX = BitConverter.UInt32BitsToSingle(AiImprovedRead(raw, 0x268));
        result.HomeY = BitConverter.UInt32BitsToSingle(AiImprovedRead(raw, 0x26c));
        uint temple = AiImprovedRead(raw, 0x294);
        if (temple != 0 && temple < (uint)Pool.Capacity && temple <= 65535)
        {
            float[] center = AiFootCenter(unchecked((int)temple));
            result.HomeX = center[0];
            result.HomeY = center[1];
        }

        result.BridgePeriod = BitConverter.UInt32BitsToSingle(AiImprovedRead(raw, 0x220));
        result.BridgeStock = unchecked((int)AiImprovedRead(raw, 0x238));
        result.MapLimit = 256;
        result.Now = ProcessTime.Value;
        // 기존 다리 탐색과 같은 점유 지도(spot)와 지면 지도(hash0)다. 지도 밖과 남의 지면은 Foreign, 자기 지면과 지면 없는 점유 칸(다리 옆 시설)은 Own이다.
        uint self = result.Owner;
        result.Cell = (x, y) =>
        {
            if (x < 0 || y < 0 || x >= 256 || y >= 256)
            {
                return AiCell.Foreign;
            }

            int at = y * 256 + x;
            if (spots[at] == 0)
            {
                return AiCell.Open;
            }

            ushort surface = surfaces[at];
            if (surface == 0)
            {
                return AiCell.Own;
            }

            return Pool.Slot(surface)[34] == self ? AiCell.Own : AiCell.Foreign;
        };
        uint abilities = AiImprovedRead(raw, 0x248);
        result.MayAdvance = (abilities & 0x1000u) != 0 && (abilities & 0x24u) != 0; // BUILD_BRIDGES와 (ATTACH_TO_ENEMY_ISLAND 또는 ENCIRCLE_ENEMY_ISLAND)다.
        result.Wallet = unchecked((int)AiImprovedRead(raw, 0x2d8));
        result.BaseCost = unchecked((int)AiImprovedRead(raw, 0x290));
        result.ResourcesReady = AiImprovedRead(raw, 0x2d0) != 0;
        result.GeyserIdle = AiImprovedRead(raw, 0x2d4) == 2 && AiImprovedRead(raw, 0x3cc) == 0;
        result.PriestCaptured = AiPriestCaptured(result.Owner);
        // 마무리용 연결 표적: 원본 준비가 적어 둔 주 적의 신전(+2a8), 신전이 없고 CAPTURE_ENEMY_PRIEST(0x100)가 있으면 주 적의 사제(+2a0)다. 지도 위에 있을 때만 쓴다.
        uint enemyTemple = AiImprovedRead(raw, 0x2a8), enemyPriest = AiImprovedRead(raw, 0x2a0), ownGraph = AiImprovedRead(raw, 0x298);
        uint linkNumber = enemyTemple != 0 ? enemyTemple : (abilities & 0x100u) != 0 ? enemyPriest : 0u;
        if (linkNumber != 0 && linkNumber < (uint)Pool.Capacity && linkNumber <= 65535 && (Pool.Slot(unchecked((int)linkNumber))[11] & 0x0f) == 0)
        {
            float[] center = AiFootCenter(unchecked((int)linkNumber));
            result.LinkTarget = linkNumber;
            result.LinkX = MathF.Floor(center[0]);
            result.LinkY = MathF.Floor(center[1]);
            if (enemyTemple != 0)
            {
                result.Linked = AiImprovedRead(raw, 0x2ac) == ownGraph; // 원본이 같은 프레임에 읽어 둔 적 신전 그래프다.
            }
            else
            {
                // 사제는 발밑 지면(hash 0)의 그래프로 본다.
                int cx = (int)result.LinkX, cy = (int)result.LinkY;
                ushort surface = cx >= 0 && cy >= 0 && cx < 256 && cy < 256 ? surfaces[cy * 256 + cx] : (ushort)0;
                result.Linked = surface != 0 && (_aiGraph ?? throw new InvalidOperationException("개선 AI 스냅샷 그래프 조회 미연결")).GraphFor(surface) == ownGraph;
            }
        }

        uint technologyParent = player.Technology(unchecked((int)result.Owner));
        if (technologyParent != 0 && technologyParent < (uint)Pool.Capacity && technologyParent <= 65535)
        {
            var parent = new Sid(unchecked((ushort)technologyParent));
            int count = RawContainedFinder.CountContained(Pool, finder, parent.Value, 8, 0);
            // 지금 생산할 수 있는 품목(mask 8) 가운데 아처·캐논·새집의 가장 긴 사거리를 대표 사거리로 쓴다.
            for (uint index = 0; index < unchecked((uint)count); ++index)
            {
                Sid product = AiContainedGenus.Find(Pool, finder, types, parent, 8, 0, index);
                if (product.Value == 0)
                {
                    continue;
                }

                ReadOnlySpan<byte> slot = Pool.Slot(product.Value);
                uint type = (uint)slot[18] | ((uint)slot[19] << 8);
                if (type < (uint)types.Count && (types[(int)type].Group == 0 || types[(int)type].Group == 1 || types[(int)type].Group == 3) && types[(int)type].Range > result.Reach)
                {
                    result.Reach = types[(int)type].Range; // 아처·캐논·새집이다.
                }
            }
        }

        uint capacity = (uint)Pool.Capacity;
        // 지도 위에 실제로 놓인(free·dead·void·contained가 아닌) 자산 객체만 번호 순서로 읽는다.
        for (uint number = 2; number < capacity && number <= 65535; ++number)
        {
            ReadOnlySpan<byte> slot = Pool.Slot(unchecked((int)number));
            if ((slot[11] & 0x0f) != 0 || slot[RawSidPool.TypeOffset] < 70 || slot[RawSidPool.TypeOffset] >= types.Count)
            {
                continue;
            }

            OriginalTypeRecord type = types[slot[RawSidPool.TypeOffset]];
            uint owner = slot[34];
            // 원본 배치·사격이 쓰는 발자국 중심(004adea0)이다.
            float[] center = AiFootCenter(unchecked((int)number));
            float x = center[0], y = center[1];
            if (owner == result.Owner && slot[RawSidPool.TypeOffset] == BridgeState.BridgeType)
            {
                result.Anchors.Add(new RawPathPoint(x, y)); // 자기 다리는 다리 출발점의 표본이다.
                continue;
            }

            AiTargetKind kind = AiImprovedStrategy.ClassifyAiTarget(type.Flags2, type.Group);
            if (kind == AiTargetKind.Ignored || owner < 1 || owner >= 9)
            {
                continue;
            }

            bool own = owner == result.Owner;
            if (own && kind == AiTargetKind.Workshop) result.OwnWorkshops++;
            if (!(own && kind == AiTargetKind.Gun) && !result.Hostile[owner])
            {
                continue; // 자기 사격 시설과 적 표적만 전략 계산에 쓴다.
            }

            var unit = new AiImprovedUnit
            {
                Sid = number,
                Owner = owner,
                X = x,
                Y = y,
                Hp = unchecked((int)AiImprovedRead(slot, 26)),
                MaxHp = type.MaxHitPoints,
                Dps = AiImprovedStrategy.AiUnitDps(type.Group, type.DamagePerSecond),
                Range = type.Range,
                Kind = kind,
            };
            if (kind == AiTargetKind.Gun && !own)
            {
                // 사제 안전 판단이 쓰는 사격 방향이다. 레인·썬더 캐논은 놓인 방향, 윈드 아처는 보는 방향으로만 쏜다. 2026-12-29 DN 2.503
                byte number10 = slot[RawSidPool.TypeOffset];
                unit.Arc = type.Group == 1 ? (type.Theme is 1 or 2 ? AiGunArc.Line : AiGunArc.Cross) : number10 == GameAux.WindArcherTypeBox.Value ? AiGunArc.Cone : AiGunArc.Any;
                unit.HitsGround = type.Group != 6 && number10 != AiAirOnlyArcherType; // 밴더 타워는 공중만 쏘고, 펜스(그룹 6)는 짝을 이룬 시설 사이에만 작용한다.
                if (unit.Arc is AiGunArc.Line or AiGunArc.Cone) unit.Facing = (int)((_aiGunMode ??= new RawGunMode(Pool, WorldFrames, GameAux.WindArcherTypeBox)).Get(unchecked((ushort)number)) & 7u);
            }
            if (!own && result.PriestCaptured)
            {
                // 자기 사제의 실제 내용물/원래 소유자(WORD 하위 7비트)로 포획 운반체와 억류 제단을 식별한다. 다른 사제를 실은 운반체와 빈 제단은 해당하지 않는다.
                if (kind == AiTargetKind.Carrier)
                {
                    Sid captive = AiContainedGenus.Find(Pool, finder, types, new Sid(unchecked((ushort)number)), 0x20, 0x200000, 0);
                    unit.HoldsOwnPriest = captive.Value != 0 && (Pool.Slot(captive.Value)[12] & 0x7fu) == result.Owner;
                }
                else if (kind == AiTargetKind.Altar)
                {
                    uint word = (uint)slot[12] | ((uint)slot[13] << 8);
                    unit.HoldsOwnPriest = word != 0 && (word & 0x7fu) == result.Owner;
                }
            }

            result.Units.Add(unit);
        }

        return result;
    }

    /// <summary>20차 개선 AI: 기존 배치 행동이 이번 호출에서 실제로 배치했으면(+3f4) 그 시설의 예정 화력을 표적(+3fc)에 예약한다. 기존 전략 AI에는 아무 일도 하지 않는다.</summary>
    /// <param name="token">AI 본체 토큰이다.</param>
    /// <remarks>2026-12-24 추가. 근거: cpppj RawCampaignSession.cpp의 AiImprovedAfterDrops다. 프레임 Drops 단계에서 기존 배치 행동 바로 뒤에 부른다.</remarks>
    private void AiImprovedAfterDrops(uint token)
    {
        if (AiImproved.Policy(token) != AiPolicy.Improved20)
        {
            return;
        }

        ReadOnlySpan<byte> raw = AiBrainMemory.Bytes(token);
        if (AiImprovedRead(raw, 0x3f4) == 0)
        {
            return;
        }

        IReadOnlyList<OriginalTypeRecord> types = _terrainPopTypes ?? throw new InvalidOperationException("개선 AI 배치 기록 TYPE 미연결");
        uint type = AiImprovedRead(raw, 0x3e0);
        if (type >= (uint)types.Count)
        {
            return;
        }

        AiImproved.NoteDeployment(token, AiImprovedRead(raw, 0x3fc), types[(int)type].DamagePerSecond);
    }

    /// <summary>20차 개선 AI: owner AI의 전략 판본·결론·거점·횟수를 탭으로 구분한 한 줄로 돌려준다(DescribeAiImprovedPlan 형식). 계획이 없으면 빈 문자열이다.</summary>
    /// <param name="owner">AI 소유자 번호다.</param>
    /// <returns>관측 한 줄 또는 빈 문자열이다.</returns>
    /// <remarks>2026-12-24 추가. 근거: cpppj RawCampaignSession::AiImprovedObservation이다. 사용법: 테스트 자동 플레이의 상태 덤프가 <c>aiplan</c> 행으로 쓴다. 읽기 전용이며 AI를 실행하지 않는다.</remarks>
    public string AiImprovedObservation(uint owner)
    {
        AiImprovedPlan? plan = _aiImproved?.PlanOfOwner(owner);
        return plan is null ? "" : AiImprovedStrategy.DescribeAiImprovedPlan(plan);
    }

    /// <summary>상태 덤프의 ai 행에 쓸 살아 있는 AI 본문을 소유자 순서로 모은다. 시험 전용 옵션이 꺼져 있으면 비어 있다.</summary>
    /// <returns>본문이 있는 소유자의 관측이다.</returns>
    /// <remarks>근거: cpppj SessionStateDump.cpp DumpSessionState의 ais 수집이다. AI를 실행하지 않는다. 2026-12-25 DN 2.463에서 추가했다.</remarks>
    public IReadOnlyList<Automation.SessionDumpAi> DumpAis()
    {
        var rows = new List<Automation.SessionDumpAi>();
        if (!TestPlayActive) return rows;
        // 실제 Player1..8의 현재 핸들 순서대로 관측한다.
        for (uint owner = 1; owner < 9; ++owner)
        {
            uint token = AiImprovedRead(PlayerRecords, (int)owner * PlayerRecordStride + PlayerParticipation.BrainOffset);
            if (token != 0 && AiBrainMemory.Contains(token)) rows.Add(new(owner, token, AiBrainMemory.Bytes(token)));
        }

        return rows;
    }

    /// <summary>상태 덤프의 aiplan 행(owner, 관측 한 줄)을 소유자 순서로 모은다. 시험 전용 옵션이 꺼져 있으면 비어 있다.</summary>
    /// <returns>살아 있는 AI 본체가 있고 계획이 등록된 소유자의 행이다.</returns>
    /// <remarks>2026-12-24 추가. 근거: cpppj SessionStateDump.cpp DumpSessionState의 aiPlans 수집이다. 본문이 없는 Player에 가짜 행을 만들지 않는다.</remarks>
    public IReadOnlyList<(uint Owner, string Text)> DumpAiPlans()
    {
        var rows = new List<(uint Owner, string Text)>();
        if (!TestPlayActive)
        {
            return rows;
        }

        // 실제 Player1..8의 현재 순서대로 관측한다.
        for (uint owner = 1; owner < 9; ++owner)
        {
            uint brain = AiImprovedRead(PlayerRecords, (int)owner * PlayerRecordStride + PlayerParticipation.BrainOffset);
            string plan = AiImprovedObservation(owner);
            if (brain != 0 && plan.Length != 0)
            {
                rows.Add((owner, plan));
            }
        }

        return rows;
    }
}
