using System.Text;
using Netstorm.Assets;
using Netstorm.Client.Host;
using Netstorm.Client.Mission;
using Netstorm.Core.Original;

// 현재 실제 파일의 부분 read를 같은 Native Player/복구 슬롯에 직접 연결한다.
namespace Netstorm.Client;

/// <summary>SavedStateFileRead.cpp의 현재 Client 저장 상태 판독 장치다.</summary>
public static class SavedStateFileRead
{
    /// <summary>현재 사용자 경로의 UTF-8 BYTE이며 원문 reader의 Latin1 문자열 운반과 구별한다.</summary>
    private static readonly Encoding FileNames = new UTF8Encoding(false, true);
    /// <summary>원문 char 운반 문자열을 변환 손실 없이 다시 BYTE로 만든다.</summary>
    private static byte[] RawBytes(string value) => Encoding.Latin1.GetBytes(value);
    /// <summary>파일이 실제 존재할 때만 현재 CRT scratch를 공급하고 같은 reader/복구 상자/Player/Core를 빌린다.</summary>
    public static int Read(ClientSurfaceGlobals surface, ClientFortGlobals fort, GameFileSystem files, string path,
        Func<IRawBaseFileDevice> devices, Action<byte[]>? allocationBytes = null, Action? pendingAssertion = null)
    {
        ArgumentNullException.ThrowIfNull(surface); ArgumentNullException.ThrowIfNull(fort); ArgumentNullException.ThrowIfNull(files);
        ArgumentNullException.ThrowIfNull(path); ArgumentNullException.ThrowIfNull(devices);
        byte[] scratch = new byte[SavedStateFormat.ScratchBytes]; using IRawBaseFileDevice reader = devices();
        ClientLocalStateGlobals local = surface.Clock.LocalState; ClientGameplayGlobals game = surface.Gameplay;
        return RawSavedState.ReadSavedState(scratch, new()
        {
            Owner = () => local.RestoreOwner, Subscriber = () => local.RestoreSubscriber,
            PreviousHandle = () => local.PreviousHandle, Players = () => game.PlayerRecords.Records,
            Tail = [() => game.GameAux.SavedGeyserCountBox, () => local.SourceType, () => local.GameTicks],
        }, new()
        {
            Path = () => FileNames.GetBytes(path + '\0'),
            Exists = name =>
            {
                bool exists;
                try { _ = File.GetAttributes(FileNames.GetString(RawBytes(name))); exists = true; }
                catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException) { exists = false; }
                if (exists) { if (allocationBytes is null) ClientAllocationBytes.ReadCurrent(scratch); else allocationBytes(scratch); }
                return exists ? 1 : 0;
            },
            Open = (name, _, mode, create) => { RawBaseFileEnvironment.OpenByPolicy(files, reader.State, RawBytes(name + '\0'), mode, create, reader.IO); return 1; },
            ReadDirect = (token, destination, offset) =>
            {
                if (token != 1 || reader.State.File == 0) throw new InvalidOperationException("저장상태 reader의 실제 File 대여 없음");
                byte[] encryptedScratch = reader.State.Key == 0 ? [] : new byte[4096];
                if (encryptedScratch.Length != 0) ClientAllocationBytes.ReadCurrent(encryptedScratch);
                RawBaseFileIO.ReadBaseFileSpan(reader.State, destination, unchecked((int)offset), reader.IO, encryptedScratch);
            },
            Close = (token, _) => { if (token != 1) throw new InvalidOperationException("저장상태 reader File 반납 식별자 오류"); RawBaseFileIO.DestructBaseFile(reader.State, reader.IO); },
            Pending = name => FortSelection.SetPendingFortName(fort.PendingMemory.Span, RawBytes(name + '\0'), pendingAssertion),
            InitializeCore = core => RawPlayerCoreRecords.InitializePlayerCore(core),
            Metadata = (owner, subscriber, core) => game.CoreData.StoreMetadata(owner, subscriber, core),
        });
    }
}
