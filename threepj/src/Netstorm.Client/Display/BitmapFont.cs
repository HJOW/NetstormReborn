using System.Buffers.Binary;
using Netstorm.Core.Original;

namespace Netstorm.Client.Display; // 원본 비트맵 글꼴 캐시와 플랫폼 생성 경계 영역이다.

/// <summary>원본 문맥의 스타일 번호다. 슬롯2는 비어 있다.</summary>
public enum FontStyle
{
    /// <summary>보통.</summary>
    Normal,
    /// <summary>기울임.</summary>
    Italic,
    /// <summary>굵게.</summary>
    Bold,
    /// <summary>취소선.</summary>
    Strikeout,
    /// <summary>밑줄.</summary>
    Underline,
}

/// <summary>각 글자의 독립 측정 폭·ABC A·출력 폭과 실제 VFX 포인터다.
/// 근거: cpppj/src/client/BitmapFont.h 의 FontGlyph. 특수 빈 프레임과 포인터 없음은 구별한다.</summary>
public sealed class FontGlyph
{
    /// <summary>첫 표의 측정 전진 폭.</summary>
    public int Advance { get; init; }
    /// <summary>둘째 표의 ABC A. 출력 x에 다시 더하지 않는다.</summary>
    public int Bearing { get; init; }
    /// <summary>실제 출력 반복이 더하는 셋째 표의 전진 폭.</summary>
    public int DrawAdvance { get; init; }
    /// <summary>실제 글리프 블록. null일 때만 출력과 전진을 모두 생략한다.</summary>
    public ShapeDatabase? Shape { get; init; }
}

/// <summary>원본 .chfnt의 네 정수 표와256개 독립 VFX를 그대로 보존한다.
/// 근거: cpppj/src/client/BitmapFont.cpp, 004a3240/CD00425980. GDI 생성은 Windows 호스트에 둔다.
/// 2026-12-14 2.154에서 cpppj 1322의 외부 갈무리11 비트맵 확장 글리프 경로를 DN에 옮겼다.</summary>
public sealed class BitmapFont
{
    /// <summary>NUL을 포함하는16바이트 원본 캐시 서명.</summary>
    public static ReadOnlySpan<byte> Signature => "BitmapFontData\x1a\0"u8;
    /// <summary>다섯 헤더 DWORD 뒤 첫 표.</summary>
    public const int TableStart = 36;
    /// <summary>한 폭/크기 표의 바이트 수.</summary>
    public const int TableBytes = 1024;
    /// <summary>네 표 뒤 첫 글리프 블록.</summary>
    public const int PayloadStart = 4132;
    /// <summary>원본 투명 바탕 색 번호다.</summary>
    private const byte FontBackground = 32;
    /// <summary>원본 글자 색 번호다.</summary>
    private const byte FontInk = 100;
    /// <summary>곱셈 기호의 Windows-1252 바이트이자 유니코드 번호다. 확장 글꼴이 있으면 그쪽 글자를 쓴다. 2026-12-26 DN 2.475에서 추가했다.</summary>
    private const byte MultiplicationSign = 0xd7;
    /// <summary>파일의 실제 tmHeight.</summary>
    private readonly int _height;
    /// <summary>파일의 실제 tmAscent.</summary>
    private readonly int _ascent;
    /// <summary>파일의 실제 tmDescent.</summary>
    private readonly int _descent;
    /// <summary>0~255바이트에 직접 대응하는 안정된 글리프 표.</summary>
    private readonly FontGlyph[] _glyphs = new FontGlyph[256];
    /// <summary>확장 글리프의 표시 family 이름이다. 비어 있으면 확장을 끈다.</summary>
    private string _extendedFace = string.Empty;
    /// <summary>확장 비트맵 외부 글꼴 파일의 실행 파일 상대 경로다.</summary>
    private string _extendedFile = string.Empty;
    /// <summary>굵기 700 이상에서 쓸 실제 굵은 외부 글꼴 파일이다. 비어 있으면 일반 파일을 공유한다.</summary>
    private string _extendedBoldFile = string.Empty;
    /// <summary>확장 글리프의 논리 높이·굵기다.</summary>
    private int _extendedHeight;
    /// <summary>확장 글리프의 논리 굵기다.</summary>
    private int _extendedWeight;
    /// <summary>확장 글리프의 기울임 여부다.</summary>
    private bool _extendedItalic;
    /// <summary>확장 글리프의 밑줄 여부다.</summary>
    private bool _extendedUnderline;
    /// <summary>확장 글리프의 취소선 여부다.</summary>
    private bool _extendedStrikeout;
    /// <summary>비트맵 표가 없는 확장 글꼴을 그리는 플랫폼 장치다. 없으면 그런 글꼴의 글자는 지원하지 않는다.</summary>
    /// <remarks>2026-12-26 DN 2.475(DN-LANG-3)에서 일본어 Noto Sans JP를 위해 추가했다.</remarks>
    private OutlineGlyphSource? _extendedOutline;
    /// <summary>이미 만든 확장 코드 포인트의 보관 표다.</summary>
    private readonly Dictionary<uint, FontGlyph> _extendedGlyphs = [];
    /// <summary>확장 전진 폭 보관 값이다. -1이면 아직 계산하지 않았다.</summary>
    private int _extendedAdvanceCache = -1;

    /// <summary>비정렬 DWORD를 읽고 잘린 입력은 C++ runtime_error와 같은 파일 오류로 거부한다.</summary>
    private static uint Read32(ReadOnlySpan<byte> bytes, int offset)
    {
        if (offset < 0 || offset > bytes.Length - 4) throw new InvalidDataException("잘린 비트맵 글꼴"); return BinaryPrimitives.ReadUInt32LittleEndian(bytes[offset..]);
    }

    /// <summary>서명/메트릭·블록 경계·단일 프레임·실제 RLE와 마지막 바이트까지 검사한다.</summary>
    public BitmapFont(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length < PayloadStart || !bytes[..16].SequenceEqual(Signature) || Read32(bytes, 16) != 1 || Read32(bytes, 32) != 256) throw new InvalidDataException("비트맵 글꼴 헤더 오류");
        _height = unchecked((int)Read32(bytes, 20)); _ascent = unchecked((int)Read32(bytes, 24)); _descent = unchecked((int)Read32(bytes, 28));
        if (_height <= 0 || _height > 512 || _ascent < 0 || _descent < 0 || _ascent > _height || _descent > _height) throw new InvalidDataException("비트맵 글꼴 메트릭 오류");
        int position = PayloadStart;
        // 각 코드의 독립 VFX 포인터와 세 폭을 입력 순서대로 읽는다.
        for (int code = 0; code < _glyphs.Length; code++)
        {
            uint size = Read32(bytes, TableStart + TableBytes * 3 + code * 4); if (size > (uint)(bytes.Length - position)) throw new InvalidDataException("잘린 글리프 블록");
            ShapeDatabase? shape = null;
            if (size != 0)
            {
                shape = new(bytes.Slice(position, (int)size).ToArray());
                if (shape.Blocks().Count != 1 || shape.Blocks()[0].Frames.Count != 1) throw new InvalidDataException("글리프 단일 블록/프레임 오류");
                if (!shape.Blocks()[0].Frames[0].IsSpecial()) shape.Decode(0, 0);
            }
            _glyphs[code] = new() { Advance = unchecked((int)Read32(bytes, TableStart + code * 4)), Bearing = unchecked((int)Read32(bytes, TableStart + TableBytes + code * 4)), DrawAdvance = unchecked((int)Read32(bytes, TableStart + TableBytes * 2 + code * 4)), Shape = shape };
            position += (int)size;
        }
        if (position != bytes.Length) throw new InvalidDataException("글꼴 뒤 불필요한 바이트");
    }

    /// <summary>확장 글리프를 지원하는지 판정한다. face가 비어 있으면 끈다.</summary>
    /// <returns>확장 family가 설정됐으면 참이다.</returns>
    public bool HasExtended() => !string.IsNullOrEmpty(_extendedFace);

    /// <summary>외부 비트맵 확장 글꼴 명세를 설정하고 기존 보관 글리프를 비운다.</summary>
    /// <param name="face">확장 글리프 family 이름이다. 비어 있으면 확장을 끈다.</param>
    /// <param name="fontFile">외부 글꼴 파일의 실행 파일 상대 경로다.</param>
    /// <param name="height">논리 높이이며 비트맵 정수 배율 기준이다.</param>
    /// <param name="weight">논리 굵기이며 굵은 파일 선택에 쓴다.</param>
    /// <param name="italic">기울임 여부다.</param>
    /// <param name="underline">밑줄 여부다.</param>
    /// <param name="strikeout">취소선 여부다.</param>
    /// <param name="boldFile">굵기 700 이상용 실제 굵은 파일이다. 비어 있으면 일반 파일을 공유한다.</param>
    /// <param name="outline">비트맵 표가 없는 글꼴을 그리는 플랫폼 장치다. 갈무리11만 쓰면 생략한다. 2026-12-26 DN 2.475에서 추가했다.</param>
    public void ConfigureExtended(string face, string fontFile, int height, int weight, bool italic, bool underline, bool strikeout, string boldFile = "",
        OutlineGlyphSource? outline = null)
    {
        ArgumentNullException.ThrowIfNull(face); ArgumentNullException.ThrowIfNull(fontFile); ArgumentNullException.ThrowIfNull(boldFile);
        _extendedFace = face; _extendedFile = fontFile; _extendedHeight = height; _extendedWeight = weight;
        _extendedItalic = italic; _extendedUnderline = underline; _extendedStrikeout = strikeout; _extendedBoldFile = boldFile;
        _extendedOutline = outline;
        _extendedGlyphs.Clear(); _extendedAdvanceCache = -1;
    }

    /// <summary>같은 12칸 격자의 확장 전진 폭을 돌려준다. 설정이 없으면 0이다.</summary>
    /// <returns>대표 글자의 전진 폭이며 없으면 0이다. 대표 글자는 한글 '가'이고 Noto Sans JP에서는 히라가나 'あ'다(2026-12-26 DN 2.475).</returns>
    public int ExtendedAdvance()
    {
        // 대표 문자로 격자 폭을 한 번만 확정한다.
        if (!HasExtended()) return 0;
        if (_extendedAdvanceCache < 0)
        {
            FontGlyph? glyph = ExtendedGlyph(_extendedFace.Contains(JapaneseFontFamily.Name, StringComparison.Ordinal) ? JapaneseFontFamily.RepresentativeCodePoint : 0xac00u);
            _extendedAdvanceCache = glyph is null ? 0 : glyph.Advance;
        }
        return _extendedAdvanceCache;
    }

    /// <summary>외부 비트맵에서 코드 포인트의 확장 글리프를 만들어 보관한다.</summary>
    /// <param name="codePoint">유니코드 BMP 문자다.</param>
    /// <returns>설정/글자가 없으면 null이다.</returns>
    public FontGlyph? ExtendedGlyph(uint codePoint)
    {
        // 설정 없음·BMP 밖은 원본처럼 지원하지 않는다.
        if (!HasExtended() || codePoint > 0xffffu) return null;
        if (_extendedGlyphs.TryGetValue(codePoint, out FontGlyph? cached)) return cached;
        string file = _extendedWeight >= 700 && !string.IsNullOrEmpty(_extendedBoldFile) ? _extendedBoldFile : _extendedFile;
        string full = Path.IsPathRooted(file) ? file : Path.Combine(AppContext.BaseDirectory, file.Replace('/', Path.DirectorySeparatorChar));
        EmbeddedBitmapFont? loader;
        try { loader = EmbeddedBitmapFont.Load(full); }
        catch (Exception) { return null; }
        if (loader is null) return OutlineGlyph(full, codePoint);
        EmbeddedBitmapGlyph? bitmap = loader.Glyph(codePoint);
        // 굵은 파일에 없는 옛 호환 자모 등은 같은 갈무리11 일반 파일에서 찾는다.
        if (bitmap is null && file == _extendedBoldFile && !string.IsNullOrEmpty(_extendedFile))
        {
            string regular = Path.IsPathRooted(_extendedFile) ? _extendedFile : Path.Combine(AppContext.BaseDirectory, _extendedFile.Replace('/', Path.DirectorySeparatorChar));
            try
            {
                EmbeddedBitmapFont? fallback = EmbeddedBitmapFont.Load(regular);
                bitmap = fallback?.Glyph(codePoint);
            }
            catch (Exception) { return null; }
        }
        // 없는 문자는 다른 시스템 글꼴로 대체하지 않는다.
        if (bitmap is null) return null;
        EmbeddedBitmapGlyph glyph = bitmap.Value;
        int scale = Math.Max(1, (_extendedHeight + glyph.Ppem / 2) / glyph.Ppem);
        // 정수 배율을 벗어나면 원본처럼 범위로 거부한다.
        if (scale > 16) throw new InvalidOperationException("외부 비트맵 글꼴의 정수 확대 범위 초과");
        int shift = Math.Max(0, _ascent - glyph.BearingY * scale);
        int left = Math.Min(0, glyph.BearingX * scale);
        int slant = _extendedItalic ? glyph.Height * scale / 4 : 0;
        int cell = glyph.Advance * scale;
        int width = Math.Max(cell, glyph.BearingX * scale + glyph.Width * scale + slant) - left + 2;
        int height = Math.Max(Math.Max(_height, shift + glyph.Height * scale), _ascent + 2) + 1;
        // 잘못된 크기는 원본처럼 거부한다.
        if (cell <= 0 || width > 4096 || height > 4096) throw new InvalidOperationException("외부 비트맵 글리프의 크기 범위 오류");
        byte[] pixels = new byte[width * height];
        // 바탕 32로 채운다.
        for (int i = 0; i < pixels.Length; i++) pixels[i] = FontBackground;
        // 정수 배율로 같은 원본 행을 반복해 획 두께를 유지한다.
        for (int y = 0; y < glyph.Height * scale; y++)
        {
            int shear = _extendedItalic ? (glyph.Height * scale - 1 - y) / 4 : 0;
            // 각 반복은 원본 한 행의 같은 열을 복제한다.
            for (int x = 0; x < glyph.Width * scale; x++)
            {
                if (glyph.Pixels[(y / scale) * glyph.Width + x / scale] != 0)
                    pixels[(y + shift) * width + x + glyph.BearingX * scale - left + shear] = FontInk;
            }
        }
        // 두 스타일을 함께 요청해도 각각의 선을 보존한다.
        foreach (bool underline in new[] { false, true })
        {
            if (!(underline ? _extendedUnderline : _extendedStrikeout)) continue;
            int row = underline ? _ascent + 1 : Math.Max(0, _ascent - 5 * scale);
            // 같은 줄의 셀 폭을 글자 색으로 채운다.
            for (int x = 0; x < cell; x++) pixels[row * width - left + x] = FontInk;
        }
        byte[] shape = EncodeGlyph(pixels, width, width, height);
        int bearing = left;
        // 음수 bearing도 실제 VFX 위치에 보존한다.
        if (left != 0)
        {
            uint originalLeft = BinaryPrimitives.ReadUInt32LittleEndian(shape.AsSpan(24));
            uint originalRight = BinaryPrimitives.ReadUInt32LittleEndian(shape.AsSpan(32));
            if (originalLeft != 0x7fffffffu)
            {
                BinaryPrimitives.WriteUInt32LittleEndian(shape.AsSpan(24), unchecked(originalLeft + (uint)left));
                BinaryPrimitives.WriteUInt32LittleEndian(shape.AsSpan(32), unchecked(originalRight + (uint)left));
            }
        }
        var result = new FontGlyph { Advance = cell, Bearing = bearing, DrawAdvance = cell, Shape = new ShapeDatabase(shape) };
        // 보관 뒤 같은 참조를 돌려준다.
        _extendedGlyphs[codePoint] = result;
        return result;
    }

    /// <summary>비트맵 표가 없는 글꼴의 한 글자를 플랫폼 장치로 그려 보관한다.</summary>
    /// <param name="file">글꼴 파일의 전체 경로다.</param>
    /// <param name="codePoint">유니코드 BMP 문자다.</param>
    /// <returns>장치가 없거나 그리지 못하면 null이다.</returns>
    /// <remarks>근거: cpppj BitmapFont::ExtendedGlyph의 GDI 경로. 칸 전체가 전진 폭이라 bearing은 0이다. 2026-12-26 DN 2.475(DN-LANG-3)에서 추가했다.</remarks>
    private FontGlyph? OutlineGlyph(string file, uint codePoint)
    {
        if (_extendedOutline?.Invoke(new(_extendedFace, file, _extendedHeight, _extendedWeight, _extendedItalic, _extendedUnderline, _extendedStrikeout,
            _ascent, _height, codePoint)) is not { } drawn) return null;
        var shape = new ShapeDatabase(EncodeGlyph(drawn.Pixels, drawn.Pitch, drawn.Width, drawn.Height));
        // 라틴 글자처럼 잘못된 셰이프를 그리기 전에 찾는다.
        if (!shape.Blocks()[0].Frames[0].IsSpecial()) shape.Decode(0, 0);
        var result = new FontGlyph { Advance = drawn.Advance, Bearing = 0, DrawAdvance = drawn.Advance, Shape = shape };
        _extendedGlyphs[codePoint] = result;
        return result;
    }

    /// <summary>바탕32가 아닌 최소 영역을 원본100색 투명 skip/반복 run으로 저장한다.</summary>
    /// <param name="pixels">행 간격 pitch의 8비트 픽셀이다.</param>
    /// <param name="pitch">한 행의 바이트 간격이다.</param>
    /// <param name="width">요청 폭이다.</param>
    /// <param name="height">요청 높이이다.</param>
    /// <returns>단일 블록/프레임 셰이프 바이트다.</returns>
    private static byte[] EncodeGlyph(byte[] pixels, int pitch, int width, int height)
    {
        int left = width, top = height, right = -1, bottom = -1;
        // 실제 글자의 최소 사각형을 행 순서로 찾는다.
        for (int y = 0; y < height; y++)
        {
            // 원본 DIB 행 간격 안의 요청 폭만 읽는다.
            for (int x = 0; x < width; x++) if (pixels[y * pitch + x] != FontBackground) { left = Math.Min(left, x); top = Math.Min(top, y); right = Math.Max(right, x); bottom = Math.Max(bottom, y); }
        }
        var shape = new List<byte>(new byte[40]); Put(shape, 0, 0x30312e31); Put(shape, 4, 1); Put(shape, 8, 16); Put(shape, 16, (uint)(height - 1), 2); Put(shape, 18, (uint)(width - 1), 2);
        if (right < 0) { Put(shape, 24, 0x7fffffff); Put(shape, 28, 0x7fffffff); Put(shape, 32, 0x80000001); Put(shape, 36, 0x80000001); return shape.ToArray(); }
        Put(shape, 24, (uint)left); Put(shape, 28, (uint)top); Put(shape, 32, (uint)right); Put(shape, 36, (uint)bottom);
        // 압축 영역의 각 행을 원본 RLE 형식으로 기록한다.
        for (int y = top; y <= bottom; y++)
        {
            int x = left;
            // 같은 종류의 구간을127픽셀까지 묶는다.
            while (x <= right)
            {
                bool ink = pixels[y * pitch + x] != FontBackground; int count = 1;
                // 다음 픽셀도 같은 투명/불투명 종류인지 검사한다.
                while (count < 127 && x + count <= right && (pixels[y * pitch + x + count] != FontBackground) == ink) count++;
                shape.Add((byte)(ink ? count * 2 : 1)); shape.Add((byte)(ink ? FontInk : count)); x += count;
            }
            shape.Add(0);
        }
        return shape.ToArray();
    }

    /// <summary>캐시/셰이프의 WORD/DWORD를 명시 리틀 엔디언으로 쓴다.</summary>
    /// <param name="bytes">쓸 바이트 목록이다.</param>
    /// <param name="offset">쓸 위치다.</param>
    /// <param name="value">쓸 값이다.</param>
    /// <param name="size">쓸 바이트 수다.</param>
    private static void Put(List<byte> bytes, int offset, uint value, int size = 4)
    {
        // 정렬과 무관하게 원본 하위 바이트 순서로 쓴다.
        for (int i = 0; i < size; i++) bytes[offset + i] = unchecked((byte)(value >> (i * 8)));
    }

    /// <summary>원본 바이트와 확장 시퀀스를 같은 전진 폭으로 합한다. 확장 lead라도 설정 없거나 해독 실패면 원본 글자로 읽는다.</summary>
    /// <param name="bytes">표시 바이트다.</param>
    /// <returns>전체 전진 폭이다.</returns>
    public int Measure(ReadOnlySpan<byte> bytes)
    {
        long width = 0;
        // 확장 시퀀스는 한 글자로 읽고 위치를 3바이트 건너뛴다.
        for (int position = 0; position < bytes.Length; position++)
        {
            byte code = bytes[position];
            if (code == ExtendedText.ExtendedTextLead && HasExtended() && ExtendedText.DecodeExtendedSequence(bytes, position) is not null)
            {
                width += ExtendedAdvance(); position += ExtendedText.ExtendedTextLength - 1; continue;
            }
            width += Glyph(code).Advance;
        }
        if (width < int.MinValue || width > int.MaxValue) throw new OverflowException("글꼴 측정 폭 초과"); return (int)width;
    }
    /// <summary>코드의 안정된 글리프 객체.</summary>
    /// <remarks>곱셈 기호(0xd7)는 확장 글꼴에 있으면 그 글자를 측정과 출력에 함께 쓴다. 한국어·일본어 Windows에서 생성한 캐시에는 이 자리가 다른 글자이기 때문이다.
    /// 근거: cpppj BitmapFont::Glyph. 2026-12-26 DN 2.475(DN-LANG-3-02)에서 맞췄다.</remarks>
    public FontGlyph Glyph(byte code) => code == MultiplicationSign && HasExtended() && ExtendedGlyph(MultiplicationSign) is { } sign ? sign : _glyphs[code];
    /// <summary>캐시 실제 높이.</summary>
    public int Height() => _height;
    /// <summary>캐시 기준선 위 높이.</summary>
    public int Ascent() => _ascent;
    /// <summary>캐시 기준선 아래 높이.</summary>
    public int Descent() => _descent;
}

/// <summary>원본 슬롯/스타일 조합을 동일 이름의 캐시와 메모리 생성 경계에 연결한다.
/// 근거: cpppj/src/client/BitmapFont.cpp 의 FontStore. BaseFileSystem과 GDI는 플랫폼 경계의 조회/생성자로 전달한다.</summary>
public sealed class FontStore
{
    /// <summary>원본 CreateFontA 높이. 슬롯2는0이다.</summary>
    private static readonly int[] Heights = [14, 13, 0, 20, 48, 14, 12];
    /// <summary>원본 슬롯 굵기.</summary>
    private static readonly int[] Weights = [700, 0, 0, 700, 0, 0, 0];
    /// <summary>캐시 파일 이름에 쓰는 원본 스타일 순서.</summary>
    private static readonly string[] Styles = ["normal", "italic", "bold", "strikeout", "underline"];
    /// <summary>한국어·일본어 화면의 라틴·확장 글리프에 쓰는 일반 굵기다.</summary>
    public const int RegularWeight = 400;
    /// <summary>스톰파워 숫자용 추가 슬롯이다. 제목 슬롯3과 같은 글꼴이며 한국어·일본어에서도 원래 굵기 700을 지킨다.</summary>
    /// <remarks>사용법은 글자 문맥의 글꼴 번호에 넣는 것이다. 원본에 없는 번호라 <c>~숫자</c> 명령으로는 고를 수 없다.
    /// 일반 굵기 규칙(DN-FONT-1)이 숫자까지 얇게 만들어 2026-12-27 사용자 요청으로 DN 2.481에서 추가했다.</remarks>
    public const int StormPowerSlot = 7;
    /// <summary>스톰파워 슬롯이 빌리는 원본 제목 슬롯이다.</summary>
    private const int TitleSlot = 3;
    /// <summary>한일 일반체 캐시 파일의 별도 접두다. 원본 캐시를 덮어쓰지 않는다.</summary>
    private const string RegularCachePrefix = "!1101-regular-";
    /// <summary>보호 원본/아카이브의 읽기 전용 파일 공급 경계.</summary>
    private readonly Func<string, byte[]?> _read;
    /// <summary>캐시가 없거나 손상됐을 때 원본 GDI와 같은 메모리 글꼴을 생성하는 플랫폼 경계.</summary>
    private readonly Func<string, int, int, FontStyle, BitmapFont> _generate;
    /// <summary>비트맵 표가 없는 확장 글꼴을 그리는 플랫폼 장치다. 없으면 갈무리11처럼 비트맵 표가 있는 글꼴만 쓴다. 2026-12-26 DN 2.475에서 추가했다.</summary>
    private readonly OutlineGlyphSource? _outline;
    /// <summary>인트로 자막 전용 생성기다. 유럽 언어 글자의 폭을 바르게 읽는다. 2026-12-29 DN 2.494에서 추가했다.</summary>
    private readonly Func<string, int, int, FontStyle, BitmapFont> _generateSubtitle;
    /// <summary>설정의 fontFaceName. 빈 값은 Arial이다.</summary>
    private string _face;
    /// <summary>7슬롯×5스타일의 안정된 글꼴 참조.</summary>
    private readonly BitmapFont?[,] _fonts = new BitmapFont?[7, 5];
    /// <summary>한국어·일본어용 일반 굵기 글꼴을 원본 표와 분리해 보관한다. 언어 전환 때 원본 글꼴을 되살린다.</summary>
    private readonly BitmapFont?[,] _regularFonts = new BitmapFont?[7, 5];
    /// <summary>현재 확장 글꼴 설정이 한일 일반 굵기 모드인지 나타낸다.</summary>
    private bool _regularWeight;
    /// <summary>005accd8의 현재 요청 이름이다. GDI가 대신 고른 물리 글꼴 이름과 구별한다.</summary>
    /// <remarks>사용법은 설정 기록 때 읽는다. 생성/캐시가 모두 자연 반환한 뒤에만 바뀐다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public string CurrentFace { get; private set; } = string.Empty;
    /// <summary>확장 글리프의 family 이름이다. 비어 있으면 확장을 끈다.</summary>
    private string _extendedFace = string.Empty;
    /// <summary>확장 비트맵 외부 글꼴 파일의 실행 파일 상대 경로다.</summary>
    private string _extendedFile = string.Empty;
    /// <summary>굵기 700 이상용 실제 굵은 외부 글꼴 파일이다.</summary>
    private string _extendedBoldFile = string.Empty;

    /// <summary>읽기/생성 경계를 빌린다. 생성 결과를 원본 캐시에 쓰지 않는다.</summary>
    /// <param name="read">보호 원본의 읽기 전용 파일 조회다.</param>
    /// <param name="face">설정의 글꼴 이름이다. 빈 값은 Arial이다.</param>
    /// <param name="generate">캐시가 없을 때의 메모리 글꼴 생성기다.</param>
    /// <param name="outline">윤곽선 확장 글꼴(Noto Sans JP)을 그리는 플랫폼 장치다. 2026-12-26 DN 2.475에서 추가했다.</param>
    /// <param name="subtitle">인트로 자막 글꼴 생성기다. 없으면 <paramref name="generate"/>를 쓴다. 2026-12-29 DN 2.494에서 추가했다.</param>
    public FontStore(Func<string, byte[]?> read, string face, Func<string, int, int, FontStyle, BitmapFont> generate, OutlineGlyphSource? outline = null, Func<string, int, int, FontStyle, BitmapFont>? subtitle = null)
    {
        _outline = outline; _generateSubtitle = subtitle ?? generate;
        ArgumentNullException.ThrowIfNull(read); ArgumentNullException.ThrowIfNull(generate); _read = read; _face = face.Length == 0 ? "Arial" : face; _generate = generate;
    }
    /// <summary>캐시 tmHeight와 별개인 원본의 논리 슬롯 높이.</summary>
    public static int LogicalHeight(int slot) => slot == StormPowerSlot ? Heights[TitleSlot] : slot >= 0 && slot < Heights.Length ? Heights[slot] : throw new ArgumentException("Gump 글꼴 슬롯 범위 오류");
    /// <summary>원본10.78 초기화가 실제 만드는 조합. 나머지를 생성으로 채우지 않는다.</summary>
    public static bool Available(int slot, FontStyle style) => slot == StormPowerSlot ? style == FontStyle.Normal : slot >= 0 && slot < 7 && slot != 2 && (uint)style < Styles.Length && ((slot != 1 && slot != 3 && slot != 4) || style == FontStyle.Normal);
    /// <summary>캐시 파일의 원본 경로. Bold도 원래 슬롯 굵기로 파일 이름을 만든다. 한일 일반체는 별도 접두와 400을 쓴다.</summary>
    public string CachePath(int slot, FontStyle style = FontStyle.Normal)
    {
        if (!Available(slot, style)) throw new ArgumentException("없는 글꼴 슬롯/스타일");
        bool regular = UsesRegular(slot); if (slot == StormPowerSlot) slot = TitleSlot;
        string prefix = regular ? RegularCachePrefix : "!";
        int weight = regular ? RegularWeight : Weights[slot];
        return $"d/{prefix}{(slot == 1 ? "Courier New" : _face)}.{Styles[(int)style]}.{Heights[slot]}.{weight}.chfnt";
    }
    /// <summary>이 슬롯이 현재 한일 일반체를 쓰는지다. 스톰파워 슬롯만 언제나 원래 굵기다.</summary>
    private bool UsesRegular(int slot) => _regularWeight && slot != StormPowerSlot;
    /// <summary>슬롯·스타일에 요청할 GDI 굵기다. 한일 일반체는 굵은 스타일도 400이다.</summary>
    private int RequestedWeight(int slot, FontStyle style) =>
        slot == StormPowerSlot ? Weights[TitleSlot] : _regularWeight ? RegularWeight : style == FontStyle.Bold ? Weights[slot] + (slot == 0 ? 100 : 700) : Weights[slot];
    /// <summary>한 번만 캐시를 읽거나 생성한다. 손상 캐시의 파일 오류는 메모리 생성으로 대체한다.</summary>
    public BitmapFont Get(int slot = 0, FontStyle style = FontStyle.Normal)
    {
        if (!Available(slot, style)) throw new ArgumentException("없는 글꼴 슬롯/스타일"); int index = (int)style;
        // 한일 일반체와 다른 언어 원본은 서로 다른 표를 써서 언어 전환 때 기존 글꼴을 보존한다.
        // 스톰파워 슬롯은 언어와 관계없이 원본 표의 제목 글꼴 객체를 함께 쓴다.
        BitmapFont?[,] table = UsesRegular(slot) ? _regularFonts : _fonts; int source = slot == StormPowerSlot ? TitleSlot : slot;
        BitmapFont? font = table[source, index];
        if (font is null)
        {
            if (_read(CachePath(slot, style)) is { } bytes)
            {
                try { font = new(bytes); } catch (InvalidDataException) { /* 원본도 손상 캐시를 GDI로 다시 만든다. */ }
            }
            font ??= _generate(slot == 1 ? "Courier New" : _face, Heights[source], RequestedWeight(slot, style), style);
            table[source, index] = font;
        }
        // 같은 높이/굵기/스타일로 확장 글꼴을 맞춘다.
        if (!string.IsNullOrEmpty(_extendedFace) && !font.HasExtended())
        {
            int weight = RequestedWeight(slot, style);
            // 일반 파일과 굵은 파일을 둘 다 넘겨야 굵은 파일에 없는 글자를 일반 파일에서 찾는다. 굵은 파일을 일반 자리에도 넣어
            // 갈무리11 굵은체에 없는 일본어가 빈칸이던 것을 2026-12-19 2.316에서 고쳤다.
            font.ConfigureExtended(_extendedFace, _extendedFile, Heights[source], weight, style == FontStyle.Italic, style == FontStyle.Underline, style == FontStyle.Strikeout, _extendedBoldFile, _outline);
        }
        return font;
    }

    /// <summary>인트로 자막의 글자 높이다. 갈무리11이 정수 두 배로 그려지고 640×480의 80픽셀 여백에 두 줄이 들어간다.</summary>
    private const int SubtitleHeight = 24;
    /// <summary>자막 전용 글꼴이다. 확장 글꼴이나 이름이 바뀌면 다시 만든다.</summary>
    private BitmapFont? _subtitle;
    /// <summary>인트로 자막에 쓰는 일반 굵기 글꼴을 돌려준다. 원본 슬롯에는 이 크기가 없어 메모리에서 만들고 캐시 파일은 읽지 않는다.</summary>
    /// <returns>현재 언어의 확장 글꼴이 설정된 글꼴이다.</returns>
    /// <remarks>제목 슬롯3은 한국어가 한 배로만 그려져 영상 옆에서 작았다. 2026-12-29 DN 2.494(DN-SUB-02)에서 추가했다.</remarks>
    public BitmapFont Subtitle()
    {
        if (_subtitle is not null) return _subtitle;
        BitmapFont font = _generateSubtitle(_face, SubtitleHeight, RegularWeight, FontStyle.Normal);
        if (!string.IsNullOrEmpty(_extendedFace)) font.ConfigureExtended(_extendedFace, _extendedFile, SubtitleHeight, RegularWeight, false, false, false, string.Empty, _outline);
        return _subtitle = font;
    }

    /// <summary>일반/굵은 외부 글꼴을 설정하고 기존 슬롯도 갱신한다.</summary>
    /// <param name="face">확장 글리프 family 이름이다. 비어 있으면 확장을 끈다.</param>
    /// <param name="fontFile">외부 글꼴 파일의 실행 파일 상대 경로다.</param>
    /// <param name="boldFile">굵기 700 이상용 실제 굵은 파일이다. 비어 있으면 일반 파일을 공유한다.</param>
    /// <param name="regularWeight">참이면 모든 슬롯·굵은 스타일에서 일반 굵기 400과 별도 한일 일반체 캐시를 쓴다. 2026-12-22 DN-FONT-1에서 추가했다.</param>
    public void SetExtendedFace(string face, string fontFile, string boldFile = "", bool regularWeight = false)
    {
        ArgumentNullException.ThrowIfNull(face); ArgumentNullException.ThrowIfNull(fontFile); ArgumentNullException.ThrowIfNull(boldFile);
        _extendedFace = face; _extendedFile = fontFile; _extendedBoldFile = boldFile; _regularWeight = regularWeight; _subtitle = null;
        // 기존 글꼴의 명세를 비워 다음 Get이 새 글꼴로 다시 설정하게 한다. 원본/한일 일반 표의 객체는 각자 유지한다.
        foreach (BitmapFont? font in _fonts)
        {
            if (font is not null) font.ConfigureExtended(string.Empty, string.Empty, 0, 0, false, false, false);
        }
        // 일반 글꼴들의 확장 글꼴 설정을 비운다.
        foreach (BitmapFont? font in _regularFonts)
        {
            if (font is not null) font.ConfigureExtended(string.Empty, string.Empty, 0, 0, false, false, false);
        }
    }

    /// <summary>모든 이전 글리프를 먼저 반납하고 같은 저장소 참조 아래 18개 유효 캐시를 원문 순서로 다시 읽는다.</summary>
    /// <param name="face">요청한 글꼴 이름이다. null은 Arial이며 유효 빈 이름은 null과 다르다.</param>
    /// <remarks>사용법은 글꼴 변경 진입 때 호출한다. 원문 4a39f0도 7칸 전체 Clear를 새 글꼴 생성보다 먼저 수행한다. cpppj BitmapFont.cpp와 같고 2026-12-07 H-1f3a3c에서 추가했다.
    /// 2026-12-22 DN-FONT-1에서 한일 일반체 표도 함께 비운다.</remarks>
    public void Rebuild(string? face)
    {
        Array.Clear(_fonts);
        Array.Clear(_regularFonts); _subtitle = null;
        if (face is null)
        {
            _face = "Arial";
        }
        else
        {
            int end = face.IndexOf('\0');
            _face = end < 0 ? face : face.Substring(0, end);
        }

        // 글꼴 칸 0~6을 돌며 쓸 수 있는 글꼴을 다시 만든다.
        foreach (int slot in new int[] { 0, 1, 2, 3, 4, 5, 6 })
        {
            // 칸마다 글꼴 모양 다섯 가지를 돌며 쓸 수 있는 글꼴을 미리 만든다.
            foreach (FontStyle style in new FontStyle[] { FontStyle.Normal, FontStyle.Italic, FontStyle.Bold, FontStyle.Underline, FontStyle.Strikeout })
            {
                if (Available(slot, style))
                {
                    _ = Get(slot, style);
                }
            }
        }

        CurrentFace = _face.Length <= 31 ? _face : _face.Substring(0, 31);
    }
}
