namespace Netstorm.Client.Input; // 세계에 허용된 방향키의 회전·이동 순서다.

/// <summary>cpppj UserInput.cpp의 11.01 방향키 카메라 이동이다.</summary>
public static class CameraArrowInput
{
    /// <summary>방향키 한 사건의 논리 화면 이동량이다.</summary>
    public const int Step = 32;

    /// <summary>상위 표시 비트를 제외한 현재 사건이 네 방향키인지 판정한다.</summary>
    public static bool IsArrow(InputEvent input)
    {
        uint code = input.Code & 0x03ffffffu;
        return code is 0x250000u or 0x260000u or 0x270000u or 0x280000u;
    }

    /// <summary>세계 입력으로 허용된 방향키를 정지·뗌·조각 회전 뒤 카메라 이동에 전달한다.</summary>
    /// <param name="input">현재 실제 큐 사건이다.</param>
    /// <param name="paused">같은 현재 게임 시계의 정지 여부다.</param>
    /// <param name="rotate">활성 조각이 현재 키를 소비하면 참이다.</param>
    /// <param name="move">같은 실제 카메라에 논리 픽셀 이동을 요청한다.</param>
    /// <returns>방향키를 처리했으면 참이다. 상위 UI의 허용 여부는 호출자가 먼저 정한다.</returns>
    public static bool Dispatch(InputEvent input, Func<bool> paused, Func<InputEvent, bool> rotate, Action<int, int> move)
    {
        ArgumentNullException.ThrowIfNull(paused); ArgumentNullException.ThrowIfNull(rotate); ArgumentNullException.ThrowIfNull(move);
        if (!IsArrow(input)) return false;
        if ((input.Code & InputCode.Release) != 0 || paused()) return true;
        if (rotate(input)) return true;
        (int x, int y) = (input.Code & 0x03ffffffu) switch
        {
            0x250000u => (-Step, 0), 0x260000u => (0, -Step),
            0x270000u => (Step, 0), 0x280000u => (0, Step),
            _ => throw new InvalidOperationException("방향키 판정 불일치")
        };
        move(x, y); return true;
    }
}
