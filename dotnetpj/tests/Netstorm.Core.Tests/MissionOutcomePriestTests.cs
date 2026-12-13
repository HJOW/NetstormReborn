using System.Globalization;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;
using Netstorm.Tests;

namespace Netstorm.Core.Tests; // 원본 사제 조건의 각 상태와 범위 진단을 확인한다.

/// <summary>두 판본의 사제 사망·포획 조건을 독립 관측과 비교한다.</summary>
public sealed class MissionOutcomePriestTests
{
    /// <summary>두 원본의 320행에서 상태·반환 및 패치판 진단을 그대로 비교한다.</summary>
    [Fact]
    public void PriestConditionsMatchBothOriginalExecutables()
    {
        var rows = X86Fixture.Read("missionoutcome").Where(row => row[1] is "Dead" or "Captured").ToArray();
        Assert.Equal(320, rows.Length);
        // 각 행의 상태는 원본 관측에 명시된 Player·사제 저장소다.
        foreach (string[] row in rows)
        {
            uint[] flags = row[9].Split(',').Select(value => uint.Parse(value, CultureInfo.InvariantCulture)).ToArray();
            uint[] states = row[11].Split(',').Select(value => uint.Parse(value, CultureInfo.InvariantCulture)).ToArray();
            var trace = new List<string>();
            string snapshot = $"{row[2]},{row[3]},{row[4]}/{row[9]}/{row[10]}/{row[11]}/{row[13]}";
            var hooks = new MissionOutcomePriestHooks
            {
                PlayerFlags = player => checked((byte)flags[player]), OwnerState = player => states[player],
                InvalidPlayerAssert = player => trace.Add($"assert:{player}#{snapshot}")
            };
            OriginalEdition edition = row[0] == "originals" ? OriginalEdition.Patch1078 : OriginalEdition.Cd1072;
            uint player = X86Fixture.UInt(row[8]);
            bool result = row[1] == "Dead" ? MissionOutcomePriest.Dead(edition, player, hooks) : MissionOutcomePriest.Captured(edition, player, hooks);
            Assert.Equal(X86Fixture.UInt(row[18]) != 0, result); Assert.Equal(row[16], snapshot); Assert.Equal(row[17], string.Join('|', trace));
        }
    }
}
