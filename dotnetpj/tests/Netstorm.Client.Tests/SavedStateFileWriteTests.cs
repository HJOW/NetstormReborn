using System.Buffers.Binary;
using System.Runtime.Versioning;
using Netstorm.Assets;
using Netstorm.Client.Audio;
using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 실제 사용자 경로와 같은 Client 복구 상태의 파일 왕복을 검증한다.
namespace Netstorm.Client.Tests;

/// <summary>현재 Session의 복구 파일 쓰기와 기존 읽기 결선이다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>실제 Unicode 사용자 파일의 바이트와 같은 Client 전역 복원을 검사한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void SavedStateFileWritesAndReadsCurrentSession()
    {
        var subscribers = new ClientSubscriberGlobals(); subscribers.MySubscriber.Value = 7;
        var game = new ClientGameplayGlobals(subscribers); var local = new ClientLocalStateGlobals(game, new AmbientSoundState());
        var surface = new ClientSurfaceGlobals(game, new(local), new(), () => 123u);
        var (session, _) = Scene(surface, initializeSurfaceAssets: true); session.BuildPlayerWorldHooks(); session.WorldGlobals.MissionPost = false;
        local = session.LocalState; var readSurface = new ClientSurfaceGlobals(game, new(local), new(), () => 123u);
        session.MissionPlayer.PlayerKnown = 1; session.MissionPlayer.BattleOwner = 1; session.Sp.Set(1, BitConverter.SingleToUInt32Bits(8001));
        session.PriestState.Regen.Patch.Remaining = 1; game.PatchSample.Value = 42; game.PatchDiagnostic.Value = 0;
        session.PlayerRecords[180 + 12] = (byte)'N'; session.HandleBuffer[0] = (byte)'H'; game.GameAux.SavedGeyserCountBox.Value = 11; local.SourceType.Value = 12; local.GameTicks.Value = 13; local.LoginEnd.Value = 1;
        var fort = new ClientFortGlobals(); "TEST"u8.CopyTo(fort.CurrentBytes());
        string root = Path.Combine(Path.GetTempPath(), "Netstorm-SavedWrite-" + Guid.NewGuid().ToString("N"), "한글😀"); string path = Path.Combine(root, "Saves", "!state.dat");
        var files = new GameFileSystem(root, []); int devices = 0;
        int pathQueries = 0;
        SavedStateFileWrite.WriteSelectedPath(session, fort, files, () => { pathQueries++; return path; }, () => { devices++; return new WindowsBaseFileDevice(); }, () => 123, (_, _) => throw new InvalidOperationException());
        Assert.Equal(1, pathQueries); Assert.Equal(1, devices); Assert.Equal(42u, game.PatchDiagnostic.Value); Assert.Equal(0u, session.PriestState.Regen.Patch.Remaining);
        byte[] bytes = File.ReadAllBytes(path); Assert.Equal(SavedStateFormat.Signature, BinaryPrimitives.ReadUInt32LittleEndian(bytes));
        Assert.Equal(11u, BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(bytes.Length - 16))); Assert.Equal(12u, BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(bytes.Length - 12))); Assert.Equal(13u, BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(bytes.Length - 8)));
        Assert.Equal(1u, local.RestoreOwner.Value); Assert.Equal(7u, local.RestoreSubscriber.Value); Assert.Equal((byte)'H', local.PreviousHandle.Span[0]);
        game.GameAux.SavedGeyserCountBox.Value = 0; local.SourceType.Value = 0; local.GameTicks.Value = 0;
        if (game.PlayerRecords.Records.Length == 0) game.PlayerRecords.Initialize((owner, mask) => game.PlayerRecords.Alliances[owner * 9 + owner] = mask);
        _ = SavedStateFileRead.Read(readSurface, fort, files, path, () => new WindowsBaseFileDevice(), bytes => Array.Clear(bytes));
        Assert.Equal(11u, game.GameAux.SavedGeyserCountBox.Value); Assert.Equal(12u, local.SourceType.Value); Assert.Equal(13u, local.GameTicks.Value);
        using var exclusive = File.Open(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        // 열린 파일 뒤 원문 진단 예외에서도 같은 파일이 닫힌다.
        string failed = Path.Combine(root, "Saves", "failure.dat"); fort.CurrentBytes().Clear(); "BAD.NAME"u8.CopyTo(fort.CurrentBytes()); game.AiDebug.Checking.Value = 1;
        Assert.Throws<InvalidOperationException>(() => SavedStateFileWrite.Write(session, fort, files, failed, () => new WindowsBaseFileDevice(), () => 123, (_, _) => throw new InvalidOperationException("진단 실패")));
        using var failedExclusive = File.Open(failed, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
    }
    /// <summary>미션 또는 미확인 Player 관문은 디렉터리와 파일 장치를 만들지 않는다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void SavedStateFileSkipsFileForMissionOrUnknownPlayer()
    {
        var subscribers = new ClientSubscriberGlobals(); var game = new ClientGameplayGlobals(subscribers); var local = new ClientLocalStateGlobals(game, new AmbientSoundState());
        var surface = new ClientSurfaceGlobals(game, new(local), new(), () => 123u); var (session, _) = Scene(surface, initializeSurfaceAssets: true); session.BuildPlayerWorldHooks();
        string root = Path.Combine(Path.GetTempPath(), "Netstorm-SavedGuard-" + Guid.NewGuid().ToString("N")); string path = Path.Combine(root, "Saves", "!state.dat");
        var files = new GameFileSystem(root, []); int calls = 0; Func<IRawBaseFileDevice> device = () => { calls++; throw new InvalidOperationException(); };
        session.WorldGlobals.MissionPost = true; session.MissionPlayer.PlayerKnown = 1;
        SavedStateFileWrite.Write(session, new(), files, "상대 경로", device, () => 123, (_, _) => throw new InvalidOperationException());
        SavedStateFileWrite.Write(session, new(), files, path, device, () => 123, (_, _) => throw new InvalidOperationException());
        int pathQueries = 0;
        SavedStateFileWrite.WriteSelectedPath(session, new(), files, () => { pathQueries++; throw new IOException("선택하지 않은 사용자 경로"); }, device, () => 123, (_, _) => throw new InvalidOperationException());
        session.WorldGlobals.MissionPost = false; session.MissionPlayer.PlayerKnown = 0;
        SavedStateFileWrite.Write(session, new(), files, path, device, () => 123, (_, _) => throw new InvalidOperationException());
        SavedStateFileWrite.WriteSelectedPath(session, new(), files, () => { pathQueries++; throw new IOException("선택하지 않은 사용자 경로"); }, device, () => 123, (_, _) => throw new InvalidOperationException());
        Assert.Equal(0, pathQueries); Assert.Equal(0, calls); Assert.False(Directory.Exists(root));
    }
}
