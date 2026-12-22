using System.Buffers.Binary;
using System.Text;
using Netstorm.Assets;
using Netstorm.Client.Host;
using Netstorm.Core.Original;
using Netstorm.Tests;

// 실제 Windows CRT 파일을 현재 Client 슬롯으로 읽어 Unicode·부재·부분 읽기를 검증한다.
namespace Netstorm.Client.Tests;

/// <summary>실제 File reader/Player/Core/pending/반납을 같은 장기 저장소에서 확인한다.</summary>
public sealed class SavedStateFileReadTests
{
    /// <summary>일반 초기화된 Player와 같은 실제 Surface/clock을 만든다. 파일/시각은 여기서 읽지 않는다.</summary>
    private static ClientSurfaceGlobals Scene()
    {
        var game = new ClientGameplayGlobals(); game.PlayerRecords.Initialize((owner, mask) => game.PlayerRecords.Alliances[owner * 9 + owner] = mask);
        return new(game, new(new(game, new())), new(), () => throw new InvalidOperationException("reader에서 시계 조회"));
    }
    /// <summary>검사별 Unicode 사용자 경로를 생성한다. 원본 파일을 수정하지 않는다.</summary>
    private static string DirectoryPath()
    {
        string root = Path.Combine(Path.GetTempPath(), "Netstorm-SavedState-" + Guid.NewGuid().ToString("N"), "한글😀"); Directory.CreateDirectory(root); return root;
    }
    /// <summary>실제 파일을 현재 장치로 열고 제공한 scratch 입력만 사용한다.</summary>
    private static int Read(ClientSurfaceGlobals surface, ClientFortGlobals fort, string root, string path, Action<byte[]>? scratch = null) =>
        SavedStateFileRead.Read(surface, fort, new GameFileSystem(root, []), path, () => new WindowsBaseFileDevice(), scratch ?? (bytes => Array.Fill(bytes, (byte)0xe5)));
    /// <summary>실제 Unicode 파일·UTF8 이름과 같은 Player/Core/복구 상자·파일 반납을 확인한다.</summary>
    [Fact]
    public void ActualFileUpdatesCurrentPlayerCoreAndPendingWithoutClock()
    {
        string root = DirectoryPath(), path = Path.Combine(root, "저장.dat"); File.WriteAllBytes(path, SavedStateTestData.Build("복구맵")); var surface = Scene(); var fort = new ClientFortGlobals();
        "Prior\0"u8.CopyTo(surface.Gameplay.PlayerRecords.Records.Span[(180 + 12)..]); int scratch = 0;
        Assert.Equal(400, Read(surface, fort, root, path, bytes => { Array.Fill(bytes, (byte)0xe5); scratch++; }));
        var local = surface.Clock.LocalState; Assert.Equal(1, scratch); Assert.Equal(1u, local.RestoreOwner.Value); Assert.Equal(101u, local.RestoreSubscriber.Value);
        Assert.Equal("Prior\0"u8.ToArray(), local.PreviousHandle.Span[..6].ToArray()); Assert.Equal(0x12345678u, surface.Gameplay.GameAux.SavedGeyserCount); Assert.Equal(0x81234567u, local.SourceType.Value); Assert.Equal(0x90abcdefu, local.GameTicks.Value);
        Assert.Equal("Player1\0"u8.ToArray(), surface.Gameplay.PlayerRecords.Records.Span.Slice(180 + 12, 8).ToArray()); Assert.Equal(101u, BinaryPrimitives.ReadUInt32LittleEndian(surface.Gameplay.CoreData.Records().AsSpan(16, 4)));
        byte[] name = Encoding.UTF8.GetBytes("복구맵\0"); Assert.Equal(name, fort.PendingMemory.Span[..name.Length].ToArray());
        using var exclusive = File.Open(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None); Assert.True(exclusive.Length > 0);
    }
    /// <summary>파일 부재는 현재 Player와 복구 슬롯을 건드리지 않으며 scratch도 요구하지 않는다.</summary>
    [Fact]
    public void MissingFileLeavesUninitializedPlayerUntouched()
    {
        string root = DirectoryPath(); var game = new ClientGameplayGlobals(); var local = new ClientLocalStateGlobals(game, new()); var surface = new ClientSurfaceGlobals(game, new(local), new(), () => 0); byte[] before = game.PlayerRecords.Records.ToArray();
        Assert.Equal(0, Read(surface, new(), root, Path.Combine(root, "absent"), _ => throw new InvalidOperationException("부재에서 scratch 조회")));
        Assert.Equal(before, game.PlayerRecords.Records.ToArray()); Assert.Equal(uint.MaxValue, local.RestoreOwner.Value); Assert.Equal(uint.MaxValue, local.RestoreSubscriber.Value);
    }
    /// <summary>디렉터리도 존재 관문을 통과하지만 실제 CRT open 실패를 정상 반환으로 숨기지 않는다.</summary>
    [Fact]
    public void ExistingDirectoryFailsRealOpenAfterScratch()
    {
        string root = DirectoryPath(); var surface = Scene(); int calls = 0;
        Assert.Throws<ColorCacheUnableToOpenException>(() => Read(surface, new(), root, root, _ => calls++)); Assert.Equal(1, calls); Assert.Equal(uint.MaxValue, surface.Clock.LocalState.RestoreOwner.Value);
    }
    /// <summary>틀린 실제 signature는 DWORD 전체를 판독한 뒤 정상 부적합0을 반환하고 파일을 반납한다.</summary>
    [Fact]
    public void BadSignatureClosesFileWithoutPlayerReset()
    {
        string root = DirectoryPath(), path = Path.Combine(root, "bad.dat"); File.WriteAllBytes(path, new byte[] { 0, 0, 0, 0 }); var surface = Scene(); byte[] before = surface.Gameplay.PlayerRecords.Records.ToArray();
        Assert.Equal(0, Read(surface, new(), root, path)); Assert.Equal(before, surface.Gameplay.PlayerRecords.Records.ToArray()); Assert.Equal(uint.MaxValue, surface.Clock.LocalState.RestoreOwner.Value);
        using var exclusive = File.Open(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
    }
    /// <summary>안내용 조회는 같은 저장 시각을 돌려주되 현재 Player/Core/pending 이름과 복구 상자를 바꾸지 않는다.</summary>
    /// <remarks>2026-12-22 2.378, DN-CP1526-1. cpppj 1527의 조회/반영 구분에 대응한다.</remarks>
    [Fact]
    public void InspectReturnsSavedTimeWithoutTouchingCurrentState()
    {
        string root = DirectoryPath(), path = Path.Combine(root, "저장.dat"); File.WriteAllBytes(path, SavedStateTestData.Build("복구맵")); var surface = Scene(); var fort = new ClientFortGlobals();
        "Prior\0"u8.CopyTo(surface.Gameplay.PlayerRecords.Records.Span[(180 + 12)..]);
        byte[] players = surface.Gameplay.PlayerRecords.Records.ToArray(), core = surface.Gameplay.CoreData.Records().ToArray(), pending = fort.PendingMemory.Span.ToArray();
        var local = surface.Clock.LocalState; uint source = local.SourceType.Value, ticks = local.GameTicks.Value, geysers = surface.Gameplay.GameAux.SavedGeyserCount;

        Assert.Equal(400, SavedStateFileRead.Read(surface, fort, new GameFileSystem(root, []), path, () => new WindowsBaseFileDevice(), bytes => Array.Fill(bytes, (byte)0xe5), inspect: true));

        Assert.Equal(players, surface.Gameplay.PlayerRecords.Records.ToArray()); Assert.Equal(core, surface.Gameplay.CoreData.Records().ToArray()); Assert.Equal(pending, fort.PendingMemory.Span.ToArray());
        Assert.Equal(uint.MaxValue, local.RestoreOwner.Value); Assert.Equal(uint.MaxValue, local.RestoreSubscriber.Value);
        Assert.Equal(source, local.SourceType.Value); Assert.Equal(ticks, local.GameTicks.Value); Assert.Equal(geysers, surface.Gameplay.GameAux.SavedGeyserCount);
        // 같은 파일을 실제 반영하면 기존처럼 Player와 복구 번호가 바뀐다.
        Assert.Equal(400, Read(surface, fort, root, path)); Assert.Equal(1u, local.RestoreOwner.Value); Assert.NotEqual(players, surface.Gameplay.PlayerRecords.Records.ToArray());
    }
    /// <summary>메타는 미루고, 통신 전투는 시작 완료 뒤에만 게시하며, 단일 미션은 원래대로 허용한다.</summary>
    /// <param name="battle">전투 모드다.</param><param name="network">일반 전투 로그인 여부다.</param><param name="ready">시작 완료다.</param><param name="expected">허용 여부다.</param>
    [Theory]
    [InlineData(false, false, true, false)]
    [InlineData(true, true, false, false)]
    [InlineData(true, true, true, true)]
    [InlineData(true, false, false, true)]
    public void CheckpointWaitsForNetworkBattleStart(bool battle, bool network, bool ready, bool expected)
        => Assert.Equal(expected, SavedStateFileWrite.CheckpointAllowed(battle, network, ready));
}
