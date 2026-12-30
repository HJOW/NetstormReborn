
// 게임 파일을 읽고 해석하는 네임스페이스다. 이 파일에는 IndexRle 형식이 있다.
namespace Netstorm.Assets.Enhanced;

/// <summary>
/// 향상 에셋 묶음의 색 번호 그림 payload 형식이다. 원본 SHP와 같은 행 토큰 RLE를 쓴다.
/// 0 = 행 끝, 1 n = 투명 n칸, 홀수 t = (t>>1)바이트 그대로, 짝수 t = 다음 1바이트를 (t>>1)번 반복.
/// 사용법: <c>byte[] payload = IndexRle.Encode(image);</c> 를 저장하고 <c>IndexRle.Decode(payload, 폭, 높이)</c> 로 되읽는다. (2.385)
/// </summary>
public static class IndexRle
{
    /// <summary>한 토큰이 담을 수 있는 최대 칸 수다. 토큰은 (칸 수 &lt;&lt; 1)이라 127이 한계다.</summary>
    private const int MaxRun = 127;

    /// <summary>투명 토큰 하나가 담을 수 있는 최대 칸 수다. 뒤따르는 1바이트 값이다.</summary>
    private const int MaxSkip = 255;

    /// <summary>색 번호 그림을 payload로 만든다. 같은 그림은 항상 같은 바이트가 된다.</summary>
    public static byte[] Encode(IndexedImage image)
    {
        var output = new List<byte>();
        // 행마다 토큰을 만들고 0으로 끝낸다.
        for (int y = 0; y < image.Height; y++)
        {
            EncodeRow(output, image, y);
            output.Add(0);
        }
        return [.. output];
    }

    /// <summary>한 행을 토큰으로 만든다. 행 끝의 투명 칸은 적지 않는다(해독 기본값이 투명).</summary>
    private static void EncodeRow(List<byte> output, IndexedImage image, int y)
    {
        int rowBase = y * image.Width;
        // 마지막 불투명 칸의 다음 위치까지만 적는다.
        int end = image.Width;
        // 행 끝의 투명 칸을 건너뛰어 마지막 불투명 칸 다음 위치를 찾는다.
        while (end > 0 && !image.Opaque[rowBase + end - 1]) end--;
        int x = 0;
        // 투명 구간·반복 구간·그대로 구간을 차례로 적는다.
        while (x < end)
        {
            if (!image.Opaque[rowBase + x])
            {
                int skip = 1;
                // 이어지는 투명 칸의 길이를 MaxSkip을 넘지 않게 센다.
                while (x + skip < end && !image.Opaque[rowBase + x + skip] && skip < MaxSkip) skip++;
                output.Add(1);
                output.Add((byte)skip);
                x += skip;
                continue;
            }
            int repeat = RepeatLength(image, rowBase, x, end);
            // 세 칸 이상 같으면 반복 토큰이 짧다.
            if (repeat >= 3)
            {
                output.Add((byte)(repeat << 1));
                output.Add(image.Indices[rowBase + x]);
                x += repeat;
                continue;
            }
            int start = x;
            // 다음 투명 칸이나 세 칸 이상의 반복이 나오기 전까지를 그대로 적는다.
            while (x < end && image.Opaque[rowBase + x] && x - start < MaxRun && RepeatLength(image, rowBase, x, end) < 3) x++;
            int count = x - start;
            output.Add((byte)((count << 1) | 1));
            // 그대로 구간의 색 번호를 count개 차례로 출력에 옮긴다.
            for (int k = 0; k < count; k++) output.Add(image.Indices[rowBase + start + k]);
        }
    }

    /// <summary>x부터 같은 색의 불투명 칸이 이어지는 길이(최대 127)를 센다.</summary>
    private static int RepeatLength(IndexedImage image, int rowBase, int x, int end)
    {
        byte value = image.Indices[rowBase + x];
        int length = 1;
        // 같은 색의 불투명 칸이 이어지는 동안 길이를 늘리되 MaxRun과 행 끝에서 멈춘다.
        while (x + length < end && length < MaxRun && image.Opaque[rowBase + x + length] && image.Indices[rowBase + x + length] == value) length++;
        return length;
    }

    /// <summary>payload를 지정한 크기의 그림으로 해독한다. 손상되면 <see cref="InvalidDataException"/> 을 던진다.</summary>
    public static IndexedImage Decode(ReadOnlySpan<byte> payload, int width, int height)
    {
        if (width <= 0 || height <= 0) throw new InvalidDataException("그림 크기가 0 이하입니다.");
        var indices = new byte[checked(width * height)];
        var opaque = new bool[indices.Length];
        int pos = 0;
        // 행 수만큼 토큰을 읽는다.
        for (int y = 0; y < height; y++)
        {
            int x = 0;
            // 행 끝 토큰(0)까지 처리한다.
            while (true)
            {
                byte token = Next(payload, ref pos);
                if (token == 0) break;
                if (token == 1)
                {
                    x += Next(payload, ref pos);
                    continue;
                }
                int count = token >> 1;
                bool literal = (token & 1) != 0;
                if (x + count > width) throw new InvalidDataException("행이 그림 폭을 넘습니다.");
                byte repeated = literal ? (byte)0 : Next(payload, ref pos);
                // count 칸을 채운다.
                for (int k = 0; k < count; k++, x++)
                {
                    indices[y * width + x] = literal ? Next(payload, ref pos) : repeated;
                    opaque[y * width + x] = true;
                }
            }
        }
        if (pos != payload.Length) throw new InvalidDataException("payload 뒤에 남는 바이트가 있습니다.");
        return new IndexedImage(width, height, indices, opaque);
    }

    /// <summary>다음 바이트를 읽고 위치를 옮긴다. 끝을 넘으면 손상으로 본다.</summary>
    private static byte Next(ReadOnlySpan<byte> payload, ref int pos)
    {
        if (pos >= payload.Length) throw new InvalidDataException("payload가 잘렸습니다.");
        return payload[pos++];
    }
}
