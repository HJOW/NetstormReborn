using System.Text;
using Netstorm.Assets;
using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 현재 Session 저장 본체를 사용자 경로의 실제 동기 파일 장치에 연결한다.
namespace Netstorm.Client;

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

    /// <summary>원문 저장 관문을 지나 실제 Open을 요청한 자리에서만 현재 사용자 경로와 파일명 고리를 선택한다.</summary>
    public static void WriteSelectedPath(HostSession session, ClientFortGlobals fort, GameFileSystem files, Func<string> selectPath,
        Func<IRawBaseFileDevice> devices, Func<double> wallSeconds, Action<string, uint> assertion)
    {
        ArgumentNullException.ThrowIfNull(session); ArgumentNullException.ThrowIfNull(fort); ArgumentNullException.ThrowIfNull(files);
        ArgumentNullException.ThrowIfNull(selectPath); ArgumentNullException.ThrowIfNull(devices); ArgumentNullException.ThrowIfNull(wallSeconds); ArgumentNullException.ThrowIfNull(assertion);
        IRawBaseFileDevice? writer = null;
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
                    writer = devices() ?? throw new InvalidOperationException("저장 상태 실제 파일 장치 없음");
                    RawBaseFileEnvironment.OpenByPolicy(files, writer.State, name, mode, create, writer.IO);
                },
                Write = (bytes, offset) => { var current = writer ?? throw new InvalidOperationException("저장 상태 파일 미개방"); RawBaseFileIO.WriteBaseFile(current.State, bytes, offset, current.IO); },
                Close = () => { var current = writer ?? throw new InvalidOperationException("저장 상태 파일 미개방"); writer = null; current.Dispose(); },
            };
            session.WriteCurrentSavedState(hooks);
        }
        finally { writer?.Dispose(); }
    }
}
