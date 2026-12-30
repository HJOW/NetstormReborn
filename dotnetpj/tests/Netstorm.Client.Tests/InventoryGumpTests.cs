using System.Buffers.Binary;
using System.Globalization;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Core.Original;
using Netstorm.Tests;
using static Netstorm.Client.Tests.InventoryRawSupport;

namespace Netstorm.Client.Tests; // 실제 생성/목록/점멸의 전체 원본 상태를 대조한다.

/// <summary>독립170격자/196덱열/110점멸과 실제 공통 처리기의 조합 검사다.</summary>
/// <remarks>2026-12-16 DN-DECKCOL-1a에서 196행 fixture를, DN-DECKCOL-1b에서 최소2열 정책을 추가했다.</remarks>
public sealed class InventoryGumpTests
{
    /// <summary>원본 관측의 단일 노드 주소다.</summary>
    private const uint Token = 0x12401000;
    /// <summary>첫 원본 자식 주소다.</summary>
    private const uint Born = 0x12403000;
    /// <summary>명시 외부 입력과 실제 기본 생성기를 공급한다.</summary>
    private sealed class Scene
    {
        /// <summary>같은 실제 내용물 물리다.</summary>
        public readonly RawSidPool Pool = new(24000, true);
        /// <summary>같은 실제 순회 정책이다.</summary>
        public readonly ContainedFinderState Finder = new();
        /// <summary>같은 단일 등록표다.</summary>
        public readonly GumpCreateState Create = new() { Serial = 23 };
        /// <summary>실제 같은 격자 주소다.</summary>
        public readonly InventoryGridNode Grid = InventoryRawSupport.Grid(Canary(196));
        /// <summary>실제 생성한 항목의 주소 순서다.</summary>
        public readonly SortedDictionary<uint, InventoryItemNode> Items = [];
        /// <summary>실제 같은 기본 생성기다.</summary>
        public readonly GumpCreate Factory;
        /// <summary>원문과 같은 외부 장치다.</summary>
        public readonly InventoryGumpHooks Hooks;
        /// <summary>현재 실제 처리기다.</summary>
        public readonly InventoryGump Handler;
        /// <summary>현재 외부 커서/부모/반환/범위 응답이다.</summary>
        public uint Cursor, Parent = 50, Forward, BaseReturn, Inside;
        /// <summary>현재 명시 벽시계다.</summary>
        public double Now;
        /// <summary>전체 원문 효과 순서다.</summary>
        public string Trace = "";
        /// <summary>동일 파생 저장소에 실제 기본 생성과 목록 검색을 연결한다.</summary>
        public Scene(bool item = false)
        {
            Factory = new(Create, new() { Node = t => item ? Items.GetValueOrDefault(t) : t == Token ? Grid : Items.GetValueOrDefault(t) });
            Hooks = new()
            {
                Grid = t => t == Token ? Grid : null, Item = t => Items.GetValueOrDefault(t), Assertion = text => Event("Assert," + Hex(text)),
                ClearChildren = t => { Assert.Equal(Token, t); Event("Clear"); }, BaseAttach = (t, x, y, parent, mode) => { Assert.Equal(Token, t); Event("BaseAttach", B(x), B(y), parent, mode); },
                AllocateItem = size => { Assert.Equal(192, size); uint t = Born + (uint)Items.Count * 256; Items.Add(t, Item(Canary(192))); Event("New", (uint)size, t); return t; },
                Attach = (t, x, y, parent, mode) => { if (t == Token) Event("V", B(x), B(y), parent, mode); else Event("ItemAttach", t, B(x), B(y), parent, mode); },
                Push = t => { Assert.Equal(Token, t); Event("Push"); }, Bind = (t, sid) => { Assert.Equal(Token, t); Event("Bind", sid); Grid.Object = sid; },
                Idle = (t, enabled) => { Assert.True(enabled); Event("Idle", t, 1); (item ? Items[t] : t == Token ? Grid : (GumpCreateNode)Items[t]).Flags |= 0x80; },
                Now = () => { Event("Now"); return Now; }, ContentParent = sid => { Event("Parent", sid); return Parent; },
                Forward = (t, code, first, second) => { Assert.Equal(Token, t); Event("Forward", code, first, second); return Forward; },
                BaseHandle = (t, code, first, second) => { Assert.Equal(Token, t); Event("BaseHandle", code, first, second); return BaseReturn; },
                Local = (t, code, point) => { Assert.Equal(Token, t); Event("Local", code, unchecked((uint)point.X), unchecked((uint)point.Y)); return (7.5f, -3.25f); },
                Inside = (t, point) => { Assert.Equal(Token, t); Event("Inside", B(point.X), B(point.Y)); return Inside != 0; }, CancelCursor = () => Event("Cancel"),
            };
            Handler = new(Create, Factory, Pool, Finder, new() { CursorPoint = () => new(7, -3), CursorFlags = () => Cursor }, Hooks);
        }
        /// <summary>호출 인자의 전체 DWORD만 기록한다.</summary>
        public void Event(string name, params uint[] args) { if (Trace.Length != 0) Trace += ';'; Trace += name + string.Concat(args.Select(value => "," + value.ToString(CultureInfo.InvariantCulture))); }
        /// <summary>입력 flags/slot을 실제 목록 WORD와 내용물 바이트에 쓴다.</summary>
        public void Contents(string text)
        {
            var parts = text == "-" ? [] : text.Split(';'); BinaryPrimitives.WriteUInt16LittleEndian(Raw(Pool, 50)[6..], (ushort)(parts.Length == 0 ? 0 : 100));
            // 원문 입력 순서의 실제 next/종류/flags/slot만 쓴다.
            for (int i = 0; i < parts.Length; i++) { var fields = parts[i].Split(':'); var raw = Raw(Pool, 100 + i); raw[10] = 6; BinaryPrimitives.WriteUInt16LittleEndian(raw[4..], (ushort)(i + 1 < parts.Length ? 101 + i : 0)); BinaryPrimitives.WriteUInt16LittleEndian(raw[20..], (ushort)U(fields[0])); raw[23] = (byte)U(fields[1]); }
        }
    }
    /// <summary>독립170관측의 전체0xc4/0xc0·반환·모든 생성 항목/순서를 대조한다.</summary>
    [Fact]
    public void Native170GridItemLayoutEventsAndWholeMemory()
    {
        int count = 0;
        // 각 관측은 독립 명시 입력이며 기대 출력은 비교에만 사용한다.
        foreach (var row in Rows("inventory-grid"))
        {
            Assert.Equal(6, row.Length); var s = new Scene(row[0] == "Item"); string result = "-", encoded = "";
            if (row[0] == "Grid") { var a = Inputs(row[1]); result = s.Handler.ConstructGrid(Token, unchecked((int)a[0]), unchecked((int)a[1]), a[2]).ToString(CultureInfo.InvariantCulture); }
            else if (row[0] == "Item") { var a = row[1].Split(','); s.Now = double.Parse(a[4], CultureInfo.InvariantCulture); uint content = U(a[2]); BinaryPrimitives.WriteUInt16LittleEndian(Raw(s.Pool, (int)content)[20..], (ushort)U(a[3])); s.Items.Add(Token, Item(Canary(192))); result = s.Handler.ConstructItem(Token, F(U(a[0])), F(U(a[1])), content).ToString(CultureInfo.InvariantCulture); encoded = Encode(s.Items[Token]); s.Items.Clear(); }
            else
            {
                s.Handler.ConstructGrid(Token, 2, 6, 8); s.Grid.Object = 50; s.Grid.X = 1.25f; s.Grid.Y = -2.5f; s.Trace = "";
                if (row[0] == "Attach") { var parts = row[1].Split('|'); var a = Inputs(parts[0]); s.Grid.MinimumColumns = unchecked((int)a[0]); s.Grid.MinimumRows = unchecked((int)a[1]); s.Grid.ContentMask = a[2]; s.Grid.Fixed = a[3]; s.Grid.ItemScale = F(a[4]); s.Grid.RequireImageHit = a[5]; s.Grid.BaseWidth = F(a[6]); s.Grid.BaseHeight = F(a[7]); s.Grid.Width = F(a[8]); s.Grid.Height = F(a[9]); s.Contents(parts[1]); s.Handler.AttachGrid(Token, 5, 6, 0, a[10]); }
                else if (row[0] == "Handle") { var a = Inputs(row[1]); s.Parent = a[1]; BinaryPrimitives.WriteUInt16LittleEndian(Raw(s.Pool, 100)[20..], (ushort)a[2]); s.Inside = a[3]; s.Cursor = a[4]; s.Grid.AcceptedCursor = a[5]; s.Forward = a[6]; s.BaseReturn = a[7]; result = s.Handler.HandleGrid(Token, a[0], 100, 9).ToString(CultureInfo.InvariantCulture); }
                else { Assert.Equal("Gone", row[0]); s.Handler.ParentGone(Token, U(row[1])); }
            }
            if (encoded.Length == 0) encoded = Encode(s.Grid); string children = s.Items.Count == 0 ? "-" : string.Join(';', s.Items.Select(pair => pair.Key.ToString(CultureInfo.InvariantCulture) + "=" + Encode(pair.Value)));
            string trace = string.Join(';', row[5].Split(';').Where(value => value != "Next" && value != "Begin,50")); Assert.Equal(row[2], result); Assert.Equal(row[3], encoded); Assert.Equal(row[4], children); Assert.Equal(trace, s.Trace.Length == 0 ? "-" : s.Trace); count++;
        }
        Assert.Equal(170, count);
    }
    /// <summary>정책이 꺼진 AttachGrid가 196행 전체를 원본과 같게 낸다.</summary>
    /// <remarks>2026-12-16 DN-DECKCOL-1a에서 추가했다. CP1464 fixture 등록과 원본 경로 대조용이며 정책 기본값(false) 그대로 둔다.</remarks>
    [Fact]
    public void Native196DeckColumnsPolicyOffMatchesOriginal()
    {
        int count = 0;
        // 170행과 같은 원문 경로이며 정책이 꺼져 있으므로 같은 결과가 나와야 한다.
        foreach (var row in Rows("inventory-deck-columns-1464"))
        {
            Assert.Equal(6, row.Length); var s = new Scene(row[0] == "Item"); string result = "-", encoded = "";
            if (row[0] == "Grid") { var a = Inputs(row[1]); result = s.Handler.ConstructGrid(Token, unchecked((int)a[0]), unchecked((int)a[1]), a[2]).ToString(CultureInfo.InvariantCulture); }
            else if (row[0] == "Item") { var a = row[1].Split(','); s.Now = double.Parse(a[4], CultureInfo.InvariantCulture); uint content = U(a[2]); BinaryPrimitives.WriteUInt16LittleEndian(Raw(s.Pool, (int)content)[20..], (ushort)U(a[3])); s.Items.Add(Token, Item(Canary(192))); result = s.Handler.ConstructItem(Token, F(U(a[0])), F(U(a[1])), content).ToString(CultureInfo.InvariantCulture); encoded = Encode(s.Items[Token]); s.Items.Clear(); }
            else
            {
                s.Handler.ConstructGrid(Token, 2, 6, 8); s.Grid.Object = 50; s.Grid.X = 1.25f; s.Grid.Y = -2.5f; s.Trace = "";
                // 정책이 꺼진 기본값(false)을 그대로 둔다. 1b의 정책 켜짐과 구별한다.
                Assert.False(s.Grid.MinimumTwoColumns);
                if (row[0] == "Attach") { var parts = row[1].Split('|'); var a = Inputs(parts[0]); s.Grid.MinimumColumns = unchecked((int)a[0]); s.Grid.MinimumRows = unchecked((int)a[1]); s.Grid.ContentMask = a[2]; s.Grid.Fixed = a[3]; s.Grid.ItemScale = F(a[4]); s.Grid.RequireImageHit = a[5]; s.Grid.BaseWidth = F(a[6]); s.Grid.BaseHeight = F(a[7]); s.Grid.Width = F(a[8]); s.Grid.Height = F(a[9]); s.Contents(parts[1]); s.Handler.AttachGrid(Token, 5, 6, 0, a[10]); }
                else if (row[0] == "Handle") { var a = Inputs(row[1]); s.Parent = a[1]; BinaryPrimitives.WriteUInt16LittleEndian(Raw(s.Pool, 100)[20..], (ushort)a[2]); s.Inside = a[3]; s.Cursor = a[4]; s.Grid.AcceptedCursor = a[5]; s.Forward = a[6]; s.BaseReturn = a[7]; result = s.Handler.HandleGrid(Token, a[0], 100, 9).ToString(CultureInfo.InvariantCulture); }
                else { Assert.Equal("Gone", row[0]); s.Handler.ParentGone(Token, U(row[1])); }
            }
            if (encoded.Length == 0) encoded = Encode(s.Grid); string children = s.Items.Count == 0 ? "-" : string.Join(';', s.Items.Select(pair => pair.Key.ToString(CultureInfo.InvariantCulture) + "=" + Encode(pair.Value)));
            string trace = string.Join(';', row[5].Split(';').Where(value => value != "Next" && value != "Begin,50")); Assert.Equal(row[2], result); Assert.Equal(row[3], encoded); Assert.Equal(row[4], children); Assert.Equal(trace, s.Trace.Length == 0 ? "-" : s.Trace); count++;
        }
        Assert.Equal(196, count);
    }

    /// <summary>실제 표시 개수 24/25 경계·빈 슬롯·mask 제외와 기존 3열을 정책 켜짐에서 확인한다.</summary>
    /// <remarks>2026-12-16 DN-DECKCOL-1b에서 추가했다. CP1465 InventoryGump_DenseUnitDeckPolicy 대응이다.</remarks>
    [Fact]
    public void DenseUnitDeckPolicyCountsActualItems()
    {
        // 높이·항목 수·슬롯 간격·기대 열/행이다. 빈 슬롯은 개수 하한과 별도로 원본 행 범위를 유지한다.
        uint[][] cases =
        [
            [810, 0, 1, 1, 6], [810, 1, 1, 1, 6], [810, 24, 1, 1, 24], [810, 25, 1, 2, 13],
            [810, 48, 1, 2, 24], [626, 48, 1, 2, 24], [554, 48, 1, 2, 24], [266, 48, 1, 3, 16],
            [810, 24, 2, 1, 47], [810, 25, 2, 2, 25],
        ];
        // 항목 수와 격자 높이를 바꾼 경우마다 촘촘한 유닛 덱의 배치 정책을 확인한다.
        foreach (var c in cases)
        {
            var s = new Scene(); s.Handler.ConstructGrid(Token, 1, 6, 8); s.Grid.Object = 50; s.Grid.MinimumTwoColumns = true;
            s.Grid.BaseWidth = s.Grid.Width = 80; s.Grid.BaseHeight = s.Grid.Height = c[0];
            string contents = "";
            // 격자 개수와 슬롯 범위를 분리할 수 있게 일부 사례는 한 칸씩 비운다.
            for (uint i = 0; i < c[1]; i++) { if (contents.Length != 0) contents += ';'; contents += "8:" + (i * c[2]); }
            if (contents.Length != 0) contents += ';'; contents += "64:255"; s.Contents(contents);
            var positions = new Dictionary<uint, float[]>();
            // 실제 자식 가상 부착의 현재 좌표이며 기대 배치를 주입하지 않는다.
            s.Hooks.Attach = (t, x, y, parent, mode) => { Assert.Equal(Token, parent); Assert.Equal(0u, mode); positions[t] = [x, y]; };
            s.Handler.AttachGrid(Token, 5, 6, 0, 0);
            float width = 80f / c[3], height = c[0] / (float)c[4];
            // 같은 새 격자의 칸 크기와 항목 수·부착 좌표를 확인한다.
            Assert.Equal(width, s.Grid.CellWidth); Assert.Equal(height, s.Grid.CellHeight); Assert.Equal(c[1], (uint)s.Items.Count); Assert.Equal((int)c[1], positions.Count);
            // 배치된 각 항목의 번호가 범위 안이고 크기와 부착 좌표가 맞는지 검사한다.
            foreach (var pair in s.Items)
            {
                uint index = pair.Value.Content - 100, slot = index * c[2];
                Assert.True(index < c[1]);
                // 실제 항목 크기는 새 격자 칸 크기를 그대로 쓴다.
                Assert.Equal(width, pair.Value.Width); Assert.Equal(height, pair.Value.Height);
                Assert.Equal(positions[pair.Key][0], (slot % c[3]) * width);
                Assert.Equal(positions[pair.Key][1], (slot / c[3]) * height);
            }
        }
    }

    /// <summary>정책은 원본 고정 다리 격자에 적용하지 않으며 생성자를 다시 부르면 기본 원본 모드로 돌아간다.</summary>
    /// <remarks>2026-12-16 DN-DECKCOL-1b에서 추가했다. CP1465 InventoryGump_DensePolicyIgnoresFixedBridgeGridAndResets 대응이다.</remarks>
    [Fact]
    public void DensePolicyIgnoresFixedBridgeGridAndResets()
    {
        // UI에서 선택 가능한 다리 2/4/6개는 새 표시 정책이 켜져도 기존 고정 2열/36높이를 유지한다.
        foreach (uint slots in new uint[] { 2, 4, 6 })
        {
            var s = new Scene();
            s.Grid.MinimumTwoColumns = true; s.Handler.ConstructGrid(Token, 2, (int)(slots / 2), 64); Assert.False(s.Grid.MinimumTwoColumns);
            s.Grid.Object = 50; s.Grid.MinimumTwoColumns = true; s.Grid.Fixed = 1; s.Grid.BaseWidth = s.Grid.Width = 80; s.Grid.BaseHeight = s.Grid.Height = slots * 18;
            string contents = "";
            // 실제 지원하는 후보 수만 입력하며 생성되는 항목 수를 그대로 확인한다.
            for (uint i = 0; i < slots; i++) { if (contents.Length != 0) contents += ';'; contents += "64:" + i; }
            s.Contents(contents); s.Handler.AttachGrid(Token, 0, 26, 0, 0);
            Assert.Equal(40f, s.Grid.CellWidth); Assert.Equal(36f, s.Grid.CellHeight); Assert.Equal((int)slots, s.Items.Count);
        }
    }

    /// <summary>같은 격자를 48개 2열에서 높이 축소 후 3열로 재배치하고 24/25/0/48개로 다시 붙인다.</summary>
    /// <remarks>2026-12-16 DN-DECKCOL-1b에서 추가했다. CP1465 InventoryGump_DenseRebuildAndResize 대응이며 트리 수명 반납 대신 같은 목록 다시 세기로 확인한다.</remarks>
    [Fact]
    public void DenseRebuildAndResizeCountsActualItems()
    {
        var s = new Scene(); s.Handler.ConstructGrid(Token, 1, 6, 8); s.Grid.Object = 50; s.Grid.MinimumTwoColumns = true;
        s.Grid.BaseWidth = s.Grid.Width = 80; s.Grid.BaseHeight = s.Grid.Height = 810;
        string contents = "";
        // 편집 전체 48개와 같은 연속 슬롯 입력이다.
        for (uint i = 0; i < 48; i++) { if (contents.Length != 0) contents += ';'; contents += "8:" + i; }
        s.Contents(contents); s.Handler.AttachGrid(Token, 0, 26, 0, 0);
        Assert.Equal(40f, s.Grid.CellWidth); Assert.Equal(48, s.Items.Count);
        // 높이를 줄이면 원본 3열로 재배치된다. 검사 하네스의 ClearChildren은 실제 수명 반납을 하지 않으므로 이전 항목을 비운다.
        s.Items.Clear(); s.Grid.BaseHeight = s.Grid.Height = 266; s.Handler.AttachGrid(Token, 0, 26, 0, 0);
        Assert.Equal(80f / 3, s.Grid.CellWidth); s.Items.Clear();
        // 내용물을 24/25 경계 양쪽·빈 목록·48개로 바꿔 현재 목록을 다시 센다.
        foreach (uint count in new uint[] { 24, 25, 0, 48 })
        {
            contents = "";
            // 항목 수만큼 내용물 문자열을 세미콜론으로 이어 만든다.
            for (uint i = 0; i < count; i++) { if (contents.Length != 0) contents += ';'; contents += "8:" + i; }
            s.Items.Clear(); s.Contents(contents.Length == 0 ? "-" : contents); s.Grid.BaseHeight = s.Grid.Height = 810; s.Handler.AttachGrid(Token, 0, 26, 0, 0);
            Assert.Equal((int)count, s.Items.Count);
            Assert.Equal(count > 24 ? 40f : 80f, s.Grid.CellWidth);
        }
    }

    /// <summary>110관측의 현재 시각 재조회·표시 앞뒤·Idle500칸·내용물 비트·실제 dirty 요청을 대조한다.</summary>
    [Fact]
    public void Native110BlinkWholeStateIdleTableContentAndActualDirtyRegions()
    {
        int count = 0;
        // 같은 실제 기본 위치/가시성/수명 처리를 사용하고 원문 출력은 그대로 대조한다.
        foreach (var row in Rows("inventory-blink"))
        {
            // 관측 행마다 원시 바이트를 복원해 인벤토리 깜빡임 상태를 대조한다.
            Assert.Equal(11, row.Length); byte[] rootRaw = Convert.FromHexString(row[1]); Array.Resize(ref rootRaw, 160); var root = GumpRawSupport.Decode(rootRaw); var item = Item(Convert.FromHexString(row[2])); const uint rootToken = 0x15000000, itemToken = rootToken + 128;
            // 원본이 기록한 두 안정된 주소만 기본/파생에서 공유한다.
            GumpCreateNode? Node(uint token) => token == rootToken ? root : token == itemToken ? item : null;
            var create = new GumpCreateState(); create.Collection.Root = rootToken; var factory = new GumpCreate(create, new() { Node = Node }); var state = new GumpLifetimeState(); if ((item.Flags & 0x80) != 0) state.Idle[0] = itemToken;
            var life = new GumpLifetime(create, state, new() { Node = Node }); var collection = new GumpCollection(create.Collection, new() { Node = Node }); var pool = new RawSidPool(24000, true); Raw(pool, 1).Clear(); Raw(pool, 1)[21] = 255; int calls = 0; string trace = "", requests = ""; var times = row[3].Split(',');
            // 조작 앞의 원문 위치에서 현재 플래그를 기록한다.
            void Event(string name, string value) { if (trace.Length != 0) trace += ';'; trace += name + ',' + item.Flags.ToString(CultureInfo.InvariantCulture) + ',' + value; }
            var redraw = new GumpRedraw(collection, new() { Node = Node, Map = () => default, Invalidate = (rect, flags) => { if (requests.Length != 0) requests += ';'; requests += string.Join(',', unchecked((uint)rect.Left), unchecked((uint)rect.Top), unchecked((uint)rect.Right), unchecked((uint)rect.Bottom), flags); } });
            var hooks = new InventoryGumpHooks
            {
                Item = t => t == itemToken ? item : null, Idle = (t, on) => { Event("idle", on ? "1" : "0"); life.SetIdle(t, on); },
                Now = () => { if (calls == 0 && row[10] != "-") item.BlinkUntil = BitConverter.UInt64BitsToDouble(ulong.Parse(row[10], NumberStyles.HexNumber, CultureInfo.InvariantCulture)); ulong bits = ulong.Parse(times[calls++], NumberStyles.HexNumber, CultureInfo.InvariantCulture); double value = BitConverter.UInt64BitsToDouble(bits); Event("clock", bits.ToString("x16", CultureInfo.InvariantCulture)); return value; },
                Redraw = (t, erase) => { Event("redraw", erase ? "1" : "0"); redraw.Whole(t, erase ? 1U : 0U); }, ClearBlink = sid => { Assert.Equal(1u, sid); Raw(pool, 1)[21] &= 0xfd; },
            };
            var handler = new InventoryGump(create, factory, pool, new(), new() { CursorPoint = () => default, CursorFlags = () => 0 }, hooks); handler.IdleItem(itemToken);
            Assert.Equal(row[4], Encode(item)); Assert.Equal(row[5], trace.Length == 0 ? "-" : trace); Assert.Equal(Inputs(row[6]), state.Idle); Assert.Equal(U(row[7]), Raw(pool, 1)[21]); Assert.Equal(row[8], requests.Length == 0 ? "-" : requests); Assert.Equal(U(row[9]), (uint)calls); Assert.Equal(Convert.ToHexStringLower(rootRaw), GumpRawSupport.Encode(root)); count++;
        }
        Assert.Equal(110, count);
    }
}
