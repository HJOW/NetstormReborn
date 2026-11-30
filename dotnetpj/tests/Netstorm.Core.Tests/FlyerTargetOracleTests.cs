using System.Buffers.Binary;
using System.Globalization;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// 기존 원문 검색·의존 경쟁·포위1302입력의 전체 기록과 호출 순서를 대조한다.
namespace Netstorm.Core.Tests;

/// <summary>cpppj/tests/FlyerTargetTests.cpp의 독립 입력과 경계 변이만 공급한다.</summary>
public sealed class FlyerTargetOracleTests
{
    /// <summary>원문DWORD 숫자를 읽는다.</summary>
    private static uint N(string value) => uint.Parse(value, CultureInfo.InvariantCulture);
    /// <summary>원문WORD/DWORD 입력 폭만 기록한다.</summary>
    private static void Put(Span<byte> raw, int at, uint value, int width = 4) { if (width == 2) BinaryPrimitives.WriteUInt16LittleEndian(raw[at..], (ushort)value); else BinaryPrimitives.WriteUInt32LittleEndian(raw[at..], value); }
    /// <summary>원문WORD 입력을 읽는다.</summary>
    private static ushort Word(ReadOnlySpan<byte> raw, int at) => BinaryPrimitives.ReadUInt16LittleEndian(raw[at..]);
    /// <summary>원문float 입력 비트만 쓴다.</summary>
    private static void Float(Span<byte> raw, int at, float value) => BinaryPrimitives.WriteSingleLittleEndian(raw[at..], value);
    /// <summary>원문 전체22객체의 출력 순서다.</summary>
    private static readonly ushort[] Ids = [50, 51, 52, 53, 60, 61, 62, 63, 70, 71, 72, 73, 80, 81, 82, 83, 84, 90, 91, 92, 93, 94];
    /// <summary>현재 자료·원문 이미지와 명시 외부 반환/변경의 검사 장면이다.</summary>
    private sealed class Scene
    {
        /// <summary>모든관찰번호까지실제확보한같은PATCH풀이다.</summary>
        public RawSidPool Pool { get; } = new(24000);
        /// <summary>같은현재TYPE의발자국/genus입력이다.</summary>
        public OriginalTypeRecord[] Types { get; } = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray();
        /// <summary>같은TYPE의실제사거리입력이다.</summary>
        public float[] Ranges { get; } = new float[188];
        /// <summary>원문112BYTE의같은이미지다.</summary>
        public FlyerProcessFields Fields { get; } = new(0xa5);
        /// <summary>현재서버권한이다.</summary>
        private bool _server = true;
        /// <summary>현재진단권한이다.</summary>
        private bool _checking;
        /// <summary>각효과뒤현재게임시각이다.</summary>
        private double _now = 100;
        /// <summary>현재훨리기그역할이다.</summary>
        private readonly UIntBox _sun = new() { Value = 73 };
        /// <summary>현재프로세스상한역할이다.</summary>
        private readonly UIntBox _end = new() { Value = 63 };
        /// <summary>현재의존Form역할이다.</summary>
        private readonly UIntBox _depend = new() { Value = 1 };
        /// <summary>Native의명시경계변이다.</summary>
        private uint _mutation;
        /// <summary>외부자격함수에공급한명시bit반환이다.</summary>
        private uint _may = 15;
        /// <summary>외부finder의현재커서다.</summary>
        private int _index;
        /// <summary>외부finder가반환하는원문입력순서다.</summary>
        private List<ushort> _candidates = [60, 61, 62, 63];
        /// <summary>실제로호출한외부경계순서다.</summary>
        private readonly List<string> _trace = [];
        /// <summary>같은실제종속체인진단몸체다.</summary>
        private readonly RawFlyerFrame _checks;
        /// <summary>대조하는실제제품검색본체다.</summary>
        public RawFlyerTarget Body { get; }
        /// <summary>기대값을계산하지않고Native와같은전체입력만준비한다.</summary>
        public Scene(char kind, string[] v)
        {
            // 전체관찰번호까지원문Client슬롯을실제확보한다.
            while (Pool.Allocate(SidAllocation.Client) is var sid && sid != 94) if (sid == 0 || sid > 94) throw new InvalidOperationException("비행 표적 검사 SID 확보 오류");
            // 결과와독립된열한TYPE의실제입력이다.
            foreach (int type in new[] { 1, 6, 9, 31, 63, 73, 80, 81, 82, 83, 144 }) { Types[type].FootX = 2; Types[type].FootY = 2; Types[type].Flags2 = type is 73 or 144 ? 0x100000u : 0; Ranges[type] = 30; }
            // 전체50BYTE를원문과같은패턴으로준비한다.
            foreach (ushort sid in Ids)
            {
                Span<byte> raw = Pool.AllocatedBytes(sid); raw.Fill(0xa5); Put(raw, 0, 0x50a388); Put(raw, 4, 0, 2); Put(raw, 6, 0, 2); Put(raw, 8, 0, 2); raw[10] = 144; raw[11] = 0; Float(raw, 14, 50.25f); Float(raw, 18, 50.5f); raw[34] = 1; raw[40] = 0; Put(raw, 36, 0); Put(raw, 42, 0); Put(raw, 46, 0);
            }
            // 각부모/후보/프로세스Form의독립명시연결이다.
            for (int i = 0; i < 4; i++)
            {
                Span<byte> raw = Pool.AllocatedBytes(50 + i); Put(raw, 6, (uint)(70 + i), 2); Float(raw, 14, new float[] { 50.25f, 55.25f, 70.25f, 58.25f }[i]); raw[10] = (byte)(i == 3 ? 80 : 144);
                raw = Pool.AllocatedBytes(60 + i); raw[10] = (byte)(80 + i); Float(raw, 14, new float[] { 60.25f, 55.25f, 52.25f, 80.25f }[i]); Float(raw, 18, 50.5f);
                raw = Pool.AllocatedBytes(70 + i); Put(raw, 0, 0x512098); raw[10] = 31; raw[11] = 8; Put(raw, 16, (uint)(50 + i), 2);
            }
            // 감시쌍의반대Form부모는실제processForm이다.
            for (int i = 0; i < 5; i++)
            {
                Span<byte> raw = Pool.AllocatedBytes(80 + i); Put(raw, 0, 0x512110); raw[10] = (byte)(i == 4 ? 6 : 1); raw[11] = 8; Put(raw, 18, (uint)(90 + i), 2);
                raw = Pool.AllocatedBytes(90 + i); Put(raw, 0, 0x512110); raw[10] = 1; raw[11] = 8; Put(raw, 16, (uint)(i < 4 ? 70 + i : 0), 2);
            }
            Put(Fields.Bytes, 0, 0x509f60); Fields.Bytes[8] = 0x10; Put(Fields.Bytes, 10, 61, 2); Put(Fields.Bytes, 12, 0, 2); Time(40, 0); Put(Fields.Bytes, 48, 0x509f40); Put(Fields.Bytes, 52, 70); Put(Fields.Bytes, 56, 50); List<ushort> chain = [84, 82, 80, 81, 83];
            if (kind == 'F')
            {
                uint scene = N(v[0]), origin = N(v[1]), parentType = N(v[3]); _server = N(v[8]) != 0; _checking = N(v[9]) != 0; _may = N(v[5]); _mutation = N(v[11]); Pool.AllocatedBytes(50)[10] = (byte)parentType; Ranges[parentType] = BitConverter.UInt32BitsToSingle(N(v[2])); Put(Fields.Bytes, 10, N(v[4]), 2); Time(40, new double[] { 0, 99, 101 }[N(v[10])]); Types[80].Flags2 = N(v[6]); Types[80].FootX = Types[80].FootY = unchecked((int)N(v[7]));
                var point = new (int X, int Y)[] { (0, 0), (48, 49), (0, 49), (-2, -3), (17000001, 17000003) }[origin]; Put(Pool.AllocatedBytes(50), 42, unchecked((uint)point.X)); Put(Pool.AllocatedBytes(50), 46, unchecked((uint)point.Y));
                if (scene == 1) _candidates.Reverse(); if (scene == 2) _candidates.Clear(); if (scene == 3) _candidates = [60, 60, 62]; if (scene == 4) Float(Pool.AllocatedBytes(61), 14, 60.25f);
                if (scene == 5) { _candidates = [60]; Float(Pool.AllocatedBytes(60), 14, 79.25f); } if (scene == 6) _candidates = [61]; if (scene == 7) _candidates = [63]; if (scene == 8) _candidates = [62, 60, 61];
            }
            else
            {
                Types[80].FootX = unchecked((int)N(v[2])); Types[80].FootY = unchecked((int)N(v[3])); _checking = N(v[7]) != 0; _mutation = N(v[8]); uint scene = N(v[6]);
                if (scene == 1) chain.Reverse(); if (scene == 2) chain.Clear(); if (scene == 3) chain.Remove(80); if (scene == 4) chain = [80]; if (scene == 5) Put(Pool.AllocatedBytes(80), 18, 0, 2);
                if (scene == 6) Pool.AllocatedBytes(71)[10] = 9; if (scene == 7) Pool.AllocatedBytes(71)[10] = 63; if (scene == 8) Pool.AllocatedBytes(51)[10] = 80; if (scene == 9) Pool.AllocatedBytes(51)[11] = 2;
                if (scene == 10) Float(Pool.AllocatedBytes(51), 14, 50.25f); if (scene == 11) Float(Pool.AllocatedBytes(51), 14, 50.250003814697266f); if (scene == 12) _end.Value = 31; if (scene == 13) Put(Pool.AllocatedBytes(51), 6, 0, 2); if (scene == 14) { Pool.AllocatedBytes(50)[10] = 73; Pool.AllocatedBytes(52)[10] = 73; }
            }
            Put(Pool.AllocatedBytes(60), 6, chain.Count == 0 ? 0u : chain[0], 2);
            // 순회순서와숫자순서가다른같은현재next를준비한다.
            for (int i = 0; i < chain.Count; i++) Put(Pool.AllocatedBytes(chain[i]), 4, i + 1 < chain.Count ? chain[i + 1] : 0u, 2);
            if (kind != 'F') { Pool.AllocatedBytes(60)[11] = (byte)N(v[4]); Pool.AllocatedBytes(50)[11] = (byte)N(v[5]); }
            _checks = new(Pool, Types, new FlyerFrameType[188], new uint[188], new() { Server = () => _server, Boss = () => true, Checking = new(() => _checking ? 1u : 0), Now = () => _now, Frame = () => 0, SunType = _sun, WindType = new() { Value = 138 }, RainType = new() { Value = 144 }, SunAviaryProcess = new() { Value = 32 }, SoundProcess = new() { Value = 47 } }, new());
            Body = new(Pool, Types, Ranges, Globals(), Hooks());
        }
        /// <summary>같은현재전역owner를공급한다.</summary>
        public FlyerTargetGlobals Globals() => new() { Server = () => _server, Checking = new(() => _checking ? 1u : 0), Now = () => _now, SunType = _sun, ProcessEnd = _end, DependType = _depend };
        /// <summary>원문double의입력비트만쓴다.</summary>
        private void Time(int at, double value) => BinaryPrimitives.WriteDoubleLittleEndian(Fields.Bytes.AsSpan(at), value);
        /// <summary>실제경계호출순서만기록한다.</summary>
        private void Event(string value) => _trace.Add(value);
        /// <summary>Native에공급한효과뒤현재입력변경만수행한다.</summary>
        private void Mutate(string where)
        {
            if (where == "Offset" && _mutation == 1) { Put(Fields.Bytes, 56, 51); Float(Pool.AllocatedBytes(50), 14, 71.25f); Float(Pool.AllocatedBytes(50), 18, 72.5f); }
            if (where == "May" && _mutation == 2) { Put(Fields.Bytes, 10, 0, 2); Put(Fields.Bytes, 56, 51); Pool.AllocatedBytes(50)[10] = 73; Types[80].Flags2 = 0x120000; }
            if (where == "Begin" && _mutation == 3) _sun.Value = 144; if (where == "Next" && _mutation == 4) { _now = 200; Float(Pool.AllocatedBytes(62), 14, 49.25f); }
            if (where == "Process" && _mutation == 5) Float(Pool.AllocatedBytes(51), 14, 49.75f); if (where == "Watch" && _mutation == 6) { Put(Pool.AllocatedBytes(82), 4, 0, 2); Put(Pool.AllocatedBytes(71), 16, 52, 2); }
            if (where == "Command" && _mutation == 7) { Put(Fields.Bytes, 12, 0, 2); Put(Fields.Bytes, 56, 51); _now = 200; } if (where == "Delay" && _mutation == 8) { _now = 200; Time(40, 777); }
            if (where == "Check" && _mutation == 9) { Put(Pool.AllocatedBytes(50), 42, 17); Put(Pool.AllocatedBytes(50), 46, 18); }
        }
        /// <summary>원문큰하위의명시반환/변경만공급하고선택결과는계산하지않는다.</summary>
        public FlyerTargetHooks Hooks() => new()
        {
            Assertion = line => Event($"Assert,{line}"), CheckForms = sid => { Event($"Check,{sid}"); Mutate("Check"); return _checks.CheckForms(sid); },
            Offset = sid => { Event($"Offset,{sid}"); Mutate("Offset"); return (1, 0); }, Begin = (area, flags) => { Event($"Begin,{area.Left},{area.Top},{area.Right},{area.Bottom},{flags}"); Mutate("Begin"); _index = 0; return _candidates.Count == 0 ? (ushort)0 : _candidates[0]; }, Next = () => { Event("Next"); Mutate("Next"); _index++; return _index < _candidates.Count ? _candidates[_index] : (ushort)0; },
            MayTarget = (parent, target) => { Event($"May,{parent},{target}"); Mutate("May"); return (_may & (1u << (target - 60))) != 0; }, Watcher = form => { Event($"Watch,{form}"); Mutate("Watch"); ushort other = Word(Pool.Slot(form), 18); return other == 0 ? (ushort)0 : Word(Pool.Slot(other), 16); }, ProcessParent = form => { Event($"Process,{form}"); Mutate("Process"); return Word(Pool.Slot(form), 16); },
            ReturnDelay = _ => { Event("Delay"); Mutate("Delay"); return 10000000; }, Command = (sid, command) => { Event($"Command,{sid},{command}"); Mutate("Command"); },
        };
        /// <summary>같은원문22객체전체1100BYTE를읽는다.</summary>
        public byte[] Objects() => Ids.SelectMany(sid => Pool.Slot(sid).ToArray()).ToArray();
        /// <summary>현재권한/진단/시각/세역할의28BYTE다.</summary>
        public byte[] GlobalImage() { byte[] raw = new byte[28]; Put(raw, 0, _server ? 1u : 0); Put(raw, 4, _checking ? 1u : 0); BinaryPrimitives.WriteDoubleLittleEndian(raw.AsSpan(8), _now); Put(raw, 16, _sun.Value); Put(raw, 20, _end.Value); Put(raw, 24, _depend.Value); return raw; }
        /// <summary>빈표현을포함한실제호출순서다.</summary>
        public string Trace => _trace.Count == 0 ? "-" : string.Join(';', _trace);
    }
    /// <summary>원문의거리·자리·포위·전체검색1302입력을모든바이트와순서로대조한다.</summary>
    [Theory]
    [InlineData('C', 334)] [InlineData('P', 60)] [InlineData('I', 334)] [InlineData('S', 334)] [InlineData('F', 240)]
    public void NativeFlyerTargetMatchesEveryByte(char kind, int expected)
    {
        int count = 0;
        // 기대값을제품결과로만들지않고기존독립원문입력을재생한다.
        foreach (string line in File.ReadLines(Path.Combine(AppContext.BaseDirectory, "X86", "flyer-target-x86.tsv")).Skip(1))
        {
            string[] row = line.Split('\t'); Assert.Equal(7, row.Length); if (row[0] != kind.ToString()) continue; string[] v = row[1].Split(','); var scene = new Scene(kind, v); string result = "-";
            if (kind == 'F') scene.Body.Find(scene.Fields); else { ushort target = (ushort)N(v[0]), flyer = (ushort)N(v[1]); if (kind == 'C') result = scene.Body.CloserCount(target, flyer).ToString(CultureInfo.InvariantCulture); if (kind == 'P') result = scene.Body.Capacity(target).ToString(CultureInfo.InvariantCulture); if (kind == 'I') result = scene.Body.SlotIndex(target, flyer).ToString(CultureInfo.InvariantCulture); if (kind == 'S') { var point = scene.Body.Scatter(target, flyer); Float(scene.Fields.Bytes, 16, point.X); Float(scene.Fields.Bytes, 20, point.Y); } }
            Assert.True(Convert.FromHexString(row[2]).SequenceEqual(scene.Fields.Bytes), $"{kind}/{row[1]} fields; {scene.Trace}"); Assert.True(Convert.FromHexString(row[3]).SequenceEqual(scene.Objects()), $"{kind}/{row[1]} objects; {scene.Trace}"); Assert.Equal(Convert.FromHexString(row[4]), scene.GlobalImage()); Assert.Equal(row[5], result); Assert.Equal(row[6], scene.Trace); count++;
        }
        Assert.Equal(expected, count);
    }
    /// <summary>미선택next는요구하지않고선택begin누락의앞선쓰기를보존한다.</summary>
    [Fact]
    public void NativeFlyerTargetMissingBoundariesKeepOriginalPrefix()
    {
        string[] input = "2,0,1106247680,144,61,15,0,2,1,0,0,0".Split(','); var scene = new Scene('F', input); FlyerTargetHooks hooks = scene.Hooks(); hooks.Next = null; var noNext = new RawFlyerTarget(scene.Pool, scene.Types, scene.Ranges, scene.Globals(), hooks); noNext.Find(scene.Fields); Assert.Equal(0, Word(scene.Fields.Bytes, 12));
        scene = new Scene('F', input); hooks = scene.Hooks(); hooks.Begin = null; var missing = new RawFlyerTarget(scene.Pool, scene.Types, scene.Ranges, scene.Globals(), hooks); byte[] before = scene.Fields.Bytes.ToArray(); Assert.Throws<InvalidOperationException>(() => missing.Find(scene.Fields)); Assert.NotEqual(0, scene.Fields.Bytes[8] & 4); Assert.NotEqual(0u, BinaryPrimitives.ReadUInt32LittleEndian(scene.Pool.Slot(50)[42..])); Assert.False(before.SequenceEqual(scene.Fields.Bytes));
    }
}
