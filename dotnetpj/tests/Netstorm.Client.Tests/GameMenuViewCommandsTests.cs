using Netstorm.Client.Input;

namespace Netstorm.Client.Tests; // 보호 원본의 독립 보기 명령 관측을 비교한다.

/// <summary>고향·사제 보기의 원본 관문과 현재 Player 조회를 검사한다.</summary>
public sealed class GameMenuViewCommandsTests
{
    /// <summary>원본 610행 중 선행 소비·중단·중간 변경이 없는 보기 48행을 대조한다.</summary>
    [Fact]
    public void ViewCommandsMatchIndependentNativeRows()
    {
        int count = 0;
        // 독립 입력 전역과 장치 물리를 사용하고 기대 효과는 출력열에서만 읽는다.
        foreach (string line in File.ReadLines(Path.Combine(AppContext.BaseDirectory, "X86", "game-menu-actions-x86.tsv")))
        {
            if (line.Length == 0 || line[0] == '#') continue;
            string[] row = line.Split('\t'); string[] input = row[1].Split(':'); uint code = uint.Parse(input[0]);
            uint command = code & 0x03ffffffu;
            if (command is not (0x020000aeu or 0x020000b8u) || row[2] != "0" || row[3] != "0" || row[8] != "-" || row[9] != "-") continue;
            uint[] globals = row[4].Split(':').Select(uint.Parse).ToArray(); byte[] devices = Convert.FromHexString(row[5]);
            var trace = new List<string>();
            var hooks = new GameMenuViewHooks
            {
                PlayerKnown = () => globals[4], Challenge = () => globals[2], LocalOwner = () => globals[5],
                Player = owner =>
                {
                    uint address = unchecked(globals[12] + owner * 180u);
                    if (address == 0) return ReadOnlyMemory<byte>.Empty;
                    int offset = checked((int)(address - 0x01010000u)); return devices.AsMemory(offset);
                },
                Assertion = lineNumber => trace.Add("assert:" + lineNumber), CenterObject = sid => trace.Add("center:" + sid),
                ViewPriest = owner => trace.Add("priest:" + owner)
            };
            Assert.True(GameMenuViewCommands.Dispatch(new InputEvent(code, unchecked((int)uint.Parse(input[1])), unchecked((int)uint.Parse(input[2]))), hooks));
            Assert.Equal(row[17], trace.Count == 0 ? "-" : string.Join(';', trace)); count++;
        }
        Assert.Equal(48, count);
    }

    /// <summary>비대상과 뗌은 현재 Player·카메라 장치를 요구하지 않는다.</summary>
    [Fact]
    public void OtherCommandAndReleaseDoNotRequireDevices()
    {
        var hooks = new GameMenuViewHooks();
        Assert.False(GameMenuViewCommands.Dispatch(new InputEvent(0x02000094u, 0, 0), hooks));
        Assert.True(GameMenuViewCommands.Dispatch(new InputEvent(0x820000aeu, 0, 0), hooks));
        Assert.Throws<InvalidOperationException>(() => GameMenuViewCommands.Dispatch(new InputEvent(0x020000aeu, 0, 0), hooks));
    }
}
