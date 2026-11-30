using System.Buffers.Binary;
using Netstorm.Core.Original;
using Netstorm.Tests;

// 원문1300입력의 생성/통지/기록과 실제 wire의 현재 전역·중첩/예외 접두를 검증한다.
namespace Netstorm.Core.Tests;

/// <summary>typed와 실제 지역512BYTE 경로를 같은 원문 입력과 명시된 외부 효과로 대조한다.</summary>
public sealed class RawConstructionConfirmTests
{
    /// <summary>원문 입력의 DWORD를 기대 출력과 구별해 읽는다.</summary>
    private static uint[] Numbers(string input) => input.Split(',').Select(X86Fixture.UInt).ToArray();
    /// <summary>실제 통지의 비트/필드·SID 순서를 원문 관측 문자열로 기록한다.</summary>
    private static string NoticeText(ConstructionNotice notice) => string.Join(':', new uint[] { notice.Type, BitConverter.SingleToUInt32Bits(notice.X), BitConverter.SingleToUInt32Bits(notice.Y), notice.Argument, notice.Direction, notice.Player, notice.Flags, notice.Quality, notice.TimeLow, notice.TimeHigh, (uint)notice.Sids.Count }) + ":" + (notice.Sids.Count == 0 ? "-" : string.Join(',', notice.Sids));
    /// <summary>현재 wire 결과를 관측할 때만 typed 문자열 입력으로 읽으며 생산 코드에는 공급하지 않는다.</summary>
    private static ConstructionNotice Observe(Memory<byte> packet)
    {
        var view = new ConstructionPacketView(packet); var notice = new ConstructionNotice { Type = (byte)view.Type(), X = view.X(), Y = view.Y(), Argument = (byte)view.Argument(), Direction = (byte)view.Direction(), Player = (byte)view.Player(), Flags = (byte)view.Flags(), Quality = (byte)view.Quality(), TimeLow = view.TimeLow(), TimeHigh = view.TimeHigh() };
        // 실제 생성된 현재 count/SID WORD만 관측한다.
        for (uint index = 0; index < view.SidCount(); index++) notice.Sids.Add(view.SidAt(index));
        return notice;
    }
    /// <summary>같은 실제 풀/메타와 관측 가능한 외부 효과를 소유하는 작은 독립 입력 장면이다.</summary>
    private sealed class Scene
    {
        /// <summary>두 판본에서 동일하게 유지하는24000 raw 슬롯이다.</summary>
        public RawSidPool Pool { get; }
        /// <summary>현재 flags1을 보충하는 판본별 TYPE다.</summary>
        public OriginalTypeRecord[] Types { get; }
        /// <summary>같은 입력 profile/기본 프레임의 메타다.</summary>
        public PriestPlainCanonType[] Frames { get; }
        /// <summary>현재 관문/패턴을 변경할 수 있는 같은 상태다.</summary>
        public ConstructionConfirmState State { get; } = new();
        /// <summary>외부 경계의 실제 호출 순서다.</summary>
        public List<string> Events { get; } = [];
        /// <summary>생성 요청의 실제 호출 횟수다.</summary>
        public int Created { get; set; }
        /// <summary>현재 판본의 실제 표와 공통 plain 프레임을 준비한다.</summary>
        public Scene(OriginalEdition edition = OriginalEdition.Patch1078)
        {
            Pool = new(24000, edition: edition); int count = edition == OriginalEdition.Patch1078 ? 188 : 171; Types = Enumerable.Range(0, count).Select(_ => new OriginalTypeRecord()).ToArray(); Frames = Enumerable.Range(0, count).Select(_ => new PriestPlainCanonType()).ToArray(); Frames[100] = new() { Frames = RawConstructionClearTests.InputFrames(0), DefaultFrame = 3 };
        }
        /// <summary>풀은 유지하고 행별 TYPE/메타와 경계 관측만 원문 value 초기화로 준비한다.</summary>
        public void ResetInputTables()
        {
            Created = 0; Events.Clear();
            // 각 행이 앞 행의 TYPE/프레임 입력을 빌리지 않도록 다시 보충한다.
            for (int index = 0; index < Types.Length; index++) { Types[index] = new(); Frames[index] = new(); }
        }
        /// <summary>모든 외부 경계를 관측하며 기본적으로 plain 한 칸의 생성/통지에 사용한다.</summary>
        public ConstructionConfirmHooks Hooks() => new()
        {
            FindBuilder = (player, type, x, y) => { Events.Add("Builder"); return 77; },
            Create = (type, flags) => { Events.Add("Create"); return Pool.ServerFirstValue + 8 + Created++; },
            Broadcast = _ => Events.Add("Broadcast"), Handle = _ => Events.Add("Handle"), RecorderActive = () => { Events.Add("Active"); return true; }, Record = sid => Events.Add("Record:" + sid),
            TransmitAndHandle = _ => Events.Add("Transmit"), Assertion = (expression, file, line) => { Assert.Equal("sidCount < MAX_SIDS", expression); Assert.Equal(@"\Ns\O\Construction.cpp", file); Assert.Equal(0x32du, line); Events.Add("Assert"); },
        };
        /// <summary>같은 장면으로 현재 모듈을 만들며 이후 외부 hook 재연결은 실행 중 묶음과 분리한다.</summary>
        public RawConstructionConfirm Body(ConstructionConfirmHooks hooks) => new(Pool, Types, Frames, State, hooks);
    }
    /// <summary>세 PE1300입력을 typed와 실제 wire 양쪽에 재생하며 생성/전송·직접 처리/기록 순서를 비교한다.</summary>
    [Theory]
    [InlineData("originals", 508, false)]
    [InlineData("originalCD", 396, false)]
    [InlineData("original1037", 396, false)]
    [InlineData("originals", 508, true)]
    [InlineData("originalCD", 396, true)]
    [InlineData("original1037", 396, true)]
    public void MatchesOriginalConfirmObservations(string edition, int count, bool actual)
    {
        string[][] rows = X86Fixture.Read("constructionconfirm"); Assert.Equal(1300, rows.Length); int checkedRows = 0; var scene = new Scene(edition == "originals" ? OriginalEdition.Patch1078 : OriginalEdition.Cd1072);
        // 각 원문 입력의 현재 TYPE/메타/관문과 외부 반환만 준비한다.
        foreach (string[] row in rows.Where(row => row[0] == edition))
        {
            uint[] input = Numbers(row[1]); scene.ResetInputTables(); scene.Types[(int)input[0]].Flags1 = input[10]; scene.Frames[(int)input[0]] = new() { Frames = RawConstructionClearTests.InputFrames(input[15]), DefaultFrame = unchecked((int)input[16]) }; scene.State.SkipBuilderCheck = input[11] != 0; scene.State.RecorderEnabled = input[13] != 0;
            var hooks = scene.Hooks(); hooks.FindBuilder = (player, type, x, y) => { scene.Events.Add($"B:{player}:{type}:{BitConverter.SingleToUInt32Bits(x)}:{BitConverter.SingleToUInt32Bits(y)}"); return unchecked((ushort)input[12]); }; hooks.Create = (type, flags) => { scene.Events.Add($"C:{type}:{flags}"); return scene.Pool.ServerFirstValue + 8 + scene.Created++; };
            hooks.Broadcast = notice => scene.Events.Add("S:" + NoticeText(notice)); hooks.Handle = notice => scene.Events.Add("H:9:0:" + NoticeText(notice)); hooks.RecorderActive = () => { scene.Events.Add("Q"); return input[14] != 0; }; hooks.Record = sid => scene.Events.Add("R:" + sid);
            hooks.TransmitAndHandle = packet => { Assert.Equal(512, packet.Length); Assert.Equal((ushort)4, BinaryPrimitives.ReadUInt16LittleEndian(packet.Span[2..])); var notice = Observe(packet); scene.Events.Add("S:" + NoticeText(notice)); scene.Events.Add("H:9:0:" + NoticeText(notice)); };
            var request = new ConstructionConfirmRequest(input[0], BitConverter.UInt32BitsToSingle(input[1]), BitConverter.UInt32BitsToSingle(input[2]), input[3], input[4], input[5], input[6], input[7], input[8], input[9]); var body = scene.Body(hooks); bool result = actual ? body.ActualConfirm(request, new()) : body.Confirm(request);
            Assert.Equal(row[3] == "1", result); Assert.Equal(input[17] * (result ? 1u : 0u), (uint)scene.Created); Assert.True(row[2] == (scene.Events.Count == 0 ? "-" : string.Join(';', scene.Events)), $"{edition}/{actual}/{checkedRows}: {row[1]}\n기대: {row[2]}\n실제: {string.Join(';', scene.Events)}"); checkedRows++;
        }
        Assert.Equal(count, checkedRows);
    }
    /// <summary>typed SID 거부와 실제 원문0번 store를 구별하고 생성 중 예외의 접두를 보존한다.</summary>
    [Fact]
    public void ActualCreationPrefixAndTypedSidValidationRemainDistinct()
    {
        var request = new ConstructionConfirmRequest(100, 20, 21, 3, 0, 0, 0, 0, 0, 0); var typed = new Scene(); var hooks = typed.Hooks(); hooks.Create = (_, _) => { typed.Created++; return 0; };
        Assert.Throws<ArgumentException>(() => typed.Body(hooks).Confirm(request)); Assert.Equal(1, typed.Created); Assert.Empty(typed.Events);
        var actual = new Scene(); hooks = actual.Hooks(); hooks.Create = (_, _) => { actual.Created++; return 0; }; hooks.TransmitAndHandle = packet => { var view = new ConstructionPacketView(packet); Assert.Equal(1u, view.SidCount()); Assert.Equal((ushort)0, view.SidAt(0)); actual.Events.Add("Transmit"); };
        Assert.True(actual.Body(hooks).ActualConfirm(request, new())); Assert.Equal(1, actual.Created); Assert.Equal(new[] { "Transmit" }, actual.Events);
        var interrupted = new Scene(); hooks = interrupted.Hooks(); hooks.Create = (_, _) => { interrupted.Created++; throw new IOException("실제 생성 중단"); }; Assert.Throws<IOException>(() => interrupted.Body(hooks).ActualConfirm(request, new())); Assert.Equal(1, interrupted.Created); Assert.Empty(interrupted.Events);
    }
    /// <summary>실제 decoder는 builder 뒤 현재 패턴/헤더를 선택하고 전송 뒤 현재 기록 관문과 지역 첫 SID를 사용한다.</summary>
    [Fact]
    public void ActualCurrentOwnersAndMutableWireKeepLocalFirstSid()
    {
        var scene = new Scene(); scene.Types[100].Flags1 = 0x8000; var fullDeck = new UIntBox(); var recorder = new UIntBox(); scene.State.SkipBuilderCheck = true; scene.State.SharedFullDeck = fullDeck; scene.State.SharedRecorderEnabled = recorder; scene.State.PatternTypes[0] = 100; var header = new ConstructionPacketHeader();
        scene.State.PatternTypesRead = () => { scene.Events.Add("Pattern"); return new uint[] { 107, 82, 94, 157, 131, 129, 140, 142 }; };
        var hooks = scene.Hooks(); hooks.FindBuilder = (player, type, x, y) => { Assert.Equal(0x80000003u, player); scene.Events.Add("Builder"); header.DeclaredLength = 9; return 77; };
        hooks.TransmitAndHandle = packet => { Assert.Equal((ushort)9, BinaryPrimitives.ReadUInt16LittleEndian(packet.Span[2..])); Assert.Equal(1u, new ConstructionPacketView(packet).SidCount()); BinaryPrimitives.WriteUInt16LittleEndian(packet.Span[27..], 60000); recorder.Value = 0x80000000; scene.Events.Add("Transmit"); };
        var body = scene.Body(hooks); Assert.True(body.ActualConfirm(new(100, 20, 21, 0x80000003, 0, 0, 0, 0, 0, 0), header)); Assert.Equal(new[] { "Builder", "Pattern", "Create", "Transmit", "Active", "Record:15008" }, scene.Events);
        fullDeck.Value = uint.MaxValue; Assert.True(scene.State.CurrentSkipBuilderCheck()); fullDeck.Value = 0; Assert.False(scene.State.CurrentSkipBuilderCheck());
    }
    /// <summary>중첩 확정은 호출별512BYTE를 소유하고 바깥 통지/지역 첫 SID를 덮지 않는다.</summary>
    [Fact]
    public void ActualNestedConfirmKeepsIndependentWireAndFirstSid()
    {
        var scene = new Scene(); scene.State.RecorderEnabled = true; RawConstructionConfirm? body = null; bool nested = false; var packets = new List<byte[]>(); var recorded = new List<int>(); var hooks = scene.Hooks();
        hooks.Create = (type, flags) => { int sid = 15008 + scene.Created++; if (!nested) { nested = true; Assert.True(body!.ActualConfirm(new(100, 30, 31, 2, 0, 0, 0, 0, 0, 0), new())); } return sid; }; hooks.Record = recorded.Add; hooks.TransmitAndHandle = packet => packets.Add(packet.ToArray()); body = scene.Body(hooks);
        Assert.True(body.ActualConfirm(new(100, 20, 21, 1, 0, 0, 0, 0, 0, 0), new())); Assert.Equal(2, packets.Count); Assert.Equal(30f, new ConstructionPacketView(packets[0]).X()); Assert.Equal(20f, new ConstructionPacketView(packets[1]).X()); Assert.Equal(new[] { 15009, 15008 }, recorded);
    }
    /// <summary>같은 Canon 진단이 SID 생성 전에 중단하는 접두를 두 경로에서 확인한다.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void CanonDiagnosticStopsBeforeAnySidCreation(bool actual)
    {
        var scene = new Scene(); scene.Frames[100] = new() { Frames = new([new((byte)'A', (byte)'P', 0, 0x20)]), DefaultFrame = 0 }; scene.State.DecoderDiagnostics = new() { Checking = new(() => 1), Assertion = (_, _, line) => { Assert.Equal(0x325u, line); throw new IOException("원문 Canon 진단 중단"); } }; var body = scene.Body(scene.Hooks());
        Assert.Throws<IOException>(() => { if (actual) body.ActualConfirm(new(100, 20, 21, 1, 0, 0, 0, 0, 0, 0), new()); else body.Confirm(new(100, 20, 21, 1, 0, 0, 0, 0, 0, 0)); }); Assert.Equal(0, scene.Created); Assert.Empty(scene.Events);
    }
}
