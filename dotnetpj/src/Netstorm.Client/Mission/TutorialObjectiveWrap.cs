using Netstorm.Core.Original;

namespace Netstorm.Client.Mission; // 현재 글꼴 폭으로 튜토리얼 목표의 원문 표시 바이트를 나눈다.

/// <summary>확장 문자 시퀀스와 단어 경계를 보존하는 목표 줄바꿈이다.</summary>
public static class TutorialObjectiveWrap
{
    /// <summary>지정 폭을 기준으로 완전한 표시 문자 단위의 줄을 만든다.</summary>
    /// <param name="bytes">현재 번역 결과의 원본 표시 바이트다.</param>
    /// <param name="width">실제 지도와 글꼴을 기준으로 정한 최대 폭이다.</param>
    /// <param name="measure">같은 실제 글꼴로 후보 줄의 폭을 측정한다.</param>
    public static IReadOnlyList<byte[]> Wrap(byte[] bytes, int width, Func<byte[], int> measure)
    {
        ArgumentNullException.ThrowIfNull(bytes); ArgumentNullException.ThrowIfNull(measure);
        if (width <= 0) throw new ArgumentOutOfRangeException(nameof(width));
        var lines = new List<byte[]>(); int begin = 0;
        // 각 반복은 적어도 한 완전한 표시 문자 또는 개행을 소비한다.
        while (begin < bytes.Length)
        {
            // 줄 앞의 공백을 건너뛴다.
            while (begin < bytes.Length && bytes[begin] == (byte)' ') begin++;
            if (begin == bytes.Length) break;
            int end = begin, lastSpace = -1;
            // 폭을 초과하기 전까지 각 완전 문자 단위의 실제 글꼴 폭을 측정한다.
            while (end < bytes.Length && bytes[end] != (byte)'\n')
            {
                int next = end + (ExtendedText.DecodeExtendedSequence(bytes, end).HasValue ? ExtendedText.ExtendedTextLength : 1);
                if (measure(bytes[begin..next]) > width && end > begin) break;
                if (bytes[end] == (byte)' ') lastSpace = end;
                end = next;
            }
            bool overflow = end < bytes.Length && bytes[end] != (byte)'\n';
            int cut = overflow && bytes[end] != (byte)' ' && lastSpace > begin ? lastSpace : end;
            int lineEnd = cut;
            // 줄 끝의 공백은 정렬 폭과 표시 결과에 포함하지 않는다.
            while (lineEnd > begin && bytes[lineEnd - 1] == (byte)' ') lineEnd--;
            if (lineEnd > begin) lines.Add(bytes[begin..lineEnd]);
            begin = cut;
            if (begin < bytes.Length && (bytes[begin] == (byte)' ' || bytes[begin] == (byte)'\n')) begin++;
        }
        return lines;
    }
}
