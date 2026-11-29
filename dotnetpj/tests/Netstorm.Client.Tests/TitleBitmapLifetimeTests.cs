using System.Globalization;
using Netstorm.Assets;
using Netstorm.Client.Display;
using Netstorm.Client.Host;
using Netstorm.Core.Original;
using Netstorm.Tests;

// 제품 결과로 기대값을 만들지 않고 독립 x86 전체 효과열과 실제 파일 경로를 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>원문 타이틀의 세 공유 치수·반납·paint/예약 및 부분 실패를 대조한다.</summary>
public sealed class TitleBitmapLifetimeTests
{
    /// <summary>독립 관측의 불투명 bitmap 주소 시작값이다.</summary>
    private const uint BitmapBase = 0x12003000;
    /// <summary>선택된 적재/팔레트 직전 중단을 구별한다.</summary>
    private sealed class Stop(string reason) : Exception(reason);
    /// <summary>signed로 표기된 -1도 원래 DWORD 비트로 읽는다.</summary>
    private static uint U(string value) => unchecked((uint)long.Parse(value, CultureInfo.InvariantCulture));
    /// <summary>원문의 네 raw DWORD로 사각형을 기록한다.</summary>
    private static string Rect(ScreenRect rect) => Words([unchecked((uint)rect.Left), unchecked((uint)rect.Top), unchecked((uint)rect.Right), unchecked((uint)rect.Bottom)]);
    /// <summary>현재 표의 모든 DWORD를 원문 십진수로 기록한다.</summary>
    private static string Words(IEnumerable<uint> words) => string.Join(',', words.Select(value => value.ToString(CultureInfo.InvariantCulture)));
    /// <summary>fixture 본문을 검사 이름에 노출하지 않고 독립33행을 각각 실행한다.</summary>
    public static IEnumerable<object[]> Cases() => Enumerable.Range(0, 33).Select(index => new object[] { index });

    /// <summary>원문33행의 전체 trace·표·현재 번호·깊이·게임 시각과 뒤136BYTE 보존을 대조한다.</summary>
    [Theory]
    [MemberData(nameof(Cases))]
    public void IndependentNative33(int rowIndex)
    {
        string[][] rows = X86Fixture.Read("title-bitmap-lifetime"); Assert.Equal(33, rows.Length);
        string[] row = rows[rowIndex], p = row[0].Split(','); Assert.Equal(8, row.Length); Assert.Equal(7, p.Length);
        uint mode = U(p[0]), skip = U(p[3]), fail = U(p[4]), seed = U(p[6]);
        int width = unchecked((int)U(p[1])), height = unchecked((int)U(p[2]));
        var current = new IntBox { Value = unchecked((int)U(p[5])) }; var depth = new UIntBox { Value = 3 };
        double game = 7.25, clock = 0; uint pops = 0; uint[] slots = new uint[8]; byte[] next = Enumerable.Repeat((byte)0xa5, 144).ToArray();
        // 입력 표는 명시 원문 주소이며 각 반복의 값도 그대로 유지한다.
        for (int index = 0; index < slots.Length; index++) slots[index] = seed != 0 || mode == 1 ? BitmapBase + (uint)index * 4 : 0;
        var events = new List<string>(); string outcome = "ok";
        // 복사의 signed 인자도 같은 DWORD 비트로 기록한다.
        void Copy(TitleBitmapCopy copy, string name) => events.Add(name + ":" + Words([unchecked((uint)copy.X), unchecked((uint)copy.Y), copy.Bitmap, unchecked((uint)copy.Stride), unchecked((uint)copy.Source.Left), unchecked((uint)copy.Source.Top), unchecked((uint)copy.Source.Right), unchecked((uint)copy.Source.Bottom)]));
        var hooks = new TitleBitmapHooks
        {
            Pump = () => events.Add("P"), Input = () => { uint code = skip != 0 && ++pops == skip ? 65u : 0; if (skip == 0) ++pops; events.Add("I:" + code); return code; },
            Game = () => { events.Add("Gtime:123.5"); return 123.5; },
            Wall = () => { double value = clock; string text = value.ToString(CultureInfo.InvariantCulture); events.Add("W:" + (text.Contains('.') ? text : text + ".0")); clock += 1.25; return value; },
            Load = (string literal, ref int w, ref int h) =>
            {
                events.Add("N:" + literal); uint index = literal == "title0.gif" ? 0u : literal == "title6.gif" ? 6u : 7u; events.Add("G:" + index);
                if (fail == index + 1) throw new Stop("load" + index);
                w = index == 0 ? 100 : index == 6 ? 120 : 111; h = index == 0 ? 80 : index == 6 ? 90 : 81; return BitmapBase + index * 4;
            },
            Palette = literal => { events.Add("N:" + literal); events.Add("A:" + literal); if (fail == 20) throw new Stop("palette"); },
            Clip = rect => events.Add("C:" + Rect(rect)), Lock = () => events.Add("L"), Unlock = () => events.Add("U"), Present = () => events.Add("V"), Flip = () => events.Add("F"),
            FrontLock = () => events.Add("FL"), FrontUnlock = () => events.Add("FU"), Copy = copy => Copy(copy, "B"), FrontCopy = copy => Copy(copy, "FB"),
            Fill = (rect, color) => events.Add("Z:" + Rect(rect) + "," + color), Release = token => events.Add("R:" + token),
        };
        var globals = new TitleBitmapGlobals { Bitmaps = slots, Current = current, PaintDepth = depth, Width = () => width, Height = () => height, SetGameSeconds = value => game = value };
        try { if (mode == 0) TitleBitmapLifetime.Run(globals, hooks); else if (mode == 1) TitleBitmapLifetime.Redraw(globals, hooks); else TitleBitmapLifetime.Request(next); }
        catch (Stop failure) { outcome = failure.Message; }
        Assert.Equal(row[1], outcome); Assert.Equal(U(row[2]), unchecked((uint)current.Value)); Assert.Equal(U(row[3]), depth.Value);
        Assert.Equal(double.Parse(row[4], CultureInfo.InvariantCulture), game); Assert.Equal(row[5], Words(slots)); Assert.Equal(row[6], events.Count == 0 ? "-" : string.Join(';', events)); Assert.Equal(row[7], Convert.ToHexString(next).ToLowerInvariant());
    }

    /// <summary>잠금 callback이 바꾼 실제 현재 번호·표·화면 크기를 재조회한다.</summary>
    [Fact]
    public void RedrawReadsCurrentValuesAfterFrontLock()
    {
        uint[] slots = new uint[8]; slots[1] = 5; var current = new IntBox { Value = 1 }; int width = 640, height = 480; TitleBitmapCopy? copied = null; bool unlocked = false;
        var globals = new TitleBitmapGlobals { Bitmaps = slots, Current = current, PaintDepth = new(), Width = () => width, Height = () => height, SetGameSeconds = _ => throw new Stop("game") };
        TitleBitmapLifetime.Redraw(globals, new()
        {
            FrontLock = () => { current.Value = 7; slots[7] = 29; width = 1024; height = 768; }, FrontCopy = copy => copied = copy, FrontUnlock = () => unlocked = true,
        });
        Assert.Equal(new TitleBitmapCopy(0, 0, 29, 1024, new(0, 0, 1024, 768)), copied); Assert.True(unlocked);
    }

    /// <summary>반납 뒤 매번의 실제 화면 크기를 읽고 입력 중단도 stale 표와 게임 시각을 보존한다.</summary>
    [Fact]
    public void InterruptedCleanupUsesDimensionsAfterLastRelease()
    {
        uint[] slots = new uint[8]; slots[0] = 3; slots[7] = 9; int width = 640, height = 480; var depth = new UIntBox { Value = uint.MaxValue }; ScreenRect? filled = null;
        var globals = new TitleBitmapGlobals { Bitmaps = slots, Current = new(), PaintDepth = depth, Width = () => width, Height = () => height, SetGameSeconds = _ => throw new Stop("game") };
        var freed = new List<uint>();
        TitleBitmapLifetime.Run(globals, new()
        {
            Clip = _ => { }, Pump = () => { }, Input = () => 65, Release = token => { freed.Add(token); width += 10; height += 20; }, Lock = () => { }, Unlock = () => { }, Fill = (rect, color) => { Assert.Equal(0, color); filled = rect; }, Present = () => { }, Flip = () => { },
        });
        Assert.Equal(new uint[] { 3, 9 }, freed); Assert.Equal(new ScreenRect(0, 0, 660, 520), filled); Assert.Equal(uint.MaxValue, depth.Value); Assert.Equal(-1, globals.Current.Value); Assert.Equal(3u, slots[0]); Assert.Equal(9u, slots[7]);
    }

    /// <summary>미연결 실제 장치는 앞선 번호/깊이/clip/pump를 되돌리지 않고 실패한다.</summary>
    [Fact]
    public void MissingInputRetainsSourcePrefix()
    {
        var current = new IntBox { Value = 7 }; var depth = new UIntBox { Value = 4 }; string trace = "";
        var globals = new TitleBitmapGlobals { Bitmaps = new uint[8], Current = current, PaintDepth = depth, Width = () => 1024, Height = () => 768, SetGameSeconds = _ => throw new Stop("game") };
        Assert.Throws<InvalidOperationException>(() => TitleBitmapLifetime.Run(globals, new() { Clip = _ => trace += 'C', Pump = () => trace += 'P' }));
        Assert.Equal("CP", trace); Assert.Equal(-1, current.Value); Assert.Equal(5u, depth.Value);
    }

    /// <summary>기한 도달은 pump/input을 요구하지 않으며 signed 음수 ms도 그대로 처리한다.</summary>
    [Theory]
    [InlineData(0)]
    [InlineData(-3000)]
    public void ExpiredDeadlineDoesNotPump(int milliseconds) => Assert.False(TitleBitmapLifetime.Wait(milliseconds, new() { Wall = () => 4.25 }));

    /// <summary>서로 다른 유니코드 설치 루트의 세 GIF/두 COL은 같은 상대 이름으로 각자의 자료만 읽는다.</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void RelativeNamesUseSelectedUnicodeInstall(byte color)
    {
        string root = Path.Combine(Path.GetTempPath(), "Netstorm-title-1249-" + Guid.NewGuid().ToString("N"), "설치 " + color);
        Directory.CreateDirectory(Path.Combine(root, "d"));
        try
        {
            var files = GameFileSystem.Open(root); var names = files.FileNameOwner;
            // 세 실제 소비자의 파일명 고리와 원시 GIF FILE 적재를 모두 확인한다.
            foreach (string literal in new[] { "title0.gif", "title6.gif", "title7.gif" })
            {
                File.WriteAllBytes(Path.Combine(root, "d", literal), GifFileReadTests.Input(2, 1, color)); int before = names.Index;
                string path = TitleBitmapFiles.FormatPath(names, literal); Assert.Equal(".\\d\\" + literal, path); Assert.Equal((before + 1) % 10, names.Index);
                int width = -1, height = -1; var image = GifFileRead.ReadImage(files, path, ref width, ref height, () => new WindowsBaseFileDevice());
                Assert.Equal(2, width); Assert.Equal(1, height); Assert.Equal(new[] { color, color }, image.Indices);
            }
            // 같은 COL 경로에도 설치 접두를 중복하지 않는다.
            foreach (string literal in new[] { "title00.col", "title06.col" })
            {
                byte[] bytes = [color, 7, 9]; File.WriteAllBytes(Path.Combine(root, "d", literal), bytes); int before = names.Index;
                string path = TitleBitmapFiles.FormatPath(names, literal); Assert.Equal(".\\d\\" + literal, path); Assert.Equal((before + 1) % 10, names.Index); Assert.Equal(bytes, files.ReadAllBytes(path));
            }
        }
        finally { Directory.Delete(Path.GetDirectoryName(root)!, true); }
    }
}
