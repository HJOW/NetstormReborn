using System.Buffers.Binary;
using System.Globalization;
using Netstorm.Assets;
using Netstorm.Client.Display;
using Netstorm.Client.Host;
using Netstorm.Core.Display;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;
using Netstorm.Tests;

// 원본65클러스터/130물리프레임과 실제 생성·공간·장부·Regular로 두 배출 부모를 대조한다.
namespace Netstorm.Client.Tests;

/// <summary>현재 제품 출력으로 기대값을 만들지 않는 두 PE의 생성/배출596행 재생이다.</summary>
public sealed class DudeSpawnDropReplayTests
{
    /// <summary>독립 원문 자료를 읽고 주석을 제외한 행을 반환한다.</summary>
    private static IEnumerable<string[]> Rows(string name) => File.ReadLines(Path.Combine(AppContext.BaseDirectory, "X86", name + "-x86.tsv"))
        .Where(line => line.Length != 0 && !line.StartsWith('#')).Select(line => line.Split('\t'));
    /// <summary>문화권과 무관하게 원문 DWORD를 읽는다.</summary>
    private static uint N(string value) => uint.Parse(value, CultureInfo.InvariantCulture);
    /// <summary>원문 비트 좌표를 읽는다.</summary>
    private static float F(string value) => BitConverter.UInt32BitsToSingle(N(value));
    /// <summary>현재 수치 출력의 문화권 차이를 제거한다.</summary>
    private static string S<T>(T value) where T : IFormattable => value.ToString(null, CultureInfo.InvariantCulture);

    /// <summary>양쪽 보호 자산의 타입·Run·표시 셰이프를 읽기 전용으로 보관한다.</summary>
    private sealed class Assets
    {
        /// <summary>원본 로딩 순서와 생성자 주소를 가진 실제 타입 표다.</summary>
        internal readonly OriginalTypeRecord[] Types;
        /// <summary>현재 실제 A/I Run 표다.</summary>
        internal readonly RiftTypeFrames[] Frames;
        /// <summary>같은 SHP 블록의 실제 크기·핫스폿이다.</summary>
        internal readonly IReadOnlyList<SquidDisplayShape> Shapes;
        /// <summary>실제 보호 archive와 디스크 파일만 읽으며 창이나 설정 파일은 만들지 않는다.</summary>
        internal Assets(OriginalEdition edition)
        {
            DirectoryInfo? root = new(AppContext.BaseDirectory);
            // 실제 저장소 루트의 보호 파일을 찾으며 내용은 읽기만 한다.
            while (root is not null && !File.Exists(Path.Combine(root.FullName, "originals", "Netstorm.exe"))) root = root.Parent;
            if (root is null) throw new DirectoryNotFoundException("Dude 보호 원본 루트 미발견");
            GameFileSystem files = GameFileSystem.Open(Path.Combine(root.FullName, edition == OriginalEdition.Patch1078 ? "originals" : "originalCD"));
            IReadOnlyList<string> order = RiftTypeLoadOrder.Get(edition); var sources = new List<RiftTypeSource>(); var definitions = new List<RiftTypeDefinition>();
            // 판본 로딩 순서대로 독립 실제 .type 입력을 파싱한다.
            foreach (string name in order)
            {
                byte[] raw = files.ReadAllBytes("d/" + name + ".type");
                string text = raw.AsSpan().StartsWith((ReadOnlySpan<byte>)[0xef, 0xbb, 0xbf]) ? System.Text.Encoding.UTF8.GetString(raw, 3, raw.Length - 3) : OriginalText.DecodeWindows1252(raw);
                var definition = RiftTypeDefinition.Parse(text); definitions.Add(definition); sources.Add(new(name, definition));
            }
            Types = new RiftTypeTable(edition, sources).Types.ToArray(); Frames = Types.Select(_ => new RiftTypeFrames([])).ToArray();
            // 실제 자산 번호70부터 해당 판본의 Run을 채운다.
            for (int index = 0; index < definitions.Count; index++) Frames[index + 70] = definitions[index].FrameTable();
            Shapes = TerrainDisplayShapes.Build(definitions, new Netstorm.Assets.ShapeDatabase(files.ReadAllBytes("d/_shapes.shp"))).Take(Types.Length).ToArray();
            Assert.Equal(0, Types[70].FootX); Assert.Equal(0, Types[70].FootY); Assert.Equal(20, Types[70].MaxHitPoints);
            Assert.Equal(64, Frames[70].Run((byte)'I').First); Assert.Equal(65, Shapes[70].FrameCount); Assert.Equal(130, Shapes[70].Frames.Count);
            Types[74] = new();
        }
    }
    /// <summary>패치 보호 자산을 같은 입력으로 한 번만 읽는다.</summary>
    private static readonly Lazy<Assets> PatchAssets = new(() => new(OriginalEdition.Patch1078));
    /// <summary>CD 보호 자산을 같은 입력으로 한 번만 읽는다.</summary>
    private static readonly Lazy<Assets> CdAssets = new(() => new(OriginalEdition.Cd1072));

    /// <summary>원문 viewport의 실제 DirtyRegions 병합기를 사용한다.</summary>
    private sealed class Sink : SquidDisplaySink
    {
        /// <summary>실제 표시가 갱신한 변경 영역과 전체 갱신 상태다.</summary>
        internal readonly DirtyRegions Dirty = new(1024, 768);
        /// <summary>전체 갱신 이후의 억제를 반환한다.</summary>
        public override bool Suppressed() => Dirty.FullRedraw;
        /// <summary>원문 main/shadow 순서로 실제 병합기에 추가한다.</summary>
        public override void Invalidate(DisplayRect rect, uint flags) => Dirty.Add(new(rect.Left, rect.Top, rect.Right, rect.Bottom), flags);
    }

    /// <summary>실제 풀·공장·owner·공간·장부·프레임·Dude 후처리를 같은 장면에서 합성한다.</summary>
    private sealed class Scene
    {
        /// <summary>실제 일반 Client 영역에서5번부터 배정하는 풀이다.</summary>
        internal readonly RawSidPool Pool;
        /// <summary>같은 현재 네 단계 해시다.</summary>
        private readonly RawSquidHash _hash = new();
        /// <summary>전체 칸별 점유 BYTE 입력이다.</summary>
        private readonly byte[] _spots = new byte[65536];
        /// <summary>보호 타입·SHP·Run 자료다.</summary>
        private readonly Assets _assets;
        /// <summary>실제 세 통계표와 비용·깊이·소유자 목록이다.</summary>
        private readonly RawPostPopState _book = new() { LocalOwner = 1 };
        /// <summary>현재 capacity/count/stale를 가진 실제 목록이다.</summary>
        private readonly RawPostPopList _population = new();
        /// <summary>같은 생성/최초 후처리 population·blocked 입력이다.</summary>
        private readonly DudeSpawnState _state;
        /// <summary>실제 화면 변경 표다.</summary>
        private readonly Sink _sink = new();
        /// <summary>실제 생성·owner·Pop 몸체다.</summary>
        private readonly RawDudeSpawn _spawn;
        /// <summary>실제 최초 I 프레임·목록 후처리다.</summary>
        private readonly RawDudePostPop _dudePost;
        /// <summary>같은 풀/해시의 Form 삭제 장치를 구성하는 현재 Unpop이다.</summary>
        private readonly RawUnpop _unpop;

        /// <summary>기대 출력 없이 원문 현재 입력과 실제 하위 처리기를 준비한다.</summary>
        internal Scene(string[] input)
        {
            bool patch = input[0] == "originals"; Pool = new(32768, true, edition: patch ? OriginalEdition.Patch1078 : OriginalEdition.Cd1072);
            _assets = (patch ? PatchAssets : CdAssets).Value;
            _population.Entries = new uint[N(input[1])]; _population.Count = N(input[2]); _state = new() { Population = _population, Blocked = N(input[3]) != 0 };
            // count 바깥의 stale DWORD도 현재 입력 그대로 준비한다.
            for (int index = 0; index < _population.Entries.Length; index++) _population.Entries[index] = 0x60000000u + (uint)index;
            var display = new SquidDisplay(Pool.Edition, _assets.Types, _assets.Shapes, _sink, new() { Zoom = 65536, Viewport = new(0, 0, 1024, 768) });
            _unpop = new(Pool, _hash, _spots, display); var post = new RawPostPop(Pool, _assets.Types, _book); var pop = new RawPop(Pool, _hash, _spots, display, post);
            var factory = new RawSquidFactory(Pool, _assets.Types, unpop: _unpop); var owner = new SquidOwner(Pool, _assets.Types, _book, new());
            var frame = new SquidFrame(Pool, _assets.Types, SquidFrameBinding.MakeSquidFrameHooks(Pool, _assets.Types, display, _unpop, pop));
            _dudePost = new(Pool, _assets.Frames, _state, new() { SetFrame = frame.Set, ValidateBase = (sid, flags) => post.ValidateBase(sid, flags), Base = (sid, flags) => post.PostPopBase(sid, flags) });
            Assert.Equal(5, factory.Create(74, SidAllocation.Client));
            uint[][] tables = [_book.LocalCounts, _book.LocalSecondaryCounts, _book.GlobalCounts];
            // 각 표의 원문 seed0·17 오프셋을 저장 비트 그대로 채운다.
            for (int table = 0; table < tables.Length; table++)
                // 세 통계표의 전체 입력을 같은 DWORD 산술로 준비한다.
                for (int index = 0; index < tables[table].Length; index++) tables[table][index] = unchecked((uint)index * 2654435761u + (uint)table * 17u);
            post.SetDudePostPop(_dudePost);
            _spawn = new(Pool, factory, owner, _state, (sid, x, y, flags) =>
            {
                ReadOnlySpan<byte> raw = Pool.Slot(sid); float[] size = display.FrameSize(Pool.Edition, raw, 0);
                Assert.Equal(RawPopResult.Registered, pop.Pop(sid, _assets.Types[raw[10]], size[0], size[1], x, y, flags));
            });
        }

        /// <summary>원문 판본 슬롯 폭을 직렬화하고 CD 관리 꼬리 보존을 별도로 검사한다.</summary>
        private string Raw(int sid)
        {
            int width = Pool.Edition == OriginalEdition.Patch1078 ? 50 : 36;
            if (width == 36) Assert.All(Pool.Slot(sid)[width..].ToArray(), value => Assert.Equal(0, value));
            return Convert.ToHexString(Pool.Slot(sid)[..width]).ToLowerInvariant();
        }
        /// <summary>물리 DWORD 배열을 little endian으로 직렬화해 원문 Adler32를 계산한다.</summary>
        private static uint WordAdler(uint[] words)
        {
            byte[] bytes = new byte[words.Length * 4];
            // 호스트 바이트 순서와 무관하게 각 DWORD를 기록한다.
            for (int index = 0; index < words.Length; index++) BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(index * 4), words[index]);
            return X86Fixture.Adler32(bytes);
        }
        /// <summary>변경 영역의 순서·flags를 현재 병합 결과에서 직렬화한다.</summary>
        private string Rectangles() => _sink.Dirty.Entries.Count == 0 ? "-" : string.Join(';', _sink.Dirty.Entries.Select(entry => string.Join(',', entry.Rect.Left, entry.Rect.Top, entry.Rect.Right, entry.Rect.Bottom, entry.Flags)));
        /// <summary>생성/배출이 공통으로 비교하는 실제 현재 장부와 raw 후반 출력이다.</summary>
        private string[] Tail(int born) => [S(_book.TotalCost), S(_book.ProductionDirty), S(_book.Depth), S(WordAdler(_book.LocalCounts)), S(WordAdler(_book.LocalSecondaryCounts)), S(WordAdler(_book.GlobalCounts)),
            "0,0," + string.Join(',', _book.OwnerFactories.Select(list => list.Count)), "1", Raw(born == 0 ? 6 : born), _sink.Dirty.FullRedraw ? "1" : "0", Rectangles()];
        /// <summary>생성/후처리 실행 뒤 전체 공간·장부·목록·raw를 원문 출력 순서로 반환한다.</summary>
        internal string[] RunSpawn(string[] row)
        {
            int born = _spawn.Spawn(F(row[4]), F(row[5]), N(row[6])); if (born != 0 && N(row[7]) != 0) _dudePost.PostPop(born, 0x50);
            var heads = new List<byte>();
            // 네 해시 버킷의 모든 WORD를 low byte부터 기록한다.
            for (int level = 0; level < 4; level++)
                // 버킷의 현재 전체 저장소를 순서대로 직렬화한다.
                foreach (ushort value in _hash.Entries(level)) { heads.Add((byte)value); heads.Add((byte)(value >> 8)); }
            return [S(born), S(_population.Count), _population.Entries.Length == 0 ? "-" : string.Join(',', _population.Entries), Raw(born == 0 ? 6 : born), S(X86Fixture.Adler32(heads.ToArray())), S(X86Fixture.Adler32(_spots)), .. Tail(born)];
        }
        /// <summary>부모89 입력을 준비하고 실제 생성/Regular 예약까지 두 배출 경로를 실행한다.</summary>
        internal string[] RunDrop(string[] row)
        {
            OriginalTypeRecord[] types = _assets.Types.Select(record => record.Clone()).ToArray();
            types[89].FootX = unchecked((int)N(row[3])); types[89].FootY = unchecked((int)N(row[4])); types[89].Flags2 = N(row[5]);
            Span<byte> source = Pool.AllocatedBytes(5); source.Clear(); source[10] = 89; source[Pool.Edition == OriginalEdition.Patch1078 ? 34 : 32] = (byte)N(row[6]);
            BinaryPrimitives.WriteSingleLittleEndian(source[14..], 20.75f); BinaryPrimitives.WriteSingleLittleEndian(source[18..], 21.9f); source[11] = (byte)N(row[7]);
            var clock = new SquidProcessState { Now = BitConverter.UInt64BitsToDouble(ulong.Parse(row[13], CultureInfo.InvariantCulture)) };
            var destroy = new RawSquidDestroy(Pool, _unpop, types); var host = new SquidProcessHost(Pool, types, new Kernel(), destroy, clock, (_, _, _, _) => 1f);
            var random = new GameRandom(N(row[9])); var speeds = types.Select(_ => new DudeNoticeTypeData()).ToArray();
            var notice = new RawDudeNotice(Pool, _hash, types, _assets.Frames, speeds, new(), new() { Clock = clock }, new());
            var events = new List<string>(); RegularProcess? current = null; DudeTaskHooks hooks = RawDudeTask.MakeHostHooks(Pool, host, new());
            var task = new RawDudeTask(Pool, new() { Clock = clock }, hooks with
            {
                TaskRegular = sid => { events.Add($"R:{sid}:65520:20736"); return hooks.TaskRegular!(sid); },
                AddTaskRegular = (sid, ev) => { events.Add("N:40"); current = hooks.AddTaskRegular!(sid, ev); events.Add($"B:46:{sid}:0:80"); return current; },
            });
            var drop = new RawDudeDrop(Pool, types, _spawn, task, notice, random); string status = "return";
            try { drop.Drop((int)N(row[8]), unchecked((int)N(row[2])), N(row[1]) != 0); }
            catch (InvalidOperationException error) when (error.Message == "Dude drop sourceSID 원본 assert") { status = "assert"; events.Add("A:" + (N(row[1]) != 0 ? 452 : 469)); }
            int born = Pool.Slot(6)[10] == 70 ? 6 : 0;
            string regular = current is null ? "-" : string.Join(',', BitConverter.DoubleToUInt64Bits(current.Time()), current.Event(), BitConverter.SingleToUInt32Bits(current.Payload()), current.Count());
            return [status, S(born), string.Join(';', events), regular, S(random.State()), S(_population.Count), _population.Entries.Length == 0 ? "-" : string.Join(',', _population.Entries), Raw(born == 0 ? 6 : born), .. Tail(born)];
        }
    }

    /// <summary>원문 입력8칸/출력17칸을 분리해 양쪽144행을 전수 재생한다.</summary>
    [Theory]
    [InlineData("originals")]
    [InlineData("originalCD")]
    public void MatchesNativeSpawnRows(string edition)
    {
        int count = 0;
        // 실제 실행 후에만 원문 독립 기대 출력과 비교한다.
        foreach (string[] row in Rows("dudespawn").Where(row => row[0] == edition))
        {
            Assert.Equal(25, row.Length); string[] actual = new Scene(row).RunSpawn(row);
            Assert.True(row[8..].SequenceEqual(actual), $"{edition} 생성 행{count}:\n기대 {string.Join('|', row[8..])}\n실제 {string.Join('|', actual)}"); count++;
        }
        Assert.Equal(144, count);
    }
    /// <summary>원문 입력14칸/출력19칸을 분리해 양쪽154행을 전수 재생한다.</summary>
    [Theory]
    [InlineData("originals")]
    [InlineData("originalCD")]
    public void MatchesNativeDropRows(string edition)
    {
        int count = 0;
        // 생성 장면은 부모의 population·blocked 입력만 빌리고 기대값은 실행 뒤 비교한다.
        foreach (string[] row in Rows("dudedrop").Where(row => row[0] == edition))
        {
            Assert.Equal(33, row.Length); string[] input = [row[0], row[10], row[11], row[12], "0", "0", row[6], "0"];
            string[] actual = new Scene(input).RunDrop(row);
            Assert.True(row[14..].SequenceEqual(actual), $"{edition} 배출 행{count}:\n기대 {string.Join('|', row[14..])}\n실제 {string.Join('|', actual)}"); count++;
        }
        Assert.Equal(154, count);
    }
}
