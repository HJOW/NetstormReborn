using System.Text;
using Netstorm.Client.Mission;
using Netstorm.Core.Original;

namespace Netstorm.Client.Tests; // 목표 문구 줄바꿈의 문자 경계와 실제 폭 계약을 검사한다.

/// <summary>문구를 완전한 표시 문자와 공백 경계에서 나누는지 확인한다.</summary>
public sealed class TutorialObjectiveWrapTests
{
    /// <summary>영문은 단어를 우선하며 긴 단어와 개행도 폭에 맞춘다.</summary>
    [Fact]
    public void WrapUsesWordsAndExplicitLines()
    {
        byte[] text = Encoding.ASCII.GetBytes("  hello world  longword\nnext");
        string[] lines = TutorialObjectiveWrap.Wrap(text, 6, value => value.Length).Select(value => Encoding.ASCII.GetString(value)).ToArray();
        Assert.Equal(new[] { "hello", "world", "longwo", "rd", "next" }, lines);
    }

    /// <summary>확장 한글 한 글자는 네 바이트를 분리하지 않고 같은 글꼴 폭 콜백으로 잰다.</summary>
    [Fact]
    public void WrapKeepsExtendedCharactersWhole()
    {
        byte[] text = ExtendedText.EncodeDisplayText("가나다");
        // 확장 문자는 2픽셀, 다른 바이트는 1픽셀로 글 폭을 잰다.
        int Measure(byte[] value)
        {
            int width = 0;
            // 시험 글꼴은 확장 문자당 두 픽셀이고 원시 바이트당 한 픽셀이다.
            for (int index = 0; index < value.Length; index++)
                if (ExtendedText.DecodeExtendedSequence(value, index).HasValue) { width += 2; index += ExtendedText.ExtendedTextLength - 1; }
                else width++;
            return width;
        }
        IReadOnlyList<byte[]> lines = TutorialObjectiveWrap.Wrap(text, 3, Measure);
        Assert.Equal(new[] { "가", "나", "다" }, lines.Select(value => ExtendedText.DecodeDisplayText(value)));
        Assert.All(lines, line => Assert.Equal(ExtendedText.ExtendedTextLength, line.Length));
        Assert.Equal(text, lines.SelectMany(value => value).ToArray());
        Assert.Throws<ArgumentOutOfRangeException>(() => TutorialObjectiveWrap.Wrap(text, 0, Measure));
    }
}
