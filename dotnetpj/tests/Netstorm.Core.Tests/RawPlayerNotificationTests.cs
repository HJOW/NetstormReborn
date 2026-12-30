using System.Buffers.Binary;
using System.Globalization;
using Netstorm.Core.Original;

// 원본 실행에서 얻은 프레임 끝 알림 자료로 판단·쓰기·호출 순서를 검사한다.
namespace Netstorm.Core.Tests;

/// <summary>원문 490da0 이식의 회귀 시험이다. 2026-12-27 DN 2.484(DN-EXP-F-02)에서 추가했다.</summary>
public sealed class RawPlayerNotificationTests
{
    /// <summary>효과가 적용되기 전에 멈춰 부분 상태를 보는 신호다.</summary>
    private sealed class Stop : Exception;

    /// <summary>저장소에 함께 있는 cpppj 원본 관측 자료를 찾는다.</summary>
    private static string Fixture()
    {
        // 시험 실행 폴더에서 위로 올라가며 저장소를 찾는다.
        for (DirectoryInfo? folder = new(AppContext.BaseDirectory); folder is not null; folder = folder.Parent)
        {
            string path = Path.Combine(folder.FullName, "cpppj", "tests", "fixtures", "player-notices-x86.tsv");
            if (File.Exists(path)) return path;
        }
        throw new FileNotFoundException("player-notices-x86.tsv");
    }

    /// <summary>원본의 118가지 입력에서 9명 전체 기록·owner·호출 순서·중단 시점이 같은지 확인한다.</summary>
    [Fact]
    public void NativePendingResultsMatch()
    {
        // 십진 문자열을 읽어 DWORD로 바꾼다.
        static uint Number(string text) => unchecked((uint)long.Parse(text, CultureInfo.InvariantCulture));
        int cases = 0;
        // 각 행은 새 Player 기록으로 시작하는 독립 입력이다.
        foreach (string line in File.ReadLines(Fixture()))
        {
            string[] f = line.Split('\t'); Assert.Equal(14, f.Length);
            byte[] players = new byte[9 * 180];
            for (int index = 0; index < players.Length; index++) players[index] = unchecked((byte)(index * 37 + 11)); // 이웃 기록 보존까지 보려는 무늬다.
            // 플레이어 버퍼의 지정 오프셋에 DWORD를 쓴다.
            void Store(int offset, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(players.AsSpan(offset), value);
            // 플레이어 버퍼의 지정 오프셋 DWORD를 읽는다.
            uint Load(int offset) => BinaryPrimitives.ReadUInt32LittleEndian(players.AsSpan(offset));
            Store(180 + 0xa0, Number(f[3])); Store(180 + 0x9c, Number(f[4])); players[180 + 0x71] = (byte)Number(f[5]);
            uint owner = 1, events = 0; var trace = new List<string>();
            // 사건을 기록하고 지정한 번째에서 중단 예외를 던진다.
            void Event(string text) { trace.Add(text); if (++events == Number(f[8])) throw new Stop(); }
            // 지정 시점이면 소유자와 기록 값을 바꿔 도중 변경을 흉내 낸다.
            void Mutate(uint point) { if (Number(f[9]) == point) { owner = 2; Store(180 + 0xa0, 125); } }
            bool completed = true;
            try
            {
                RawPlayerNotification.Notify(new()
                {
                    Known = () => Number(f[1]) != 0, Battle = () => Number(f[2]) != 0, Owner = () => owner, NoIslandType = () => 93, NuggetType = () => 154,
                    Players = () => players, Technology = () => { Event("T"); return Number(f[1]) != 0 ? Load((int)owner * 180 + 0x9c) : 0; },
                    Weight = core => { Event("W," + Convert.ToHexStringLower(core.Span)); Mutate(1); return (byte)Number(f[6]); },
                    Contained = (parent, mask, type, index) => { Event($"F,{parent},{mask},{type},{index}"); Mutate(2); return Number(f[7]); },
                    Tell = text => { Event("N," + text); Mutate(3); }, Grant = (type, current) => Event($"G,{type},{current}"), Refresh = () => Event("S"),
                });
            }
            catch (Stop) { completed = false; }
            Assert.True(completed == (f[10] == "1"), f[0]); Assert.True(owner == Number(f[11]), f[0]);
            Assert.True(Convert.ToHexStringLower(players) == f[12], f[0]); Assert.True(string.Join(';', trace) == f[13], f[0]); cases++;
        }
        Assert.Equal(118, cases);
    }
}
