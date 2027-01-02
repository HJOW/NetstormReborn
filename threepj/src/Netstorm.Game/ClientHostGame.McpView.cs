using System.Buffers.Binary;
using System.Text;
using System.Text.Json.Nodes;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Core.Original;

// 4차 MCP의 메시지 창·플레이 조회다. 화면에 있는 값만 읽고 게임 상태를 바꾸지 않는다.
// 이름과 응답 형식은 docs/mcp-dialog-play-contract-20261229.md이며 cpppj CP1591이 기준이다. (2026-12-29 DN 2.502 DN-MCP-05~07에서 추가)
namespace Netstorm.Client.Host;

/// <summary>게임 창을 담당하는 부분 클래스다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>마지막으로 연 지식 화면의 카드 토큰이다. 살아 있는 카드가 있으면 지식 화면이 열려 있다.</summary>
    private IReadOnlyList<uint> _knowledgeCards = [];

    /// <summary>원본 글자 바이트를 첫 NUL 앞까지 화면 글자로 바꾼다.</summary>
    /// <param name="bytes">라벨·본문·섹션의 원본 바이트다.</param>
    private static string McpText(ReadOnlySpan<byte> bytes) { int end = bytes.IndexOf((byte)0); return ExtendedText.DecodeDisplayText(end < 0 ? bytes : bytes[..end]).Replace('\n', ' ').Replace('\r', ' ').Replace('\t', ' '); }

    /// <summary>실제 트리에 붙어 있고 보이며 닫히는 중이 아닌 노드인지 본다.</summary>
    /// <param name="node">볼 노드다.</param>
    private static bool McpShown(GumpCreateNode? node) => node is { Parent: not 0 } && (node.Flags & 1) != 0 && (node.Flags & 0x10000) == 0;

    /// <summary>TYPE 설명을 화면 언어로 바꾼다. 조회 한 번에 같은 글자를 여러 번 바꾸지 않게 표를 함께 쓴다.</summary>
    /// <param name="cache">이번 조회 동안만 쓰는 번역 표다.</param>
    /// <param name="source">영어 원문이다.</param>
    private string McpTranslate(Dictionary<string, string> cache, string source)
    {
        if (source.Length == 0) return "";
        if (!cache.TryGetValue(source, out string? text)) cache.Add(source, text = McpText(Encoding.Latin1.GetBytes(TranslateNativeChatText(source))));
        return text;
    }

    /// <summary>명령 번호와 인자 글자로 언어와 무관한 단추 이름을 만든다. 예: 0x02000089, 0x02000095:TryAgain.</summary>
    /// <param name="command">단추의 명령 번호다.</param>
    /// <param name="parameter">명령 인자다. 문자열 고리에 있는 토큰만 글자로 붙인다.</param>
    private string McpKey(uint command, uint parameter)
    {
        string argument = "";
        if (parameter > 100) try { argument = McpText(Encoding.Latin1.GetBytes(_scriptStrings.Resolve(parameter))); } catch (ArgumentOutOfRangeException) { } // 숫자 인자와 이미 덮어쓴 토큰은 빈 값이다.
        return argument.Length == 0 ? $"0x{command:x8}" : $"0x{command:x8}:{argument}";
    }

    /// <summary>화면 사각형의 가운데를 누를 좌표로 넣는다.</summary>
    /// <param name="item">좌표를 넣을 객체다.</param>
    /// <param name="rect">화면 사각형이다.</param>
    private static JsonObject McpPoint(JsonObject item, ScreenRect rect) { item["x"] = (rect.Left + rect.Right) / 2; item["y"] = (rect.Top + rect.Bottom) / 2; return item; }

    /// <summary>서식 있는 글자 조각 사슬을 한 줄로 이어 붙인다.</summary>
    /// <param name="head">첫 조각 토큰이다.</param>
    private string McpFragments(uint head)
    {
        var fragments = _htmlText!.Fragments.Fragments; var line = new List<byte>();
        // 그림과 서식은 빼고 글자만 차례로 읽는다.
        for (uint part = head; part != 0; part = fragments[part].Next) { ReadOnlySpan<byte> bytes = fragments[part].Text; int end = bytes.IndexOf((byte)0); line.AddRange(end < 0 ? bytes : bytes[..end]); }
        return McpText(line.ToArray());
    }

    /// <summary>메뉴 하나의 줄을 위에서 아래로 넣는다. 제목과 구분선처럼 고를 수 없는 줄은 enabled가 거짓이다.</summary>
    /// <param name="tree">창 트리다.</param>
    /// <param name="token">메뉴 토큰이다.</param>
    /// <param name="output">줄을 더할 배열이다.</param>
    private void McpMenuItems(GumpButtonTree tree, uint token, JsonArray output)
    {
        var menu = (MenuGumpNode)tree.Node(token)!; ScreenPoint position = tree.Collection.Position(token);
        // 실제 항목 수만큼 읽는다.
        for (int index = 0; index < menu.ItemCount && index < menu.Items.Count; index++)
        {
            MenuGumpItem item = menu.Items[index]; string label = item.Styled != 0 ? McpFragments(item.Styled) : McpText(item.Label);
            if (label.Length == 0) continue;
            bool horizontal = (menu.MenuFlags & 0x40000) != 0; int top = position.Y + (int)menu.Offsets[index];
            ScreenRect rect = horizontal ? new(position.X + (int)(index * menu.ItemWidth), position.Y, position.X + (int)((index + 1) * menu.ItemWidth), position.Y + (int)menu.Height)
                : new(position.X, top, position.X + (int)menu.Width, top + (int)menu.Heights[index]);
            var entry = new JsonObject
            {
                ["index"] = output.Count, ["kind"] = "menuItem", ["label"] = label, ["key"] = item.Command != 0 ? McpKey(item.Command, item.Parameter) : "",
                ["enabled"] = (item.Command != 0 || item.ChildId != 0) && (item.Flags & 0x200) == 0,
            };
            if (item.ChildId != 0) entry["submenu"] = true; // 하위 메뉴를 여는 줄도 누를 수 있다.
            output.Add(McpPoint(entry, rect));
        }
    }

    /// <summary>창 하나의 자식을 차례로 읽어 본문·단추·입력 칸을 모은다.</summary>
    /// <param name="tree">창 트리다.</param>
    /// <param name="root">창 토큰이다.</param>
    /// <param name="active">지금 누를 수 있는 창인지다.</param>
    /// <param name="modal">다른 입력을 막는 창인지다.</param>
    private JsonObject McpWindow(GumpButtonTree tree, uint root, bool active, bool modal)
    {
        GumpCreateNode node = tree.Node(root)!; var html = node as HtmlWindowGumpNode; var help = node as QuickHelpWindowNode; var save = node as SaveFortNameDialogNode; var maps = node as MapListWindowNode;
        var buttons = new JsonArray(); var inputs = new JsonArray(); var lines = new List<string>(); var captions = new List<(int Y, int X, string Text)>(); var pending = new Stack<uint>([root]); int visited = 0;
        // 부모에서 자식으로, 형제는 원래 순서로 내려간다.
        while (pending.Count != 0)
        {
            uint token = pending.Pop(); if (++visited > 4096) throw new InvalidOperationException("창 조회의 자식 연결 순환");
            GumpCreateNode? current = tree.Node(token); if (current is null || (token != root && !McpShown(current))) continue;
            if (current is StoneButtonGumpNode stone && token != root)
            {
                uint command = stone.Command, parameter = 0; string label = McpText(stone.Label);
                // 부모 HTML 창이 가진 실제 명령을 쓴다.
                // HTML 창의 컨트롤에서 이 단추를 찾아 실제 명령과 인수를 가져온다.
                if (html is not null) for (int row = 0; row < html.ControlCount && row < html.Controls.Length; row++) if (html.Controls[row].Child == token) { command = html.Controls[row].Command; parameter = html.Controls[row].Parameter; }
                string key = html is not null ? McpKey(command, parameter)
                    : help is not null ? (token == help.BackButton ? "back" : token == help.LearnButton ? (help.LearnType != 0 ? "sacrifice" : "ok") : token == help.CancelButton ? "cancel" : "")
                    : save is not null ? (token == save.Ok ? "ok" : token == save.Cancel ? "cancel" : "")
                    : maps is not null ? (token == maps.Create ? "ok" : token == maps.Cancel ? "cancel" : token == maps.PreviousPage ? "previousPage" : token == maps.NextPage ? "nextPage" : "") : "";
                bool pager = maps is not null && (token == maps.PreviousPage || token == maps.NextPage); if (pager) label = token == maps!.PreviousPage ? "Previous Page" : "Next Page"; // 글자가 없는 화살표라 이름을 붙여 준다. (2027-01-01 DN-MAPLIST-2)
                if (label.Length == 0 && (html is null || !html.Controls.Any(control => control.Child == token))) continue; // 스크롤 막대의 화살표는 창의 단추가 아니다.
                buttons.Add(McpPoint(new JsonObject { ["index"] = buttons.Count, ["kind"] = "button", ["label"] = label, ["key"] = key, ["enabled"] = active && (!pager || (stone.ButtonFlags & 1) == 0) }, tree.Collection.Bounds(token))); continue;
            }
            if (current is MenuGumpNode) McpMenuItems(tree, token, buttons);
            uint buffer = current is ScrollingTextGumpNode body ? body.Buffer : 0;
            // 메뉴의 제목은 본문이 아니므로 뺀다.
            // 창 본문의 줄을 하나씩 글자 목록에 옮긴다.
            if (buffer != 0 && tree.Node(current.Parent) is not MenuGumpNode) foreach (uint head in _htmlText!.Buffers.Binding(buffer).State.HardLines) lines.Add(McpFragments(head).TrimEnd());
            if (current is TextGumpNode { Head: not 0 } caption && tree.Node(current.Parent) is not MenuGumpNode) { ScreenPoint at = tree.Collection.Position(token); captions.Add((at.Y, at.X, McpFragments(caption.Head).TrimEnd())); } // 이름 입력 창과 접속 창의 한 줄 글자다.
            if (current is TextEntryGumpNode) inputs.Add(McpPoint(maps is not null ? new JsonObject { ["value"] = McpText(Encoding.Latin1.GetBytes(maps.Query)) } : new JsonObject(), tree.Collection.Bounds(token)));
            // 노드의 자식들을 연결 순서대로 모은다.
            var children = new List<uint>(); for (uint child = current.Child; child != 0; child = tree.Node(child)!.Next) children.Add(child);
            // 먼저 연결된 자식부터 처리되도록 거꾸로 스택에 넣는다.
            for (int index = children.Count - 1; index >= 0; index--) pending.Push(children[index]);
        }
        lines.InsertRange(0, captions.Order().Select(caption => caption.Text)); // 한 줄 글자는 만든 순서가 거꾸로라서 화면 위에서 아래로 놓는다.
        if (!active) foreach (JsonNode? button in buttons) button!["enabled"] = false; // 위 창에 가려 누를 수 없다.
        var text = new StringBuilder(); int blank = 0;
        // 그림 자리를 채우던 빈 줄이 이어지면 한 줄만 남긴다.
        foreach (string line in lines) { if (line.Length == 0) { blank++; continue; } if (text.Length != 0) text.Append(blank != 0 ? "\n\n" : "\n"); text.Append(line); blank = 0; }
        string whole = text.ToString(); int split = whole.IndexOf('\n');
        bool loading = html is not null && node.Serial == _htmlWindows?.State.TransientSerial && NativeMissionLoadingOpen();
        var window = new JsonObject
        {
            ["id"] = node.Serial, ["kind"] = html is not null ? (loading ? "loading" : "message") : help is not null ? "help" : save is not null ? "saveName" : maps is not null ? "mapList" : "window", ["modal"] = modal,
            ["title"] = split < 0 ? whole : whole[..split], ["text"] = whole, ["buttons"] = buttons, ["inputs"] = inputs,
        };
        if (maps is not null) { window["page"] = maps.View.Page + 1; window["pages"] = maps.View.Pages; window["found"] = maps.View.Found; } // 맵 목록 창의 페이지와 찾은 수다.
        return window;
    }

    /// <summary>떠 있는 창을 맨 위부터 읽는다. 지식 화면은 닫는 단추 하나만 가진 창으로 넣는다.</summary>
    private JsonArray McpWindows()
    {
        var output = new JsonArray(); if (_mainMenu is not { } menu || _htmlText is null) return output;
        GumpButtonTree tree = menu.Tree; var roots = new List<uint>();
        // 입력을 막는 창을 위에서부터 모은다.
        for (uint index = tree.LifeState.DialogCount; index-- > 0;) { uint token = tree.LifeState.Dialogs[index]; if (token != 0 && McpShown(tree.Node(token)) && !roots.Contains(token)) roots.Add(token); }
        int modal = roots.Count;
        // 입력을 막지 않는 HTML 창을 뒤에 더한다.
        foreach (uint token in tree.Create.Entries.Order()) if (token != 0 && tree.Node(token) is HtmlWindowGumpNode other && McpShown(other) && !roots.Contains(token)) roots.Add(token);
        bool mainMenu = _missionSession is null;
        // 메인 메뉴의 바탕처럼 글자·단추·입력 칸이 모두 없는 창은 뺀다.
        for (int order = 0; order < roots.Count; order++)
        {
            JsonObject window = McpWindow(tree, roots[order], modal == 0 || order == 0, order < modal);
            if (!mainMenu || window["text"]!.GetValue<string>().Length != 0 || window["buttons"]!.AsArray().Count != 0 || window["inputs"]!.AsArray().Count != 0) output.Add(window);
        }
        uint[] cards = [.. _knowledgeCards.Where(token => McpShown(tree.Node(token)))];
        if (modal == 0 && cards.Length != 0)
        {
            int x = _driver.Screen.Width - 120, y = _driver.Screen.Height - 120;
            // 카드 밖을 누르면 닫힌다. 화면 끝은 틀이라 안쪽에서 카드와 겹치지 않는 첫 높이를 고른다. Esc는 위쪽 메뉴를 함께 열어 정지가 남으므로 쓰지 않는다.
            for (int at = y; at > 48; at -= 16) if (!cards.Any(token => { ScreenRect r = tree.Collection.Bounds(token); return x >= r.Left && x < r.Right && at >= r.Top && at < r.Bottom; })) { y = at; break; }
            output.Add(new JsonObject
            {
                ["id"] = tree.Node(cards[0])!.Serial, ["kind"] = "knowledge", ["modal"] = false, ["title"] = "", ["text"] = "",
                ["buttons"] = new JsonArray(new JsonObject { ["index"] = 0, ["kind"] = "outside", ["label"] = "", ["key"] = "close", ["enabled"] = true, ["x"] = x, ["y"] = y }), ["inputs"] = new JsonArray(),
            });
        }
        return output;
    }

    /// <summary>지금 게임을 스스로 멈춘 미션 안내 창이 있는지다. 그 창이 닫히면 풀린다.</summary>
    private bool McpScriptHeld => (_nativeGuideOwner?.Runtime ?? _nativeTutorialRuntime)?.Gate.ScriptPaused is not (null or 0);

    /// <summary>netstorm_dialog 응답이다. 떠 있는 창, 그 창 때문에 멈췄는지, 맨 위 창의 섹션 이름을 준다.</summary>
    private JsonObject NativeMcpDialog()
    {
        JsonArray dialogs = McpWindows(); bool open = dialogs.Count != 0, paused = _clientClock.Clock.IsPaused();
        string section = open && dialogs[0]!["kind"]!.GetValue<string>() == "message" && _startup is { } startup ? McpText(startup.TellState.Current) : ""; // 다른 종류의 창이면 앞서 연 섹션이라 넣지 않는다.
        return new JsonObject { ["open"] = open, ["pausesGame"] = open && paused && (McpScriptHeld || _clientClock.UiPauseHeld), ["gamePaused"] = paused, ["section"] = section, ["dialogs"] = dialogs };
    }

    /// <summary>보이는 메뉴를 연 순서로 읽는다. 메인 메뉴의 단추도 메뉴 하나로 넣는다.</summary>
    /// <param name="mainMenu">메인 메뉴 화면이면 참이다. 메시지 창이 떠 있으면 단추가 가려지므로 거짓이다.</param>
    private JsonArray McpMenus(bool mainMenu)
    {
        var output = new JsonArray(); if (_mainMenu is not { } menu || _htmlText is null) return output;
        GumpButtonTree tree = menu.Tree;
        // 토큰은 만든 순서라서 하위 메뉴가 뒤에 온다.
        foreach (uint token in tree.Create.Entries.Order())
        {
            if (token == 0 || tree.Node(token) is not MenuGumpNode node || node.Parent == 0) continue;
            bool visible = true;
            // 닫혔거나 숨긴 조상이 있으면 뺀다.
            for (uint current = token; visible && current != 0; current = tree.Node(current)!.Parent) visible = (tree.Node(current)!.Flags & 0x10001) == 1;
            if (!visible) continue;
            var items = new JsonArray(); McpMenuItems(tree, token, items); output.Add(new JsonObject { ["object"] = node.Object, ["items"] = items });
        }
        if (mainMenu && menu.DescribeButtons() is { Count: > 0 } buttons)
        {
            bool enabled = _htmlMenus?.HasOpenPopup() != true && tree.LifeState.DialogCount == 0; var items = new JsonArray(); var cache = new Dictionary<string, string>();
            // key는 언어와 무관한 영어 이름이다.
            foreach ((string name, ScreenRect bounds) in buttons) items.Add(McpPoint(new JsonObject { ["index"] = items.Count, ["kind"] = "button", ["label"] = McpTranslate(cache, name), ["key"] = name, ["enabled"] = enabled }, bounds));
            output.Add(new JsonObject { ["object"] = 0, ["items"] = items });
        }
        return output;
    }

    /// <summary>netstorm_view 응답이다. 다음 행동을 정하는 데 필요한 상태를 화면에 보이는 범위에서 준다.</summary>
    /// <param name="arguments">owner·relation·type·area·on_screen·terrain·limit로 객체를 거르는 인자다.</param>
    private JsonObject NativeMcpViewState(JsonObject arguments)
    {
        JsonArray windows = McpWindows(); string top = windows.Count == 0 ? "" : windows[0]!["kind"]!.GetValue<string>(); HostSession? session = _missionSession;
        string phase = _nativeLoadingActive || top == "loading" ? "loading" : top == "message" ? (McpScriptHeld ? "briefing" : "dialog") : session is null ? "menu" : "mission";
        var view = new JsonObject
        {
            ["phase"] = phase, ["frame"] = _driver.Frame, ["gameSeconds"] = _clientClock.Frame.Value.Game, ["paused"] = _clientClock.Clock.IsPaused(),
            ["mission"] = session is null ? null : CurrentMissionScript?.Name, ["dialogOpen"] = windows.Count != 0, ["menus"] = McpMenus(phase == "menu"),
            ["screen"] = new JsonObject { ["width"] = _driver.Screen.Width, ["height"] = _driver.Screen.Height },
        };
        if (session is null || !NativeGameMenuSessionReady(session) || _worldSprites is null || _nativeLoadingActive) { view["objects"] = new JsonArray(); view["deck"] = new JsonArray(); view["truncated"] = false; return view; }
        uint owner = session.MissionPlayer.BattleOwner; ScreenRect rect = NativeMapView(); var camera = session.Gameplay.Camera.Snapshot; var pointer = Poll(0); var cell = RawCameraView.ScreenToWorld(camera, pointer.X, pointer.Y);
        var cache = new Dictionary<string, string>(); var types = _surfaceGlobals.Storage.Types;
        view["localOwner"] = owner; view["stormPower"] = owner is >= 1 and <= 8 ? (double)BitConverter.UInt32BitsToSingle(session.Sp.Get(owner)) : null;
        view["camera"] = new JsonObject { ["x"] = camera.Pixels[0], ["y"] = camera.Pixels[1] };
        view["mapRect"] = new JsonObject { ["left"] = rect.Left, ["top"] = rect.Top, ["right"] = rect.Right, ["bottom"] = rect.Bottom };
        view["pointer"] = new JsonObject { ["x"] = pointer.X, ["y"] = pointer.Y, ["cellX"] = (double)cell.X, ["cellY"] = (double)cell.Y }; view["selected"] = session.Gameplay.Selection.Selected.Value;
        var drop = session.Gameplay.Cursor;
        if (drop.LockDepth == 0 && drop.Preview != 0 && drop.Type < (uint)types.Count)
        {
            var held = types[(int)drop.Type]; view["holding"] = new JsonObject { ["typeId"] = drop.Type, ["type"] = held.AssetName.Length == 0 ? held.Name : held.AssetName, ["name"] = McpTranslate(cache, held.Description), ["legal"] = drop.Legal != 0 };
        }
        else view["holding"] = null;
        view["objects"] = McpObjects(session, arguments, cache, rect, out bool truncated); view["truncated"] = truncated;
        view["deck"] = _missionProduction?.Describe(text => McpTranslate(cache, text)) ?? []; return view;
    }

    /// <summary>현재 월드의 객체를 번호 순서로 거르고 읽는다. 상대의 스톰파워나 AI 판단은 넣지 않는다.</summary>
    /// <param name="session">읽을 월드다.</param>
    /// <param name="arguments">거르는 인자다.</param>
    /// <param name="cache">이번 조회의 번역 표다.</param>
    /// <param name="view">화면에서 지도가 보이는 영역이다.</param>
    /// <param name="truncated">한도를 넘어 줄였으면 참이다.</param>
    private JsonArray McpObjects(HostSession session, JsonObject arguments, Dictionary<string, string> cache, ScreenRect view, out bool truncated)
    {
        var output = new JsonArray(); truncated = false; var types = _surfaceGlobals.Storage.Types; uint local = session.MissionPlayer.BattleOwner, bridge = _surfaceGlobals.Storage.Links.BridgeType; bool paused = _clientClock.Clock.IsPaused();
        // 인수에서 문자열 값을 읽으며 없으면 빈 문자열이다.
        string Word(string name) => arguments[name] is JsonValue value && value.TryGetValue(out string? text) ? text : "";
        // 인수에서 참·거짓 값을 읽으며 없으면 거짓이다.
        bool Flag(string name) => arguments[name] is JsonValue value && value.TryGetValue(out bool flag) && flag;
        // area 인수의 경계 값을 읽으며 없으면 fallback을 쓴다.
        double Edge(string name, double fallback) => arguments["area"]?[name] is JsonValue value && double.TryParse(value.ToJsonString(), System.Globalization.CultureInfo.InvariantCulture, out double number) ? number : fallback;
        long wantedOwner = Automation.McpProtocol.Number(arguments["owner"], -1); string wantedType = Word("type"), wantedRelation = Word("relation"); bool terrain = Flag("terrain"), visibleOnly = Flag("on_screen");
        int limit = (int)Math.Clamp(Automation.McpProtocol.Number(arguments["limit"], 200), 1, 1000); double left = Edge("left", 0), top = Edge("top", 0), right = Edge("right", 256), bottom = Edge("bottom", 256);
        int Pick(int px, int py) => session.OwnerMode.Challenge ? PickNativeMetaWorldObject(px, py) : PickNativeMissionWorldObject(px, py); // 실제 클릭과 같은 고르기다.
        // 살아 있는 파일 자산 객체만 번호 순서로 본다.
        for (int sid = RawSidPool.FirstOrdinary; sid < session.Pool.Capacity; sid++)
        {
            ReadOnlySpan<byte> raw = session.Pool.Slot(sid); int type = raw[10]; if ((raw[11] & 3) != 0 || type < 70 || type >= types.Count) continue;
            var record = types[type]; string name = record.AssetName.Length == 0 ? record.Name : record.AssetName; uint owner = raw[34];
            bool ground = (record.Flags1 & 0x8000000) != 0 || type == bridge || (record.Flags2 & 4) != 0 || record.Name is "edgeFarm" or "bridgeConnector"; // 섬 바닥, 섬 가장자리 장식, 다리와 그 이음이다.
            if ((ground && !terrain) || name.Equals("noisland", StringComparison.OrdinalIgnoreCase)) continue;
            string relation = owner == 0 ? "neutral" : owner == local ? "self" : owner < 9 && local < 9 && session.Alliances[local * 9 + owner] != 0 ? "ally" : "enemy";
            if ((wantedOwner >= 0 && wantedOwner != owner) || (wantedType.Length != 0 && !name.Equals(wantedType, StringComparison.OrdinalIgnoreCase)) || (wantedRelation.Length != 0 && wantedRelation != relation)) continue;
            float x = BinaryPrimitives.ReadSingleLittleEndian(raw[14..]), y = BinaryPrimitives.ReadSingleLittleEndian(raw[18..]); if (x < left || x > right || y < top || y > bottom) continue;
            if (_worldSprites!.BodyBounds(sid, session.Gameplay.Camera.Snapshot) is not { } rect) continue; // 화면에 그리지 않는 객체다.
            bool onScreen = rect.Right > view.Left && rect.Left < view.Right && rect.Bottom > view.Top && rect.Top < view.Bottom; if (visibleOnly && !onScreen) continue;
            if (output.Count >= limit) { truncated = true; break; }
            var item = new JsonObject
            {
                ["sid"] = sid, ["typeId"] = type, ["type"] = name, ["name"] = McpTranslate(cache, record.Description), ["owner"] = owner, ["relation"] = relation,
                ["cellX"] = (double)x, ["cellY"] = (double)y, ["mobile"] = (record.Flags2 & 0x10000) != 0, ["onScreen"] = onScreen,
            };
            if (session.Reward.HasHitPoints(sid)) { item["hp"] = BinaryPrimitives.ReadInt32LittleEndian(raw[26..]); item["maxHp"] = session.Reward.MaxHitPoints(sid); }
            if ((record.Flags2 & 0x10000000) != 0) item["resource"] = BinaryPrimitives.ReadUInt16LittleEndian(raw[12..]); // 간헐천에 남은 양이다.
            if ((record.Flags2 & 0x230000) != 0 && session.PriestWorld.Carrier.FindContained(sid, 0x20, 0, 0) is not 0 and var content)
            {
                int kind = BinaryPrimitives.ReadUInt16LittleEndian(session.Pool.Slot(content)[18..]); item["carrying"] = kind < types.Count ? types[kind].Name : "";
            }
            // 누르면 이 객체가 골라지는 점을 가운데부터 찾는다. 다른 객체에 가려 있으면 넣지 않는다.
            if (onScreen)
            {
                ScreenPoint? point = null; int middleX = (rect.Left + rect.Right) / 2, middleY = (rect.Top + rect.Bottom) / 2; if (paused || Pick(middleX, middleY) == sid) point = new(middleX, middleY); // 정지 중에는 아무것도 고를 수 없으므로 가운데를 알려 주기만 한다.
                int stepX = Math.Max(2, (rect.Right - rect.Left) / 8), stepY = Math.Max(2, (rect.Bottom - rect.Top) / 8);
                for (int py = rect.Top + 1; py < rect.Bottom && point is null; py += stepY) for (int px = rect.Left + 1; px < rect.Right && point is null; px += stepX) if (Pick(px, py) == sid) point = new(px, py); // 8칸 격자로 훑는다.
                if (point is { } place) { item["x"] = place.X; item["y"] = place.Y; }
            }
            output.Add(item);
        }
        return output;
    }
}
