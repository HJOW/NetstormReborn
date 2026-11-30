using System.Globalization;
using System.Text;
using Netstorm.Core.Original;

// 두 원문 타입 부모의 독립432행과 현재 슬롯/전역 재판정을 대조한다.
namespace Netstorm.Core.Tests;

/// <summary>기대 분기를 다시 계산하지 않고 저장된 효과/전체raw/현재 전역과 비교한다.</summary>
public sealed class RawFenceTypeParentTests
{
    /// <summary>원문 DWORD 십진수의 모든 비트를 보존한다.</summary>
    private static uint N(string value) => uint.Parse(value, CultureInfo.InvariantCulture);
    /// <summary>원문 문자열 BYTE의 소문자 hex를 기록한다.</summary>
    private static string HexText(string text) => Convert.ToHexString(Encoding.ASCII.GetBytes(text)).ToLowerInvariant();
    /// <summary>독립 원문432입력에서 정상/중단·진단 후 raw/전역 변경과 전체50BYTE를 비교한다.</summary>
    [Fact]
    public void Native432FullParentsMatch()
    {
        int count = 0;
        // 주석 밖 모든 동결 행을 원래 순서대로 소비한다.
        foreach (string line in File.ReadLines(Path.Combine(AppContext.BaseDirectory, "X86", "fence-type-parent-x86.tsv")))
        {
            if (line.Length == 0 || line[0] == '#') continue;
            string[] row = line.Split('\t'); uint[] a = row[0].Split(',').Select(N).ToArray();
            byte[] raw = Enumerable.Range(0, 50).Select(i => unchecked((byte)(i * 17 + 3))).ToArray(); raw[10] = (byte)a[2];
            uint checking = a[1], type = a[3]; string trace = "", outcome = "return"; var op = a[0] == 0 ? FenceTypeOperation.Rebuild : FenceTypeOperation.Refresh;
            var hooks = new FenceTypeParentHooks
            {
                Assertion = (expression, file, at) =>
                {
                    Assert.Equal("fence.getType() == sunFenceType", expression); Assert.Equal("\\Ns\\O\\Fence.cpp", file);
                    trace = $"D:{HexText(expression)}:{HexText(file)}:{at}";
                    if (a[5] == 0) throw new IOException("명시 진단 중단");
                    if (a[4] == 1) { raw[10] = (byte)type; checking = 0; }
                    if (a[4] == 2) { type = (type & 0xffffff00) | raw[10]; checking = 0; }
                },
                Body = sid => { Assert.Equal(50, sid); if (trace.Length != 0) trace += ";"; trace += op == FenceTypeOperation.Rebuild ? "B:50" : "F:50"; },
            };
            try { RawFenceTypeParent.Run(raw, 50, () => type, new(() => checking), op, hooks); }
            catch (IOException error) { Assert.Equal("명시 진단 중단", error.Message); outcome = "assertion"; }
            Assert.Equal(row[1], trace.Length == 0 ? "-" : trace); Assert.Equal(row[2], Convert.ToHexString(raw).ToLowerInvariant()); Assert.Equal(N(row[3]), checking); Assert.Equal(N(row[4]), type); Assert.Equal(row[5], outcome); count++;
        }
        Assert.Equal(432, count);
    }
    /// <summary>미선택 장치·DWORD 전체·물리 오류를 확인하며 진단 복귀가 현재 함수를 바꾸면 반영한다.</summary>
    [Fact]
    public void SelectedCallbacksAndWholeDwordStayCurrent()
    {
        byte[] raw = new byte[50]; uint type = 136; var hooks = new FenceTypeParentHooks();
        RawFenceTypeParent.Run(raw, 0, () => type, new(), FenceTypeOperation.Rebuild, hooks);
        Assert.Throws<InvalidOperationException>(() => RawFenceTypeParent.Run(raw, 0, () => type, new(true), FenceTypeOperation.Rebuild, hooks));
        hooks.Assertion = (_, _, _) => { raw[10] = 136; hooks.Body = sid => { Assert.Equal(0, sid); type = 137; }; };
        RawFenceTypeParent.Run(raw, 0, () => type, new(0x80000000u), FenceTypeOperation.Refresh, hooks); Assert.Equal(137u, type);
        type = 0xffffff88; hooks.Body = _ => throw new Exception("DWORD를 BYTE로 좁힘");
        RawFenceTypeParent.Run(raw, 0, () => type, new(), FenceTypeOperation.Refresh, hooks);
        Assert.Throws<ArgumentException>(() => RawFenceTypeParent.Run(new byte[49], 0, () => type, new(), FenceTypeOperation.Rebuild, hooks));
        Assert.Throws<ArgumentException>(() => RawFenceTypeParent.Run(raw, 0, () => type, new(), (FenceTypeOperation)99, hooks));
    }
    /// <summary>새 Session 없이 일반 월드 초기화 후에도 같은 장기 역할/타이머 헤더를 유지한다.</summary>
    [Fact]
    public void ActualAuxKeepsBombRolesAndHeaderAcrossGeneralReset()
    {
        var aux = new RawGameAuxState(); Assert.Equal(136u, aux.SunFenceTypeBox.Value); Assert.Equal(new byte[] { 0x7d, 1 }, aux.BombTimerHeader); Assert.Equal(0u, aux.BombTimerInitialLengthBox.Value);
        aux.SunFenceTypeBox.Value = 0xffffff88; aux.BombTimerHeader[0] = 0x33; aux.BombTimerInitialLengthBox.Value = 0x12340005; aux.ResetForGeneralWorld();
        Assert.Equal(0xffffff88u, aux.SunFenceTypeBox.Value); Assert.Equal(0x33, aux.BombTimerHeader[0]); Assert.Equal(0x12340005u, aux.BombTimerInitialLengthBox.Value);
    }
}
