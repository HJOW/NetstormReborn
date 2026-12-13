using Netstorm.Client.Input;

namespace Netstorm.Client.Tests; // 보호 원본에서 독립 관측한 정지 효과를 대조한다.

/// <summary>원본 게임 메뉴 정지 명령의 모드·시계·효과 순서를 검사한다.</summary>
public sealed class GameMenuPauseTests
{
    /// <summary>원본 610행 중 선행 소비·중단·중간 변경이 없는 정지 46행을 대조한다.</summary>
    [Fact]
    public void PauseMatchesIndependentNativeRows()
    {
        int count = 0;
        // 독립 관측 행은 입력 전 전역과 출력 효과·최종 정지 깊이를 따로 사용한다.
        foreach (string line in File.ReadLines(Path.Combine(AppContext.BaseDirectory, "X86", "game-menu-actions-x86.tsv")))
        {
            if (line.Length == 0 || line[0] == '#') continue;
            string[] row = line.Split('\t'); uint code = uint.Parse(row[1].Split(':')[0]);
            if ((code & 0x03ffffffu) != 0x020000cfu || row[2] != "0" || row[3] != "0" || row[8] != "-" || row[9] != "-") continue;
            uint[] values = row[4].Split(':').Select(uint.Parse).ToArray(); uint depth = values[8];
            var trace = new List<string>();
            var hooks = new GameMenuPauseHooks
            {
                Mission = () => values[3], Editor = () => values[0],
                Paused = () => { trace.Add("paused:" + depth); return unchecked((int)depth) > 0; },
                Status = enabled => trace.Add("status:11:0:" + (enabled ? "1" : "0") + ":0:"),
                CancelCursor = () => trace.Add("cancel"),
                PauseClock = () => { depth = unchecked(depth + 1); trace.Add("pause"); },
                ResumeClock = () => { if (depth != 0) depth--; trace.Add("resume"); },
                MuteSound = () => trace.Add("mute"), ResumeSound = () => trace.Add("unmute")
            };
            Assert.True(GameMenuPause.Dispatch(new InputEvent(code, 0, 0), hooks));
            Assert.Equal(row[17], trace.Count == 0 ? "-" : string.Join(';', trace));
            Assert.Equal(uint.Parse(row[12].Split(':')[8]), depth); count++;
        }
        Assert.Equal(46, count);
    }

    /// <summary>다른 명령은 소비하지 않고 정지 뗌은 효과 장치 없이 소비한다.</summary>
    [Fact]
    public void OtherCommandAndReleaseDoNotRequireDevices()
    {
        var hooks = new GameMenuPauseHooks();
        Assert.False(GameMenuPause.Dispatch(new InputEvent(0x020000f0, 0, 0), hooks));
        Assert.True(GameMenuPause.Dispatch(new InputEvent(0x820000cf, 0, 0), hooks));
        Assert.Throws<InvalidOperationException>(() => GameMenuPause.Dispatch(new InputEvent(0x020000cf, 0, 0), hooks));
    }
}
