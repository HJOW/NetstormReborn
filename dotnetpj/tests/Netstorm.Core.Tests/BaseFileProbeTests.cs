using System.Text;
using Netstorm.Assets;
using Netstorm.Core.Original;

// 원문41ab10의 모든 출처 조합과 검색/고리 물리를 전체 대조한다.
namespace Netstorm.Tests;

/// <summary>독립 Native640입력과 선택된 metadata 실패의 검색 수명을 검사한다.</summary>
public sealed class BaseFileProbeTests
{
    /// <summary>첫 NUL 앞 원시 BYTE를 인코딩 변환 없이 직렬화한다.</summary>
    private static string Hex(ReadOnlyMemory<byte> bytes) => Convert.ToHexStringLower(bytes.Span);
    /// <summary>독립9열 중 앞4열만 입력하며 반환·모든 효과·현재/첫 Device 물리 전체를 비교한다.</summary>
    [Fact]
    public void Original640InputsMatchSourcesSearchLifetimeAndBothPhysicalSlots()
    {
        int rows = 0, native = 0;
        // Native의 모든5bit 출처 조합/검색 성공/이전 고리 번호를 각자 새 장면으로 준비한다.
        foreach (string[] row in X86Fixture.Read("file-probe-consumers"))
        {
            Assert.Equal(9, row.Length); byte[] input = X86Fixture.Bytes(row[0]); uint mask = X86Fixture.UInt(row[1]), found = X86Fixture.UInt(row[2]), initial = X86Fixture.UInt(row[3]);
            // 관측의 \root\ 이름은 Linux에서 실제로 있는 전체 경로라 원문과 다르게 읽는 것이 맞다. Windows에는 이런 행이 없다. 2026-12-29 DN 2.506
            if (PortablePath.IsNativeAbsolute(input)) { native++; continue; }
            var names = new RawFileName(); var slots = new ReadOnlyMemory<byte>[10];
            // 같은 실제10칸 물리를 빌리고 한 바퀴 뒤 번호0으로 돌아온다.
            for (int index = 0; index < 10; index++) { names.Format([]); slots[names.Index] = names.CurrentBytes; }
            // 출력 기대 대신 입력이 정한 최초 번호만 설정한다.
            for (uint index = 0; index < initial; index++) names.Format([]);
            bool active = false; var events = new List<string>();
            var search = new FileSpecQueryHooks
            {
                Find = pattern => { Assert.False(active); active = true; events.Add("find:" + Hex(pattern)); return new(found != 0 ? 0x1234u : nuint.MaxValue, "chosen.gif"u8.ToArray()); },
                Close = handle => { Assert.True(active); events.Add($"searchClose:{unchecked((uint)handle)}"); active = false; },
            };
            int end = input.AsSpan().IndexOf((byte)0); ReadOnlyMemory<byte> literal = input.AsMemory(0, end < 0 ? input.Length : end);
            bool patterned = literal.Span.IndexOfAny((byte)'*', (byte)'?') >= 0;
            uint result = RawBaseFileProbe.ProbeBaseFileByPolicy(input, (site, query) =>
            {
                if (patterned) Assert.True(active);
                uint which = (uint)site;
                if (site is BaseFileReadSite.PrimaryArchive or BaseFileReadSite.SecondaryArchive)
                {
                    events.Add($"A:{(site == BaseFileReadSite.SecondaryArchive ? 1 : 0)}:{Hex(query)}"); return (mask & (1u << (int)which)) != 0;
                }
                ReadOnlyMemory<byte> name = site == BaseFileReadSite.DirectDisk ? query : names.Format(new FileNamePart[]
                {
                    new(-2, Encoding.ASCII.GetBytes(site == BaseFileReadSite.PrimaryDisk ? @"C:\base" : @"D:\disc")), new(-3, query),
                });
                events.Add($"D:{which}:{Hex(name)}");
                if ((mask & (1u << (int)which)) == 0) return false;
                events.Add("C:304087040"); return true;
            }, names, search);
            Assert.False(active); Assert.Equal(X86Fixture.UInt(row[4]), result); Assert.Equal(row[5], string.Join(';', events)); Assert.Equal(X86Fixture.Int(row[6]), names.Index);
            Assert.Equal(X86Fixture.Bytes(row[7]), slots[(initial + 1) % 10].ToArray()); Assert.Equal(X86Fixture.Bytes(row[8]), names.CurrentBytes.ToArray()); rows++;
        }
        Assert.Equal(640, rows + native); Assert.True(rows >= 320); if (OperatingSystem.IsWindows()) Assert.Equal(0, native);
    }

    /// <summary>같은 검색을 metadata 예외 뒤 한 번 닫고 미발견으로 숨기거나 고리를 되돌리지 않는다.</summary>
    [Fact]
    public void MetadataFailureClosesActiveSearchAndPreservesDeviceSlot()
    {
        var names = new RawFileName(); bool active = false; int closed = 0;
        var search = new FileSpecQueryHooks
        {
            Find = _ => { active = true; return new(0x1234, "found.gif"u8.ToArray()); },
            Close = handle => { Assert.Equal((nuint)0x1234, handle); Assert.True(active); active = false; closed++; },
        };
        Assert.Throws<IOException>(() => RawBaseFileProbe.ProbeBaseFileByPolicy("d\\*.gif"u8.ToArray(), (_, _) => { Assert.True(active); throw new IOException("명시 metadata 조회 실패"); }, names, search));
        Assert.False(active); Assert.Equal(1, closed); Assert.Equal(1, names.Index);
    }

    /// <summary>formatter 없는 독립 값형 API도 상대 순서와 직접 장치 실패의 fallback 생략을 유지한다.</summary>
    [Fact]
    public void LiteralPolicyKeepsRelativePriorityAndDirectFailure()
    {
        // 결과 기대는 원문 출처 순서로 명시하며 입력은 모든32개 출처 mask다.
        for (uint mask = 0; mask < 32; mask++)
        {
            var visits = new List<BaseFileReadSite>(); uint result = RawBaseFileProbe.ProbeBaseFileByPolicy("movie\\intro.smk"u8.ToArray(), (site, _) => { visits.Add(site); return (mask & (1u << (int)site)) != 0; });
            uint expected = (mask & 4) != 0 ? 2u : (mask & 2) != 0 ? 1u : (mask & 8) != 0 ? 3u : (mask & 16) != 0 ? 4u : 0;
            Assert.Equal(expected, result); Assert.Equal(BaseFileReadSite.PrimaryArchive, visits[0]);
            visits.Clear(); Assert.Equal((mask & 1) != 0 ? 5u : 0u, RawBaseFileProbe.ProbeBaseFileByPolicy("C:\\movie.smk"u8.ToArray(), (site, _) => { visits.Add(site); return (mask & 1) != 0; }));
            Assert.Equal(new[] { BaseFileReadSite.DirectDisk }, visits);
        }
    }
}
