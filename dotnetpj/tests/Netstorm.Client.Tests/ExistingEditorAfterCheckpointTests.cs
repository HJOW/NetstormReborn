using System.Buffers.Binary;
using Netstorm.Client.Input;
using Netstorm.Core.Original;

// checkpoint 이후 현재값을 바꿔 원문의 재조회·예외 접두·입력 예약을 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>공통 후반이 같은 상태 블록·주변음 기한·실제 입력 고리만 쓰는지 검증한다.</summary>
public sealed class ExistingEditorAfterCheckpointTests
{
    /// <summary>같은 Client의 현재/다음 DWORD를 쓰되 뒤140BYTE는 유지한다.</summary>
    private static void Word(Memory<byte> block, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(block.Span, value);
    /// <summary>현재 요청에 따른 빈 섬 검사와 다음4 예약·기한 공유를 확인한다.</summary>
    [Theory]
    [InlineData(1u, 0u, true)]
    [InlineData(1u, 2u, false)]
    [InlineData(3u, 0u, false)]
    public void CurrentStateControlsIslandQueryAndQueuesOnly(uint current, uint islands, bool queued)
    {
        var local = new ClientLocalStateGlobals(new(), new()); var input = new InputQueue(); var trace = new List<string>();
        Word(local.State.Current, current); local.State.Next.Span.Fill(0xa5); local.State.Old.Span.Fill(0xe1); local.State.Phase.Span.Fill(0xe2);
        local.AddIslandCommand.Value = 0x02000031;
        ExistingEditorAfterCheckpoint.Apply(local, input, new()
        {
            Hud = code => { Assert.Equal(0x0200003du, code); trace.Add("hud"); }, WallSeconds = () => { trace.Add("time"); return 27.5; },
            RequestMusic = name => { Assert.Equal("ser22.mus", name); Assert.Equal(37.5, local.ActivityEnd.Value); trace.Add("music"); },
            FortPalette = () => trace.Add("palette"), IslandCount = () => { trace.Add("islands"); return islands; },
            BattleOver = () => throw new InvalidOperationException("결과 분기 도달 오류"),
        });
        Assert.Equal(current == 3 ? new[] { "hud", "time", "music", "palette" } : new[] { "hud", "time", "music", "palette", "islands" }, trace);
        Assert.Equal(4u, BinaryPrimitives.ReadUInt32LittleEndian(local.State.Next.Span)); Assert.All(local.State.Next.Span[4..].ToArray(), value => Assert.Equal(0xa5, value));
        Assert.All(local.State.Old.ToArray(), value => Assert.Equal(0xe1, value)); Assert.All(local.State.Phase.ToArray(), value => Assert.Equal(0xe2, value));
        Assert.Equal(37.5, local.AmbientSound.Deadline); Assert.Equal(!queued, input.Empty);
        if (queued) Assert.Equal(new InputEvent(0x02000031, 0, 0), input.Pop(false));
    }
    /// <summary>음악 callback이 현재6으로 바꾸면 결과 부모만 부르며 다음 블록 전체를 보존한다.</summary>
    [Fact]
    public void MusicMutationSelectsBattleOverAfterDeadline()
    {
        var local = new ClientLocalStateGlobals(new(), new()); local.State.Next.Span.Fill(0xa5); int calls = 0;
        ExistingEditorAfterCheckpoint.Apply(local, new(), new()
        {
            Hud = _ => { }, WallSeconds = () => 9, RequestMusic = _ => Word(local.State.Current, 6),
            BattleOver = () => { Assert.Equal(19, local.ActivityEnd.Value); calls++; },
        });
        Assert.Equal(1, calls); Assert.All(local.State.Next.ToArray(), value => Assert.Equal(0xa5, value));
    }
    /// <summary>palette callback 뒤 현재3을 재조회하므로 처음1이어도 섬 장치가 필요하지 않다.</summary>
    [Fact]
    public void PaletteMutationUsesLatestStateAndPreservesOldPhase()
    {
        var local = new ClientLocalStateGlobals(new(), new()); Word(local.State.Current, 1);
        ExistingEditorAfterCheckpoint.Apply(local, new(), new() { Hud = _ => { }, WallSeconds = () => 0, RequestMusic = _ => { }, FortPalette = () => Word(local.State.Current, 3) });
        Assert.Equal(4u, BinaryPrimitives.ReadUInt32LittleEndian(local.State.Next.Span));
    }
    /// <summary>선택된 palette 누락은 선행 HUD/기한/음악만 남기며 next를 미리 쓰지 않는다.</summary>
    [Fact]
    public void MissingPaletteKeepsExecutedPrefixAndOldNext()
    {
        var local = new ClientLocalStateGlobals(new(), new()); Word(local.State.Current, 3); Word(local.State.Next, 0xdeadbeef); var trace = new List<string>();
        Assert.Throws<InvalidOperationException>(() => ExistingEditorAfterCheckpoint.Apply(local, new(), new() { Hud = _ => trace.Add("hud"), WallSeconds = () => 1, RequestMusic = _ => trace.Add("music") }));
        Assert.Equal(new[] { "hud", "music" }, trace); Assert.Equal(11, local.ActivityEnd.Value); Assert.Equal(0xdeadbeefu, BinaryPrimitives.ReadUInt32LittleEndian(local.State.Next.Span));
    }
}
