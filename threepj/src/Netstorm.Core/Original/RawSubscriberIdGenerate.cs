// 같은 현재 CRT와 최초 시드 DWORD를 소비하는 원본 ID 생성기다.
namespace Netstorm.Core.Original;

/// <summary>004bc950이 실제 선택하는 시각·CRT·로그 경계다. 자체 난수 상태를 만들지 않는다.</summary>
public sealed record SubscriberIdGenerateHooks
{
    /// <summary>최초 시드에서만 읽는 signed time32다.</summary>
    public Func<int>? Time32 { get; init; }
    /// <summary>time32 복귀 뒤의 현재 CRT clock DWORD다.</summary>
    public Func<uint>? Clock { get; init; }
    /// <summary>같은 현재 CRT의 srand다.</summary>
    public Action<uint>? Seed { get; init; }
    /// <summary>signed rand DWORD다. 부모에서15비트 제한을 추가하지 않는다.</summary>
    public Func<int>? Next { get; init; }
    /// <summary>재시도 소진 로그9다. 복귀하면 실패 DWORD를 반환한다.</summary>
    public Action<int, string>? Expired { get; init; }
}

/// <summary>최초 시드·현재 플래그 증가·매 호출100회 버림·최대16후보의 원본 부모다.</summary>
public static class RawSubscriberIdGenerate
{
    /// <summary>원본 매 호출의 버림 횟수다.</summary>
    private const uint Warmup = 100;
    /// <summary>원본 후보 재시도 횟수다.</summary>
    private const uint Attempts = 16;
    /// <summary>후보 한 개의 signed rand 소비 폭이다.</summary>
    private const uint Bits = 32;
    /// <summary>완성한 후보의 하위27비트 마스크다.</summary>
    private const uint Mask = 0x07ffffff;
    /// <summary>후보는 이 값보다 커야 한다.</summary>
    private const uint Minimum = 64;
    /// <summary>원문 소진 진단의 정확한 본문이다.</summary>
    private const string ExpiredText = "Expired retry count in generateSubId()\n";
    /// <summary>선택한 경계에서만 장치를 요구한다. 선행 쓰기나 CRT 소비를 복구하지 않는다.</summary>
    private static T Need<T>(T? device) where T : class => device ?? throw new InvalidOperationException("Subscriber ID 실제 장치 미연결");

    /// <summary>같은 현재 초기화 DWORD와 CRT를 사용해 ID 또는 실패ffffffff를 반환한다.</summary>
    public static uint GenerateSubscriberId(UIntBox initialized, SubscriberIdGenerateHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(initialized); ArgumentNullException.ThrowIfNull(hooks);
        if (initialized.Value == 0)
        {
            uint seconds = unchecked((uint)Need(hooks.Time32)()), ticks = Need(hooks.Clock)();
            Need(hooks.Seed)(seconds ^ ticks); initialized.Value = unchecked(initialized.Value + 1);
        }
        // 호출마다100회를 버리며 후보 재시도 때 반복하지 않는다.
        for (uint discarded = 0; discarded < Warmup; discarded++) _ = Need(hooks.Next)();
        uint result = uint.MaxValue;
        // 각 후보를 독립적으로 만들어 상위 비트부터 정확히32회를 소비한다.
        for (uint attempt = 0; attempt < Attempts; attempt++)
        {
            uint candidate = 0;
            // signed idiv100의 나머지를50과 비교한다. 음수 응답도 그대로 허용한다.
            for (uint remaining = Bits; remaining != 0; remaining--)
                if (Need(hooks.Next)() % 100 < 50) candidate |= 1u << (int)(remaining - 1);
            candidate &= Mask;
            if (candidate > Minimum) { result = candidate; if (result != uint.MaxValue) return result; break; }
        }
        Need(hooks.Expired)(9, ExpiredText); return result;
    }

    /// <summary>기존 실제 CRT 객체의 두 경계만 연결하고 시각·로그는 보존한다.</summary>
    public static SubscriberIdGenerateHooks BindSubscriberIdCrtRandom(CrtRandom crt, SubscriberIdGenerateHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(crt); ArgumentNullException.ThrowIfNull(hooks);
        return hooks with { Seed = crt.SetState, Next = () => unchecked((int)crt.Next()) };
    }
}
