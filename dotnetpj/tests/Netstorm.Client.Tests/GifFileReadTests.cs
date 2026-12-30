using System.Buffers.Binary;
using System.Globalization;
using System.Text;
using Netstorm.Client.Display;
using Netstorm.Core.Original;
using Netstorm.Tests;

// 실제 원본56관측의 파일 효과열·부분 입력·치수 출력·예외 소멸을 모두 대조한다.
namespace Netstorm.Client.Tests;

/// <summary>004dae60의 독립 x86 관측과 같은 입력/현재 File/key 수명을 확인한다.</summary>
public sealed class GifFileReadTests
{
    /// <summary>작은 원본 관측과 같은 clear/pixel 반복의 명시 GIF 입력이다. 기대 픽셀은 만들지 않는다.</summary>
    internal static byte[] Input(uint width = 3, uint height = 2, byte color = 3, bool invalid = false)
    {
        var bytes = new List<byte>("GIF89a"u8.ToArray());
        // 실제 리틀엔디언 WORD를 원래 헤더와 descriptor에 넣는다.
        void Word(uint value) { bytes.Add((byte)value); bytes.Add((byte)(value >> 8)); }
        Word(width); Word(height); bytes.AddRange([0, 0, 0, 0x2c]); Word(0); Word(0); Word(width); Word(height); bytes.Add(0); bytes.Add(invalid ? (byte)1 : (byte)2);
        var payload = new List<byte>(); uint bits = 0; int shift = 0;
        // 한 코드의 낮은3비트를 추가하고 완성 BYTE만 차례대로 내보낸다.
        // 3비트 LZW 코드를 비트 버퍼에 이어 붙이고 찬 바이트를 payload에 내보낸다.
        void Code(uint value) { bits |= value << shift; shift += 3; while (shift >= 8) { payload.Add((byte)bits); bits >>= 8; shift -= 8; } }
        // 매 픽셀 앞 clear로 실제 코드 폭3을 고정한다.
        for (uint index = 0; index < width * height; index++) { Code(4); Code(color); }
        Code(5); if (shift != 0) payload.Add((byte)bits);
        // 큰 실제 입력도 GIF의 최대255BYTE sub-block으로 나누며 작은 원본 관측은 그대로다.
        for (int offset = 0; offset < payload.Count; offset += 255) { int count = Math.Min(255, payload.Count - offset); bytes.Add((byte)count); bytes.AddRange(payload.GetRange(offset, count)); }
        bytes.AddRange([0, 0x3b]); return bytes.ToArray();
    }
    /// <summary>현재 여섯 Native 필드를 DWORD 숫자로 기록한다.</summary>
    private static string Fields(RawBaseFileState s) => string.Join(',', (ulong)s.File, s.Flags, unchecked((uint)s.Offset), unchecked((uint)s.Length), (ulong)s.Key, s.KeyLength);
    /// <summary>원문 파일 부모의 정상/중단/부분 읽기와 실제 LZW 픽셀을 같은56행으로 검증한다.</summary>
    [Fact]
    public void All56OriginalFileObservationsMatch()
    {
        string[][] rows = X86Fixture.Read("gif-file-read"); Assert.Equal(56, rows.Length);
        // 모든 독립 관측 행을 입력과 기대 열로 분리해 같은 부모에 전달한다.
        foreach (string[] row in rows)
        {
            uint[] f = row[0].Split(',').Select(value => uint.Parse(value, CultureInfo.InvariantCulture)).ToArray(); uint w = f[0], h = f[1], key = f[3], sub = f[4], scenario = f[6];
            byte[] payload = Input(w, h, (byte)f[2], scenario == 6), stored = payload.ToArray();
            // 키가 있는 명시 입력만 원래 abc 키로 저장 BYTE를 작성한다.
            // 키가 있는 경우 저장 바이트를 "abc" 키와 XOR 해 암호화한 입력을 만든다.
            if (key != 0) for (int i = 0; i < stored.Length; i++) stored[i] ^= (byte)"abc"[i % 3];
            // 시험에 쓰는 파일, 키, 입력, 비트맵의 가짜 주소 토큰이다.
            const nuint file = 0x12200000, keyToken = 0x12300100, inputToken = 0x12302000, bitmapToken = 0x12310000;
            var state = new RawBaseFileState { File = file, Flags = 0x65656565, Offset = 0x65656565, Length = 0x65656565, Key = keyToken, KeyLength = 3 };
            var events = new List<string>(); string inputHex = "-", outcome = "ok"; byte[] pixels = Enumerable.Repeat((byte)0xcd, (int)(w * h)).ToArray(); int actualRows = 0, position = 0, used = 0, available = payload.Length - (int)f[5]; int width = unchecked((int)0xdeadbeef), height = 0x12345678;
            // 같은 선택 중단의 선행 관측을 보존한다.
            void Stop(string text) => throw new IOException(text);
            var io = new RawBaseFileIOHooks
            {
                Tell = token => { Assert.Equal(file, token); events.Add("T"); return position; },
                Seek = (token, offset, origin) => { Assert.Equal(file, token); events.Add("S:" + origin); position = origin == 2 ? payload.Length : offset; },
                Read = (token, bytes, size, count) =>
                {
                    Assert.Equal(file, token); Assert.Equal(1u, count); int read = Math.Min((int)size, available); if (key == 0) Assert.All(bytes.ToArray(), value => Assert.Equal(0, value)); events.Add($"R:{size}:{read}");
                    if (scenario == 4) Stop("read"); stored.AsMemory(used, read).CopyTo(bytes); used += read; available -= read; position += read;
                },
                Key = (token, size) => { Assert.Equal(keyToken, token); Assert.Equal(3u, size); return "abc"u8.ToArray(); },
                Close = token => { Assert.Equal(file, token); events.Add("C"); if (scenario == 8) Stop("close"); },
                FreeKey = token => { Assert.Equal(keyToken, token); events.Add("K"); },
            };
            try
            {
                Assert.Equal(bitmapToken, GifFileRead.Read(state, "input.gif", ref width, ref height, io, new()
                {
                    Open = (current, name, mode, create) =>
                    {
                        Assert.Equal("input.gif", name); Assert.Equal(0u, mode); Assert.Equal(1u, create); Assert.Equal((nuint)0, current.Key); Assert.Equal(0u, current.KeyLength); events.Add("O");
                        current.File = scenario == 2 ? 0 : file; current.Flags = 0x80 | sub; current.Offset = sub != 0 ? 37 : 0; current.Length = sub != 0 ? payload.Length : 0; current.Key = key != 0 ? keyToken : 0; current.KeyLength = key != 0 ? 3u : 0; position = sub != 0 ? 37 : 0; if (scenario == 1) Stop("open");
                    },
                    AllocateInput = size => { events.Add("I:" + size); if (scenario == 3) Stop("input"); return new(inputToken, Enumerable.Repeat((byte)0xcd, checked((int)size)).ToArray()); },
                    AllocateBitmap = size => { Assert.Equal((int)w, width); Assert.Equal((int)h, height); Assert.Equal(w * h, size); Assert.Equal(file, state.File); events.Add("B:" + size); if (scenario == 5) Stop("bitmap"); return bitmapToken; },
                    Decode = (token, bytes, cw, ch) =>
                    {
                        Assert.Equal(bitmapToken, token); Assert.Equal(file, state.File); Assert.Equal(w, cw); Assert.Equal(h, ch); events.Add("X"); inputHex = Convert.ToHexString(bytes.Span).ToLowerInvariant(); if (scenario == 6) Stop("decode");
                        if (f[7] != 0) { pixels = Netstorm.Client.Display.GifImage.DecodeBackgroundGif(bytes.Span).Indices; actualRows = (int)h; }
                    },
                    ReleaseInput = token => { Assert.Equal(inputToken, token); events.Add("F"); if (scenario == 7) Stop("inputFree"); },
                    Assertion = line => { events.Add("D:" + line); Stop("assertion"); },
                }, new byte[4096]));
            }
            catch (IOException failure) { outcome = failure.Message; }
            Assert.Equal(row[1], outcome); Assert.Equal(row[2], unchecked((uint)width) + "," + unchecked((uint)height)); Assert.Equal(row[3], Fields(state)); Assert.Equal(row[4], string.Join(';', events)); Assert.Equal(row[5], inputHex);
            Assert.Equal(row[6], pixels.Length == 0 ? "-" : Convert.ToHexString(pixels).ToLowerInvariant()); Assert.Equal(int.Parse(row[7], CultureInfo.InvariantCulture), actualRows);
        }
    }
}
