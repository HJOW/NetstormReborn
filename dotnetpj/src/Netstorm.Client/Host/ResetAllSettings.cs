// 15차 Reset All의 사용자 설정·진행 파일 초기화다. 설치 자료·커스텀 맵·로그는 건드리지 않는다.
namespace Netstorm.Client.Host;

/// <summary>확인된 설정 초기화가 사용자 Saves의 명시 파일만 바꾸는 디스크 경계다.</summary>
/// <remarks>
/// 사용법: 확인 창의 초기화 단추를 누른 뒤 <see cref="Apply"/>를 한 번 부르고 게임을 종료한다.
/// <c>options.cfg</c>는 지우지 않고 빈 파일로 남겨 설치 <c>d/options.cfg</c>의 진행이 다시 들어오지 않게 한다.
/// 근거: cpppj client/ResetAllSettings.cpp(CP1325, AGENTS.md 15차). 2026-12-19 2.289에서 추가했다.
/// </remarks>
public static class ResetAllSettings
{
    /// <summary>초기화 때 빈 파일로 남기는 설정 파일 이름이다.</summary>
    public const string OptionsFileName = "options.cfg";

    /// <summary>초기화 뒤 저장 파일에 이어 남기는 표식 키다. 있으면 설치 options.cfg를 다시 섞지 않는다. cpppj는 모르는 키로 무시한다.</summary>
    public const string MarkerKey = "resetAllApplied";

    /// <summary>초기화 때 삭제하는 사용자 파일 이름이다. 저장 상태·옛 화면 표식·서버 목록 캐시다.</summary>
    public static readonly string[] DiscardedFileNames = ["!state.dat", "!state.dat.lan", "!state.dat.lan.next", "!state.dat.lan.prev", "fullscreenStateFile.dat", "!rootservers.dat"];

    /// <summary>모든 대상 경로를 먼저 확인한 뒤 설정 파일을 비우고 명시 파일만 삭제한다.</summary>
    /// <param name="savesDirectory">사용자 Saves 폴더의 절대 경로다.</param>
    /// <exception cref="IOException">대상 경로가 디렉터리·링크이거나 쓰기·삭제에 실패했다. 폴더 전체는 지우지 않는다.</exception>
    public static void Apply(string savesDirectory)
    {
        ArgumentException.ThrowIfNullOrEmpty(savesDirectory);
        var targets = new List<string> { Path.Combine(savesDirectory, OptionsFileName) };
        // 삭제 대상도 쓰기 전에 함께 검사하도록 목록에 더한다.
        foreach (string name in DiscardedFileNames) targets.Add(Path.Combine(savesDirectory, name));
        RequirePlainDirectory(savesDirectory);
        // 하나라도 디렉터리나 링크면 아무것도 바꾸지 않는다.
        foreach (string path in targets) RequirePlainFileOrMissing(path);
        Directory.CreateDirectory(savesDirectory);
        File.WriteAllBytes(targets[0], []);
        // 명시한 일반 파일만 지우며 다른 Saves 파일과 하위 폴더는 열거하지 않는다.
        for (int index = 1; index < targets.Count; index++) File.Delete(targets[index]);
    }

    /// <summary>존재하는 폴더는 링크가 아닌 디렉터리여야 한다.</summary>
    /// <param name="path">검사할 폴더다.</param>
    private static void RequirePlainDirectory(string path)
    {
        var info = new DirectoryInfo(path);
        if (File.Exists(path) || (info.Exists && info.LinkTarget is not null))
            throw new IOException("설정 초기화 폴더 종류가 올바르지 않습니다: " + path);
    }

    /// <summary>존재하는 대상은 링크·디렉터리가 아닌 일반 파일이어야 한다.</summary>
    /// <param name="path">검사할 파일이다.</param>
    private static void RequirePlainFileOrMissing(string path)
    {
        var info = new FileInfo(path);
        if (Directory.Exists(path) || info.LinkTarget is not null)
            throw new IOException("설정 초기화 파일 종류가 올바르지 않습니다: " + path);
    }
}
