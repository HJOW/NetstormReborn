using System.Globalization;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;
using Netstorm.Tests;

namespace Netstorm.Core.Tests; // 두 원본 실행 파일에서 관찰한 미션 사건 경계를 검증한다.

/// <summary>미션 사건의 잠금과 안내 효과를 독립 원본 관측과 비교한다.</summary>
public sealed class MissionOutcomeEventTests
{
    /// <summary>두 판본의 사건 64행을 현재 상태와 각 효과 시점의 잠금까지 대조한다.</summary>
    [Fact]
    public void EventMatchesBothOriginalExecutables()
    {
        var rows = X86Fixture.Read("missionoutcome").Where(row => row[1] == "Event").ToArray();
        Assert.Equal(64, rows.Length);
        // 각 관측은 독립된 현재 상태와 잠금을 사용한다.
        foreach (string[] row in rows)
        {
            uint[] latches = row[13].Split(',').Select(value => uint.Parse(value, CultureInfo.InvariantCulture)).ToArray();
            var latch = new UIntBox { Value = latches[40] }; var trace = new List<string>();
            // 실제 콜백 시점의 잠금만 원본과 같은 43칸 표에 반영해 기록한다.
            string Snapshot()
            {
                latches[40] = latch.Value;
                return $"{row[2]},{row[3]},{row[4]}/{row[9]}/{row[10]}/{row[11]}/{string.Join(',', latches)}";
            }
            var hooks = new MissionOutcomeEventHooks
            {
                Demo = () => X86Fixture.UInt(row[3]), TellBlocked = () => X86Fixture.UInt(row[4]),
                Section = name => { trace.Add($"section:{name}#{Snapshot()}"); return X86Fixture.UInt(row[5]) != 0; },
                CloseTransient = () => trace.Add("close#" + Snapshot()), OnSection = () => trace.Add("stop#" + Snapshot())
            };
            bool result = MissionOutcomeEvent.Execute(latch, X86Fixture.UInt(row[8]) != 0, "BadTeamDead", hooks);
            Assert.Equal(X86Fixture.UInt(row[18]) != 0, result);
            Assert.Equal(row[16], Snapshot()); Assert.Equal(row[17], string.Join('|', trace));
        }
    }

    /// <summary>재진입은 바깥 호출의 잠금 확정 전에 가능하며 둘 다 효과 뒤에 확정한다.</summary>
    [Fact]
    public void ReentrantEventCommitsAfterBothCallbacks()
    {
        var latch = new UIntBox(); var trace = new List<string>(); bool nested = false;
        MissionOutcomeEventHooks? hooks = null;
        hooks = new()
        {
            Demo = () => 0, TellBlocked = () => 0,
            Section = _ =>
            {
                trace.Add("section"); Assert.Equal(0u, latch.Value);
                if (!nested) { nested = true; Assert.True(MissionOutcomeEvent.Execute(latch, true, "BadTeamDead", hooks!)); }
                return true;
            },
            CloseTransient = () => trace.Add("close"), OnSection = () => trace.Add("on")
        };
        Assert.True(MissionOutcomeEvent.Execute(latch, true, "BadTeamDead", hooks));
        Assert.Equal(new[] { "section", "section", "close", "on", "close", "on" }, trace);
        Assert.Equal(1u, latch.Value);
    }
}
