// 20차 개선 AI(CP-AI20)의 세션 결선을 검사한다: AI 생성 직후의 전략 판본 분배(난이도×적/동맹, 테스트 아군, 명시 지정, 데모·편집·멀티플레이),
// 등록이 원본 0xb08 본체를 건드리지 않는 것, 소멸 때의 계획 삭제, 시험 전용 실행 인자, 상태 덤프의 aiplan 행을 게임 실행 없이 확인한다.
// 근거: cpppj tests/CampaignTestPlayTests.cpp의 CampaignTestPlay_ActualAiPolicyDistribution·CampaignTestPlay_ParseOptions(정책 인자)와 SessionStateDump.cpp의 aiplan 행이다.
// (2026-12-24 신규: AGENTS.md 20차 목표의 dotnetpj 이식)
using System.Buffers.Binary;
using Netstorm.Assets;
using Netstorm.Client.Automation;
using Netstorm.Client.Host;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 HostSessionAiImprovedTests 형식이 있다.
namespace Netstorm.Client.Tests;

/// <summary>개선 AI 전략 판본의 세션 분배와 시험 전용 인자·덤프 행을 검사한다.</summary>
/// <remarks>2026-12-24 CP-AI20 이식에서 추가했다. cpppj는 실제 미션(GuardMyBack)으로 분배를 확인하고, DN은 같은 생성 경로(BuildLiveAiCreateHooks의 Construct)를 합성 장면으로 확인한다.</remarks>
public sealed class HostSessionAiImprovedTests
{
    /// <summary>로컬 플레이어 번호다. 2번은 동맹/적을 바꿔 보는 AI, 4번은 항상 적인 AI다.</summary>
    private const uint Local = 3;

    /// <summary>게임 실행 없이 AI 생성을 검사할 세션과 빈 타입 표를 만든다. 2번(동맹 여부 선택)과 4번(적) AI를 둔다.</summary>
    /// <param name="allied">2번 AI를 로컬의 동맹으로 둘지다.</param>
    /// <returns>세션·미션 플레이어·타입 표·자산 정의다.</returns>
    private static (HostSession Session, MissionPlayers Players, OriginalTypeRecord[] Types, RiftTypeDefinition[] Definitions) NewScene(bool allied)
    {
        var session = new HostSession(new Kernel(), new GameRandom(), new CrtRandom());
        var players = new MissionPlayers();
        // 2번과 4번을 활성 전산 소유자로 두고 600바이트 설정을 준다.
        foreach (int owner in new[] { 2, 4 })
        {
            players.Players[owner].Active = true;
            players.Players[owner].Computer = true;
            session.AiSettings[owner] = new byte[RawMissionAiSettings.Size];
        }

        session.MissionPlayer.BattleOwner = Local;
        // 동맹이면 설정의 선언 동맹 마스크에 로컬 비트를, 로컬 Player 기록에 2번 비트를 둔다(11차와 같은 두 입력).
        int localMask = (int)Local * PlayerParticipation.PlayerStride + PlayerParticipation.AllyMaskOffset;
        BinaryPrimitives.WriteUInt32LittleEndian(session.AiSettings[2].AsSpan(AiAllianceSide.SettingsAllyMaskOffset), allied ? 1u << (int)Local : 0u);
        BinaryPrimitives.WriteUInt32LittleEndian(session.PlayerRecords.AsSpan(localMask), allied ? 1u << 2 : 0u);
        return (session, players, Enumerable.Range(0, HostSession.WorldFrameCount).Select(_ => new OriginalTypeRecord()).ToArray(),
            Enumerable.Range(0, 116).Select(_ => new RiftTypeDefinition()).ToArray());
    }

    /// <summary>옵션 난이도 하나로 두 AI를 만든다. 난이도 조회는 제품과 같은 ResolveMissionAiDifficulty다.</summary>
    /// <param name="scene">NewScene의 장면이다.</param><param name="level">옵션 난이도다. null이면 난이도 조회를 주지 않는다.</param>
    private static void Create((HostSession Session, MissionPlayers Players, OriginalTypeRecord[] Types, RiftTypeDefinition[] Definitions) scene, AiDifficultyLevel? level)
    {
        HostSession session = scene.Session;
        session.CreateAiBrainsLive(scene.Players, scene.Types, scene.Definitions,
            initialUpdate: (_, _) => { },
            difficulty: level is { } value ? (owner, active) => session.ResolveMissionAiDifficulty(value, owner, active) : null);
    }

    /// <summary>관측 한 줄의 첫 칸(판본 이름)이다. 계획이 없으면 빈 문자열이다.</summary>
    /// <param name="session">조회할 세션이다.</param><param name="owner">AI 소유자다.</param>
    /// <returns>"legacy"/"improved" 또는 빈 문자열이다.</returns>
    private static string Policy(HostSession session, uint owner)
    {
        string text = session.AiImprovedObservation(owner);
        int tab = text.IndexOf('\t');
        return tab < 0 ? text : text[..tab];
    }

    /// <summary>동맹 난이도를 주지 않으면 개선 전략은 어려움/아주 어려움의 적 AI에만 붙고, 보통 이하·아주 쉬움의 적과 동맹 AI는 기존 전략이다. 난이도 조회가 없어도 기존 전략이다.</summary>
    /// <param name="level">옵션 난이도다(0이면 조회 없음).</param><param name="allied">2번 AI가 동맹인지다.</param><param name="expected">2번 AI의 기대 판본 이름이다.</param>
    [Theory]
    [InlineData(0u, false, "legacy")]
    [InlineData(1u, false, "legacy")]
    [InlineData(2u, false, "legacy")]
    [InlineData(4u, false, "legacy")]
    [InlineData(3u, false, "improved")]
    [InlineData(5u, false, "improved")]
    [InlineData(3u, true, "legacy")]
    [InlineData(5u, true, "legacy")]
    public void PolicyFollowsDifficultyAndSide(uint level, bool allied, string expected)
    {
        var scene = NewScene(allied);
        Create(scene, level == 0 ? null : AiDifficulty.FromValue(level));
        Assert.Equal(expected, Policy(scene.Session, 2));
        // 4번은 항상 적이므로 어려움/아주 어려움에서만 개선이다. 로컬에는 AI가 없다.
        Assert.Equal(level is 3 or 5 ? "improved" : "legacy", Policy(scene.Session, 4));
        Assert.Equal("", scene.Session.AiImprovedObservation(Local));
        // 방금 등록한 계획은 아직 평가하지 않았다.
        Assert.StartsWith(expected + "\tnone\t0\t0\t", scene.Session.AiImprovedObservation(2), StringComparison.Ordinal);
        Assert.Equal(2, scene.Session.AiImproved.Size());
    }

    /// <summary>동맹 AI는 따로 준 난이도로 시작 자금과 개선 전략을 받고, 적과 데모·편집·LAN은 그 영향을 받지 않는다.</summary>
    /// <remarks>2026-12-27 AGENTS.md 11차 변경으로 2.487에서 추가했다.</remarks>
    [Fact]
    public void AllyFollowsLowDifficultyPolicy()
    {
        // 한 장면을 만들어 2번(동맹)과 4번(적)의 시작 자금 증가와 판본을 돌려준다.
        static (int Ally, string AllyPolicy, int Enemy, string EnemyPolicy) Run(AiDifficultyLevel level, Action<HostSession>? change = null)
        {
            var scene = NewScene(true);
            scene.Session.AllyDifficulty = () => level;
            change?.Invoke(scene.Session);
            Create(scene, level);
            // 지정 플레이어 AI 두뇌의 자금 값을 읽는다.
            int Money(uint owner) => BinaryPrimitives.ReadInt32LittleEndian(scene.Session.AiBrainMemory.Bytes(scene.Session.AiBrains[owner]).AsSpan(0x22c));
            return (Money(2), Policy(scene.Session, 2), Money(4), Policy(scene.Session, 4));
        }

        Assert.Equal((2000, "improved", 0, "legacy"), Run(AiDifficultyLevel.VeryEasy));
        Assert.Equal((1000, "legacy", 0, "legacy"), Run(AiDifficultyLevel.Easy));
        Assert.Equal((0, "legacy", 0, "legacy"), Run(AiDifficultyLevel.Normal));
        Assert.Equal((0, "legacy", 1000, "improved"), Run(AiDifficultyLevel.Hard));
        Assert.Equal((0, "legacy", 2000, "improved"), Run(AiDifficultyLevel.VeryHard));
        var excluded = (0, "legacy", 0, "legacy");
        Assert.Equal(excluded, Run(AiDifficultyLevel.VeryEasy, session => session.BindAiDemo(() => 1u)));
        Assert.Equal(excluded, Run(AiDifficultyLevel.VeryEasy, session => session.AiPolicyEditing = true));
        Assert.Equal(excluded, Run(AiDifficultyLevel.VeryEasy, session => session.OwnerMode.Challenge = true));
        // 튜토리얼 1~6은 동맹·적 모두 시작 자금만 빠지고 전략 정책은 그대로다. 2026-12-27 2.488
        Assert.Equal((0, "improved", 0, "legacy"), Run(AiDifficultyLevel.VeryEasy, session => session.DifficultyStartMoney = false));
        Assert.Equal((0, "legacy", 0, "improved"), Run(AiDifficultyLevel.VeryHard, session => session.DifficultyStartMoney = false));
    }

    /// <summary>11차 수치(적 시작 자금 가산)는 판본과 무관하게 그대로 적용되고, 판본 등록은 원본 0xb08 본체를 건드리지 않는다.</summary>
    [Fact]
    public void RegistrationKeepsBrainBodyAndDifficultyBonuses()
    {
        var baseline = NewScene(false);
        Create(baseline, AiDifficultyLevel.Normal);
        byte[] plain = baseline.Session.AiBrainMemory.Bytes(baseline.Session.AiBrains[4]).ToArray();
        // 같은 보통 난이도에서 판본만 개선으로 고정해도 본체 바이트는 같다.
        var forced = NewScene(false);
        forced.Session.TestEnemyPolicy = AiPolicy.Improved20;
        Create(forced, AiDifficultyLevel.Normal);
        Assert.Equal("improved", Policy(forced.Session, 4));
        Assert.Equal(plain, forced.Session.AiBrainMemory.Bytes(forced.Session.AiBrains[4]));
        // 어려움의 적은 개선이면서 시작 자금 +1000을 그대로 받는다.
        var hard = NewScene(false);
        Create(hard, AiDifficultyLevel.Hard);
        Assert.Equal("improved", Policy(hard.Session, 4));
        Assert.Equal(BinaryPrimitives.ReadInt32LittleEndian(plain.AsSpan(0x22c)) + 1000,
            BinaryPrimitives.ReadInt32LittleEndian(hard.Session.AiBrainMemory.Bytes(hard.Session.AiBrains[4]).AsSpan(0x22c)));
    }

    /// <summary>테스트 자동 플레이: 로컬·동맹 AI는 난이도와 무관하게 개선이고 적은 난이도 규칙을 따른다. 명시 지정이 두 규칙보다 우선한다.</summary>
    [Fact]
    public void TestAllyAndForcedPoliciesOverrideDifficulty()
    {
        // 아군 자동 플레이 + 적 쉬움: 동맹(2)은 개선, 적(4)은 기존이다.
        var played = NewScene(true);
        played.Session.TestAllyAi = true;
        Create(played, AiDifficultyLevel.Easy);
        Assert.Equal("improved", Policy(played.Session, 2));
        Assert.Equal("legacy", Policy(played.Session, 4));
        // 로컬 자신에게 붙는 AI도 테스트 아군이다(설정의 동맹 마스크와 무관하게 자기 자신은 적이 아니다).
        Assert.Equal(AiPolicy.Improved20, played.Session.AiPolicyFor(Local, new byte[RawMissionAiSettings.Size], null));
        var normal = NewScene(true);
        Assert.Equal(AiPolicy.Legacy1078, normal.Session.AiPolicyFor(Local, new byte[RawMissionAiSettings.Size], null));
        // 적 난이도 어려움이면 적도 개선이다.
        var hard = NewScene(true);
        hard.Session.TestAllyAi = true;
        Create(hard, AiDifficultyLevel.Hard);
        Assert.Equal("improved", Policy(hard.Session, 2));
        Assert.Equal("improved", Policy(hard.Session, 4));
        // 비교 시험용 명시 지정이 난이도·테스트 아군 규칙보다 우선한다.
        var forcedLegacy = NewScene(true);
        forcedLegacy.Session.TestAllyAi = true;
        forcedLegacy.Session.TestAllyPolicy = AiPolicy.Legacy1078;
        forcedLegacy.Session.TestEnemyPolicy = AiPolicy.Legacy1078;
        Create(forcedLegacy, AiDifficultyLevel.Hard);
        Assert.Equal("legacy", Policy(forcedLegacy.Session, 2));
        Assert.Equal("legacy", Policy(forcedLegacy.Session, 4));
        Assert.Equal(AiPolicy.Legacy1078, forcedLegacy.Session.AiPolicyFor(Local, new byte[RawMissionAiSettings.Size], null));
        var forcedEnemy = NewScene(true);
        forcedEnemy.Session.TestAllyAi = true;
        forcedEnemy.Session.TestEnemyPolicy = AiPolicy.Improved20;
        Create(forcedEnemy, AiDifficultyLevel.Easy);
        Assert.Equal("improved", Policy(forcedEnemy.Session, 2));
        Assert.Equal("improved", Policy(forcedEnemy.Session, 4));
        // 아군 자동 플레이 없이 적만 고정하면 동맹은 난이도 규칙(기존)이다.
        var enemyOnly = NewScene(true);
        enemyOnly.Session.TestEnemyPolicy = AiPolicy.Improved20;
        Create(enemyOnly, AiDifficultyLevel.Easy);
        Assert.Equal("legacy", Policy(enemyOnly.Session, 2));
        Assert.Equal("improved", Policy(enemyOnly.Session, 4));
    }

    /// <summary>데모·편집(Test Battle 포함)·LAN/메타는 어려움 적·테스트 아군·명시 지정이어도 기존 전략이다. 편집·멀티플레이는 난이도 조회도 부르지 않는다.</summary>
    [Fact]
    public void DemoEditorAndMultiplayerStayLegacy()
    {
        byte[] settings = new byte[RawMissionAiSettings.Size];
        int asked = 0;
        // 조회 횟수를 세는 아주 어려움 난이도다.
        uint Difficulty(uint owner, ReadOnlyMemory<byte> active)
        {
            ++asked;
            return (uint)AiDifficultyLevel.VeryHard;
        }

        // 각 모드를 하나씩 켠 세션을 만든다.
        HostSession Scene(Action<HostSession> mode)
        {
            HostSession session = NewScene(false).Session;
            session.TestAllyAi = true;
            session.TestAllyPolicy = AiPolicy.Improved20;
            session.TestEnemyPolicy = AiPolicy.Improved20;
            mode(session);
            return session;
        }

        // 모드가 없으면 같은 입력이 개선이다(시험 입력이 실제로 개선 조건임을 먼저 확인한다).
        Assert.Equal(AiPolicy.Improved20, Scene(_ => { }).AiPolicyFor(4, settings, Difficulty));
        Assert.Equal(1, asked);
        Assert.Equal(AiPolicy.Legacy1078, Scene(session => session.BindAiDemo(() => 1u)).AiPolicyFor(4, settings, Difficulty));
        asked = 0;
        Assert.Equal(AiPolicy.Legacy1078, Scene(session => session.AiPolicyEditing = true).AiPolicyFor(4, settings, Difficulty));
        Assert.Equal(AiPolicy.Legacy1078, Scene(session => session.WorldGlobals.Editor = 1).AiPolicyFor(4, settings, Difficulty));
        Assert.Equal(AiPolicy.Legacy1078, Scene(session => session.OwnerMode.Challenge = true).AiPolicyFor(4, settings, Difficulty));
        Assert.Equal(0, asked);
        // 범위 밖 소유자는 동맹표를 읽지 않고 기존 전략이다.
        Assert.Equal(AiPolicy.Legacy1078, Scene(_ => { }).AiPolicyFor(9, settings, Difficulty));
        Assert.Equal(AiPolicy.Legacy1078, Scene(session => session.MissionPlayer.BattleOwner = 0).AiPolicyFor(4, settings, Difficulty));
        Assert.Equal(0, asked);
    }

    /// <summary>AI 본체가 사라지면 그 계획도 함께 버려 다음 AI에 남지 않는다.</summary>
    [Fact]
    public void ReleasingBrainForgetsItsPlan()
    {
        var scene = NewScene(false);
        Create(scene, AiDifficultyLevel.Hard);
        Assert.Equal("improved", Policy(scene.Session, 4));
        _ = scene.Session.ResetAiForState(4);
        Assert.Equal("", scene.Session.AiImprovedObservation(4));
        Assert.Equal(1, scene.Session.AiImproved.Size());
        scene.Session.ReleaseMissionAiBrains();
        Assert.Equal(0, scene.Session.AiImproved.Size());
        Assert.Equal("", scene.Session.AiImprovedObservation(2));
    }

    /// <summary>상태 덤프의 aiplan 행은 시험 전용 옵션이 켜진 실행에서만 살아 있는 AI 소유자 순서로 붙고, 꺼져 있으면 덤프 바이트가 그대로다.</summary>
    [Fact]
    public void DumpAppendsAiPlanRowsOnlyForTestPlay()
    {
        var scene = NewScene(false);
        Create(scene, AiDifficultyLevel.Hard);
        HostSession session = scene.Session;
        // 같은 세션 상태를 world 1 덤프로 만든다.
        string Dump(IReadOnlyList<(uint Owner, string Text)>? plans) => SessionStateDump.FormatWorld1(
            "originals", 1, 0, 0, 0, 0, 39999, null, session.DumpPool(),
            session.DumpPlayers(), session.DumpSp(), session.DumpGraph(), session.DumpTotals(), session.DumpTotalMade(), plans);
        Assert.Empty(session.DumpAiPlans());
        string plain = Dump(null);
        Assert.Equal(plain, Dump(session.DumpAiPlans()));
        Assert.DoesNotContain("aiplan", plain, StringComparison.Ordinal);
        session.TestPlayActive = true;
        IReadOnlyList<(uint Owner, string Text)> rows = session.DumpAiPlans();
        Assert.Equal(new uint[] { 2, 4 }, rows.Select(row => row.Owner).ToArray());
        string text = Dump(rows);
        Assert.EndsWith("aiplan\t2\t" + session.AiImprovedObservation(2) + "\naiplan\t4\t" + session.AiImprovedObservation(4) + "\nend\n", text, StringComparison.Ordinal);
        Assert.Equal(plain, text.Replace("aiplan\t2\t" + session.AiImprovedObservation(2) + "\naiplan\t4\t" + session.AiImprovedObservation(4) + "\n", "", StringComparison.Ordinal));
        // 실제 두 AI 본문의 관측 행도 같은 소유자 순서로 나온다. 2026-12-25 DN 2.463
        IReadOnlyList<Netstorm.Client.Automation.SessionDumpAi> brains = session.DumpAis();
        Assert.Equal(new uint[] { 2, 4 }, brains.Select(row => row.Owner).ToArray());
        string observed = SessionStateDump.FormatWorld1("originals", 1, 0, 0, 0, 0, 39999, null, session.DumpPool(), session.DumpPlayers(), session.DumpSp(),
            session.DumpGraph(), session.DumpTotals(), session.DumpTotalMade(), null, brains);
        Assert.Equal(2, observed.Split('\n').Count(line => line.StartsWith("ai\t", StringComparison.Ordinal) && line.Split('\t').Length == 37));
        // 탭 수로 관측 한 줄의 열 수(20칸)를 확인한다.
        Assert.Equal(19, rows[0].Text.Count(character => character == '\t'));
    }

    /// <summary>시험 전용 전략 판본 인자는 legacy/improved만 받고(대소문자 무시), 그것만 지정해도 시험 설정이 활성이다. 지정하지 않으면 null이다.</summary>
    [Fact]
    public void ParsesTestPolicyOptions()
    {
        HostOptions empty = HostOptions.Parse([]);
        Assert.Null(empty.TestAllyPolicy);
        Assert.Null(empty.TestEnemyPolicy);
        Assert.False(empty.TestPlayActive);
        HostOptions policy = HostOptions.Parse(["--test-ally-policy", "Legacy", "--test-enemy-policy", "improved"]);
        Assert.Equal(AiPolicy.Legacy1078, policy.TestAllyPolicy);
        Assert.Equal(AiPolicy.Improved20, policy.TestEnemyPolicy);
        Assert.True(policy.TestPlayActive);
        Assert.False(policy.TestAllyAi);
        // 다른 시험 옵션만 지정하면 판본을 고정하지 않는다.
        HostOptions ally = HostOptions.Parse(["--test-ally-ai", "--test-start-sp", "100"]);
        Assert.Null(ally.TestAllyPolicy);
        Assert.Null(ally.TestEnemyPolicy);
        Assert.True(ally.TestPlayActive);
        Assert.True(HostOptions.Parse(["--test-start-sp", "100"]).TestPlayActive);
        Assert.Throws<ArgumentException>(() => HostOptions.Parse(["--test-ally-policy", "smart"]));
        Assert.Throws<ArgumentException>(() => HostOptions.Parse(["--test-enemy-policy"]));
        Assert.Throws<ArgumentException>(() => HostOptions.Parse(["--test-enemy-policy", "--window"]));
    }
}
