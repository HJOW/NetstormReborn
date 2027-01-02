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
    /// <param name="surface">현재 Client의 장기 전역이다.</param><param name="fort">대기 Fort 이름 물리다.</param>
    /// <param name="files">파일 선택 정책이다.</param><param name="path">저장 상태 파일 경로다.</param>
    /// <param name="devices">실제 파일 장치 공장이다.</param><param name="allocationBytes">검사용 scratch 공급자다.</param>
    /// <param name="pendingAssertion">pending 이름 점 진단이다.</param>
    /// <param name="inspect">참이면 안내용 조회다. 같은 판독을 독립 버퍼에 하고 저장 시각만 돌려주며 현재 Player/Core/이름/복구 번호를 바꾸지 않는다.</param>
    /// <param name="image">복구 기록과 짝이 맞음을 확인한 976바이트다. 주면 파일을 다시 열지 않고 이 사본을 읽는다(2026-12-25 DN 2.458).</param>
    /// <returns>파일의 signed 저장 벽시각이다. 없거나 부적합하면 0이다.</returns>
    /// <remarks>조회 목적 구분은 cpppj SavedStateFileRead.cpp(1527)를 따른다. 2026-12-22 2.378에서 추가했다.</remarks>
    public static int Read(ClientSurfaceGlobals surface, ClientFortGlobals fort, GameFileSystem files, string path,
        Func<IRawBaseFileDevice> devices, Action<byte[]>? allocationBytes = null, Action? pendingAssertion = null, bool inspect = false, byte[]? image = null)
    {
        ArgumentNullException.ThrowIfNull(surface); ArgumentNullException.ThrowIfNull(fort); ArgumentNullException.ThrowIfNull(files);
        ArgumentNullException.ThrowIfNull(path); ArgumentNullException.ThrowIfNull(devices);
        int imageAt = 0; // 검증한 사본에서 다음에 읽을 위치다.
        byte[] scratch = new byte[SavedStateFormat.ScratchBytes]; using IRawBaseFileDevice reader = devices();
        ClientLocalStateGlobals local = surface.Clock.LocalState; ClientGameplayGlobals game = surface.Gameplay;
        // 조회 목적의 출력은 이 호출에서만 쓰고 버린다. 안내 단계가 현재 Fort 통계를 덮어쓰면 통계가 0이 된다(NB30).
        UIntBox owner = new() { Value = uint.MaxValue }, subscriber = new(), geysers = new(), sourceType = new(), ticks = new();
        byte[] players = inspect ? new byte[9 * 180] : [], previous = inspect ? new byte[256] : [];
        return RawSavedState.ReadSavedState(scratch, new()
        {
            Owner = () => inspect ? owner : local.RestoreOwner, Subscriber = () => inspect ? subscriber : local.RestoreSubscriber,
            PreviousHandle = () => inspect ? previous : local.PreviousHandle, Players = () => inspect ? players : game.PlayerRecords.Records,
            Tail = [() => inspect ? geysers : game.GameAux.SavedGeyserCountBox, () => inspect ? sourceType : local.SourceType,
                () => inspect ? ticks : local.GameTicks],
        }, new()
        {
            Path = () => FileNames.GetBytes(path + '\0'),
            Exists = name =>
            {
                bool exists = image is not null;
                if (!exists) try { _ = File.GetAttributes(FileNames.GetString(RawBytes(name))); exists = true; }
                catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException) { exists = false; }
                if (exists) { if (allocationBytes is null) ClientAllocationBytes.ReadCurrent(scratch); else allocationBytes(scratch); }
                return exists ? 1 : 0;
            },
            Open = (name, _, mode, create) => { if (image is not null) return 1; RawBaseFileEnvironment.OpenByPolicy(files, reader.State, RawBytes(name + '\0'), mode, create, reader.IO); return 1; },
            ReadDirect = (token, destination, offset) =>
            {
                if (image is not null)
                {
                    int count = Math.Min(destination.Length, image.Length - imageAt);
                    image.AsSpan(imageAt, count).CopyTo(destination); imageAt += count;
                    return;
                }
                if (token != 1 || reader.State.File == 0) throw new InvalidOperationException("저장상태 reader의 실제 File 대여 없음");
                byte[] encryptedScratch = reader.State.Key == 0 ? [] : new byte[4096];
                if (encryptedScratch.Length != 0) ClientAllocationBytes.ReadCurrent(encryptedScratch);
                RawBaseFileIO.ReadBaseFileSpan(reader.State, destination, unchecked((int)offset), reader.IO, encryptedScratch);
            },
            Close = (token, _) => { if (token != 1) throw new InvalidOperationException("저장상태 reader File 반납 식별자 오류"); if (image is null) RawBaseFileIO.DestructBaseFile(reader.State, reader.IO); },
            Pending = name => { if (!inspect) FortSelection.SetPendingFortName(fort.PendingMemory.Span, RawBytes(name + '\0'), pendingAssertion); },
            InitializeCore = core => RawPlayerCoreRecords.InitializePlayerCore(core),
            Metadata = (player, member, core) => { if (!inspect) game.CoreData.StoreMetadata(player, member, core); },
        });
    }
}
