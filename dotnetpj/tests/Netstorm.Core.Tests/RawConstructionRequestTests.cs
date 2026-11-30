using System.Buffers.Binary;
using Netstorm.Core.Original;
using Netstorm.Tests;

// 원문2192입력의 배치/충돌·판본별 밀어내기·받침/본 확정·실패 정리를 대조한다.
namespace Netstorm.Core.Tests;

/// <summary>예상 출력을 계산에 공급하지 않고 같은 현재 표/실제 finder와 외부 반환만 준비한다.</summary>
public sealed class RawConstructionRequestTests
{
    /// <summary>원문 입력 DWORD의 순서와 비트를 그대로 읽는다.</summary>
    private static uint[] Numbers(string input) => input.Split(',').Select(X86Fixture.UInt).ToArray();
    /// <summary>외부 함수 관측에 사용하는 float 저장 비트다.</summary>
    private static uint Bits(float value) => BitConverter.SingleToUInt32Bits(value);
    /// <summary>풀/해시와 같은 spot 표를 재사용하며 행별 TYPE·메타/후보만 보충한다.</summary>
    private sealed class Scene
    {
        /// <summary>같은24000 raw 슬롯의 판본별 입력 풀이다.</summary>
        public RawSidPool Pool { get; }
        /// <summary>원문 후보 등록 순서를 보존하는 실제 해시다.</summary>
        public RawSquidHash Hash { get; } = new();
        /// <summary>현재 발자국/flags를 공급하는 같은 TYPE 표다.</summary>
        public OriginalTypeRecord[] Types { get; }
        /// <summary>요청별 원문 frame profile/default 메타다.</summary>
        public PriestPlainCanonType[] Frames { get; }
        /// <summary>생성 후에도 같은 주소를 유지하는65536BYTE 지도다.</summary>
        public byte[] Spots { get; } = new byte[65536];
        /// <summary>행별 현재 모드/소유자와 역할 뷰다.</summary>
        public ConstructionRequestState State { get; private set; } = new();
        /// <summary>기대 출력과 구별한31DWORD 입력이다.</summary>
        public uint[] Input { get; private set; } = new uint[31];
        /// <summary>실제 외부 경계/범위의 순서 관측이다.</summary>
        public List<string> Events { get; } = [];
        /// <summary>받침과 본 확정의 원문 외부 반환 선택 인덱스다.</summary>
        private int _confirmIndex;
        /// <summary>현재 판본의 물리 표와 일반 plain 입력을 준비한다.</summary>
        public Scene(OriginalEdition edition)
        {
            Pool = new(24000, false, edition: edition); int count = edition == OriginalEdition.Patch1078 ? 188 : 171; Types = Enumerable.Range(0, count).Select(_ => new OriginalTypeRecord()).ToArray(); Frames = Enumerable.Range(0, count).Select(_ => new PriestPlainCanonType()).ToArray(); Types[100].FootX = Types[100].FootY = Types[94].FootX = Types[94].FootY = 1; Frames[100] = new() { Frames = RawConstructionClearTests.InputFrames(0), DefaultFrame = 0 };
        }
        /// <summary>같은 풀을 유지하며 행별 value 초기화와 현재 입력만 보충한다.</summary>
        public void Prepare(uint[] input)
        {
            Input = input; Hash.Reset(); Events.Clear(); _confirmIndex = 0; State = new() { Editor = input[13] != 0, LocalPlayer = input[14], DisplaceGenus = input[17] };
            // 앞 행의 타입/메타 상태를 이번 입력에 섞지 않는다.
            for (int index = 0; index < Types.Length; index++) { Types[index] = new(); Frames[index] = new(); }
            int type = (int)input[0]; Types[type].FootX = unchecked((int)input[7]); Types[type].FootY = unchecked((int)input[8]); Types[type].Flags1 = input[15]; Types[type].Flags2 = input[16]; Frames[type] = new() { Frames = RawConstructionClearTests.InputFrames(input[9]), DefaultFrame = unchecked((int)input[10]) }; Types[102].FootX = unchecked((int)input[11]); Types[102].FootY = unchecked((int)input[12]); Types[94].FootX = unchecked((int)input[24]); Types[94].FootY = unchecked((int)input[25]); if (type != 157) Types[157].FootX = Types[157].FootY = 1;
            Array.Fill(Spots, unchecked((byte)(input[22] == 8 ? 0 : input[22]))); if (input[22] == 8) Spots[22 * 256 + 21] = 2; Pool.RawSlot(0).Clear();
        }
        /// <summary>원문 후보를 지정한 단계의 실제 해시 머리에 입력 순서대로 연결한다.</summary>
        public void Node(uint[] input)
        {
            bool patch = Pool.Edition == OriginalEdition.Patch1078; Span<byte> raw = Pool.RawSlot((ushort)input[0]); raw.Clear(); BinaryPrimitives.WriteUInt32LittleEndian(raw, 0x11010000); raw[10] = (byte)input[1]; raw[patch ? 40 : 35] = (byte)input[2]; BinaryPrimitives.WriteUInt32LittleEndian(raw[14..], input[3]); BinaryPrimitives.WriteUInt32LittleEndian(raw[18..], input[4]); raw[patch ? 34 : 32] = (byte)input[5]; if (patch) BinaryPrimitives.WriteUInt32LittleEndian(raw[36..], input[6]); else raw[34] = (byte)input[6];
            ref ushort head = ref Hash.Bucket((int)input[7], BitConverter.UInt32BitsToSingle(input[3]), BitConverter.UInt32BitsToSingle(input[4])); BinaryPrimitives.WriteUInt16LittleEndian(raw[4..], head); head = (ushort)input[0];
        }
        /// <summary>실행기와 같은 buried 표면을 준비하며 finder에서는 원래 관문으로 생략된다.</summary>
        public void Surface()
        {
            if (Input[23] == 0) return; bool patch = Pool.Edition == OriginalEdition.Patch1078; int x = (int)((double)BitConverter.UInt32BitsToSingle(Input[3]) + 0.9998999834060669), y = (int)((double)BitConverter.UInt32BitsToSingle(Input[4]) + 0.9998999834060669);
            if (x < 0 || y < 0 || x >= 256 || y >= 256) { Pool.RawSlot(0)[patch ? 40 : 35] = 1; return; }
            Span<byte> raw = Pool.RawSlot(80); raw.Clear(); raw[10] = 157; raw[patch ? 40 : 35] = 9; BinaryPrimitives.WriteSingleLittleEndian(raw[14..], x); BinaryPrimitives.WriteSingleLittleEndian(raw[18..], y); ref ushort head = ref Hash.Cell(0, x, y); BinaryPrimitives.WriteUInt16LittleEndian(raw[4..], head); head = 80;
        }
        /// <summary>외부 효과의 원문 DWORD 인자를 순서대로 보존한다.</summary>
        private void Append(char letter, params uint[] values) => Events.Add(letter + ":" + string.Join(':', values));
        /// <summary>기록만 하는 실제 외부 경계이며 반환은 입력 배열의 선언 값만 사용한다.</summary>
        public ConstructionRequestHooks Hooks() => new()
        {
            MayPlace = query => { Append('M', query.Type, query.Argument, Bits(query.X), Bits(query.Y), query.Flags, query.Owner, query.Mode, Input[18]); return Input[18] != 0; },
            Displace = (x, y, type, player) => { Append('D', Bits(x), Bits(y), type, player, Input[19]); return Input[19] != 0; }, DisplaceCd = (x, y, type) => Append('V', Bits(x), Bits(y), type),
            Confirm = query => { uint result = Input[_confirmIndex++ == 0 ? 20 : 21]; Append('C', query.Type, Bits(query.X), Bits(query.Y), query.Player, query.Argument, query.Direction, query.Flags, query.TimeLow, query.TimeHigh, query.Quality, result); return result != 0; },
            Cancel = (x, y, flags, player) => Append('K', Bits(x), Bits(y), flags, player), Scan = area => Append('A', unchecked((uint)area.Left), unchecked((uint)area.Top), unchecked((uint)area.Right), unchecked((uint)area.Bottom)),
        };
        /// <summary>같은 실제 부품/지도와 현재 상태로 요청 본체를 만든다.</summary>
        public RawConstructionRequest Body(ConstructionRequestHooks hooks) => new(Pool, Hash, Types, Frames, Spots, State, hooks);
    }
    /// <summary>PATCH816·CD 두 PE 각688행의 반환/모든 경계 사건을 원문과 일치 대조한다.</summary>
    [Theory]
    [InlineData("originals", 816)]
    [InlineData("originalCD", 688)]
    [InlineData("original1037", 688)]
    public void MatchesOriginalRequestObservations(string edition, int count)
    {
        string[][] rows = X86Fixture.Read("constructionrequest"); Assert.Equal(2192, rows.Length); var scene = new Scene(edition == "originals" ? OriginalEdition.Patch1078 : OriginalEdition.Cd1072); int checkedRows = 0;
        // 독립 원문 요청/후보를 준비하고 출력은 실행 뒤 비교에만 사용한다.
        foreach (string[] row in rows.Where(row => row[0] == edition))
        {
            uint[] input = Numbers(row[1]); Assert.Equal(31, input.Length); scene.Prepare(input);
            if (row[2] != "-")
                // 후보는 원문 등록 순서를 그대로 따른다.
                foreach (string node in row[2].Split(';')) scene.Node(Numbers(node));
            scene.Surface(); var body = scene.Body(scene.Hooks()); Assert.Same(scene.Pool, body.Pool); bool result = body.Request(new(input[0], BitConverter.UInt32BitsToSingle(input[3]), BitConverter.UInt32BitsToSingle(input[4]), input[5], input[1], input[2], input[26], input[27], input[28], input[29])); Assert.Equal(X86Fixture.UInt(row[3]) != 0, result); Assert.True(row[4] == string.Join(';', scene.Events), $"{edition}/{checkedRows}: {row[1]} | {row[2]}\n기대: {row[4]}\n실제: {string.Join(';', scene.Events)}"); checkedRows++;
        }
        Assert.Equal(count, checkedRows);
    }
    /// <summary>편집 소유자는 진입에서 선택하고 MayPlace/scan/밀어내기 뒤 현재 패턴·마스크/역할과 실패 flags를 읽는다.</summary>
    [Fact]
    public void CurrentOwnersAreSelectedAfterOriginalEffectsAndHookCopy()
    {
        var scene = new Scene(OriginalEdition.Patch1078); bool editor = true; uint owner = 1; var island = new UIntBox { Value = 94 }; var noIsland = new UIntBox { Value = 157 }; var displace = new UIntBox(); uint[] patterns = scene.State.PatternTypes.ToArray(); var trace = new List<string>(); int scans = 0, reads = 0;
        scene.State.LocalPlayer = 8; scene.State.SharedEditor = () => editor; scene.State.SharedLocalPlayer = () => owner; scene.State.SharedIslandType = island; scene.State.SharedNoIslandType = noIsland; scene.State.SharedDisplaceGenus = displace; scene.State.PatternTypesRead = () => { reads++; trace.Add("Pattern"); return patterns; }; scene.Types[100].Flags1 = 0x400; scene.Types[100].Flags2 = 0x200; scene.Types[95].FootX = 3; scene.Types[95].FootY = 4;
        var hooks = scene.Hooks(); hooks.MayPlace = query => { Assert.Equal(1u, query.Owner); Assert.Equal(0, reads); trace.Add("May"); owner = 2; editor = false; patterns[0] = 100; return true; }; hooks.Scan = _ => { if (scans++ == 0) trace.Add("Scan"); displace.Value = 0x200; }; hooks.Displace = (_, _, _, player) => { Assert.Equal(1u, player); Assert.True(scans > 1); trace.Add("Displace"); island.Value = 95; noIsland.Value = 156; return true; };
        hooks.Confirm = query => { Assert.Equal(1u, query.Player); if (query.Type == 156) { Assert.Equal((18f, 18f), (query.X, query.Y)); trace.Add("Base"); return true; } Assert.Equal(100u, query.Type); trace.Add("Confirm"); scene.Types[100].Flags1 = 0; return false; }; hooks.Cancel = (_, _, _, _) => throw new IOException("생략해야 하는 실패 정리"); var body = scene.Body(hooks); hooks.Confirm = null;
        Assert.False(body.Request(new(100, 20, 21, 7, 3, 0, 0, 0, 0, 0))); Assert.Equal(1, reads); Assert.Equal(new[] { "May", "Pattern", "Scan", "Displace", "Base", "Confirm" }, trace);
    }
    /// <summary>island 현재 역할 검사는 NeedsBase가 없어도 밀어내기 뒤 도달하며 MayPlace 실패는 앞에서 중단한다.</summary>
    [Fact]
    public void CurrentIslandPhysicalRangeIsCheckedAtOriginalPosition()
    {
        var scene = new Scene(OriginalEdition.Patch1078); scene.State.SharedIslandType = new() { Value = uint.MaxValue }; bool allow = false; int confirms = 0; var hooks = scene.Hooks(); hooks.MayPlace = _ => allow; hooks.Confirm = _ => { confirms++; return true; }; var body = scene.Body(hooks); var request = new ConstructionConfirmRequest(100, 20, 21, 1, 0, 0, 0, 0, 0, 0);
        Assert.False(body.Request(request)); allow = true; Assert.Throws<ArgumentOutOfRangeException>(() => body.Request(request)); Assert.Equal(0, confirms);
    }
    /// <summary>받침 좌표의1-foot는 signed DWORD 감김을 거쳐 float로 저장하고 전체 소유자를 보존한다.</summary>
    [Fact]
    public void BaseOffsetKeepsWrappedDwordAndFullOwner()
    {
        var scene = new Scene(OriginalEdition.Patch1078); scene.Types[100].Flags1 = 0x400; scene.Types[94].FootX = int.MinValue; var queries = new List<ConstructionConfirmRequest>(); var hooks = scene.Hooks(); hooks.MayPlace = _ => true; hooks.Confirm = query => { queries.Add(query); return true; };
        Assert.True(scene.Body(hooks).Request(new(100, 20, 21, 0x80000003, 0, 0, 0, 0, 0, 0))); Assert.Equal(2, queries.Count); Assert.Equal(157u, queries[0].Type); Assert.Equal(0xcf000000u, Bits(queries[0].X)); Assert.Equal(21f, queries[0].Y); Assert.All(queries, query => Assert.Equal(0x80000003u, query.Player));
    }
    /// <summary>지도/판본별 필수 장치와 초기 타입·유한좌표/기준 역할 오류는 첫 효과 전에 거부한다.</summary>
    [Theory]
    [InlineData(OriginalEdition.Patch1078)]
    [InlineData(OriginalEdition.Cd1072)]
    public void ConstructorAndInputContractsPrecedeEffects(OriginalEdition edition)
    {
        var scene = new Scene(edition); var hooks = scene.Hooks(); Assert.Throws<ArgumentException>(() => new RawConstructionRequest(scene.Pool, scene.Hash, scene.Types, scene.Frames, new byte[65535], scene.State, hooks)); var missing = scene.Hooks(); if (edition == OriginalEdition.Patch1078) missing.Displace = null; else missing.DisplaceCd = null; Assert.Throws<ArgumentException>(() => scene.Body(missing));
        var body = scene.Body(hooks); Assert.Throws<ArgumentOutOfRangeException>(() => body.Request(new(uint.MaxValue, 0, 0, 0, 0, 0, 0, 0, 0, 0))); Assert.Throws<ArgumentOutOfRangeException>(() => body.Request(new(100, float.NaN, 21, 0, 0, 0, 0, 0, 0, 0))); scene.State.PatternTypes[2] = uint.MaxValue; scene.State.SharedIslandType = new() { Value = 94 }; Assert.Throws<ArgumentOutOfRangeException>(() => body.Request(new(100, 20, 21, 0, 0, 0, 0, 0, 0, 0))); Assert.Empty(scene.Events);
    }
}
