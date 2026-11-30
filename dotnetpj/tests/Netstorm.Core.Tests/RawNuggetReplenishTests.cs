using Netstorm.Core.Original;
using Netstorm.Tests;
using static Netstorm.Core.Tests.GeyserBoundsFixtureSupport;

// 원문372입력의 권한/모드·실제 Canon 범위와 진단 뒤 현재 상태를 대조한다.
namespace Netstorm.Core.Tests;

/// <summary>기대 사각형은 계산하지 않고 같은 현재 지도/프레임과 명시 효과만 준비한다.</summary>
public sealed class RawNuggetReplenishTests
{
    /// <summary>내부 진입 표식R/O/C만 제외하고 실제 진단/배치 관측은 보존한다.</summary>
    private static string Effects(string text) { string[] values = text.Split(';').Where(part => part is not ("R" or "O" or "C" or "-")).ToArray(); return values.Length == 0 ? "-" : string.Join(';', values); }
    /// <summary>원문372입력의 전체 효과·현재 전역과 두 정밀도의 동일 관측을 대조한다.</summary>
    [Fact]
    public void Original372InputsMatchActualCanonAndCurrentStateAfterDiagnostics()
    {
        var pool = new RawSidPool(32768); int count = 0;
        // 출력에서 범위를 재계산하지 않고 각 독립11DWORD 입력을 실제 본체에 전달한다.
        foreach (string[] row in X86Fixture.Read("nugget-replenish"))
        {
            Assert.Equal(5, row.Length); uint[] input = row[0].Split(',').Select(X86Fixture.UInt).ToArray(); Assert.Equal(11, input.Length); bool boss = input[0] != 0, single = input[1] != 0, fort = input[2] != 0, changed = false; uint editor = input[3], piece = 107; int span = unchecked((int)input[4]);
            var map = new ChunkMap(); OriginalTypeRecord[] types = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray(); (int X, int Y)[] feet = [(1, 1), (2, 3), (0, 1), (-1, 2)]; var foot = feet[input[7]]; RiftTypeFrames[] frames = Frames(types, foot.X, foot.Y, input[8] != 0); byte[] players = new byte[1620]; uint[] directions = [0, 4, 0, 6, 2, 7, 3, 5, 1]; List<string> trace = [];
            // 같은 기본 지도 전체를 stale record 입력으로 초기화한다.
            for (int x = 0; x < 16; x++)
            {
                // 실제 지역 검색은 모듈의 y행/x열 순서를 사용한다.
                for (int y = 0; y < 16; y++) { map.At(x, y).Island = 127; map.At(x, y).Record = [31, 41, 59, 26, 53, 58]; }
            }
            if (input[9] != 2) { map.At(2, 3).Island = 0; map.At(2, 3).Record = [unchecked((byte)(input[5] | (input[6] << 6))), 0xa5, 0x32, 17, 29, 41]; }
            if (input[9] == 1) { map.At(3, 0).Island = 0; map.At(3, 0).Record = [unchecked((byte)(((input[5] + 7) & 63) | (input[6] << 6))), 0xa5, 0xff, 17, 29, 41]; }
            var bounds = new RawPlayerGeyserBounds(pool, map, types, frames, players, new() { Battle = () => true, Mission = () => true, Metamap = () => false, MapSize = () => 0, PuzzlePieceType = () => piece, PlayerDirections = () => directions }, kind =>
            {
                Assert.Equal(PlayerGeyserBoundsAssertion.MissingFrame, kind); trace.Add("A:299"); if (changed) return; changed = true;
                if (input[10] == 6) span = 0x8000000; else if (input[10] == 7) { types[107].FootX = 2; types[107].FootY = 3; piece = 108; }
            });
            var body = new RawNuggetReplenish(bounds, new() { Boss = () => boss, Single = () => single, Fort = () => fort, Editor = () => editor, ArchipelagoSpan = () => span }, new()
            {
                Assertion = line => { Assert.Equal(0x246u, line); trace.Add("A:" + line); if (input[10] == 0) return; boss = true; if (input[10] == 2) single = true; else if (input[10] == 3) fort = true; else if (input[10] == 4) editor = 1; else if (input[10] == 5) span = int.MaxValue; },
                Place = (area, quantity) => trace.Add("P:" + string.Join(':', new uint[] { BitConverter.SingleToUInt32Bits(area.Left), BitConverter.SingleToUInt32Bits(area.Top), BitConverter.SingleToUInt32Bits(area.Right), BitConverter.SingleToUInt32Bits(area.Bottom), quantity })),
            });
            body.Run(); Assert.Equal(Effects(row[1]), trace.Count == 0 ? "-" : string.Join(';', trace)); Assert.Equal(row[2], Words(boss ? 1u : 0, single ? 1u : 0, fort ? 1u : 0, editor, unchecked((uint)span), piece, unchecked((uint)types[107].FootX), unchecked((uint)types[107].FootY))); Assert.Equal(row[1], row[3]); Assert.Equal(row[2], row[4]); count++;
        }
        Assert.Equal(372, count);
    }
    /// <summary>단락 모드에서는 Player/Bounds/배치를 생성하지 않고 선택된 누락 효과만 거부한다.</summary>
    [Fact]
    public void CurrentModeGatesNeverDemandUnselectedBoundsOrPlacement()
    {
        bool boss = true, single = true, fort = false; uint editor = 0; int reads = 0;
        var state = new NuggetReplenishState { Boss = () => boss, Single = () => single, Fort = () => fort, Editor = () => editor, ArchipelagoSpan = () => 1 };
        var body = new RawNuggetReplenish(() => { reads++; throw new InvalidOperationException("실제 Bounds 선택"); }, state, new()); body.Run(); single = false; fort = true; body.Run(); fort = false; editor = 1; body.Run(); Assert.Equal(0, reads); editor = 0; boss = false; Assert.Throws<InvalidOperationException>(body.Run); Assert.Equal(0, reads); boss = true; Assert.Throws<InvalidOperationException>(body.Run); Assert.Equal(1, reads);
    }
}
