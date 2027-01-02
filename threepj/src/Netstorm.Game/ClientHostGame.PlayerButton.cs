using Netstorm.Client.Display;
using Netstorm.Client.Gump;

// cpppj/src/client/HudPlayerButtonDraw.cpp(004252b0)의 NSInfo 특수 버튼(참가자 좌석 표시) 그리기다.
namespace Netstorm.Client.Host;

/// <summary>NSInfo 특수 버튼 그리기 부분이다. 2026-12-20 2.342에서 추가했다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>경계·활성 상태를 먼저 읽고 배경, 안쪽 단색, 활성일 때의 표시 그림 순서로 그린다.</summary>
    /// <param name="tree">버튼 노드와 경계를 가진 현재 트리다.</param>
    /// <param name="read">원문 전역(배경 TYPE/프레임, fortGump TYPE) 조회다.</param>
    /// <param name="token">그릴 특수 버튼이다.</param>
    /// <param name="target">현재 표면이다.</param>
    /// <param name="background">같은 표면의 배경·SHP 출력이다.</param>
    /// <remarks>그전에는 장치가 없어 전투 방의 참가자 패널을 그리다 종료했다. 2026-12-20 2.342에서 추가했다.</remarks>
    private void DrawNativePlayerInfoButton(GumpButtonTree tree, Func<uint, uint> read, uint token, GumpPixelTarget target, GumpBackgroundDraw background)
    {
        ScreenRect rectangle = tree.Collection.Bounds(token);
        var node = tree.Node(token) as HudPlayerButtonNode ?? throw new InvalidOperationException("PlayerInfo 버튼의 실제 노드 없음");
        // 눌림·값은 배경을 그리기 전에 한 번만 읽는다.
        bool active = node.Value != 0 || node.Pressed != 0;
        background.Background(rectangle, 0x03e40000u, read(0x5ca920), read(0x5ca924));
        uint color = node.UntouchedC0;
        var inner = new ScreenRect(unchecked(rectangle.Left + 2), unchecked(rectangle.Top + 2), unchecked(rectangle.Right - 2), unchecked(rectangle.Bottom - 2));
        target.Fill(inner, color);
        uint type = read(0x5411c8), entry = node.Entry;
        int first = _surfaceGlobals.Storage.Frames[checked((int)type)].Run((byte)'L').First;
        if (!active) return;
        // 선택 표시는 L 구간의 여섯째, 항목 표식이 있으면 일곱째 프레임이며 안쪽 사각형 가운데에 둔다.
        uint selected = unchecked((uint)first + (entry != 0 ? 7u : 6u));
        background.Shape(type, selected, new ScreenPoint(inner.Left + (inner.Right - inner.Left) / 2, inner.Top + (inner.Bottom - inner.Top) / 2));
    }
}
