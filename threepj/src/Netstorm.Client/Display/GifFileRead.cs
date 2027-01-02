using System.Buffers.Binary;
using System.Text;
using Netstorm.Assets;
using Netstorm.Core.Original;

// GIF의 Native File 수명과 값형 LZW 해독기를 실제 원문 부모로 연결한다.
namespace Netstorm.Client.Display;

/// <summary>정확한 입력 할당 토큰과 같은 BYTE 물리다. 길이0과 NULL 토큰을 구별한다.</summary>
public readonly record struct GifFileAllocation(nuint Token, Memory<byte> Bytes);
/// <summary>현재 File/key가 살아 있는 동안 치수와 정확한 입력을 해독한다.</summary>
public delegate void GifFileDecode(nuint bitmap, ReadOnlyMemory<byte> bytes, uint width, uint height);
/// <summary>원문004dae60의 선택된 실제 열기·할당·해독·진단 장치다.</summary>
public sealed class GifFileReadHooks
{
    /// <summary>현재 File에 mode0/create1로 열며 완료 전에는 외곽 소멸자를 등록하지 않는다.</summary>
    public Action<RawBaseFileState, string, uint, uint>? Open { get; init; }
    /// <summary>최소 폭을 추가하지 않는 정확한 DWORD 길이 할당이다.</summary>
    public Func<uint, GifFileAllocation>? AllocateInput { get; init; }
    /// <summary>정상 Decode 뒤의 입력 반납이다.</summary>
    public Action<nuint>? ReleaseInput { get; init; }
    /// <summary>두 치수 출력 뒤 width*height의 별도 할당이다.</summary>
    public Func<uint, nuint>? AllocateBitmap { get; init; }
    /// <summary>같은 입력/현재 치수/완료 File로 호출하는 해독기다.</summary>
    public GifFileDecode? Decode { get; init; }
    /// <summary>원문의 Vfxdraw.cpp fb/102/10c 행 진단이다.</summary>
    public Action<uint>? Assertion { get; init; }
}

/// <summary>GifFileRead.cpp의 정확 길이·0fill·치수 선행쓰기와 Decode-before-close 부모다.</summary>
public static class GifFileRead
{
    /// <summary>선택된 효과 위치에서만 필수 장치를 요구한다.</summary>
    private static T Need<T>(T? hook) where T : Delegate => hook ?? throw new InvalidOperationException("GIF 실제 파일의 선택된 장치 미연결");
    /// <summary>서명/marker 검사를 앞당기지 않고407171의 첫 descriptor WORD 두 개만 읽는다.</summary>
    public static uint Dimensions(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length < 13) throw new ArgumentOutOfRangeException(nameof(bytes), "GIF 치수 헤더의 실제 물리 범위");
        int descriptor = 13 + ((bytes[10] & 0x80) != 0 ? 3 << ((bytes[10] & 7) + 1) : 0);
        if (descriptor > bytes.Length || bytes.Length - descriptor < 9) throw new ArgumentOutOfRangeException(nameof(bytes), "GIF 치수 descriptor의 실제 물리 범위");
        uint width = BinaryPrimitives.ReadUInt16LittleEndian(bytes[(descriptor + 5)..]), height = BinaryPrimitives.ReadUInt16LittleEndian(bytes[(descriptor + 7)..]);
        return (width << 16) | height;
    }
    /// <summary>완료 Open만 정상/예외 한 번 반납하며 입력/bitmap의 실패 반납을 원문 효과로 합성하지 않는다.</summary>
    public static nuint Read(RawBaseFileState state, string name, ref int width, ref int height, RawBaseFileIOHooks io, GifFileReadHooks hooks, Memory<byte> scratch = default)
    {
        state.Key = 0; state.KeyLength = 0; Need(hooks.Open)(state, name, 0, 1); nuint bitmap;
        try
        {
            if (state.File == 0) Need(hooks.Assertion)(0xfb);
            uint length = unchecked((uint)RawBaseFileIO.BaseFileLength(state, io)); GifFileAllocation input = Need(hooks.AllocateInput)(length);
            if ((ulong)input.Bytes.Length < length || (length != 0 && input.Token == 0)) throw new ArgumentOutOfRangeException(nameof(hooks), "GIF 입력0 채우기의 실제 할당 범위");
            Memory<byte> bytes = input.Bytes[..checked((int)length)]; bytes.Span.Clear(); if (input.Token == 0) Need(hooks.Assertion)(0x102);
            RawBaseFileIO.ReadBaseFile(state, bytes, -1, io, scratch); uint packed = Dimensions(bytes.Span), currentWidth = packed >> 16, currentHeight = packed & 0xffff;
            width = (int)currentWidth; height = (int)currentHeight;
            bitmap = Need(hooks.AllocateBitmap)(unchecked(currentWidth * currentHeight)); if (bitmap == 0) Need(hooks.Assertion)(0x10c);
            Need(hooks.Decode)(bitmap, bytes, currentWidth, currentHeight); Need(hooks.ReleaseInput)(input.Token);
        }
        catch { RawBaseFileIO.DestructBaseFile(state, io); throw; }
        RawBaseFileIO.DestructBaseFile(state, io); return bitmap;
    }
    /// <summary>현재 UTF-8 VFS/실제 FILE·키를 Decode 뒤까지 보유하고 호출자의 같은 bitmap 할당을 사용한다.</summary>
    public static nuint ReadNative(GameFileSystem files, string name, ref int width, ref int height, Func<uint, nuint> allocate, GifFileDecode decode, Func<IRawBaseFileDevice> devices)
    {
        ArgumentNullException.ThrowIfNull(allocate); ArgumentNullException.ThrowIfNull(decode);
        using IRawBaseFileDevice reader = devices(); byte[] input = [];
        return Read(reader.State, name, ref width, ref height, reader.IO, new()
        {
            Open = (state, path, mode, create) => RawBaseFileEnvironment.OpenByPolicy(files, state, Encoding.UTF8.GetBytes(path + '\0'), mode, create, reader.IO),
            AllocateInput = length => { input = new byte[checked((int)length)]; return new(1, input); },
            ReleaseInput = token => { if (token != 1) throw new ArgumentOutOfRangeException(nameof(token), "GIF 입력 반납 토큰"); input = []; },
            AllocateBitmap = allocate, Decode = decode,
            Assertion = line => throw new InvalidOperationException($"GIF 파일 부모의 원문 진단 {line}"),
        }, new byte[4096]);
    }
    /// <summary>Background 값형 이미지의 기존16MiB 한도를 유지하며 두 치수의 선행 출력을 되돌리지 않는다.</summary>
    public static IndexedImage ReadImage(GameFileSystem files, string name, ref int width, ref int height, Func<IRawBaseFileDevice> devices)
    {
        byte[] pixels = []; IndexedImage? image = null;
        ReadNative(files, name, ref width, ref height,
            length => { if (length > 16u * 1024 * 1024) throw new ArgumentOutOfRangeException(nameof(length), "GIF 기존 decoder의 실제 픽셀 한도"); pixels = new byte[(int)length]; return 1; },
            (token, bytes, w, h) =>
            {
                if (token != 1) throw new ArgumentOutOfRangeException(nameof(token), "GIF bitmap 실제 할당 토큰");
                IndexedImage decoded = GifImage.DecodeBackgroundGif(bytes.Span);
                if ((uint)decoded.Width != w || (uint)decoded.Height != h || decoded.Indices.Length != pixels.Length) throw new InvalidOperationException("GIF 현재 descriptor/decoder 치수 불일치"); image = decoded;
            }, devices);
        return image ?? throw new InvalidOperationException("GIF 정상 Decode의 이미지 없음");
    }
}
