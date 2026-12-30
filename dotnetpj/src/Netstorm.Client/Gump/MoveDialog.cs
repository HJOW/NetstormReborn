// 창과 단추 같은 화면 요소의 네임스페이스다. 이 파일에는 MoveDialog 형식이 있다.
namespace Netstorm.Client.Gump;

/// <summary>대본 명령 &lt;$MoveDialog,위치&gt;(원문 004c8df0)로 현재 모달 창을 화면 가장자리로 옮긴다. cpppj/src/client/MoveDialog.cpp를 이식했다.</summary>
/// <remarks>전투 결과 창(BattleOver1~6)이 `br`(오른쪽 아래)로 쓴다. 그전에는 명령이 없어 창이 가운데에 남아 승리 그림을 가렸다. (2026-12-25 DN 2.466)</remarks>
public static class MoveDialog
{
    /// <summary>보호 PE 00542aa8의 일반 입력 명령 번호다.</summary>
    public const uint Command = 0x020000ed;

    /// <summary>위치 글자에 맞춰 같은 노드의 좌표를 바꾸고 다시 붙인다.</summary>
    /// <param name="current">현재 모달 창이다. null이면 아무 일도 하지 않는다.</param>
    /// <param name="location">소문자 b·t·r·l의 모음이다. b보다 t, r보다 l이 우선하고 다른 글자와 NUL 뒤는 무시한다.</param>
    /// <param name="screen">떼어 낸 뒤의 실제 화면 크기를 읽는다.</param>
    /// <param name="push">창을 형제 사슬에서 떼는 효과다. 이 안에서 바뀐 크기도 계산에 쓴다.</param>
    /// <param name="attach">x·y로 다시 붙이는 효과다. 부모와 방식은 0이다.</param>
    public static void Run(GumpCreateNode? current, string location, Func<(int Width, int Height)> screen, Action push, Action<float, float> attach)
    {
        if (current is null) return;
        push();
        int nul = location.IndexOf('\0');
        if (nul >= 0) location = location[..nul];
        var (width, height) = screen();
        // 화면 정수에서 창 크기를 뺀 뒤에만 float로 저장한다.
        if (location.Contains('b')) current.Y = (float)((double)height - current.Height);
        if (location.Contains('t')) current.Y = 0;
        if (location.Contains('r')) current.X = (float)((double)width - current.Width);
        if (location.Contains('l')) current.X = 0;
        attach(current.X, current.Y);
    }

    /// <summary>실제 공통 트리의 현재 모달 창에 적용한다. 공통 부착을 쓰며 파생 부착으로 바꾸지 않는다.</summary>
    /// <param name="tree">메뉴와 안내 창이 함께 쓰는 트리다.</param>
    /// <param name="location">대본이 준 위치 글자다.</param>
    public static void Run(GumpButtonTree tree, string location)
    {
        uint token = tree.LifeState.CurrentDialog;
        if (token == 0) return;
        var node = tree.Node(token) ?? throw new InvalidOperationException("MoveDialog의 현재 모달 노드 없음");
        Run(node, location, () => (tree.Create.ScreenWidth, tree.Create.ScreenHeight), () => tree.Tree.Push(token), (x, y) => tree.Tree.Attach(token, x, y, 0, 0));
    }
}
