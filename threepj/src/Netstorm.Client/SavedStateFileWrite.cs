using System.Text;
using Netstorm.Assets;
using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 현재 Session 저장 본체를 사용자 경로의 실제 동기 파일 장치에 연결한다.
namespace Netstorm.Client;

/// <summary>전투 저장 파일을 여닫는 앞뒤에서 부르는 관문이다.</summary>
/// <remarks>2026-12-25 DN 2.458(MOD-5b4)에서 추가했다. 구현은 <see cref="LanRecoverySession"/>이다.</remarks>
public interface ISavedStateWriteGuard
{
    /// <summary>파일을 열기 직전에 부른다.</summary>
    /// <param name="path">쓸 파일의 절대 경로다.</param>
    /// <returns>거짓이면 파일을 열지 않고 이전 저장을 그대로 둔다.</returns>
    bool BeforeOpen(string path);
    /// <summary>파일을 닫은 뒤 부른다.</summary>
    /// <param name="completed">원문 저장 본체가 예외 없이 끝났는지다.</param>
    void Finished(bool completed);
}

/// <summary>같은 현재 Fort·SP·복구 슬롯을 실제 파일에 기록한다.</summary>
public static class SavedStateFileWrite
{
    /// <summary>원문 관문·진단 뒤에만 사용자 파일을 열고 모든 실패 경로에서 장치를 반납한다.</summary>
    /// <param name="session">현재 월드와 복구 전역을 빌리는 세션이다.</param>
    /// <param name="fort">같은 현재 Fort 이름 소유자다.</param>
    /// <param name="files">원본 BaseFile 경로 정책이다.</param>
    /// <param name="path">실제 사용자 저장 파일의 절대 경로다.</param>
    /// <param name="devices">실제 파일 장치 생성기다.</param>
    /// <param name="wallSeconds">현재 벽시각 장치다.</param>
    /// <param name="assertion">원문 진단을 보고하는 장치다.</param>
    public static void Write(HostSession session, ClientFortGlobals fort, GameFileSystem files, string path,
        Func<IRawBaseFileDevice> devices, Func<double> wallSeconds, Action<string, uint> assertion)
    {
        ArgumentNullException.ThrowIfNull(session); ArgumentNullException.ThrowIfNull(fort); ArgumentNullException.ThrowIfNull(files);
        ArgumentNullException.ThrowIfNull(path); ArgumentNullException.ThrowIfNull(devices); ArgumentNullException.ThrowIfNull(wallSeconds); ArgumentNullException.ThrowIfNull(assertion);
        WriteSelectedPath(session, fort, files, () => path, devices, wallSeconds, assertion);
    }

    /// <summary>복구 파일을 지금 게시해도 되는지 판정한다. 전투가 아니면 미루고, 일반 전투 로그인을 쓰는 통신 전투는 시작 완료 뒤에만 허용한다.</summary>
    /// <param name="battle">전투 모드인지 여부다. 메타맵은 거짓이다.</param>
    /// <param name="networkLogin">일반 전투 로그인을 쓰는지 여부다. 단일 미션은 거짓이다(DN의 미션 로그인 타이머는 아직 완료까지 돌지 않는다, SL-9-01).</param>
    /// <param name="ready">이 Session의 시작 완료 여부다.</param>
    /// <returns>파일을 열어도 되면 참이다.</returns>
    /// <remarks>cpppj RawCampaignSession.cpp WriteReconnect(1526)를 따른다. 2026-12-22 2.378에서 추가했다.</remarks>
    public static bool CheckpointAllowed(bool battle, bool networkLogin, bool ready) => battle && (!networkLogin || ready);

    /// <summary>관문이 파일 열기를 막았음을 저장 본체 밖으로 알리는 신호다.</summary>
    private sealed class GuardCancelled : Exception;

    /// <summary>원문 저장 관문을 지나 실제 Open을 요청한 자리에서만 현재 사용자 경로와 파일명 고리를 선택한다.</summary>
    /// <param name="guard">여닫는 앞뒤의 관문이다. 없으면 바로 저장한다(2026-12-25 DN 2.458).</param>
    public static void WriteSelectedPath(HostSession session, ClientFortGlobals fort, GameFileSystem files, Func<string> selectPath,
        Func<IRawBaseFileDevice> devices, Func<double> wallSeconds, Action<string, uint> assertion, ISavedStateWriteGuard? guard = null)
    {
        ArgumentNullException.ThrowIfNull(session); ArgumentNullException.ThrowIfNull(fort); ArgumentNullException.ThrowIfNull(files);
        ArgumentNullException.ThrowIfNull(selectPath); ArgumentNullException.ThrowIfNull(devices); ArgumentNullException.ThrowIfNull(wallSeconds); ArgumentNullException.ThrowIfNull(assertion);
        IRawBaseFileDevice? writer = null;
        bool completed = false;
        try
        {
            var hooks = new SavedStateWriteHooks
            {
                CurrentFort = () => fort.CurrentBuffer, WallSeconds = wallSeconds, Assertion = assertion,
                Open = (mode, create) =>
                {
                    if (writer is not null) throw new InvalidOperationException("저장 상태 파일 중복 열기");
                    string path = selectPath();
                    if (!Path.IsPathFullyQualified(path)) throw new ArgumentException("저장 상태의 사용자 절대 경로가 필요합니다", nameof(path));
                    byte[] name = new UTF8Encoding(false, true).GetBytes(path + '\0');
                    Directory.CreateDirectory(Path.GetDirectoryName(path) ?? throw new ArgumentException("저장 상태 부모 경로 없음", nameof(path)));
                    if (guard is not null && !guard.BeforeOpen(path)) throw new GuardCancelled();
                    writer = devices() ?? throw new InvalidOperationException("저장 상태 실제 파일 장치 없음");
                    RawBaseFileEnvironment.OpenByPolicy(files, writer.State, name, mode, create, writer.IO);
                },
                Write = (bytes, offset) => { var current = writer ?? throw new InvalidOperationException("저장 상태 파일 미개방"); RawBaseFileIO.WriteBaseFile(current.State, bytes, offset, current.IO); },
                Close = () => { var current = writer ?? throw new InvalidOperationException("저장 상태 파일 미개방"); writer = null; current.Dispose(); },
            };
            session.WriteCurrentSavedState(hooks);
            completed = true;
        }
        catch (GuardCancelled) { } // 이전 저장을 그대로 둔다. 원인은 관문이 기록한다.
        finally { writer?.Dispose(); guard?.Finished(completed); }
    }
}
