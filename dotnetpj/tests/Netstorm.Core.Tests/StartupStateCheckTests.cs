using System.Globalization;
using System.Text;
using Netstorm.Core.Original;
using Netstorm.Tests;

// 원문390관측의 실제 호출순서·signed 시각·float32 저장과 선택 예외를 대조한다.
namespace Netstorm.Core.Tests;

/// <summary>RawStartupStateCheck의 실제 원본 기계어 자료와 누락 장치 경계를 확인한다.</summary>
public sealed class StartupStateCheckTests
{
    /// <summary>원문 BYTE 문자열을 같은 소문자 hex로 표시한다.</summary>
    private static string Hex(string text) => Convert.ToHexString(Encoding.Latin1.GetBytes(text)).ToLowerInvariant();
    /// <summary>전달한 double 메모리의8BYTE를 손실 없이 표시한다.</summary>
    private static string DoubleHex(double value) => Convert.ToHexString(BitConverter.GetBytes(value)).ToLowerInvariant();
    /// <summary>390개 관측 모두에서 EAX/부분 pending/모든 선택 효과를 비교한다. 중단 EAX는 비교하지 않는다.</summary>
    [Fact]
    public void All390OriginalObservationsMatchActualParent()
    {
        string[][] rows = X86Fixture.Read("startup-state-check"); Assert.Equal(390, rows.Length);
        // 두 원래 x87 정밀도 자료를 각각 같은 현재 부모의 호출 순서와 비교한다.
        foreach (string[] row in rows)
        {
            string[] fields = row[1].Split(','); uint option = uint.Parse(fields[0], CultureInfo.InvariantCulture); int saved = int.Parse(fields[1], CultureInfo.InvariantCulture);
            double now = BitConverter.ToDouble(Convert.FromHexString(fields[2])); string mutation = fields[3], pending = "BeforeSavedState", completion = "return"; uint result = 0;
            var trace = new List<string>(); int translations = 0, formats = 0;
            // 경계의 선행 관측/변경 뒤에만 명시 예외를 발생시킨다.
            void Emit(string boundary, string value, int count = 1)
            {
                trace.Add(value); if (mutation == "saved-pending" && boundary == "saved") pending = "RestoredPending";
                if (mutation == boundary + "-stop") throw new InvalidOperationException(boundary);
                if (count == 2 && mutation == boundary + "2-stop") throw new InvalidOperationException(boundary + "2");
            }
            try
            {
                result = RawStartupStateCheck.CheckStartupState(new()
                {
                    ConfigInt = key => { Assert.Equal("startupStateCheck", key); Emit("startup-option", "STARTUP-OPTION:" + option); return unchecked((int)option); },
                    ReadSavedState = () => { Emit("saved", "SAVED-STATE:" + saved); return saved; }, WallSeconds = () => { Emit("time", "TIME:" + DoubleHex(now)); return now; },
                    Translate = text => { Emit("translate", "TRANSLATE:" + Hex(text), ++translations); return text; },
                    FormatButtons = (format, yes, no) => { Assert.Equal("Yes", yes); Assert.Equal("No", no); Emit("format", "FORMAT:" + Hex(format), ++formats); return "ExplicitButtons"; },
                    FormatWarning = (format, minutes, buttons) => { Assert.Equal("ExplicitButtons", buttons); Emit("format", "FORMAT:" + Hex(format) + ":elapsed64=" + DoubleHex(minutes), ++formats); return "ExplicitWarning"; },
                    Tell = (text, first, second) => { Assert.Equal(0u, first); Assert.Equal(0u, second); Emit("tell", "TELL:" + Hex(text) + ":0:0"); },
                });
            }
            catch (InvalidOperationException stopped) { completion = stopped.Message; }
            Assert.Equal(row[2], completion); Assert.Equal(row[4], Hex(pending)); Assert.Equal(row[5]["STARTUP:editor=1;".Length..], string.Join(';', trace));
            if (completion == "return") Assert.Equal(uint.Parse(row[3], CultureInfo.InvariantCulture), result);
        }
    }
    /// <summary>0옵션만 실제 reader를 생략하며 reader0에서도 벽시각 호출을 생략하지 않는다.</summary>
    [Fact]
    public void SelectedReaderIsRequiredAndZeroResultStillReadsWall()
    {
        Assert.Equal(0u, RawStartupStateCheck.CheckStartupState(new() { ConfigInt = _ => 0 }));
        Assert.Throws<InvalidOperationException>(() => RawStartupStateCheck.CheckStartupState(new() { ConfigInt = _ => 1 }));
        int walls = 0; Assert.Equal(0u, RawStartupStateCheck.CheckStartupState(new() { ConfigInt = _ => 1, ReadSavedState = () => 0, WallSeconds = () => { walls++; return 700; } })); Assert.Equal(1, walls);
    }
}
