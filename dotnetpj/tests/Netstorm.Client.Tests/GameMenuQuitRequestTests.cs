using Netstorm.Client.Input;

namespace Netstorm.Client.Tests; // 종료 요청의 원본 독립 관측을 비교한다.

/// <summary>원본 종료 요청의 현재 모드·확인·명령 순서를 검사한다.</summary>
public sealed class GameMenuQuitRequestTests
{
    /// <summary>원본 610행 중 선행 소비·중단·변경이 없는 종료 요청 70행을 대조한다.</summary>
    [Fact]
    public void QuitRequestMatchesIndependentNativeRows()
    {
        int count = 0;
        // 기대 효과는 독립 관측의 출력열에서만 읽는다.
        foreach (string line in File.ReadLines(Path.Combine(AppContext.BaseDirectory, "X86", "game-menu-actions-x86.tsv")))
        {
            if (line.Length == 0 || line[0] == '#') continue;
            string[] row = line.Split('\t'); uint code = uint.Parse(row[1].Split(':')[0]);
            if ((code & 0x03ffffffu) != 0x02000094u || row[2] != "0" || row[3] != "0" || row[8] != "-" || row[9] != "-") continue;
            uint[] values = row[4].Split(':').Select(uint.Parse).ToArray(); var trace = new List<string>();
            var hooks = new GameMenuQuitRequestHooks
            {
                Editor = () => values[0], Fort = () => values[1], Challenge = () => values[2],
                Tell = target => trace.Add("tell:" + target), Queue = (command, first, second) => trace.Add($"queue:{command}:{first}:{second}")
            };
            Assert.True(GameMenuQuitRequest.Dispatch(new InputEvent(code, 0, 0), hooks));
            Assert.Equal(row[17], trace.Count == 0 ? "-" : string.Join(';', trace)); count++;
        }
        Assert.Equal(70, count);
    }

    /// <summary>비대상과 뗌은 실제 모드·확인 장치 없이 처리한다.</summary>
    [Fact]
    public void OtherCommandAndReleaseDoNotRequireDevices()
    {
        var hooks = new GameMenuQuitRequestHooks();
        Assert.False(GameMenuQuitRequest.Dispatch(new InputEvent(0x02000095, 0, 0), hooks));
        Assert.True(GameMenuQuitRequest.Dispatch(new InputEvent(0x82000094, 0, 0), hooks));
        Assert.Throws<InvalidOperationException>(() => GameMenuQuitRequest.Dispatch(new InputEvent(0x02000094, 0, 0), hooks));
    }
}
