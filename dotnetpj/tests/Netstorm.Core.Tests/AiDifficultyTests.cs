using System.Buffers.Binary;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;
using PlayerParticipationHooks = Netstorm.Core.Simulation.PlayerParticipationHooks;
using PlayerParticipationState = Netstorm.Core.Simulation.PlayerParticipationState;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 AiDifficultyTests 형식이 있다.
namespace Netstorm.Core.Tests;

/// <summary>
/// 11차 난이도 배율과 10차 NB10 강제 적 정리의 계약을 검사한다
/// (cpppj <c>o/AiDifficulty.h/.cpp</c>와 <c>tests/</c>의 NB10·난이도 검사를 직접 작성했다).
/// </summary>
/// <remarks>2026-11-11 0.347에서 11차·NB10 재대조와 함께 추가했다. 원본 x86 fixture로 대조하지 않으므로 PORT_MAP 상태는 port다.</remarks>
public sealed class AiDifficultyTests
{
    /// <summary>600바이트 설정을 만든다.</summary>
    /// <returns>0으로 채운 설정이다.</returns>
    private static byte[] Settings() => new byte[RawMissionAiSettings.Size];

    /// <summary>설정의 DWORD를 쓴다.</summary>
    /// <param name="settings">쓸 설정이다.</param><param name="offset">쓸 위치다.</param><param name="value">쓸 값이다.</param>
    private static void Put(byte[] settings, int offset, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(settings.AsSpan(offset, 4), value);

    /// <summary>설정의 float을 쓴다.</summary>
    /// <param name="settings">쓸 설정이다.</param><param name="offset">쓸 위치다.</param><param name="value">쓸 값이다.</param>
    private static void PutFloat(byte[] settings, int offset, float value) => BinaryPrimitives.WriteUInt32LittleEndian(settings.AsSpan(offset, 4), BitConverter.SingleToUInt32Bits(value));

    /// <summary>설정의 float을 읽는다.</summary>
    /// <param name="settings">읽을 설정이다.</param><param name="offset">읽을 위치다.</param>
    /// <returns>읽은 값이다.</returns>
    private static float GetFloat(byte[] settings, int offset) => BitConverter.UInt32BitsToSingle(BinaryPrimitives.ReadUInt32LittleEndian(settings.AsSpan(offset, 4)));

    /// <summary>설정 파일 정수를 난이도로 바꾼다. 1/3/4/5는 각 단계이고 그 밖은 보통이다.</summary>
    /// <param name="value">저장된 값이다.</param><param name="expected">기대 난이도다.</param>
    [Theory]
    [InlineData(1u, AiDifficultyLevel.Easy)]
    [InlineData(3u, AiDifficultyLevel.Hard)]
    [InlineData(4u, AiDifficultyLevel.VeryEasy)]
    [InlineData(5u, AiDifficultyLevel.VeryHard)]
    [InlineData(0u, AiDifficultyLevel.Normal)]
    [InlineData(2u, AiDifficultyLevel.Normal)]
    [InlineData(99u, AiDifficultyLevel.Normal)]
    public void FromValueMapsStoredIntegers(uint value, AiDifficultyLevel expected)
    {
        // 0과 모르는 값은 보통이다
        Assert.Equal(expected, AiDifficulty.FromValue(value));
        Assert.Equal(value is 1u or 3u or 4u or 5u ? value : 2u, AiDifficulty.ToValue(AiDifficulty.FromValue(value)));
    }

    /// <summary>보통은 입력과 같은 바이트의 복사본을 돌려준다.</summary>
    [Fact]
    public void ApplyNormalKeepsBytes()
    {
        byte[] settings = Settings();
        PutFloat(settings, 0x220, 10.0f);
        Put(settings, 0x234, 5u);
        byte[] actual = AiDifficulty.ApplyAiDifficulty(settings, AiDifficultyLevel.Normal);
        Assert.Equal(settings, actual);
    }

    /// <summary>쉬움은 주기를 2배하고 채취 유닛을 2/3(내림, 최소 1)로 줄인다.</summary>
    [Fact]
    public void ApplyEasyScalesCyclesAndReducesCollectors()
    {
        byte[] settings = Settings();
        PutFloat(settings, 0x220, 10.0f);
        PutFloat(settings, 0x224, 20.0f);
        PutFloat(settings, 0x228, 30.0f);
        Put(settings, 0x234, 5u);
        byte[] actual = AiDifficulty.ApplyAiDifficulty(settings, AiDifficultyLevel.Easy);
        Assert.Equal(20.0f, GetFloat(actual, 0x220));
        Assert.Equal(40.0f, GetFloat(actual, 0x224));
        Assert.Equal(60.0f, GetFloat(actual, 0x228));
        Assert.Equal(3, BinaryPrimitives.ReadInt32LittleEndian(actual.AsSpan(0x234, 4)));
        // 입력은 바뀌지 않는다
        Assert.Equal(10.0f, GetFloat(settings, 0x220));
        Assert.Equal(5, BinaryPrimitives.ReadInt32LittleEndian(settings.AsSpan(0x234, 4)));
    }

    /// <summary>아주 쉬움은 주기를 4배하고 채취 유닛을 절반(최소 1)으로 줄인다.</summary>
    [Fact]
    public void ApplyVeryEasyScalesCyclesAndHalvesCollectors()
    {
        byte[] settings = Settings();
        PutFloat(settings, 0x220, 10.0f); PutFloat(settings, 0x224, 20.0f); PutFloat(settings, 0x228, 30.0f); Put(settings, 0x234, 5u);
        byte[] actual = AiDifficulty.ApplyAiDifficulty(settings, AiDifficultyLevel.VeryEasy);
        Assert.Equal(40.0f, GetFloat(actual, 0x220)); Assert.Equal(80.0f, GetFloat(actual, 0x224)); Assert.Equal(120.0f, GetFloat(actual, 0x228));
        Assert.Equal(2, BinaryPrimitives.ReadInt32LittleEndian(actual.AsSpan(0x234, 4)));
    }

    /// <summary>쉬움의 채취 유닛 하한·0 주기·비유한 주기 경계를 검사한다.</summary>
    [Fact]
    public void ApplyEasyKeepsCollectorFloorAndUnscalableCycles()
    {
        byte[] settings = Settings();
        PutFloat(settings, 0x220, 0.0f);
        PutFloat(settings, 0x224, float.NaN);
        PutFloat(settings, 0x228, 4.0f);
        Put(settings, 0x234, 1u);
        byte[] actual = AiDifficulty.ApplyAiDifficulty(settings, AiDifficultyLevel.Easy);
        // 0 이하·비유한 주기는 그대로 두고 1은 2/3 내림의 하한 1이다
        Assert.Equal(0.0f, GetFloat(actual, 0x220));
        Assert.Equal(float.NaN, GetFloat(actual, 0x224));
        Assert.Equal(8.0f, GetFloat(actual, 0x228));
        Assert.Equal(1, BinaryPrimitives.ReadInt32LittleEndian(actual.AsSpan(0x234, 4)));
        byte[] empty = Settings();
        Assert.Equal(1, BinaryPrimitives.ReadInt32LittleEndian(AiDifficulty.ApplyAiDifficulty(empty, AiDifficultyLevel.Easy).AsSpan(0x234, 4)));
    }

    /// <summary>어려움은 주기와 채취 유닛 수를 바꾸지 않는다.</summary>
    [Fact]
    public void ApplyHardKeepsCyclesAndCollectors()
    {
        byte[] settings = Settings();
        PutFloat(settings, 0x220, 10.0f);
        Put(settings, 0x234, 5u);
        byte[] actual = AiDifficulty.ApplyAiDifficulty(settings, AiDifficultyLevel.Hard);
        Assert.Equal(10.0f, GetFloat(actual, 0x220));
        Assert.Equal(5, BinaryPrimitives.ReadInt32LittleEndian(actual.AsSpan(0x234, 4)));
    }

    /// <summary>아주 어려움은 주기를 절반으로 하고 채취 유닛 수는 그대로 둔다.</summary>
    [Fact]
    public void ApplyVeryHardHalvesCyclesKeepsCollectors()
    {
        byte[] settings = Settings();
        PutFloat(settings, 0x220, 10.0f); Put(settings, 0x234, 5u);
        byte[] actual = AiDifficulty.ApplyAiDifficulty(settings, AiDifficultyLevel.VeryHard);
        Assert.Equal(5.0f, GetFloat(actual, 0x220));
        Assert.Equal(5, BinaryPrimitives.ReadInt32LittleEndian(actual.AsSpan(0x234, 4)));
    }

    /// <summary>어려움·아주 어려움의 적 시작 자금·채취 수 가산과 상한·음수 보존을 검사한다.</summary>
    [Fact]
    public void AddsEnemyBonusesAtHighDifficulties()
    {
        // 난이도별로 적의 시작 자금과 채취 유닛 수 가산을 확인한다.
        foreach (var (level, money, collectors) in new[] { (AiDifficultyLevel.Easy, 100, 5), (AiDifficultyLevel.Normal, 100, 5),
            (AiDifficultyLevel.Hard, 1100, 6), (AiDifficultyLevel.VeryHard, 2100, 7) })
        {
            byte[] settings = Settings();
            Put(settings, 0x22c, 100u); Put(settings, 0x234, 5u);
            AiDifficulty.AddEnemyDifficultyStartMoney(settings, level); AiDifficulty.AddEnemyDifficultyCollector(settings, level);
            Assert.Equal(money, BinaryPrimitives.ReadInt32LittleEndian(settings.AsSpan(0x22c, 4)));
            Assert.Equal(collectors, BinaryPrimitives.ReadInt32LittleEndian(settings.AsSpan(0x234, 4)));
        }
        byte[] edge = Settings();
        Put(edge, 0x22c, int.MaxValue); Put(edge, 0x234, unchecked((uint)-1));
        AiDifficulty.AddEnemyDifficultyStartMoney(edge, AiDifficultyLevel.VeryHard); AiDifficulty.AddEnemyDifficultyCollector(edge, AiDifficultyLevel.Hard);
        Assert.Equal(int.MaxValue, BinaryPrimitives.ReadInt32LittleEndian(edge.AsSpan(0x22c, 4)));
        Assert.Equal(-1, BinaryPrimitives.ReadInt32LittleEndian(edge.AsSpan(0x234, 4)));
        Put(edge, 0x234, int.MaxValue - 1);
        AiDifficulty.AddEnemyDifficultyCollector(edge, AiDifficultyLevel.VeryHard);
        Assert.Equal(int.MaxValue, BinaryPrimitives.ReadInt32LittleEndian(edge.AsSpan(0x234, 4)));
    }

    /// <summary>동맹의 시작 자금은 쉬움 +1000, 아주 쉬움 +2000만 늘고 채취 수는 그대로이며 상한을 넘지 않는다.</summary>
    /// <remarks>2026-12-27 AGENTS.md 11차 변경으로 2.487에서 추가했다.</remarks>
    [Fact]
    public void AddsFriendlyMoneyAtLowDifficulties()
    {
        // 난이도별로 아군의 시작 자금 가산을 확인한다.
        foreach (var (level, bonus) in new[] { (AiDifficultyLevel.VeryEasy, 2000), (AiDifficultyLevel.Easy, 1000),
            (AiDifficultyLevel.Normal, 0), (AiDifficultyLevel.Hard, 0), (AiDifficultyLevel.VeryHard, 0) })
        {
            byte[] settings = Settings();
            Put(settings, 0x22c, 100u); Put(settings, 0x234, 5u);
            Assert.Equal(bonus, AiDifficulty.FriendlyStartBonus(level));
            AiDifficulty.AddAllyDifficultyStartMoney(settings, level);
            Assert.Equal(100 + bonus, BinaryPrimitives.ReadInt32LittleEndian(settings.AsSpan(0x22c, 4)));
            Assert.Equal(5, BinaryPrimitives.ReadInt32LittleEndian(settings.AsSpan(0x234, 4)));
        }

        byte[] edge = Settings();
        Put(edge, 0x22c, int.MaxValue);
        AiDifficulty.AddAllyDifficultyStartMoney(edge, AiDifficultyLevel.VeryEasy);
        Assert.Equal(int.MaxValue, BinaryPrimitives.ReadInt32LittleEndian(edge.AsSpan(0x22c, 4)));
    }

    /// <summary>기본 간헐천 3000만 미션 난이도에 맞추고 다른 값과 비미션은 유지한다.</summary>
    [Fact]
    public void GeyserCapacityAdjustsOnlyMissionDefault()
    {
        Assert.Equal(4000, AiDifficulty.DifficultyGeyserCapacity(3000, AiDifficultyLevel.VeryEasy, true));
        Assert.Equal(3000, AiDifficulty.DifficultyGeyserCapacity(3000, AiDifficultyLevel.Easy, true));
        Assert.Equal(3000, AiDifficulty.DifficultyGeyserCapacity(3000, AiDifficultyLevel.Normal, true));
        Assert.Equal(2000, AiDifficulty.DifficultyGeyserCapacity(3000, AiDifficultyLevel.Hard, true));
        Assert.Equal(2000, AiDifficulty.DifficultyGeyserCapacity(3000, AiDifficultyLevel.VeryHard, true));
        Assert.Equal(4000, AiDifficulty.DifficultyGeyserCapacity(4000, AiDifficultyLevel.VeryHard, true));
        Assert.Equal(3000, AiDifficulty.DifficultyGeyserCapacity(3000, AiDifficultyLevel.VeryEasy, false));
    }

    /// <summary>해금 판정·잠금 대체·결과 누적과 네트워크 없는 설정값 보존을 검사한다.</summary>
    [Fact]
    public void UnlocksAndAvailabilityFollowOfficialCampaignResults()
    {
        DifficultyUnlocks locked = DifficultyUnlocks.Locked;
        Assert.Equal(AiDifficultyLevel.Normal, AiDifficulty.AvailableDifficulty(AiDifficultyLevel.VeryEasy, locked));
        Assert.Equal(AiDifficultyLevel.Normal, AiDifficulty.AvailableDifficulty(AiDifficultyLevel.VeryHard, locked));
        Assert.Equal(2u, AiDifficulty.AvailableDifficultyValue(4u, locked));
        Assert.Equal(5u, AiDifficulty.AvailableDifficultyValue(5u, new(true, true)));
        Assert.Equal(0u, AiDifficulty.AvailableDifficultyValue(0u, locked));
        Assert.Equal(new DifficultyUnlocks(true, false), AiDifficulty.UpdateDifficultyUnlocks(locked, "TheWarBegins", AiDifficultyLevel.Normal, DifficultyMissionResult.Defeat, true));
        Assert.Equal(new DifficultyUnlocks(true, false), AiDifficulty.UpdateDifficultyUnlocks(locked, "MasterOfWhirligigs", AiDifficultyLevel.Easy, DifficultyMissionResult.Defeat, true));
        Assert.Equal(new DifficultyUnlocks(true, false), AiDifficulty.UpdateDifficultyUnlocks(locked, "SaveTheIsland", AiDifficultyLevel.Normal, DifficultyMissionResult.Defeat, true));
        Assert.Equal(locked, AiDifficulty.UpdateDifficultyUnlocks(locked, "TheWarBegins", AiDifficultyLevel.Hard, DifficultyMissionResult.Defeat, true));
        Assert.Equal(locked, AiDifficulty.UpdateDifficultyUnlocks(locked, "TheWarBegins", AiDifficultyLevel.Normal, DifficultyMissionResult.Victory, true));
        Assert.Equal(locked, AiDifficulty.UpdateDifficultyUnlocks(locked, "TheWarBegins", AiDifficultyLevel.Normal, DifficultyMissionResult.Defeat, false));
        Assert.Equal(new DifficultyUnlocks(false, true), AiDifficulty.UpdateDifficultyUnlocks(locked, "FinalConfrontation", AiDifficultyLevel.Normal, DifficultyMissionResult.Victory, true));
        Assert.Equal(new DifficultyUnlocks(false, true), AiDifficulty.UpdateDifficultyUnlocks(locked, "FinalConfrontation", AiDifficultyLevel.Hard, DifficultyMissionResult.Victory, true));
        Assert.Equal(locked, AiDifficulty.UpdateDifficultyUnlocks(locked, "FinalConfrontation", AiDifficultyLevel.VeryHard, DifficultyMissionResult.Victory, true));
        Assert.Equal(locked, AiDifficulty.UpdateDifficultyUnlocks(locked, "FinalConfrontation", AiDifficultyLevel.Normal, DifficultyMissionResult.Defeat, true));
    }

    /// <summary>600바이트가 아니면 두 계산 모두 거부한다.</summary>
    [Fact]
    public void WrongSizeSettingsAreRejected()
    {
        Assert.Throws<ArgumentException>(() => AiDifficulty.ApplyAiDifficulty(new byte[599], AiDifficultyLevel.Easy));
        Assert.Throws<ArgumentException>(() => AiDifficulty.SanitizeAiForcedEnemy(new byte[599], 1));
    }

    /// <summary>범위 밖·자기 자신 강제 적은 0으로 정리하고 정상·자동 선택은 그대로 둔다.</summary>
    /// <param name="forced">설정의 강제 적이다.</param><param name="owner">소유자다.</param><param name="changed">바뀌는지 여부다.</param>
    [Theory]
    [InlineData(0u, 1u, false)]
    [InlineData(3u, 1u, false)]
    [InlineData(9u, 1u, true)]
    [InlineData(1u, 1u, true)]
    public void SanitizeAiForcedEnemyCases(uint forced, uint owner, bool changed)
    {
        byte[] settings = Settings();
        Put(settings, 0x240, forced);
        byte[] actual = AiDifficulty.SanitizeAiForcedEnemy(settings, owner);
        // 입력은 바뀌지 않는다
        Assert.Equal(forced, BinaryPrimitives.ReadUInt32LittleEndian(settings.AsSpan(0x240, 4)));
        if (!changed)
        {
            Assert.Empty(actual);
            return;
        }
        Assert.Equal(600, actual.Length);
        Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(actual.AsSpan(0x240, 4)));
    }

    /// <summary>생성 테스트용 Player 참여 모듈을 만든다.</summary>
    /// <returns>빈 참여 모듈이다.</returns>
    private static PlayerParticipation Players()
    {
        byte[] raw = new byte[PlayerParticipation.PlayerCount * PlayerParticipation.PlayerStride];
        return new PlayerParticipation(raw, new uint[81], new byte[9], new PlayerParticipationState(), new PlayerParticipationHooks());
    }

    /// <summary>생성은 입력이 아니라 난이도 복사본을 생성자·초기 갱신에 넘긴다.</summary>
    [Fact]
    public void CreateAppliesDifficultyCopyWithoutChangingInput()
    {
        byte[] settings = Settings();
        PutFloat(settings, 0x220, 8.0f);
        Put(settings, 0x234, 4u);
        byte[]? built = null;
        byte[]? updated = null;
        var hooks = new AiCreateHooks
        {
            Construct = (_, body, _) => { built = body.ToArray(); return 77u; },
            InitialUpdate = (_, body) => { updated = body.ToArray(); },
            Difficulty = (_, _) => 1u,
        };
        var create = new RawAiCreate(OriginalEdition.Patch1078, Players(), hooks);
        Assert.Equal(77u, create.Create(1, settings));
        Assert.NotNull(built);
        Assert.NotNull(updated);
        // 생성자와 초기 갱신은 같은 쉬움(2배·2/3) 복사본을 받는다
        Assert.Equal(16.0f, GetFloat(built, 0x220));
        Assert.Equal(2, BinaryPrimitives.ReadInt32LittleEndian(built.AsSpan(0x234, 4)));
        Assert.Equal(built, updated);
        // 입력 설정은 바뀌지 않는다
        Assert.Equal(8.0f, GetFloat(settings, 0x220));
        Assert.Equal(4, BinaryPrimitives.ReadInt32LittleEndian(settings.AsSpan(0x234, 4)));
    }

    /// <summary>보통·장치 없음이면 입력을 그대로 넘긴다.</summary>
    [Fact]
    public void CreateKeepsInputForNormalOrMissingDifficulty()
    {
        // 난이도가 없거나 보통으로 처리되는 값(null, 0, 2)이면 입력이 그대로인지 확인한다.
        foreach (uint? value in new uint?[] { null, 0u, 2u })
        {
            byte[] settings = Settings();
            PutFloat(settings, 0x220, 8.0f);
            byte[]? built = null;
            AiCreateHooks hooks = value is null
                ? new AiCreateHooks
                {
                    Construct = (_, body, _) => { built = body.ToArray(); return 78u; },
                    InitialUpdate = (_, _) => { },
                }
                : new AiCreateHooks
                {
                    Construct = (_, body, _) => { built = body.ToArray(); return 78u; },
                    InitialUpdate = (_, _) => { },
                    Difficulty = (_, _) => value.Value,
                };
            var create = new RawAiCreate(OriginalEdition.Patch1078, Players(), hooks);
            Assert.Equal(78u, create.Create(1, settings));
            Assert.NotNull(built);
            Assert.Equal(8.0f, GetFloat(built, 0x220));
        }
    }

    /// <summary>잘못된 강제 적은 생성 전에 0으로 정리된다.</summary>
    [Fact]
    public void CreateSanitizesInvalidForcedEnemy()
    {
        byte[] settings = Settings();
        Put(settings, 0x240, 9u);
        byte[]? built = null;
        var hooks = new AiCreateHooks
        {
            Construct = (_, body, _) => { built = body.ToArray(); return 79u; },
            InitialUpdate = (_, _) => { },
        };
        var create = new RawAiCreate(OriginalEdition.Patch1078, Players(), hooks);
        Assert.Equal(79u, create.Create(1, settings));
        Assert.NotNull(built);
        Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(built.AsSpan(0x240, 4)));
        Assert.Equal(9u, BinaryPrimitives.ReadUInt32LittleEndian(settings.AsSpan(0x240, 4)));
    }
}
