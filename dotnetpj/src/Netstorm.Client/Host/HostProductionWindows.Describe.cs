using System.Text.Json.Nodes;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;

// 왼쪽 생산 목록을 읽기만 하는 MCP 조회다. (2026-12-29 DN 2.502 DN-MCP-07에서 추가)
namespace Netstorm.Client.Host;

/// <summary>생산 창 가운데 항목 설명을 JSON으로 내보내는 부분 클래스다.</summary>
public sealed partial class HostProductionWindows
{
    /// <summary>화면에 있는 생산 항목의 종류·이름·비용·살 수 있는지·누를 좌표를 읽는다.</summary>
    /// <param name="translate">TYPE 설명을 화면 언어로 바꾸는 함수다.</param>
    /// <returns>만든 순서의 항목 배열이다.</returns>
    /// <remarks>사용법은 netstorm_view가 한 번 부른다. cpppj RawProductionControls::Describe와 같은 필드이며 상태를 바꾸지 않는다. 2026-12-29 DN 2.502에서 추가했다.</remarks>
    public JsonArray Describe(Func<string, string> translate)
    {
        ArgumentNullException.ThrowIfNull(translate); var output = new JsonArray(); uint owner = _context.Gameplay.Player.BattleOwner;
        // 같은 그림의 항목도 내용물마다 하나씩, 만든 순서로 넣는다.
        foreach (uint token in _tree.OwnedNodes(this).Order())
        {
            if (_tree.Node(token) is not InventoryItemNode item || (item.Flags & 1) == 0 || (item.Flags & 0x10000) != 0) continue;
            uint type = Word(item.Content, 18); if (type >= _context.Storage.Types.Count) continue;
            ScreenRect bounds = _tree.Collection.Bounds(token); int width = bounds.Right - bounds.Left, height = bounds.Bottom - bounds.Top; ScreenPoint? point = null;
            // 그림이 있는 점만 눌리므로 자식 그림의 픽셀을 본다.
            // 상대 좌표의 점에 자식 그림의 불투명 픽셀이 있는지 확인한다.
            bool Picture(int x, int y) { for (uint child = item.Child; child != 0; child = _tree.Node(child)!.Next) if (_tree.Node(child) is ImageGumpNode && _image.Hit(child, x, y) != 0) return true; return false; }
            if (Picture(width / 2, height / 2)) point = new(bounds.Left + width / 2, bounds.Top + height / 2);
            // 가운데가 비면 위에서부터 첫 점을 쓴다.
            // 항목 안을 위에서부터 훑어 그림이 있는 첫 점을 누를 위치로 정한다.
            for (int y = 1; y < height && point is null; y++) for (int x = 1; x < width && point is null; x++) if (Picture(x, y)) point = new(bounds.Left + x, bounds.Top + y);
            if (point is not { } place) continue;
            int cost = _context.Gameplay.RequireSession().Reward.TypeCostUnits(type); var record = _context.Storage.Types[(int)type];
            output.Add(new JsonObject
            {
                ["typeId"] = type, ["type"] = record.AssetName.Length == 0 ? record.Name : record.AssetName, ["name"] = translate(record.Description), ["cost"] = cost,
                ["enabled"] = (double)Money(owner) >= cost, ["shape"] = Word(item.Content, 12), ["x"] = place.X, ["y"] = place.Y,
            });
        }
        return output;
    }
}
