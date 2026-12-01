using Netstorm.Core.Original;
using Netstorm.Tests;

// 기존 x86 접근점 관찰의 좌표 비트·사각형·Graph와 진단 순서를 비교한다.
namespace Netstorm.Core.Tests;

/// <summary>원본 기대값을 계산 입력으로 사용하지 않는 접근점 재생이다.</summary>
public sealed class RawBoardApproachTests
{
    /// <summary>단정도 비트를 부호 없는 원문 DWORD로 보존한다.</summary>
    private static uint Bits(float value) => BitConverter.SingleToUInt32Bits(value);
    /// <summary>원문 float 배열을 십진 DWORD 목록으로 직렬화한다.</summary>
    private static string BitList(IEnumerable<float> values) => string.Join(',', values.Select(Bits));
    /// <summary>fixture 입력의 부호 없는 DWORD 목록을 읽는다.</summary>
    private static uint[] Words(string value) => value.Split(',').Select(X86Fixture.UInt).ToArray();

    /// <summary>두 정밀도에서 같은 원문 696입력의 모든 Graph 호출과 결과를 대조한다.</summary>
    [Fact]
    public void OriginalApproachInputsMatchEveryGraphAndRectangle()
    {
        string[][] rows = X86Fixture.Read("board-approach"); Assert.Equal(696, rows.Length);
        X86Fixture.CheckRows(rows, row =>
        {
            uint[] input = Words(row[0]); float[] rectangle = input.Take(4).Select(BitConverter.UInt32BitsToSingle).ToArray(); float[] original = (float[])rectangle.Clone();
            float x = BitConverter.UInt32BitsToSingle(input[4]), y = BitConverter.UInt32BitsToSingle(input[5]); uint mode = input[7]; int calls = 0; var events = new List<string>();
            var approach = new RawBoardApproach((px, py) =>
            {
                uint xb = Bits(px), yb = Bits(py); uint value = mode switch
                {
                    0 => 1, 1 => xb == input[4] && yb == input[5] ? 1u : 2u,
                    2 => ((int)px + (int)py) % 3 == 0 ? 1u : 2u, 3 => calls == 0 || calls % 5 == 0 ? 1u : 2u,
                    4 => 254, _ => (xb == input[4] && yb == input[5]) || ((int)px == (int)original[0] && (int)py == (int)original[3]) ? 1u : 2u,
                };
                events.Add($"G:{xb}:{yb}:{value}"); calls++; return value;
            }, () => events.Add("A:565"));
            ConstructionNoticePoint point = approach.Find(rectangle, x, y, input[6], new(input[8] != 0));
            return BitList(rectangle) == row[1] && $"{Bits(point.X)},{Bits(point.Y)}" == row[2] && string.Join(';', events) == row[3];
        });
    }

    /// <summary>Graph 효과가 바꾸는 사각형과 전체 checking DWORD를 원문 288입력에서 재조회한다.</summary>
    [Fact]
    public void OriginalCheckingInputsPreserveCurrentMutations()
    {
        string[][] rows = X86Fixture.Read("board-checking-parent"); Assert.Equal(288, rows.Length);
        X86Fixture.CheckRows(rows, row =>
        {
            uint[] input = Words(row[0]); uint checking = input[0], calls = 0, assertions = 0; var events = new List<string>(); float[] rectangle = [20, 20, 24, 24];
            var approach = new RawBoardApproach((x, y) =>
            {
                uint value = calls == 0 || (calls == 1 && input[3] != 0) ? 1u : 2u;
                if (calls == 1 && input[1] != 0)
                {
                    Array.Copy(new float[] { 10, 10, 30, 30 }, rectangle, 4);
                    if (input[1] >= 2) checking = new uint[] { 0, 1, 99, uint.MaxValue }[input[1] - 2];
                    events.Add($"M:{input[1]}:{checking}");
                }
                events.Add($"G:{Bits(x)}:{Bits(y)}:{value}"); calls++; return value;
            }, () =>
            {
                assertions++; events.Add("A:0:565"); if (input[2] == 1) checking = 0;
                if (input[2] == 2) Array.Copy(new float[] { 11, 11, 29, 29 }, rectangle, 4);
            });
            ConstructionNoticePoint point = approach.Find(rectangle, 30, 10, input[4], new RawCheckingFlag(() => checking));
            return BitList(rectangle) == row[1] && $"{Bits(point.X)},{Bits(point.Y)}" == row[2] && checking == X86Fixture.UInt(row[3]) && assertions == X86Fixture.UInt(row[4]) && string.Join(';', events) == row[5];
        });
    }
}
