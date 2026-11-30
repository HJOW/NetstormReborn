using System.Buffers.Binary;
using System.Globalization;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// 보호 원문334입력을 실제 일반finder와104BYTE·반환·소리장부·호출 순서로 대조한다.
namespace Netstorm.Core.Tests;

/// <summary>cpppj/tests/WindFlyerTests.cpp의 독립 입력과 실제 공간을 사용한다.</summary>
public sealed class WindFlyerOracleTests
{
    /// <summary>원문DWORD 숫자를 읽는다.</summary>
    private static uint N(string value) => uint.Parse(value, CultureInfo.InvariantCulture);
    /// <summary>원문double 숫자를 읽는다.</summary>
    private static double D(string value) => double.Parse(value, CultureInfo.InvariantCulture);
    /// <summary>원문WORD/DWORD 입력 폭만 기록한다.</summary>
    private static void Put(Span<byte> raw, int at, uint value, int width = 4) { if (width == 2) BinaryPrimitives.WriteUInt16LittleEndian(raw[at..], (ushort)value); else BinaryPrimitives.WriteUInt32LittleEndian(raw[at..], value); }
    /// <summary>원문float의 입력 비트만 쓴다.</summary>
    private static void Float(Span<byte> raw, int at, float value) => BinaryPrimitives.WriteSingleLittleEndian(raw[at..], value);
    /// <summary>같은 실제 풀/해시/TYPE와 Native의 명시 외부 반환을 준비한다.</summary>
    private sealed class Scene
    {
        /// <summary>관찰 번호까지 실제 확보한 같은 풀이다.</summary>
        public RawSidPool Pool { get; } = new(24000);
        /// <summary>표면과 일반후보가 같은 네 단계 해시다.</summary>
        public RawSquidHash Hash { get; } = new();
        /// <summary>현재 후보genus/발자국의 입력이다.</summary>
        public OriginalTypeRecord[] Types { get; } = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray();
        /// <summary>현재TYPE별 공유 소리 장부다.</summary>
        public uint[] Stamps { get; } = new uint[188];
        /// <summary>현재TYPE별 activeSound 입력이다.</summary>
        public uint[] Sounds { get; } = new uint[188];
        /// <summary>원문104BYTE와 나머지호스트 저장소다.</summary>
        public FlyerProcessFields Fields { get; } = new(0xa5);
        /// <summary>현재 게임 시각의 입력이다.</summary>
        public double Now = 100.25;
        /// <summary>현재 삭제 권한의 입력이다.</summary>
        private bool _boss = true;
        /// <summary>외부 글자 개수의 명시 반환이다.</summary>
        private int _runCount = 22;
        /// <summary>외부 자격 함수의 명시 반환bit다.</summary>
        private uint _mask = 3;
        /// <summary>실제로 호출한 외부 효과 순서다.</summary>
        private readonly List<string> _trace = [];
        /// <summary>대조하는 같은 현재 자료의 실제 제품 본체다.</summary>
        public RawWindFlyer Body { get; }
        /// <summary>원문과 같은 전체 입력만 준비하고 기대 결과는 계산하지 않는다.</summary>
        public Scene(char kind, string[] input)
        {
            // 원문Client할당으로 관찰 번호까지 실제 슬롯을 확보한다.
            while (Pool.Allocate(SidAllocation.Client) is var sid && sid != 70) if (sid == 0 || sid > 70) throw new InvalidOperationException("WindFlyer SID 입력 준비 실패");
            // 공격자·다리·후보의 원문50BYTE 입력을 구성한다.
            foreach (int sid in new[] { 50, 60, 61, 62 })
            {
                Span<byte> raw = Pool.AllocatedBytes(sid); raw.Clear(); Put(raw, 0, sid == 50 ? 0x50a050u : 0x501ea0u); raw[10] = (byte)(sid == 50 ? 138 : sid == 60 ? 82 : sid == 61 ? 78 : 79);
                Float(raw, 14, sid == 50 ? 50.25f : 51); Float(raw, 18, sid == 50 ? 50.5f : 51); raw[34] = (byte)(sid == 50 ? 1 : 2); Put(raw, 36, sid == 50 ? 13u : 0);
            }
            Types[82].Flags2 = 4; Sounds[138] = 881; Put(Fields.Bytes, 0, 0x509f98); Put(Fields.Bytes, 48, 0x509f78); Put(Fields.Bytes, 52, 70); Put(Fields.Bytes, 56, 50); Time(96, 100);
            Hash.Cell(0, 51, 51) = 60; Hash.Cell(1, 25, 25) = 61; Put(Pool.AllocatedBytes(61), 4, 62, 2);
            if (kind is 'C' or 'I') { Now = D(input[0]); Array.Fill(Fields.Bytes, (byte)N(input[1])); }
            else if (kind == 'A') { Now = D(input[0]); Time(96, D(input[1])); Put(Pool.AllocatedBytes(50), 36, unchecked((uint)int.Parse(input[2], CultureInfo.InvariantCulture))); Pool.AllocatedBytes(50)[40] = (byte)N(input[3]); _runCount = unchecked((int)N(input[4])); }
            else { _boss = N(input[1]) != 0; Stamps[138] = N(input[3]); _mask = N(input[4]); Pool.AllocatedBytes(61)[11] = (byte)N(input[5]); Types[79].Flags2 = N(input[6]); }
            Body = new(Pool, Hash, Types, Stamps, Sounds, () => Now, () => _boss, () => 77, Hooks());
        }
        /// <summary>원문double 입력 비트만 설치한다.</summary>
        public void Time(int at, double value) => BinaryPrimitives.WriteDoubleLittleEndian(Fields.Bytes.AsSpan(at), value);
        /// <summary>실제 호출 순서만 관찰한다.</summary>
        public void Event(string value) => _trace.Add(value);
        /// <summary>Native에 공급한 외부 반환과 인수 관찰만 수행한다.</summary>
        public WindFlyerHooks Hooks() => new()
        {
            RunCount = _ => { Event("Count"); return _runCount; }, Assertion = line => Event($"Assert,{line}"), Destroy = (_, flags) => Event($"Destroy,{flags}"), Sound = (_, _, token) => Event($"Sound,{token}"),
            MayTarget = (_, target) => { Event($"May,{target}"); return target is >= 61 and <= 62 && ((_mask >> (target - 61)) & 1) != 0; }, Weaken = sid => Event($"Weaken,{sid}"), DamageRate = (_, _) => 41.5f, Damage = (sid, amount, owner, source) => Event($"Damage,{sid},{amount},{owner},{source}"),
        };
        /// <summary>원문 빈 표현을 포함한 실제 호출 순서다.</summary>
        public string Trace => _trace.Count == 0 ? "-" : string.Join(';', _trace);
    }
    /// <summary>생성9·초기화9·그림180·정기72·실제공간공격64를 전수 대조한다.</summary>
    [Theory]
    [InlineData('C', 9)] [InlineData('I', 9)] [InlineData('A', 180)] [InlineData('R', 72)] [InlineData('D', 64)]
    public void NativeWindFlyerMatchesEveryByte(char kind, int expected)
    {
        int count = 0;
        // 기대값을 제품 출력으로 만들지 않고 독립 원문의 입력을 재생한다.
        foreach (string line in File.ReadLines(Path.Combine(AppContext.BaseDirectory, "X86", "wind-flyer-x86.tsv")).Skip(1))
        {
            string[] row = line.Split('\t'); Assert.Equal(6, row.Length); if (row[0] != kind.ToString()) continue; string[] input = row[1].Split(','); var scene = new Scene(kind, input); uint result = 0;
            if (kind == 'C')
            {
                var body = new RawFlyerProcess(scene.Pool, scene.Types, new(() => true, () => scene.Now, new() { Value = 31 }), new()
                {
                    Attach = (fields, parent, type, flags) => { scene.Event($"Attach,{type},{parent},{flags}"); Put(fields.Bytes, 52, 70); Put(fields.Bytes, 56, 50); },
                });
                body.Construct(scene.Fields, 50, 17, BitConverter.SingleToUInt32Bits(4), .5f); RawWindFlyer.Specialize(scene.Fields);
            }
            else if (kind == 'I') scene.Body.Initialize(scene.Fields); else if (kind == 'A') result = unchecked((uint)scene.Body.Animation(scene.Fields)); else if (kind == 'R') result = BitConverter.SingleToUInt32Bits(scene.Body.Handle(50, 0, N(input[0]), (float)D(input[2]))); else scene.Body.Attack(50, (float)D(input[2]));
            Assert.True(Convert.FromHexString(row[2]).SequenceEqual(scene.Fields.Bytes.AsSpan(0, 104).ToArray()), $"{kind}/{row[1]} fields; {scene.Trace}"); Assert.Equal(N(row[3]), result); Assert.Equal(N(row[4]), scene.Stamps[138]); Assert.Equal(row[5], scene.Trace); count++;
        }
        Assert.Equal(expected, count);
    }
    /// <summary>일반event는 원문 선택 경계만 요구하고 그림기한 뒤 하위누락은 앞선시각을 보존한다.</summary>
    [Fact]
    public void NativeWindFlyerSelectedBoundariesPreservePrefix()
    {
        var scene = new Scene('A', "100.25,100,13,0,22".Split(',')); WindFlyerHooks hooks = scene.Hooks(); hooks.RunCount = null; var body = new RawWindFlyer(scene.Pool, scene.Hash, scene.Types, scene.Stamps, scene.Sounds, () => scene.Now, () => true, () => 77, hooks); byte[] before = scene.Fields.Bytes.ToArray();
        Assert.Throws<InvalidOperationException>(() => body.Animation(scene.Fields)); Assert.False(before.SequenceEqual(scene.Fields.Bytes)); scene.Time(96, 101); Assert.Equal(13, body.Animation(scene.Fields));
        var plain = new RawWindFlyer(scene.Pool, scene.Hash, scene.Types, scene.Stamps, scene.Sounds, () => throw new InvalidOperationException("일반event의 시각 미선택"), () => throw new InvalidOperationException("일반event의 권한 미선택"), () => throw new InvalidOperationException("일반event의 프레임 미선택"), new() { Damageable = (sid, ev, count, period) => { Assert.Equal((50, 3u, 7u, 9f), ((int)sid, ev, count, period)); return -3; } }); Assert.Equal(-3, plain.Handle(50, 3, 7, 9));
    }
}
