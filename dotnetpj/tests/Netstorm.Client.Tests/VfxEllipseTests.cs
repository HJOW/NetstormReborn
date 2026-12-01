using Netstorm.Client.Display;
using Netstorm.Tests;

// 원본 타원과 퇴화 선의 전체 픽셀을 보호 영역까지 대조한다.
namespace Netstorm.Client.Tests;

/// <summary>원본 PE의 실제 화면을 제품 래스터와 비교한다.</summary>
public sealed class VfxEllipseTests
{
    /// <summary>원본270행의 signed 반경·clip·퇴화 선 픽셀을 모두 비교한다.</summary>
    [Fact]
    public void NativePixelsMatchOriginal()
    {
        string[][] rows = X86Fixture.Read("vfx-ellipse"); Assert.Equal(270, rows.Length);
        X86Fixture.CheckRows(rows, row =>
        {
            string[] a = row[0].Split(','); if (a.Length != 9 || row.Length != 2) throw new InvalidDataException("타원 입력 열 오류");
            byte[] expected = Convert.FromHexString(row[1]); if (expected.Length != 64 * 48) throw new InvalidDataException("타원 원본 화면 크기 오류");
            byte[] guarded = Enumerable.Repeat((byte)0x7d, 64 * 48 + 64).ToArray(); Span<byte> pixels = guarded.AsSpan(32, 64 * 48); pixels.Fill(199);
            VfxEllipse.Draw(pixels, 64, 48, new(int.Parse(a[0]), int.Parse(a[1]), int.Parse(a[2]), int.Parse(a[3])), new(int.Parse(a[4]), int.Parse(a[5])), int.Parse(a[6]), int.Parse(a[7]), uint.Parse(a[8]));
            return pixels.SequenceEqual(expected) && guarded.AsSpan(0, 32).ToArray().All(b => b == 0x7d) && guarded.AsSpan(64 * 48 + 32, 32).ToArray().All(b => b == 0x7d);
        });
    }
}
