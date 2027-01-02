// 원본 게임의 규칙과 상태를 옮긴 코드의 네임스페이스다. 이 파일에는 RawBattleResourceOptions 형식이 있다.
namespace Netstorm.Core.Original;

/// <summary>전투 옵션 87바이트에서 주기 SP 수입과 간헐천 보충의 현재 선택값을 읽는다(원본 0041c800/1c840/1c870).</summary>
/// <remarks>사용법: 호출할 때마다 현재 옵션을 넘긴다. 값을 미리 복사해 두지 않는다. 표 밖의 선택은 예외로 거부한다.
/// 2026-12-25 2.470에서 추가했다. 근거: cpppj o/RawBattleResourceOptions.cpp.</remarks>
public static class RawBattleResourceOptions
{
    /// <summary>옵션 물리 크기다.</summary>
    public const int OptionBytes = 87;

    /// <summary>간헐천 보충 간격 선택이 든 옵션 위치다.</summary>
    private const int GeyserPeriodOffset = 19;

    /// <summary>수입 간격 선택이 든 옵션 위치다.</summary>
    private const int IncomePeriodOffset = 20;

    /// <summary>수입 금액 선택이 든 옵션 위치다.</summary>
    private const int IncomeAmountOffset = 21;

    /// <summary>수입 간격(초) 여섯 가지다. 0은 수입 없음이다.</summary>
    private static readonly int[] IncomePeriods = [0, 30, 60, 120, 300, 600];

    /// <summary>한 번에 주는 수입 금액 네 가지다.</summary>
    private static readonly int[] IncomeAmounts = [500, 1000, 2500, 5000];

    /// <summary>간헐천 보충 간격(초) 다섯 가지다. 0은 보충 없음이다.</summary>
    private static readonly int[] GeyserPeriods = [0, 30, 60, 120, 300];

    /// <summary>현재 옵션의 수입 간격(초)을 읽는다.</summary>
    /// <param name="options">현재 87바이트 전투 옵션이다.</param>
    /// <returns>간격이며 0이면 수입이 없다.</returns>
    public static int IncomePeriod(ReadOnlySpan<byte> options) => Read(options, IncomePeriodOffset, IncomePeriods);

    /// <summary>현재 옵션의 수입 금액을 읽는다. 수입 패킷의 검증도 같은 표를 쓴다.</summary>
    /// <param name="options">현재 87바이트 전투 옵션이다.</param>
    /// <returns>한 번에 주는 금액이다.</returns>
    public static int IncomeAmount(ReadOnlySpan<byte> options) => Read(options, IncomeAmountOffset, IncomeAmounts);

    /// <summary>현재 옵션의 간헐천 보충 간격(초)을 읽는다.</summary>
    /// <param name="options">현재 87바이트 전투 옵션이다.</param>
    /// <returns>간격이며 0이면 보충하지 않는다.</returns>
    public static int GeyserPeriod(ReadOnlySpan<byte> options) => Read(options, GeyserPeriodOffset, GeyserPeriods);

    /// <summary>한 옵션 바이트를 표의 값으로 바꾼다.</summary>
    private static int Read(ReadOnlySpan<byte> options, int offset, int[] values)
    {
        if (options.Length != OptionBytes || options[offset] >= values.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(options), "전투 자원 옵션의 실제 표 범위");
        }

        return values[options[offset]];
    }
}
