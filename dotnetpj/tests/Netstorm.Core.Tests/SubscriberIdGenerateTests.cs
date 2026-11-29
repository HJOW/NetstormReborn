using Netstorm.Core.Original;

// 보존된 원문 입력만 공급해 실제 CRT/현재 플래그와 전체 외부 호출을 대조한다.
namespace Netstorm.Core.Tests;

/// <summary>004bc950의 독립 원문1024관측과 선택 경계의 부분 효과다.</summary>
public sealed class SubscriberIdGenerateTests
{
    /// <summary>명시 외부 장치 중단이며 실패 DWORD 반환과 구별한다.</summary>
    private sealed class Stop : Exception { }
    /// <summary>원문 rand 응답 입력만 구성한다. 후보나 반환 기대값을 계산하지 않는다.</summary>
    private static int Scripted(uint profile, uint ordinal)
    {
        if (ordinal <= 100) return (profile & 1) != 0 ? -1 : int.MaxValue;
        uint index = ordinal - 101, attempt = index / 32, bit = 31 - index % 32;
        uint[] signed = [49, 50, 99, 100, uint.MaxValue, 0xffffff9c, 0x80000000, 0x7fffffff];
        if (profile == 8) return unchecked((int)signed[index % 8]);
        if (profile == 9) return -1; if (profile == 10) return int.MinValue; if (profile == 11) return int.MaxValue;
        if (profile == 12) return new[] { 49, 50, 99, 100 }[index % 4];
        uint[] masks = [65, 0, 64, attempt != 0 ? 65u : 0u, attempt < 15 ? 0u : 65u, uint.MaxValue, 0x80000040, attempt < 15 ? 0x80000040u : 0x80000041u];
        return (masks[profile] & (1u << (int)bit)) != 0 ? 0 : 50;
    }
    /// <summary>앞8입력만으로 장치를 구성하며 두 번 호출의 실제 상태를 이어 쓴다.</summary>
    [Fact]
    public void IndependentNative1024Observations()
    {
        int compared = 0;
        // 각 행의 출력열은 본문 정상/중단 실행 뒤에만 비교한다.
        foreach (string row in File.ReadLines(Path.Combine(AppContext.BaseDirectory, "X86", "subscriber-id-generate-x86.tsv")))
        {
            if (row.Length == 0 || row[0] == '#') continue;
            string[] fields = row.Split('\t'), input = fields[1].Split(','); uint[] raw = input.Take(7).Select(uint.Parse).ToArray();
            UIntBox initialized = new() { Value = raw[1] }, state = new() { Value = raw[2] }; CrtRandom random = CrtRandom.Borrow(state);
            string mutation = input[7]; List<string> trace = [], results = []; uint calls = 0;
            // 명시 외부 응답의 현재 플래그/CRT 변형만 적용한다.
            void Mutate(string boundary)
            {
                int separator = mutation.IndexOf('-'); if (separator < 0) return;
                string trigger = mutation[..separator], action = mutation[(separator + 1)..], name = boundary.TrimEnd("0123456789".ToCharArray());
                if (trigger != boundary && trigger != name) return;
                switch (action)
                {
                    case "stop": throw new Stop();
                    case "init7": initialized.Value = 7; break;
                    case "init0": initialized.Value = 0; break;
                    case "initffffffff": initialized.Value = uint.MaxValue; break;
                    case "crt9": state.Value = 9; break;
                    case "crt0": state.Value = 0; break;
                    default: throw new InvalidOperationException("Subscriber ID 검사 입력 변형 미해석");
                }
            }
            var bound = RawSubscriberIdGenerate.BindSubscriberIdCrtRandom(random, new()
            {
                Time32 = () => { trace.Add("T"); Mutate("time1"); return unchecked((int)raw[3]); },
                Clock = () => { trace.Add("C"); Mutate("clock1"); return raw[4]; },
                Expired = (level, text) => { trace.Add("E:" + level + ':' + text.Replace("\n", "\\n")); Mutate("expired1"); },
            });
            var hooks = bound with
            {
                Seed = value => { trace.Add("S:" + value); Mutate("seed1"); bound.Seed!(value); },
                Next = () => { calls++; trace.Add($"R:{calls}:{initialized.Value}:{state.Value}"); Mutate("rand" + calls); return raw[0] != 0 ? Scripted(raw[5], calls) : bound.Next!(); },
            };
            string status = "normal";
            try
            {
                // 호출별 장치 순번만 초기화하고 실제 CRT/초기화 DWORD는 보존한다.
                for (uint invocation = 0; invocation < raw[6]; invocation++)
                { calls = 0; trace.Add("I:" + (invocation + 1)); results.Add(RawSubscriberIdGenerate.GenerateSubscriberId(initialized, hooks).ToString()); }
            }
            catch (Stop) { status = "stop"; }
            Assert.Equal(fields[2], status); Assert.Equal(fields[3], results.Count == 0 ? "-" : string.Join(',', results));
            Assert.Equal(fields[4], $"{initialized.Value},{state.Value}"); Assert.Equal(fields[5], string.Join(';', trace)); compared++;
        }
        Assert.Equal(1024, compared);
    }
    /// <summary>비선택 시각은 요구하지 않고 시각/seed 뒤 중단과612회 소진의 선행 효과를 보존한다.</summary>
    [Fact]
    public void SelectedDevicesAndPartialEffects()
    {
        UIntBox initialized = new() { Value = 1 }; int calls = 0;
        Assert.Equal(0x07ffffffu, RawSubscriberIdGenerate.GenerateSubscriberId(initialized, new() { Next = () => { calls++; return 0; } })); Assert.Equal(132, calls);
        initialized.Value = 0;
        Assert.Throws<InvalidOperationException>(() => RawSubscriberIdGenerate.GenerateSubscriberId(initialized, new() { Time32 = () => { initialized.Value = 7; return -1; } })); Assert.Equal(7u, initialized.Value);
        UIntBox state = new() { Value = 99 }; CrtRandom random = CrtRandom.Borrow(state);
        var bound = RawSubscriberIdGenerate.BindSubscriberIdCrtRandom(random, new() { Time32 = () => 0, Clock = () => 1 }); initialized.Value = 0;
        Assert.Throws<InvalidOperationException>(() => RawSubscriberIdGenerate.GenerateSubscriberId(initialized, bound with { Seed = value => { initialized.Value = uint.MaxValue; bound.Seed!(value); }, Next = null }));
        Assert.Equal(0u, initialized.Value); Assert.Equal(1u, state.Value);
        initialized.Value = 1; calls = 0;
        Assert.Throws<InvalidOperationException>(() => RawSubscriberIdGenerate.GenerateSubscriberId(initialized, new() { Next = () => { calls++; return 50; } })); Assert.Equal(612, calls);
    }
}
