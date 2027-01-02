// 미션 시작 흐름의 AI 생성 live 결선을 담은 세션 부분이다.
using System.Buffers.Binary;
using Netstorm.Client.Mission;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 HostSession 형식이 있다.
namespace Netstorm.Client.Host;

// 미션 시작의 실제 AI 생성 효과를 세션 소유 메모리·기록에 연결한다.
public sealed partial class HostSession
{
    /// <summary>PATCH Player 슬롯 안 소유자 바이트 위치다. 최소 live 화신의 소유자 기록에 쓴다.</summary>
    /// <remarks>2026-11-19 0.640에서 R4-5 미션 시작 InitialUpdate live 연결용으로 추가했다. 근거: RawPlayerWorld 60행의 Patch OwnerOffset이다.</remarks>
    private const int LiveAiPlayerOwnerOffset = 34;

    /// <summary>AI 초기 갱신의 theme0/1/2/3 워크샾 4개다. 분류 후보 교체 때 같은 순서로 읽는다.</summary>
    /// <remarks>2026-11-19 0.640에서 R4-5 미션 시작 InitialUpdate live 연결용으로 추가했다. 근거: cpppj src/client/RawCampaignSession.cpp 563행의 aiWorkshops다.</remarks>
    private static readonly uint[] LiveAiWorkshops = [86u, 87u, 88u, 85u];

    /// <summary>AI 초기 갱신이 분류에서 제외하는 sunWalker 타입이다.</summary>
    /// <remarks>2026-11-19 0.640에서 R4-5 미션 시작 InitialUpdate live 연결용으로 추가했다. 근거: cpppj src/client/RawCampaignSession.cpp 564행의 aiExcludedType이다.</remarks>
    private const uint LiveAiExcludedType = 133u;

    /// <summary>AI 생성과 해제 및 반납이 공유하는 세션 참여 모듈이다. 0.641에서 작업별 참여 모듈의 수명을 하나로 모았다.</summary>
    private readonly PlayerParticipation _aiParticipation;

    /// <summary>Guide의 일반 AI 소멸을 현재 Player에 실행한다. State reset/반납 증빙을 미리 만들지 않는다.</summary>
    public void RemoveCurrentGuideBrains()
    {
        EnsureRuntimeCanRelease(); _aiParticipation.RemoveAllBrains(); AiBrains.Clear();
    }

    /// <summary>각 AI에 할당을 수행한 생성기를 보관한다. 0.641에서 할당한 쪽에 해제도 맡기도록 추가했다.</summary>
    private readonly Dictionary<uint, RawAiBrainConstructor> _aiConstructors = [];

    /// <summary>세션에서 해당 AI를 구성한 생성기를 찾는다. 0.641에서 다른 생성기의 토큰이 해제되는 것을 막기 위해 추가했다.</summary>
    private RawAiBrainConstructor AiConstructorFor(uint brain) =>
        _aiConstructors.GetValueOrDefault(brain) ?? throw new InvalidOperationException("세션이 소유한 AI 토큰이 아닙니다.");

    /// <summary>지정한 플레이어의 AI와 그 하위 할당을 해제하고 같은 세션에서 사용할 반납 증빙을 돌려준다. 0.641에서 추가했다.</summary>
    public PlayerParticipation.BrainResetPass ResetAiForState(uint owner)
    {
        PlayerParticipation.BrainResetPass pass = _aiParticipation.RemoveBrainForState(owner);
        AiBrains.Remove(owner);
        return pass;
    }

    /// <summary>같은 세션에서 해제를 마친 플레이어의 AI 반납을 확정한다. 0.641에서 추가했다.</summary>
    public void ReturnAiForState(PlayerParticipation.BrainResetPass pass) => _aiParticipation.ReturnBrainForState(pass);

    /// <summary>미션이 종료되거나 시작에 실패했을 때 세션이 생성해 붙인 AI를 모두 해제한다. 0.641에서 추가했다.</summary>
    public void ReleaseMissionAiBrains()
    {
        EnsureRuntimeCanRelease();
        // 현재 Player 기록을 조회하므로 초기 갱신이 실패해 AiBrains에 등록되지 않은 토큰도 해제한다.
        for (uint owner = 1; owner < PlayerParticipation.PlayerCount; owner++)
        {
            if (_aiConstructors.ContainsKey(_aiParticipation.Brain(owner)))
            {
                ReturnAiForState(ResetAiForState(owner));
            }
        }
    }

    /// <summary>게임 옵션에서 선택한 난이도를 적 AI에만 적용한다. 0.641에서 생성 전 동맹 판정을 연결하기 위해 추가했다.</summary>
    /// <remarks>2026-12-22 2.356에서 CPP1493의 데모 제외를 반영했다.</remarks>
    public uint ResolveMissionAiDifficulty(AiDifficultyLevel level, uint owner, ReadOnlyMemory<byte> settings)
    {
        if (_aiDemo() != 0 || level == AiDifficultyLevel.Normal)
        {
            return (uint)AiDifficultyLevel.Normal;
        }

        uint localOwner = MissionPlayer.BattleOwner;
        int offset = checked((int)localOwner * PlayerParticipation.PlayerStride + PlayerParticipation.AllyMaskOffset);
        uint localAllies = BinaryPrimitives.ReadUInt32LittleEndian(PlayerRecords.AsSpan(offset));
        return (uint)(AiAllianceSide.IsAiEnemyOfLocal(owner, localOwner, localAllies, settings.Span)
            ? level : AiDifficultyLevel.Normal);
    }

    /// <summary>동맹 AI가 따를 메인 옵션 난이도 조회다. 스커미시의 AI별 난이도와는 따로이며 null이면 보통이다.</summary>
    /// <remarks>2026-12-27 AGENTS.md 11차 변경(아주 쉬움·쉬움의 동맹 지원)으로 2.487에서 추가했다. 적 AI의 난이도는 기존 조회를 쓴다.</remarks>
    public Func<AiDifficultyLevel>? AllyDifficulty { get; set; }

    /// <summary>현재 전투에서 동맹 AI에 적용할 난이도를 정한다. 데모·편집·LAN·범위 밖·로컬 자신은 보통이다.</summary>
    /// <param name="owner">AI 소유자 번호다.</param>
    /// <returns>적용할 난이도다. 적인지는 호출자가 먼저 가린다.</returns>
    /// <remarks>2026-12-27 2.487에서 추가했다.</remarks>
    private AiDifficultyLevel AllyDifficultyFor(uint owner) =>
        AllyDifficulty is null || owner is < 1 or >= 9 || owner == MissionPlayer.BattleOwner || _aiDemo() != 0
        || WorldGlobals.Editor != 0 || AiPolicyEditing || OwnerMode.Challenge || _generalBattleRequest is not null
            ? AiDifficultyLevel.Normal : AllyDifficulty();

    /// <summary>난이도에 따른 AI 시작 자금 가산을 적용할지 정한다. 튜토리얼(Early Missions) 1~6에서는 호스트가 거짓으로 둔다.</summary>
    /// <remarks>2026-12-27 사용자 결정(보유 자금 정책에서 튜토리얼 제외)으로 2.488에서 추가했다. 채취 유닛 수와 AI 전략에는 영향을 주지 않는다.</remarks>
    public bool DifficultyStartMoney { get; set; } = true;

    /// <summary>적 AI에는 어려움·아주 어려움의 시작 자금과 채취 유닛을, 동맹 AI에는 쉬움·아주 쉬움의 시작 자금을 더한 복사본을 만든다.</summary>
    /// <param name="owner">AI 소유자 번호다.</param>
    /// <param name="settings">현재 600바이트 설정이다.</param>
    /// <param name="difficulty">현재 난이도 조회다.</param>
    /// <returns>가산한 복사본 또는 원래 설정이다.</returns>
    /// <remarks>2026-12-22 2.356에서 CPP1493의 RawCampaignMissionStartBindings.cpp 72~73행 적 AI 가산을 옮겼다.
    /// 데모·보통은 원래 설정을 유지한다. 2026-12-27 2.487에서 동맹 AI 가산을 더했다.</remarks>
    private byte[] ApplyEnemyDifficultyBonuses(uint owner, byte[] settings, Func<uint, ReadOnlyMemory<byte>, uint>? difficulty)
    {
        uint localOwner = MissionPlayer.BattleOwner;
        if (localOwner >= 9) return settings;
        AiDifficultyLevel level = AiDifficulty.FromValue(difficulty is null ? 0u : difficulty(owner, settings));
        AiDifficultyLevel ally = AllyDifficultyFor(owner);
        if (level is not (AiDifficultyLevel.Hard or AiDifficultyLevel.VeryHard) && AiDifficulty.FriendlyStartBonus(ally) == 0) return settings;
        int offset = checked((int)localOwner * PlayerParticipation.PlayerStride + PlayerParticipation.AllyMaskOffset);
        uint localAllies = BinaryPrimitives.ReadUInt32LittleEndian(PlayerRecords.AsSpan(offset));
        byte[] result = settings.ToArray();
        if (!AiAllianceSide.IsAiEnemyOfLocal(owner, localOwner, localAllies, settings))
        {
            if (DifficultyStartMoney) AiDifficulty.AddAllyDifficultyStartMoney(result, ally);
            return result;
        }

        if (DifficultyStartMoney) AiDifficulty.AddEnemyDifficultyStartMoney(result, level);
        AiDifficulty.AddEnemyDifficultyCollector(result, level);
        return result;
    }

    /// <summary>미션 시작의 실제 AI 생성 효과를 세션 소유 메모리·기록에 연결한다.</summary>
    /// <param name="types">같은 실제 TYPE 표다. 패치판 188개여야 한다.</param>
    /// <param name="definitions">같은 순서의 실제 자산 정의다. 에너지 조회에 116개가 필요하다.</param>
    /// <param name="initialUpdate">실제 초기 갱신 효과다. null이면 실제 기술·목록 몸체로 잇는다. null인데 실제 표 조회도 없으면 명시 거부한다.</param>
    /// <param name="destroyTemple">실제 신전 제거 효과다. null이면 명시 거부한다.</param>
    /// <param name="difficulty">11차 난이도 조회다. null이면 보통으로 둔다. 호스트는 ResolveMissionAiDifficulty를 통해 동맹을 확인한다.</param>
    /// <param name="changeNotify">실제 색 변경 뒤의 외부 통지다. null이면 표 쓰기만 한다.</param>
    /// <param name="typeTable">실제 기술 이름 조회용 표다. null이면 live 초기 갱신을 만들지 않고 명시 거부한다. 주입한 초기 갱신을 쓸 때는 필요 없다.</param>
    /// <param name="player">실제 화신 부모다. null이면 세션 풀에 최소 live 부모를 둔다. 흐름에서는 연결된 live 부모를 넘긴다.</param>
    /// <param name="contained">실제 내용물 생성이다. null이면 세션 풀에 최소 live 생성을 둔다. 흐름에서는 요새 내용물 생성을 넘긴다.</param>
    /// <param name="finderState">실제 내용물 조회 전역이다. null이면 새로 둔다. 호출자가 소유하며 세션보다 길게 둔다.</param>
    /// <param name="defaultName">현재 언어의 기본 AI 이름이다. null이면 미션 이름이 비었을 때 명시 거부한다. 이름 있는 미션에서는 호출하지 않는다.</param>
    /// <returns>미션 시작 순서와 같은 실제 생성 효과다. 호출자가 CreateAiBrains에 그대로 넘긴다.</returns>
    /// <remarks>2026-11-19 0.639에서 R4-5 미션 시작 CreateAiBrains live 연결용으로 추가했고 0.640에서 실제 초기 갱신 live를 이었다. 근거: cpppj src/client/RawCampaignSession.cpp 2807~2830행의 createHooks와 2805~2806행의 초기 갱신 조립이다. 실제 Construct는 세션 소유 AiBrainMemory·Player 기록·섬·동맹·TYPE를 공유하는 RawAiBrainConstructor이며, FirstRegion·IslandTemple·ChangePlayerColor·사제 조회도 세션 버퍼에서 읽는다. 초기 갱신은 같은 세션 풀·기록·TYPE의 실제 기술·목록 몸체를 공유한다.</remarks>
    public AiCreateHooks BuildLiveAiCreateHooks(
        IReadOnlyList<OriginalTypeRecord> types,
        IReadOnlyList<RiftTypeDefinition> definitions,
        Action<uint, ReadOnlyMemory<byte>>? initialUpdate = null,
        Action<uint, uint>? destroyTemple = null,
        Func<uint, ReadOnlyMemory<byte>, uint>? difficulty = null,
        Action<uint, uint>? changeNotify = null,
        RiftTypeTable? typeTable = null,
        RawPlayerWorld? player = null,
        RawContainedCreate? contained = null,
        ContainedFinderState? finderState = null,
        Func<string>? defaultName = null)
    {
        ArgumentNullException.ThrowIfNull(types);
        ArgumentNullException.ThrowIfNull(definitions);
        // 같은 실제 자산과 현재 TYPE에서 생성자·초기 갱신이 읽는 에너지 문자열을 만든다.
        Func<uint, string> energy = AiTypeRequiredEnergy.BindAiTypeRequiredEnergy(types, definitions);
        // 생성자가 같은 PATCH 풀·Player 9기록을 읽는 최소 부모다. 화신 공장 장치는 아직 잇지 않아 빈 갈고리다.
        var createPlayer = new RawPlayerWorld(Pool, TrackPostPopRuntime(new RawPostPop(Pool, types, new RawPostPopState())), PlayerRecords, MissionPlayer, new PlayerWorldHooks());
        // 섬 조회가 같은 세션 기록·모드·목록·해시를 읽는 부모다. 거주 구역 owner는 실제 세션 지정으로 잇는다.
        // 0.644에서 거주 구역 owner를 실제 지정으로 이었다. 근거: cpppj ClientConstructionRegions.cpp 68행의 setResidenceOwner다.
        RawIslandRuntime islands = BuildIslands(new IslandRuntimeHooks
        {
            SetResidenceOwner = (sid, owner) => SetFortObjectOwner(sid, owner),
            Assertion = _ => throw new InvalidOperationException("AI 생성의 실제 섬 진단 미연결"),
        });
        // 같은 세션 AiBrainMemory·Player·섬·동맹·TYPE를 공유하는 실제 생성자다.
        var constructor = new RawAiBrainConstructor(
            AiBrainMemory,
            createPlayer,
            _aiParticipation,
            islands,
            Alliances,
            types,
            new AiBrainConstructorGlobals
            {
                LocalOwner = () => MissionPlayer.BattleOwner,
                NoRegion = () => TerrainGlobals.NoRegion,
                InvalidGraph = () => TerrainBookkeeping.InvalidGraph,
            },
            new AiBrainConstructorHooks
            {
                Priest = owner => new RawPriestLookup(Pool, PriestState.Priests).Find(owner),
                RegionAt = (x, y) => RegionIslandAt(x, y),
                RequiredEnergy = energy,
            });
        return new AiCreateHooks
        {
            ChangeColor = (owner, color) =>
            {
                // 같은 실제 색 표·섬 받침 프레임을 갱신한다. 빈 풀에서는 섬 객체가 없어 프레임 갈고리에 닿지 않는다.
                // 0.644에서 실제 프레임 지정으로 이었다. 근거: cpppj src/client/RawCampaignSession.cpp 2809행의 ChangePlayerColor 조립이다.
                RawPlayerColor.ChangePlayerColor(Pool, BridgeState, owner, color, (sid, frame, flags) =>
                    (_terrainFrames ?? throw new InvalidOperationException("AI 생성 색 프레임 미연결")).Set(sid, frame, flags));
                changeNotify?.Invoke(owner, color);
            },
            FirstRegion = owner =>
            {
                if (owner >= 9)
                {
                    throw new ArgumentOutOfRangeException(nameof(owner), "AI 생성의 실제 첫 지역 owner 범위 오류");
                }

                // 원문 2813행처럼 같은 현재 Player 기록의 +0x78을 매번 다시 읽는다.
                int offset = (int)owner * PlayerRecordStride + PlayerFirstRegionOffset;
                return BinaryPrimitives.ReadUInt32LittleEndian(PlayerRecords.AsSpan(offset, 4));
            },
            IslandTemple = region => islands.Temple(checked((int)region)),
            DestroyTemple = destroyTemple,
            Difficulty = difficulty,
            Pace = (brain, factor) => AiBrainMemory.Pace(brain).Reset(factor), // 11차: 모든 행동이 같은 배율을 쓰도록 본체별 속도에 적는다. (2027-01-02 2.529)
            Construct = (owner, settings, size) =>
            {
                // 20차 개선 AI: 생성자가 본체를 만들기 직전의 설정으로 이 AI의 전략 판본을 정하고, 만든 직후 등록한다.
                // 생성자가 동맹을 기록하기 전의 설정으로 적/아군을 판정한다(11차와 같은 판정). 근거: cpppj RawCampaignSession.cpp의 createHooks.construct다. (2026-12-24 CP-AI20)
                AiPolicy policy = AiPolicyFor(owner, settings, difficulty);
                // 여러 생성 갈고리를 만들더라도 실제 할당을 수행한 생성기를 해제 시점까지 보관한다.
                uint brain = constructor.Construct(owner, settings.Span, size);
                _aiConstructors.Add(brain, constructor);
                if (brain != 0)
                {
                    AiImproved.Register(brain, owner, policy);
                    if (policy == AiPolicy.Improved20) Console.Error.WriteLine("개선 AI(20차): owner " + owner + " 전략 improved 적용");
                }

                return brain;
            },
            InitialUpdate = ResolveLiveInitialUpdate(types, energy, typeTable, player, contained, finderState, defaultName, initialUpdate),
        };
    }

    /// <summary>주입한 초기 갱신이 있으면 그대로 쓰고, 없으면 실제 기술·목록 몸체로 잇는다.</summary>
    /// <param name="types">같은 실제 TYPE 표다.</param>
    /// <param name="energy">같은 실제 자산의 요구 에너지 조회다.</param>
    /// <param name="typeTable">실제 기술 이름 조회용 표다. null이면 live를 만들지 않고 null을 돌려준다.</param>
    /// <param name="player">실제 화신 부모다. null이면 최소 live 부모를 둔다.</param>
    /// <param name="contained">실제 내용물 생성이다. null이면 최소 live 생성을 둔다.</param>
    /// <param name="finderState">실제 내용물 조회 전역이다. null이면 새로 둔다.</param>
    /// <param name="defaultName">현재 언어의 기본 AI 이름이다. null이면 이름이 비었을 때 거부한다.</param>
    /// <param name="initialUpdate">주입한 초기 갱신 효과다. null이면 live를 만든다.</param>
    /// <returns>쓸 초기 갱신 효과다. 둘 다 없으면 null이며 RawAiCreate의 Need가 생성 전에 명시 거부한다.</returns>
    /// <remarks>2026-11-19 0.640에서 R4-5 미션 시작 InitialUpdate live 연결용으로 추가했다. live 초기 갱신은 같은 세션 풀·기록·TYPE의 실제 기술·목록 몸체를 공유한다.</remarks>
    private Action<uint, ReadOnlyMemory<byte>>? ResolveLiveInitialUpdate(
        IReadOnlyList<OriginalTypeRecord> types,
        Func<uint, string> energy,
        RiftTypeTable? typeTable,
        RawPlayerWorld? player,
        RawContainedCreate? contained,
        ContainedFinderState? finderState,
        Func<string>? defaultName,
        Action<uint, ReadOnlyMemory<byte>>? initialUpdate)
    {
        if (initialUpdate is not null)
        {
            return (brain, settings) => initialUpdate(brain, settings);
        }

        if (typeTable is null)
        {
            return null;
        }

        // 같은 세션 풀에 두는 최소 live 공장으로 화신 생성과 내용물 생성을 함께 잇는다.
        var factory = TrackFactoryRuntime(new RawSquidFactory(Pool, types));
        RawPlayerWorld livePlayer = player ?? BuildMinimalAiPlayer(factory, types);
        RawContainedCreate liveContained = contained ?? BuildMinimalAiContained(factory);
        ContainedFinderState liveFinder = finderState ?? new ContainedFinderState();
        // 피해·종속 갈고리는 초기 갱신 경로(조회·생성)에서 도달하지 않으므로 명시 거부한다.
        var carrier = new RawCarrierPreDestroy(Pool, liveFinder, new CarrierPreDestroyHooks
        {
            ValidateDamageable = (_, _) => throw new InvalidOperationException("AI 초기의 실제 피해 검증 미연결(R6)"),
            DamageablePre = (_, _) => throw new InvalidOperationException("AI 초기의 실제 피해 후처리 미연결(R6)"),
            DependentFound = () => throw new InvalidOperationException("AI 초기의 실제 종속 통지 미연결(R6)"),
        });
        // 실제 표 조회로 기술 목록을 잇는다. 진단은 보고 뒤 계속하며 삭제는 초기 갱신에서 도달하지 않는다.
        var technology = new RawPlayerTechnology(livePlayer, carrier, liveContained, types,
            Netstorm.Core.Original.RawPlayerTechnology.BindPlayerTechnologyTypes(typeTable, new Netstorm.Core.Original.PlayerTechnologyHooks
            {
                Assertion = _ => throw new InvalidOperationException("AI 초기의 실제 기술 진단 미연결"),
                Destroy = (_, _) => throw new InvalidOperationException("AI 초기의 실제 기술 삭제 미연결(R6)"),
                UnknownTechnology = name => Console.Error.WriteLine("알 수 없는 기술 항목을 건너뜀: " + name),
            }));
        var initial = new RawAiBrainInitialUpdate(
            AiBrainMemory,
            livePlayer,
            technology,
            liveFinder,
            types,
            new AiBrainInitialUpdateGlobals
            {
                MissionMode = () => WorldGlobals.MissionPost ? 1u : 0u,
                ExcludedType = () => LiveAiExcludedType,
                Workshops = LiveAiWorkshops,
            },
            new AiBrainInitialUpdateHooks
            {
                DefaultName = defaultName,
                RequiredEnergy = energy,
            });
        return (brain, settings) => initial.Update(brain, settings.Span);
    }

    /// <summary>같은 세션 풀에 화신을 만들고 기술 부모를 기록하는 최소 live 부모를 둔다.</summary>
    /// <param name="factory">같은 세션 풀의 실제 공장이다. 호출자가 소유하며 세션보다 길게 둔다.</param>
    /// <param name="types">같은 실제 TYPE 표다.</param>
    /// <returns>같은 Player 9기록을 읽고 쓰는 최소 부모다.</returns>
    /// <remarks>2026-11-19 0.640에서 R4-5 미션 시작 InitialUpdate live 연결용으로 추가했다. 빈 풀에서는 같은 좌표의 실제 화신이 없으므로 찾기가 0을 돌려주는 것이 실제 결과다. 흐름에서는 연결된 live 부모를 쓰므로 공간 Pop·예약 갈고리는 명시 거부한다.</remarks>
    private RawPlayerWorld BuildMinimalAiPlayer(RawSquidFactory factory, IReadOnlyList<OriginalTypeRecord> types)
    {
        ArgumentNullException.ThrowIfNull(factory);
        ArgumentNullException.ThrowIfNull(types);
        if (!ReferenceEquals(factory.Pool, Pool))
        {
            throw new ArgumentException("AI 최소 화신의 실제 공장 풀 불일치", nameof(factory));
        }

        return new RawPlayerWorld(Pool, TrackPostPopRuntime(new RawPostPop(Pool, types, new RawPostPopState())), PlayerRecords, MissionPlayer, new PlayerWorldHooks
        {
            Assertion = _ => throw new InvalidOperationException("AI 최소 화신의 실제 진단 미연결"),
            Find = (_, _, _) => 0,
            Create = (type, flags) => factory.Create(type, (SidAllocation)flags),
            SetOwner = (sid, owner) => Pool.AllocatedBytes(sid)[LiveAiPlayerOwnerOffset] = unchecked((byte)owner),
            Pop = (sid, _, _, _) =>
            {
                // 실제 기술 부모 SID를 같은 Player 기록 +0x9c에 둔다. 공간 등록·표시는 흐름의 live 부모가 맡는다.
                uint owner = Pool.AllocatedBytes(sid)[LiveAiPlayerOwnerOffset];
                BinaryPrimitives.WriteUInt32LittleEndian(PlayerRecords.AsSpan((int)owner * PlayerRecordStride + 0x9c, 4), unchecked((uint)sid));
            },
            ReserveRegular = () => throw new InvalidOperationException("AI 최소 화신의 실제 Regular 예약 미연결(R6)"),
            AddRegular = (_, _, _) => throw new InvalidOperationException("AI 최소 화신의 실제 Regular 부착 미연결(R6)"),
        });
    }

    /// <summary>같은 세션 풀에 내용물을 만들고 부모 체인에 붙이는 최소 live 생성을 둔다.</summary>
    /// <param name="factory">같은 세션 풀의 실제 공장이다. 호출자가 소유하며 세션보다 길게 둔다.</param>
    /// <returns>같은 풀의 실제 내용물 생성이다.</returns>
    /// <remarks>2026-11-19 0.640에서 R4-5 미션 시작 InitialUpdate live 연결용으로 추가했다. 기술 목록은 내용물 6번만 만들므로 표면 통지에 닿지 않는다. 흐름에서는 요새 내용물 생성을 쓰므로 부착 갈고리는 흐름의 live 몸체를 따른다.</remarks>
    private RawContainedCreate BuildMinimalAiContained(RawSquidFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        if (!ReferenceEquals(factory.Pool, Pool))
        {
            throw new ArgumentException("AI 최소 내용물의 실제 공장 풀 불일치", nameof(factory));
        }

        var hooks = new ContainedCreateHooks
        {
            NotifySurface = _ => throw new InvalidOperationException("AI 최소 내용물의 실제 표면 통지 미연결(R6)"),
            Attach = (form, parent, _) =>
            {
                // 다음 링크(+4)에 부모 head(+6 현재값)를 먼저 저장한 뒤 부모 head를 갱신한다. 원문 순서와 같다.
                Span<byte> formRaw = Pool.AllocatedBytes(form);
                ReadOnlySpan<byte> parentRaw = Pool.Slot(parent);
                BinaryPrimitives.WriteUInt16LittleEndian(formRaw.Slice(4, 2), BinaryPrimitives.ReadUInt16LittleEndian(parentRaw.Slice(6, 2)));
                BinaryPrimitives.WriteUInt16LittleEndian(Pool.RawSlot(parent).Slice(6, 2), unchecked((ushort)form));
            },
        };
        Netstorm.Core.Original.RawContainedCreate.ConnectFactory(Pool, factory, hooks);
        return new RawContainedCreate(Pool, new ContainedCreateState(), hooks);
    }

    /// <summary>원본 NoTemple 분기의 실제 신전 제거 효과를 같은 세션 파괴에 연결한다.</summary>
    /// <returns>범위 검사 뒤 실제 월드 파괴에 전달하는 효과다. 전략 setup.destroy와 같은 실제 파괴를 공유한다.</returns>
    /// <remarks>2026-11-25 1.032에서 R4-5c 신전 삭제용으로 추가했다. 근거: cpppj src/client/RawCampaignSession.cpp 2816~2818행의 createHooks.destroyTemple이다. SID 범위 검사는 원문 순서와 같고 파괴·통지는 같은 세션 삭제 분배를 쓴다.</remarks>
    public Action<uint, uint> BuildAiTempleDestroy()
    {
        SquidProcessHost processes = PlayerProcesses ?? throw new InvalidOperationException("AI 신전 제거 프로세스 미연결");
        // 전체 삭제 분배가 없는 부분 세션(집중 검사 장면)만 일반 삭제를 쓴다.
        Action<int, uint> partial = BuildSessionDestroy("AI 신전", processes);
        return (temple, flags) =>
        {
            if (temple > 65535 || temple >= (uint)Pool.Capacity)
            {
                throw new ArgumentOutOfRangeException(nameof(temple), "AI 신전 제거의 실제 SID 범위 오류");
            }

            // 신전은 전용 PreDestroy가 플레이어 신전 기록과 섬 소유를 푼다. 일반 삭제를 쓰면 없는 신전 때문에 적 섬이
            // 그 소유로 남는다. cpppj처럼 월드 삭제 전체를 쓴다. 2026-12-20 2.329
            if (_stateDeletion is null) partial(unchecked((int)temple), flags);
            else DestroyWorldObject(unchecked((int)temple), flags);
        };
    }

    /// <summary>세션 소유 live 효과로 인공지능 brain을 만들어 같은 Player 기록에 부착한다.</summary>
    /// <param name="players">미션 플레이어 목록이다. 활성 인공지능 소유자만 만든다.</param>
    /// <param name="types">같은 실제 TYPE 표다.</param>
    /// <param name="definitions">같은 순서의 실제 자산 정의다.</param>
    /// <param name="initialUpdate">실제 초기 갱신 효과다. null이면 실제 기술·목록 몸체로 잇는다.</param>
    /// <param name="destroyTemple">실제 신전 제거 효과다. null이면 명시 거부한다.</param>
    /// <param name="difficulty">11차 난이도 조회다. null이면 보통으로 둔다.</param>
    /// <param name="changeNotify">실제 색 변경 뒤의 외부 통지다.</param>
    /// <param name="typeTable">실제 기술 이름 조회용 표다. live 초기 갱신에 필요하며 주입 갱신을 쓸 때는 필요 없다.</param>
    /// <param name="player">실제 화신 부모다. null이면 최소 live 부모를 둔다.</param>
    /// <param name="contained">실제 내용물 생성이다. null이면 최소 live 생성을 둔다.</param>
    /// <param name="finderState">실제 내용물 조회 전역이다. null이면 새로 둔다.</param>
    /// <param name="defaultName">현재 언어의 기본 AI 이름이다.</param>
    /// <remarks>2026-11-19 0.639에서 R4-5 미션 시작 live 연결용으로 추가했고 0.640에서 live 초기 갱신 입력을 이었다. 기존 CreateAiBrains의 호출자 주입 순서를 바꾸지 않고 live 기본값을 묶는다.</remarks>
    public void CreateAiBrainsLive(
        MissionPlayers players,
        IReadOnlyList<OriginalTypeRecord> types,
        IReadOnlyList<RiftTypeDefinition> definitions,
        Action<uint, ReadOnlyMemory<byte>>? initialUpdate = null,
        Action<uint, uint>? destroyTemple = null,
        Func<uint, ReadOnlyMemory<byte>, uint>? difficulty = null,
        Action<uint, uint>? changeNotify = null,
        RiftTypeTable? typeTable = null,
        RawPlayerWorld? player = null,
        RawContainedCreate? contained = null,
        ContainedFinderState? finderState = null,
        Func<string>? defaultName = null)
    {
        ArgumentNullException.ThrowIfNull(players);
        CreateAiBrains(players, BuildLiveAiCreateHooks(types, definitions, initialUpdate, destroyTemple, difficulty, changeNotify, typeTable, player, contained, finderState, defaultName));
    }

    /// <summary>미션 시작 순서와 같이 사제가 있는 인공지능 소유자만 실제 brain을 만든다. 원문 Start의 AI 생성 루프와 같다.</summary>
    /// <param name="players">미션 플레이어 목록이다. 활성 인공지능 소유자만 대상으로 한다.</param>
    /// <param name="table">실제 기술 이름 조회용 표다.</param>
    /// <param name="definitions">같은 순서의 실제 자산 정의다.</param>
    /// <param name="defaultName">현재 언어의 기본 AI 이름이다.</param>
    /// <param name="destroyTemple">실제 신전 제거 효과다. null이면 NoTemple 소유자에서 명시 거부한다. 시작한 미션 흐름은 1.032부터 실제 세션 파괴를 넘긴다.</param>
    /// <param name="difficulty">11차 난이도 조회다. null이면 보통으로 둔다.</param>
    /// <param name="changeNotify">실제 색 변경 뒤의 외부 통지다.</param>
    /// <remarks>2026-11-19 0.640에서 R4-5 미션 시작 흐름 결선용으로 추가했다. 근거: RawMissionStart 163~165행의 생성 루프다. 로컬 소유자는 데모가 아니면 제외하며, 사제가 없는 인공지능은 만들지 않는다. 요새 장치가 연결됐으면 live 화신·내용물 몸체를 쓰고, 아니면 최소 live 몸체로 잇는다.</remarks>
    public void CreateMissionAiBrains(
        MissionPlayers players,
        RiftTypeTable table,
        IReadOnlyList<RiftTypeDefinition> definitions,
        Func<string> defaultName,
        Action<uint, uint>? destroyTemple = null,
        Func<uint, ReadOnlyMemory<byte>, uint>? difficulty = null,
        Action<uint, uint>? changeNotify = null)
    {
        ArgumentNullException.ThrowIfNull(players);
        ArgumentNullException.ThrowIfNull(table);
        ArgumentNullException.ThrowIfNull(definitions);
        ArgumentNullException.ThrowIfNull(defaultName);
        // 기술이름조회표와구별해실제월드가빌린같은현재TYPE물리를사용한다.
        AiCreateHooks hooks = BuildLiveAiCreateHooks(
            _terrainPopTypes ?? table.Types, definitions,
            typeTable: table,
            player: _livePlayerWorld,
            contained: _fortContained,
            defaultName: defaultName,
            destroyTemple: destroyTemple,
            difficulty: difficulty,
            changeNotify: changeNotify);
        var create = new RawAiCreate(OriginalEdition.Patch1078, _aiParticipation, hooks);
        var priestLookup = new RawPriestLookup(Pool, PriestState.Priests);
        // 원문 RawMissionStart.cpp 46행처럼 숫자0~8 순서로 현재 살아 있는 사제가 있는 소유자만 생성한다.
        // aiName/Active/Computer 플래그로 참가자를 대신 정하지 않고, 데모에서만 로컬 owner도 포함한다. (2026-12-18 2.272)
        // 시험 전용 아군 AI(--test-ally-ai)는 cpppj RawCampaignMissionStartBindings::Start처럼 원본 순회가 모두 끝난 뒤
        // 마지막에 붙인다. AI 갱신 순서가 난수 소비 순서를 정하므로 순서가 다르면 전개가 달라진다. (2026-12-25 2.473)
        for (uint step = 1; step <= (uint)MissionPlayers.PlayerCount + 1; step++)
        {
            bool testAlly = step > (uint)MissionPlayers.PlayerCount;
            if (testAlly && (!TestAllyAi || _aiDemo() != 0))
            {
                break;
            }

            uint owner = testAlly ? MissionPlayer.BattleOwner : step;
            if (!testAlly && owner == MissionPlayer.BattleOwner && _aiDemo() == 0)
            {
                continue;
            }

            if (priestLookup.Find(owner) == 0)
            {
                continue;
            }

            if (testAlly) AiSettings[(int)owner] = BuildTestAllySettings(owner);
            if (!AiSettings.TryGetValue((int)owner, out byte[]? settings))
            {
                throw new InvalidOperationException("인공지능 설정 없이 생성할 수 없다: " + owner);
            }

            settings = ApplyEnemyDifficultyBonuses(owner, settings, difficulty);
            AiBrains[owner] = create.Create(owner, settings);
        }
    }

    /// <summary>시험 전용으로 로컬 플레이어에도 AI를 붙일지 정한다. 미션 조립 때 실행 옵션에서 넣는다.</summary>
    /// <remarks>2026-12-19 2.311에서 추가했다.</remarks>
    public bool TestAllyAi { get; set; }

    /// <summary>시험 아군 AI의 설정을 만든다. 미션의 적 AI 키는 읽지 않고 기본값에 현재 이름·SP·동맹만 넣는다.</summary>
    /// <param name="owner">로컬 플레이어 번호다.</param>
    /// <returns>600바이트 AI 설정이다.</returns>
    /// <remarks>2026-12-19 2.311에서 추가했다. 근거: cpppj CampaignTestPlay.cpp의 PrepareLocalTestAiSettings다.
    /// 공통 ai* 키를 읽으면 적과 동맹이 되거나 수집자 수가 줄어 미션 전개가 달라진다.</remarks>
    private byte[] BuildTestAllySettings(uint owner)
    {
        var raw = new byte[RawMissionAiSettings.Size];
        var settings = new RawMissionAiSettings(OriginalEdition.Patch1078, new MissionAiSettingsState(), new MissionAiSettingsHooks { Get = static _ => "" });
        settings.Initialize(raw);
        // 이름 칸(30바이트)은 현재 Player 이름을 유지하고, 기술은 더하지 않아 미션의 보유 기술만으로 생산한다.
        int record = checked((int)owner * 0xb4);
        ReadOnlySpan<byte> name = PlayerRecords.AsSpan(record + 0x0c, 0x1e);
        int length = name.IndexOf((byte)0);
        raw.AsSpan(0, 0x1e).Clear();
        name[..(length < 0 ? 0x1d : Math.Min(length, 0x1d))].CopyTo(raw);
        raw[0x1e] = 0;
        float money = BitConverter.UInt32BitsToSingle(Sp.Get(owner));
        int startMoney = float.IsFinite(money) ? (int)Math.Clamp(money, 0f, 1e9f) : 0;
        System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(raw.AsSpan(0x22c), startMoney);
        // 현재 동맹 마스크를 그대로 주고 적 자동 선택·신전 유지·색·동작 값은 0으로 둔다.
        PlayerRecords.AsSpan(record + 0x54, 4).CopyTo(raw.AsSpan(0x23c));
        raw.AsSpan(0x240, 8).Clear();
        raw.AsSpan(0x250, 8).Clear();
        return raw;
    }
}
