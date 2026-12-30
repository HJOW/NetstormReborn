// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 OptionsDiskWriter 형식이 있다.
namespace Netstorm.Client.Host;

/// <summary>설정 파일을 디스크에 쓴다. 다른 프로그램이 파일을 메모리에 올려 두고 있으면 새 파일로 바꿔 끼운다.</summary>
/// <remarks>근거: cpppj ClientOptionsDisk.cpp의 WriteClientOptionsDisk다. 2026-12-25 DN 2.471(DN-PMAP-5-06)에서 추가했다.</remarks>
public static class OptionsDiskWriter
{
    /// <summary>Windows의 "사용자가 매핑한 구역이 열려 있는 파일" 오류(1224)다.</summary>
    private const int UserMappedFileResult = unchecked((int)0x800704c8);

    /// <summary>교체는 끝났지만 아직 지우지 못한 임시 폴더다. 다음 저장 때 다시 지운다.</summary>
    private static readonly List<string> _pending = [];

    /// <summary>임시 폴더 이름이 겹치지 않게 하는 번호다.</summary>
    private static int _serial;

    /// <summary>바이트 전체를 저장한다.</summary>
    /// <param name="path">설정 파일 경로다.</param><param name="bytes">저장할 바이트다.</param>
    /// <param name="write">일반 쓰기다. 시험에서만 바꾼다.</param>
    /// <remarks>사용법: 설정 저장에서 File.WriteAllBytes 대신 부른다. 매핑 오류가 아닌 실패는 기록하고 예외를 그대로 낸다.</remarks>
    public static void Write(string path, byte[] bytes, Action<string, byte[]>? write = null)
    {
        ArgumentNullException.ThrowIfNull(path); ArgumentNullException.ThrowIfNull(bytes);
        CollectPending();
        try { (write ?? File.WriteAllBytes)(path, bytes); }
        catch (IOException error) when (error.HResult == UserMappedFileResult) { Replace(path, bytes); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine($"SaveOptions fopen failed: path=\"{path}\" result=0x{error.HResult:x8}");
            throw;
        }
    }

    /// <summary>같은 폴더에 새 파일을 끝까지 쓴 뒤 원래 파일과 바꾼다. 실패하면 두 파일을 남겨 복구할 수 있게 한다.</summary>
    /// <param name="path">설정 파일 경로다.</param><param name="bytes">저장할 바이트다.</param>
    private static void Replace(string path, byte[] bytes)
    {
        string full = Path.GetFullPath(path);
        string directory = $"{full}.save-{Environment.ProcessId}-{Interlocked.Increment(ref _serial)}";
        Directory.CreateDirectory(directory);
        string next = Path.Combine(directory, "next.cfg"), previous = Path.Combine(directory, "previous.cfg");
        using (var stream = new FileStream(next, FileMode.CreateNew, FileAccess.Write))
        {
            stream.Write(bytes);
            stream.Flush(true);
        }

        File.Replace(next, full, previous);
        if (!TryRemove(directory)) _pending.Add(directory);
    }

    /// <summary>앞선 교체에서 남은 임시 폴더를 지운다.</summary>
    private static void CollectPending() => _pending.RemoveAll(TryRemove);

    /// <summary>임시 폴더를 지운다. 옛 파일이 아직 매핑돼 있으면 실패할 수 있다.</summary>
    /// <param name="directory">지울 폴더다.</param><returns>지웠거나 이미 없으면 참이다.</returns>
    private static bool TryRemove(string directory)
    {
        try { if (Directory.Exists(directory)) Directory.Delete(directory, true); return true; }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { return false; }
    }
}
