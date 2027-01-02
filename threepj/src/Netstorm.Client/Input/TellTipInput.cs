// 팁 창(Tips)의 이전·다음·OK 단추가 보내는 TellTip 명령이다.
namespace Netstorm.Client.Input;

/// <summary>팁 번호를 바꾸고 설정에 적은 뒤 같은 팁 창을 다시 여는 명령이다.</summary>
/// <remarks>근거: cpppj TellTip.cpp의 DispatchTellTip이다. 2026-12-25 DN 2.471에서 추가했다. 그전에는 단추를 눌러도 창만 닫혔다.</remarks>
public static class TellTipInput
{
    /// <summary>TellTip의 실제 명령 번호다.</summary>
    public const uint Command = 0x020000ebu;

    /// <summary>TellTip이면 처리하고 참을 돌려준다. 뗌은 효과 없이 소비한다.</summary>
    /// <param name="input">일반 입력 사건이다. 두 번째 인자가 1이면 이전, 2면 다음, 3이면 OK다.</param>
    /// <param name="tipNumber">현재 팁 번호다. 원문처럼 0 이하로 내려가면 0이다.</param>
    /// <param name="setConfig">설정 이름과 값을 쓰는 처리다.</param>
    /// <param name="tell">안내 창을 여는 처리다. OK(3)이면 부르지 않는다.</param>
    /// <returns>TellTip 명령이면 참이다.</returns>
    public static bool Dispatch(InputEvent input, Netstorm.Core.Original.UIntBox tipNumber, Action<string, string> setConfig, Action<string> tell)
    {
        ArgumentNullException.ThrowIfNull(tipNumber);
        ArgumentNullException.ThrowIfNull(setConfig);
        ArgumentNullException.ThrowIfNull(tell);
        if ((input.Code & 0x03ffffffu) != Command) return false;
        if ((input.Code & InputCode.Release) != 0) return true;
        int parameter = input.Y;
        if (parameter == 1) tipNumber.Value = Floor(unchecked(tipNumber.Value - 1u));
        else if (parameter >= 2) tipNumber.Value = Floor(unchecked(tipNumber.Value + 1u));
        setConfig("tipNumber", unchecked((int)tipNumber.Value).ToString(System.Globalization.CultureInfo.InvariantCulture));
        if (parameter != 3) tell("Tips");
        return true;
    }

    /// <summary>부호 있는 값으로 0 이하면 0으로 막는다.</summary>
    /// <param name="value">감김까지 끝난 새 번호다.</param><returns>실제로 쓸 번호다.</returns>
    private static uint Floor(uint value) => unchecked((int)value) <= 0 ? 0u : value;
}
