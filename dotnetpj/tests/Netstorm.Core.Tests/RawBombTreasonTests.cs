using System.Buffers.Binary;
using System.Globalization;
using System.Text;
using Netstorm.Core.Original;

// 독립 PE157입력과 같은 풀/해시를 사용해 소유권/지지면/이웃 전파를 대조한다.
namespace Netstorm.Core.Tests;

/// <summary>트리즌의 현재 자료 재조회와 부분 실패 접두를 확인한다.</summary>
public sealed class RawBombTreasonTests
{
    /// <summary>관측 입력의 DWORD 숫자를 읽는다.</summary>
    private static uint N(string text) => uint.Parse(text, CultureInfo.InvariantCulture);
    /// <summary>원문 입력의 비정렬 DWORD/WORD를 쓴다.</summary>
    private static void Put(Span<byte> raw, int offset, uint value, int width = 4)
    {
        if (width == 2) BinaryPrimitives.WriteUInt16LittleEndian(raw[offset..], unchecked((ushort)value));
        else BinaryPrimitives.WriteUInt32LittleEndian(raw[offset..], value);
    }
    /// <summary>효과 좌표의 float 저장 비트다.</summary>
    private static uint B(float value) => BitConverter.SingleToUInt32Bits(value);
    /// <summary>CPP 독립 검사와 같은 물리 입력만 공급한다.</summary>
    private sealed class Scene
    {
        /// <summary>부모/대상/받침/후보가 공유하는 실제 풀이다.</summary>
        public RawSidPool Pool { get; } = new(24000);
        /// <summary>실제 칸 위 검색의 네 단계 해시다.</summary>
        public RawSquidHash Hash { get; } = new();
        /// <summary>현재 이름/발자국/genus다.</summary>
        public OriginalTypeRecord[] Types { get; } = new OriginalTypeRecord[188];
        /// <summary>공통 signed 방향 조회가 빌리는188행이다.</summary>
        public RiftTypeFrames[] Frames { get; } = new RiftTypeFrames[188];
        /// <summary>외부 효과가 바꿀 수 있는 현재 전체DWORD 역할이다.</summary>
        public uint[] Roles { get; } = [157, 84, 136, 82, 155, 106];
        /// <summary>독립 장치의 순서/인자 기록이다.</summary>
        public List<string> Events { get; } = [];
        /// <summary>첫 owner 효과의 명시 재진입 입력이다.</summary>
        private readonly bool _mutate;
        /// <summary>첫 owner 효과를 한 번만 바꾸는 입력 상태다.</summary>
        private bool _first = true;
        /// <summary>독립 관측의 입력만 넣고 예상 자격/전파를 계산하지 않는다.</summary>
        public Scene(string[] row)
        {
            int kind = (int)N(row[2]); byte side = (byte)N(row[4]); _mutate = N(row[7]) != 0;
            // 모든 읽기 가능한 현재TYPE/방향을 원문 입력처럼 준비한다.
            for (int i = 0; i < Types.Length; i++) { Types[i] = new() { Name = "T" + i.ToString(CultureInfo.InvariantCulture), FootX = 1, FootY = 1 }; Frames[i] = new([new(side, 65, 0, 0)]); }
            Types[kind].Flags2 = N(row[1]); Types[120].Flags2 = 0x10040000;
            // 독립 원문이 쓰는 다섯 슬롯만 초기화한다.
            foreach (int sid in new[] { 50, 60, 61, 70, 71 }) { Span<byte> raw = Pool.RawSlot(sid); raw.Clear(); Put(raw, 0, 0x11010000); raw[34] = (byte)(sid == 50 || N(row[3]) != 0 ? 2 : 1); }
            Pool.RawSlot(50)[10] = 182; Pool.RawSlot(60)[10] = (byte)kind; Pool.RawSlot(61)[10] = 157; Put(Pool.RawSlot(50), 12, N(row[5]) != 0 ? 60u : 0, 2);
            Position(60, 100.25f, 200.75f); Position(61, 101.5f, 201.5f);
            if (N(row[8]) != 0)
            {
                // 같은 버킷의70→71 체인을 만들어 실제 finder가 순회하게 한다.
                foreach (int sid in new[] { 71, 70 })
                {
                    Span<byte> raw = Pool.RawSlot(sid); raw[10] = (byte)(sid == 70 ? kind == 82 ? 155 : 120 : 121); float y = kind == 82 ? 199 : 200;
                    Position(sid, 100, y); ref ushort head = ref Hash.Bucket(1, 100, y); Put(raw, 4, head, 2); head = (ushort)sid;
                }
            }
        }
        /// <summary>현재 raw Pop 좌표만 변경한다.</summary>
        public void Position(int sid, float x, float y) { Put(Pool.RawSlot(sid), 14, B(x)); Put(Pool.RawSlot(sid), 18, B(y)); }
        /// <summary>명시 외부 효과를 기록하며 제품의 전파 판단을 대신하지 않는다.</summary>
        public BombTreasonHooks Hooks(bool found = false) => new()
        {
            Role = role => Roles[(int)role],
            Owner = (sid, table, owner) =>
            {
                Events.Add(FormattableString.Invariant($"O:{sid}:{table}:{owner}")); Pool.RawSlot(sid)[34] = owner;
                if (_mutate && _first) { Pool.RawSlot(50)[34] = 7; Pool.RawSlot(60)[10] = 136; Put(Pool.RawSlot(60), 0, 0x11010200); } _first = false;
            },
            Refresh = (sid, table) => Events.Add(FormattableString.Invariant($"R:{sid}:{table}")),
            Fence = (sid, rebuild) => Events.Add(FormattableString.Invariant($"F:{sid}:{(rebuild ? 1 : 0)}")),
            Trace = (level, text) => { Assert.Equal(4, level); Events.Add("L:" + Convert.ToHexStringLower(Encoding.UTF8.GetBytes(text))); },
            Find = (x, y, kind) => { Events.Add(FormattableString.Invariant($"Q:{B(x)}:{B(y)}:{kind}")); return found ? 61 : 0; },
            Support = (x, y, owner) => Events.Add(FormattableString.Invariant($"P:{B(x)}:{B(y)}:{owner}")),
            Assertion = (_, file, line) => { Assert.Equal("\\Ns\\O\\Bomb.cpp", file); Events.Add(FormattableString.Invariant($"D:{line}")); },
            Flare = (sid, count, effect, kind, direction) => Events.Add(FormattableString.Invariant($"V:{sid}:{count}:{effect}:{kind}:{direction}")),
        };
        /// <summary>같은 실제 자료를 빌린 본체를 조립한다.</summary>
        public RawBombTreason Body(BombTreasonHooks hooks) => new(Pool, Hash, Types, Frames, hooks);
    }
    /// <summary>독립 원본157입력의 자격·owner와 모든 효과 순서/인자가 일치한다.</summary>
    [Fact]
    public void Native157InputsMatchEligibilityOwnershipAndEffects()
    {
        int count = 0;
        // 동결된 원문12열의 기대값을 제품으로 재생성하지 않는다.
        foreach (string line in File.ReadLines(Path.Combine(AppContext.BaseDirectory, "X86", "bomb-treason-x86.tsv")))
        {
            if (line.Length == 0 || line[0] == '#') continue; string[] row = line.Split('\t'); Assert.Equal(12, row.Length);
            var scene = new Scene(row); var body = scene.Body(scene.Hooks(N(row[6]) != 0)); Assert.Same(scene.Pool, body.Pool);
            if (row[0] == "E") { scene.Pool.RawSlot(60)[11] = 3; Assert.Equal(N(row[9]) != 0, body.MayTarget(50, 60)); } else body.Apply(50, 60);
            Assert.Equal(N(row[10]), (uint)scene.Pool.Slot(60)[34]); Assert.Equal(row[11], scene.Events.Count == 0 ? "-" : string.Join(';', scene.Events)); count++;
        }
        Assert.Equal(157, count);
    }
    /// <summary>owner를 쓴 뒤 표시 장치가 없으면 앞선 효과를 남기고 실패한다.</summary>
    [Fact]
    public void MissingRefreshPreservesOwnershipPrefix()
    {
        var scene = new Scene(["A", "0", "94", "0", "72", "0", "0", "0", "0"]); var hooks = scene.Hooks(); hooks.Refresh = null;
        Assert.Throws<InvalidOperationException>(() => scene.Body(hooks).Apply(50, 60)); Assert.Equal(2, scene.Pool.Slot(60)[34]); Assert.Equal(2, scene.Events.Count); Assert.StartsWith("O:60:", scene.Events[1]);
    }
    /// <summary>같은 owner/QA 관문은 미도달 하위를 요구하지 않고 현재 전체 역할을 BYTE로 줄이지 않는다.</summary>
    [Fact]
    public void LazyGuardsAndFullDwordRolesStaySeparate()
    {
        var scene = new Scene(["A", "0", "157", "1", "72", "1", "0", "0", "0"]); var body = scene.Body(new());
        Assert.False(body.MayTarget(50, 60)); body.Apply(50, 60); scene.Pool.RawSlot(60)[34] = 1; Assert.Throws<InvalidOperationException>(() => body.MayTarget(50, 60));
        var hooks = scene.Hooks(); body = scene.Body(hooks); Assert.True(body.MayTarget(50, 60)); scene.Roles[0] = 0x100009d; Assert.False(body.MayTarget(50, 60)); Assert.Empty(scene.Events);
    }
    /// <summary>실제 finder의 선저장 next와 다음 후보의 현재TYPE·지원 뒤 owner/플레어를 읽는다.</summary>
    [Fact]
    public void CurrentRolesAndSavedFinderNextSurviveReentry()
    {
        var scene = new Scene(["A", "268435456", "157", "0", "72", "0", "0", "0", "1"]); var hooks = scene.Hooks(); var refresh = hooks.Refresh;
        hooks.Support = (_, _, _) => { scene.Pool.RawSlot(50)[34] = 7; scene.Roles[(int)BombTreasonRole.Flare] = 0x12345678; };
        hooks.Refresh = (sid, table) => { refresh!(sid, table); if (sid == 70) { Put(scene.Pool.RawSlot(70), 4, 0, 2); scene.Pool.RawSlot(71)[10] = 120; } };
        scene.Body(hooks).Apply(50, 60);
        Assert.Equal(new[] { "O:60:285278208:2", "O:70:285278208:7", "O:71:285278208:7" }, scene.Events.Where(text => text.StartsWith("O:")).ToArray());
        Assert.Equal("V:60:1:3:305419896:3", scene.Events[^1]); Assert.Equal(7, scene.Pool.Slot(71)[34]);
    }
    /// <summary>CRT signed64 절삭/하위DWORD·비유한과 첫NUL 이름 끝을 독립 상수로 확인한다.</summary>
    [Fact]
    public void TraceUsesOriginalCellConversionAndCStringEnd()
    {
        (float Value, int Expected)[] cases = [(-3.75f, -3), (4294967296f, 0), (4294967808f, 512), (-4294967808f, -512), (2147483648f, int.MinValue), (float.NaN, 0), (float.PositiveInfinity, 0), (9223372036854775808f, 0), (-9223372036854775808f, 0), (-0f, 0)];
        // 원문 기대 상수와 실제 로그 인자를 비교하며 변환식을 검사 안에서 복제하지 않는다.
        foreach (var item in cases)
        {
            var scene = new Scene(["A", "0", "94", "0", "72", "0", "0", "0", "0"]); scene.Position(60, item.Value, item.Value); scene.Types[94].Name = "앞\0뒤"; var hooks = scene.Hooks(); List<string> messages = [];
            hooks.Trace = (level, text) => { Assert.Equal(4, level); messages.Add(text); }; scene.Body(hooks).Apply(50, 60);
            Assert.Equal(new[] { FormattableString.Invariant($"Set 앞 at ({item.Expected},{item.Expected}) from 1 to 2\n") }, messages);
        }
    }
}
