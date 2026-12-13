namespace Netstorm.Client.Input; // 원본 게임 메뉴의 signed SP 가산 명령을 현재 장부에 전달한다.

/// <summary>cpppj GameMenuActions의 AddSp 모드 관문과 효과 순서다.</summary>
public static class GameMenuAddSp
{
    /// <summary>현재 입력이 원본 SP 가산 명령이면 모드별 숫자를 실제 장부에 전달한다.</summary>
    /// <param name="input">현재 일반 입력 사건이다.</param>
    /// <param name="editor">현재 편집 모드다.</param>
    /// <param name="mission">현재 미션 모드다.</param>
    /// <param name="add">현재 로컬 장부의 실제 SP 가산이다.</param>
    /// <returns>이 명령을 소비했으면 참이다.</returns>
    public static bool Dispatch(InputEvent input, Func<uint> editor, Func<bool> mission, Action<float> add)
    {
        if ((input.Code & 0x03ffffffu) != 0x02000061u) return false;
        if ((input.Code & InputCode.Release) != 0) return true;
        ArgumentNullException.ThrowIfNull(editor); ArgumentNullException.ThrowIfNull(mission); ArgumentNullException.ThrowIfNull(add);
        float amount = editor() != 0 || mission() ? input.Y : 0f; add(amount); return true;
    }
}
