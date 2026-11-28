using System.Buffers.Binary;
using System.Text;
using Netstorm.Core.Original;

// State3의 실제 BYTE 부분 뷰·현재 모드 재조회·선택된 실패 접두를 원문 위치와 대조한다.
namespace Netstorm.Client.Tests;

/// <summary>NativeMainMenuState.cpp/h의 참조와 부분 쓰기가 사본 없이 유지되는지 검사한다.</summary>
public sealed class NativeMainMenuPhysicalTests
{
    /// <summary>현재3/이전phase를 가진 다섯 실제 크기 상태 블록이다.</summary>
    private static LocalMissionStateStorage Blocks(uint phase = 4)
    {
        var state = new LocalMissionStateStorage { Old = new byte[144], Phase = new byte[144], Immediate = new byte[144], Current = new byte[144], Next = new byte[144] };
        BinaryPrimitives.WriteUInt32LittleEndian(state.Current.Span, 3); BinaryPrimitives.WriteUInt32LittleEndian(state.Phase.Span, phase); return state;
    }
    /// <summary>각 선택 경계의 순서만 기록한다. 실제 Game 연결의 증거와 구별한다.</summary>
    private static NativeMainMenuStateHooks Hooks(List<string> calls) => new()
    {
        ConfigInt = key => { calls.Add(key); return 1; }, Request = value => calls.Add("request:" + value),
        DeleteSavedState = () => calls.Add("delete"), RequestMusic = name => calls.Add(name), SourceBackground = _ => null,
        LeaveBattle = () => calls.Add("leave"), Prefix = () => calls.Add("prefix"), HudPrefix = () => calls.Add("hud"),
        Title = () => calls.Add("title"), CloseGuide = () => calls.Add("guide"), Tell = calls.Add, Startup = () => 0,
        EditorPlayers = () => calls.Add("editor"), Tail = () => calls.Add("tail"), ChangedState = () => LocalMissionParentResult.ReturnWithoutCommit,
    };
    /// <summary>배경/이름의 부분 Memory가 같은 실제 배열만 덮고 NUL 뒤와 양쪽 이웃을 보존한다.</summary>
    [Theory]
    [InlineData(0u, "titleMenu")]
    [InlineData(1u, "victory")]
    [InlineData(2u, "defeat")]
    public void ByteSlicesPreserveNeighborsAndUnwrittenTails(uint outcome, string name)
    {
        byte[] background = Enumerable.Repeat((byte)0xa5, 96).ToArray(), current = [0x81, 0x82, 0x83], pending = [0x91, 0x92];
        var result = new UIntBox { Value = outcome }; var calls = new List<string>();
        var globals = new NativeMainMenuStateGlobals(Blocks(), new(), result, new(), background.AsMemory(8, 80), current, pending, () => false, () => 0);
        Assert.Equal(LocalMissionParentResult.Commit, NativeMainMenuState.InstallNativeMainMenuState(globals, Hooks(calls)));
        Assert.Equal(Encoding.Latin1.GetBytes(name + '\0'), background.AsSpan(8, name.Length + 1).ToArray());
        Assert.All(background[..8], value => Assert.Equal(0xa5, value));
        Assert.All(background[(9 + name.Length)..], value => Assert.Equal(0xa5, value));
        Assert.Equal(new byte[] { 0, 0x82, 0x83 }, current); Assert.Equal(new byte[] { 0, 0x92 }, pending); Assert.Equal(0u, result.Value);
        Assert.Equal(outcome == 0 ? 0 : 1, calls.Count(value => value == "delete"));
    }
    /// <summary>음악/배경 callback 뒤의 Battle과 Tell 뒤의 전체 Editor DWORD를 정확히 한 번씩 다시 읽는다.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ModesAreReadAtOriginalPositionsAfterCallbacks(bool initialBattle)
    {
        bool battle = initialBattle; uint editor = 0; int battleReads = 0, editorReads = 0; var calls = new List<string>();
        var globals = new NativeMainMenuStateGlobals(Blocks(14), new() { Value = 1 }, new(), new(), new byte[80], new byte[256], Memory<byte>.Empty,
            () => { battleReads++; calls.Add("battle-read"); return battle; }, () => { editorReads++; calls.Add("editor-read"); return editor; });
        Assert.Equal(0, battleReads); Assert.Equal(0, editorReads);
        var hooks = Hooks(calls); hooks.SourceBackground = _ => { battle = !initialBattle; return "\u00e9"; };
        hooks.Prefix = () => { Assert.Equal(1, battleReads); battle = initialBattle; editor = 0; calls.Add("prefix"); };
        hooks.Tell = _ => { Assert.Equal(0, editorReads); editor = 0x80000000; calls.Add("tell"); };
        NativeMainMenuState.InstallNativeMainMenuState(globals, hooks);
        Assert.Equal(1, battleReads); Assert.Equal(1, editorReads); Assert.Equal(!initialBattle, calls.Contains("leave"));
        Assert.True(calls.IndexOf("tell") < calls.IndexOf("editor-read")); Assert.True(calls.IndexOf("editor-read") < calls.IndexOf("editor"));
        Assert.Equal(0xe9, globals.Background[0]); Assert.Equal(0, globals.Background[1]);
    }
    /// <summary>intro0은 배경/이름/모드를 요구하지 않고 immediate39의 원문 부분 쓰기만 남긴다.</summary>
    [Fact]
    public void IntroZeroDoesNotReadMissingPhysicalOrModes()
    {
        var state = Blocks(); var source = new UIntBox { Value = 9 }; var result = new UIntBox { Value = 2 };
        var globals = new NativeMainMenuStateGlobals(state, source, result, new(), Memory<byte>.Empty, Memory<byte>.Empty, Memory<byte>.Empty,
            () => throw new InvalidOperationException("선택 안 된 Battle 조회"), () => throw new InvalidOperationException("선택 안 된 Editor 조회"));
        var calls = new List<uint>();
        Assert.Equal(LocalMissionParentResult.Commit, NativeMainMenuState.InstallNativeMainMenuState(globals, new() { ConfigInt = _ => 0, Request = calls.Add }));
        Assert.Equal(new uint[] { 39 }, calls); Assert.Equal(1u, BinaryPrimitives.ReadUInt32LittleEndian(state.Immediate.Span[140..]));
        Assert.Equal(9u, source.Value); Assert.Equal(2u, result.Value);
    }
    /// <summary>작은 배경에서 실패해도 먼저 지운 첫BYTE/출처/삭제를 롤백하거나 음악을 앞당기지 않는다.</summary>
    [Fact]
    public void SelectedBackgroundFailureKeepsOriginalPrefix()
    {
        byte[] background = Enumerable.Repeat((byte)0xe5, 7).ToArray(); var source = new UIntBox { Value = 7 }; var result = new UIntBox { Value = 1 };
        var globals = new NativeMainMenuStateGlobals(Blocks(), source, result, new(), background, new byte[256], Memory<byte>.Empty, () => false, () => 0);
        var calls = new List<string>();
        Assert.Throws<ArgumentOutOfRangeException>(() => NativeMainMenuState.InstallNativeMainMenuState(globals, Hooks(calls)));
        Assert.Equal(new[] { "intro", "delete" }, calls); Assert.Equal(0u, source.Value); Assert.Equal(1u, result.Value);
        Assert.Equal(0, background[0]); Assert.All(background[1..], value => Assert.Equal(0xe5, value));
    }
    /// <summary>제목 callback에서 current가 바뀌면 큰 설치 결과를 그대로 반환하고 메인 전용 Guide/Tell/모드를 읽지 않는다.</summary>
    [Fact]
    public void ChangedStateReturnsBeforeMainOnlyEffects()
    {
        var state = Blocks(); var calls = new List<string>();
        var globals = new NativeMainMenuStateGlobals(state, new(), new(), new(), new byte[80], new byte[256], Memory<byte>.Empty, () => false,
            () => throw new InvalidOperationException("선택 안 된 Editor 조회"));
        var hooks = Hooks(calls); hooks.Title = () => BinaryPrimitives.WriteUInt32LittleEndian(state.Current.Span, 6);
        Assert.Equal(LocalMissionParentResult.ReturnWithoutCommit, NativeMainMenuState.InstallNativeMainMenuState(globals, hooks));
        Assert.Equal(new[] { "intro", "prefix", "hud" }, calls);
    }
}
