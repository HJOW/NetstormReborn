using Netstorm.Assets;
using Netstorm.Client.Host;

namespace Netstorm.Client.Tests; // 외부 번들 도움말의 파일 우선순위를 검사한다.

/// <summary>실제 VFS와 별도 배포 파일의 공식 도움말 경계를 검증한다.</summary>
public sealed class QuickHelpLocalizedFileTests
{
    /// <summary>정확한 게임 파일이 없을 때만 언어 번들을 읽고 사용자 파일을 우선한다.</summary>
    [Fact]
    public void ExactGameFilePrecedesOnlyMatchingOfficialBundle()
    {
        string root = Path.Combine(Path.GetTempPath(), "netstorm-help-" + Guid.NewGuid().ToString("N"));
        try
        {
            string data = Path.Combine(root, "data"), bundle = Path.Combine(root, "bundle");
            Directory.CreateDirectory(Path.Combine(data, "d")); Directory.CreateDirectory(Path.Combine(bundle, "lang", "korean", "d"));
            File.WriteAllBytes(Path.Combine(bundle, "lang", "korean", "d", "help.korean"), [1, 2, 3]);
            var files = new GameFileSystem(data, []);
            Assert.Equal(new byte[] { 1, 2, 3 }, QuickHelpLocalizedFile.Read(files, @"d\help.korean", bundle));
            Assert.Null(QuickHelpLocalizedFile.Read(files, "d/other.korean", bundle));
            Assert.Null(QuickHelpLocalizedFile.Read(files, "d/../help.korean", bundle));
            Assert.Null(QuickHelpLocalizedFile.Read(files, "d/help.japanese", bundle));
            File.WriteAllBytes(Path.Combine(data, "d", "help.korean"), [8, 9]);
            Assert.Equal(new byte[] { 8, 9 }, QuickHelpLocalizedFile.Read(files, "d/help.korean", bundle));
        }
        finally
        {
            string temporary = Path.TrimEndingDirectorySeparator(Path.GetFullPath(Path.GetTempPath())) + Path.DirectorySeparatorChar;
            if (!Path.GetFullPath(root).StartsWith(temporary, StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("도움말 검사 임시 경로 범위 오류");
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }
}
