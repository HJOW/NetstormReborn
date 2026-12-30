using Netstorm.Client;
using Netstorm.Core.Original;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 DifficultyRulesTests 형식이 있다.
namespace Netstorm.Client.Tests;

/// <summary>다섯 단계 난이도의 설정·표시·해금·스커미시 규칙을 검사한다.</summary>
/// <remarks>2026-12-22 2.356에서 CPP1493 이식 검증으로 추가했다.</remarks>
public sealed class DifficultyRulesTests
{
    /// <summary>난이도 Tell은 정확한 한 자리 1~5와 대소문자 무시 접두만 허용한다.</summary>
    [Fact]
    public void ParsesExactDifficultyTargets()
    {
        Assert.Equal(AiDifficultyLevel.Easy, DifficultyRules.ParseDifficultyTarget("Patch1101.SetDifficulty(1)"));
        Assert.Equal(AiDifficultyLevel.Normal, DifficultyRules.ParseDifficultyTarget("patch1101.setdifficulty(2)"));
        Assert.Equal(AiDifficultyLevel.Hard, DifficultyRules.ParseDifficultyTarget("PATCH1101.SETDIFFICULTY(3)"));
        Assert.Equal(AiDifficultyLevel.VeryEasy, DifficultyRules.ParseDifficultyTarget("Patch1101.SetDifficulty(4)"));
        Assert.Equal(AiDifficultyLevel.VeryHard, DifficultyRules.ParseDifficultyTarget("Patch1101.SetDifficulty(5)"));
        // 형식이 어긋난 명령은 난이도로 해석되지 않는지 확인한다.
        foreach (string bad in new[] { "Patch1101.SetDifficulty(0)", "Patch1101.SetDifficulty(6)", "Patch1101.SetDifficulty(01)",
            "Patch1101.SetDifficulty( 1)", "Patch1101.SetDifficulty(1", "Patch1101.SetDifficulty(1)x", "SetDifficulty(1)" })
            Assert.Null(DifficultyRules.ParseDifficultyTarget(bad));
    }

    /// <summary>양끝 단계 표시는 여섯 언어에서 제공하고 나머지는 빈 문자열이다.</summary>
    [Fact]
    public void ExtremeLabelsCoverSixLanguages()
    {
        Assert.Equal("Very Easy", DifficultyRules.ExtremeDifficultyLabel(AiDifficultyLevel.VeryEasy, 0));
        Assert.Equal("Very Hard", DifficultyRules.ExtremeDifficultyLabel(AiDifficultyLevel.VeryHard, 1));
        Assert.Equal("Très facile", DifficultyRules.ExtremeDifficultyLabel(AiDifficultyLevel.VeryEasy, 2));
        Assert.Equal("Très difficile", DifficultyRules.ExtremeDifficultyLabel(AiDifficultyLevel.VeryHard, 2));
        Assert.Equal("Sehr leicht", DifficultyRules.ExtremeDifficultyLabel(AiDifficultyLevel.VeryEasy, 3));
        Assert.Equal("Sehr schwer", DifficultyRules.ExtremeDifficultyLabel(AiDifficultyLevel.VeryHard, 3));
        Assert.Equal("Muy fácil", DifficultyRules.ExtremeDifficultyLabel(AiDifficultyLevel.VeryEasy, 4));
        Assert.Equal("Muy difícil", DifficultyRules.ExtremeDifficultyLabel(AiDifficultyLevel.VeryHard, 4));
        Assert.Equal("とても易しい", DifficultyRules.ExtremeDifficultyLabel(AiDifficultyLevel.VeryEasy, 5));
        Assert.Equal("とても難しい", DifficultyRules.ExtremeDifficultyLabel(AiDifficultyLevel.VeryHard, 5));
        Assert.Equal("아주 쉬움", DifficultyRules.ExtremeDifficultyLabel(AiDifficultyLevel.VeryEasy, 7));
        Assert.Equal("아주 어려움", DifficultyRules.ExtremeDifficultyLabel(AiDifficultyLevel.VeryHard, 7));
        Assert.Equal("", DifficultyRules.ExtremeDifficultyLabel(AiDifficultyLevel.Normal, 7));
        Assert.Equal("", DifficultyRules.ExtremeDifficultyLabel(AiDifficultyLevel.Hard, 0));
    }

    /// <summary>설정의 잠긴 값은 보통으로 해석하고 표시된 공식 결과만 해금 키를 저장한다.</summary>
    [Fact]
    public void ReadsLockedValuesAndRecordsOfficialUnlocks()
    {
        var config = new ConfigInterface(null);
        config.SetInt(AiDifficulty.DifficultyConfigKey, 5);
        Assert.Equal(AiDifficultyLevel.Normal, DifficultyRules.CurrentDifficulty(config));
        Assert.Equal(2u, DifficultyRules.CurrentDifficultyValue(config));
        config.SetInt(AiDifficulty.DifficultyConfigKey, 0);
        Assert.Equal(0, config.GetInt(AiDifficulty.DifficultyConfigKey));
        Assert.Equal(0u, DifficultyRules.CurrentDifficultyValue(config));
        config.SetInt(AiDifficulty.DifficultyConfigKey, 3);
        Assert.Equal(AiDifficultyLevel.Hard, DifficultyRules.CurrentDifficulty(config));

        // 결과 창이 없거나 비공식이면 저장하지 않는다.
        Assert.False(DifficultyRules.RecordMissionResult(config, "FinalConfrontation", 2, "BadTeamDead", false, true));
        Assert.False(DifficultyRules.RecordMissionResult(config, "FinalConfrontation", 2, "BadTeamDead", true, false));
        Assert.Equal(0, config.GetInt(AiDifficulty.VeryHardUnlockedKey));
        Assert.True(DifficultyRules.RecordMissionResult(config, "FinalConfrontation", 2, "BadTeamDead", true, true));
        Assert.Equal(1, config.GetInt(AiDifficulty.VeryHardUnlockedKey));
        Assert.Equal(0, config.GetInt(AiDifficulty.VeryEasyUnlockedKey));
        // 이미 해금된 키는 다시 쓰지 않는다.
        Assert.False(DifficultyRules.RecordMissionResult(config, "FinalConfrontation", 3, "Succeeded", true, true));
        Assert.Equal(1, config.GetInt(AiDifficulty.VeryHardUnlockedKey));
        // 패배 결과의 팀 전멸 섹션도 패배로 본다.
        Assert.True(DifficultyRules.RecordMissionResult(config, "TheWarBegins", 1, "GoodTeamDead", true, true));
        Assert.Equal(1, config.GetInt(AiDifficulty.VeryEasyUnlockedKey));
        Assert.False(DifficultyRules.RecordMissionResult(config, "FinalConfrontation", 5, "BadTeamDead", true, true));
        Assert.Equal(DifficultyMissionResult.Other, DifficultyRules.ClassifyResult("Succeeded"));
        Assert.Equal(DifficultyMissionResult.Other, DifficultyRules.ClassifyResult("DemoBadTeamDead"));
        Assert.Equal(DifficultyMissionResult.Defeat, DifficultyRules.ClassifyResult("Failed"));
        Assert.Equal(DifficultyMissionResult.Victory, DifficultyRules.ClassifyResult("BadTeamDead"));
    }

    /// <summary>스커미시 AI별 난이도는 해금 전 양끝을 숨기고 잠근 선택·Tell을 보통으로 유지한다.</summary>
    [Fact]
    public void SkirmishHidesLockedExtremesAndNormalizesSelection()
    {
        var values = new Dictionary<string, string> { ["skirmishAiCount"] = "1", ["skirmishAi2Diff"] = "4", ["skirmishAi3Diff"] = "5" };
        SkirmishSettings locked = SkirmishSetup.Load(key => values.GetValueOrDefault(key));
        Assert.Equal(AiDifficultyLevel.Normal, locked.Ai[0].Difficulty);
        Assert.Equal(AiDifficultyLevel.Normal, locked.Ai[1].Difficulty);
        string lockedAi = SkirmishSetup.Build(SkirmishSetup.Parse("Patch1101.SkirmishAi(2)"), locked, 0);
        Assert.DoesNotContain("Very Easy", lockedAi); Assert.DoesNotContain("Very Hard", lockedAi);
        Assert.Contains("$Checked=Easy,Tell,Patch1101.SkirmishSet(diff;2;1),0,1", lockedAi);
        Assert.Contains("$Checked=Normal,Tell,Patch1101.SkirmishSet(diff;2;2),1,1", lockedAi);
        Assert.Contains("$Checked=Hard,Tell,Patch1101.SkirmishSet(diff;2;3),0,1", lockedAi);
        // 잠긴 Tell은 소비하지만 선택을 바꾸지 않는다.
        SkirmishSetup.Apply(locked, ["diff", "2", "5"]);
        Assert.Equal(AiDifficultyLevel.Normal, locked.Ai[0].Difficulty);

        values[AiDifficulty.VeryEasyUnlockedKey] = "1"; values[AiDifficulty.VeryHardUnlockedKey] = "1";
        SkirmishSettings unlocked = SkirmishSetup.Load(key => values.GetValueOrDefault(key));
        Assert.Equal(AiDifficultyLevel.VeryEasy, unlocked.Ai[0].Difficulty);
        Assert.Equal(AiDifficultyLevel.VeryHard, unlocked.Ai[1].Difficulty);
        string unlockedAi = SkirmishSetup.Build(SkirmishSetup.Parse("Patch1101.SkirmishAi(2)"), unlocked, 0);
        int veryEasy = unlockedAi.IndexOf("$Checked=Very Easy,Tell,Patch1101.SkirmishSet(diff;2;4),1,1", StringComparison.Ordinal);
        int easy = unlockedAi.IndexOf("$Checked=Easy,Tell,Patch1101.SkirmishSet(diff;2;1),0,1", StringComparison.Ordinal);
        int normal = unlockedAi.IndexOf("$Checked=Normal,Tell,Patch1101.SkirmishSet(diff;2;2),0,1", StringComparison.Ordinal);
        int hard = unlockedAi.IndexOf("$Checked=Hard,Tell,Patch1101.SkirmishSet(diff;2;3),0,1", StringComparison.Ordinal);
        int veryHard = unlockedAi.IndexOf("$Checked=Very Hard,Tell,Patch1101.SkirmishSet(diff;2;5),0,1", StringComparison.Ordinal);
        Assert.True(veryEasy >= 0 && veryEasy < easy && easy < normal && normal < hard && hard < veryHard);
        string korean = SkirmishSetup.Build(SkirmishSetup.Parse("Patch1101.SkirmishAi(2)"), unlocked, 7);
        Assert.Contains("아주 쉬움", korean); Assert.Contains("아주 어려움", korean);
        SkirmishSetup.Apply(unlocked, ["diff", "2", "5"]);
        Assert.Equal(AiDifficultyLevel.VeryHard, unlocked.Ai[0].Difficulty);
    }
}
