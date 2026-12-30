using Netstorm.Client.Host;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 UserDataIsolationTests 형식이 있다.
namespace Netstorm.Client.Tests;

// 시험 격리가 실제 사용자 폴더 쓰기를 막는지 고정한다. 2026-12-16 DN-ISO-1b에서 추가했다.
[Collection("ErrorLogSerial")]
public sealed class UserDataIsolationTests
{
    /// <summary>시험 실행 중에는 사용자 데이터 재정의가 비어 있지 않다. 실제 폴더로 떨어지지 않음을 보장한다.</summary>
    [Fact]
    public void TestProcessDefaultsToIsolatedUserRoot()
    {
        // 시험 기본값 강제(ModuleInitializer) 또는 검사별 격리로 실제 폴더를 쓰지 않는다.
        string? overridePath = Environment.GetEnvironmentVariable(UserDataRoot.OverrideVariable);
        Assert.False(string.IsNullOrEmpty(overridePath));
        string resolved = UserDataRoot.Resolve().Root;
        Assert.Equal(Path.GetFullPath(overridePath!), resolved);
    }

    /// <summary>격리 임시 루트는 실제 사용자 폴더 아래에 있지 않다. 격리된 저장 경로를 확인한다.</summary>
    [Fact]
    public void IsolatedSavedStateStaysUnderTemp()
    {
        using var temp = new EditorTempRoot(isolateUserData: true);
        string isolated = Environment.GetEnvironmentVariable(UserDataRoot.OverrideVariable)!;
        Assert.Equal(Path.Combine(temp.Root, "user"), Path.GetFullPath(isolated));
        string saved = UserDataRoot.Resolve().SavedStateFile();
        Assert.Equal(Path.Combine(Path.GetFullPath(isolated), UserDataRoot.SavesFolder, "!state.dat"), saved);
        // 실제 사용자 폴더의 같은 파일과 경로가 겹치지 않는다.
        string realRoot = ResolveRealUserRoot();
        Assert.NotEqual(Path.GetFullPath(realRoot), Path.GetFullPath(isolated));
    }

    /// <summary>격리가 끝나면 이전 값으로 되돌아간다. 다음 검사가 영향을 받지 않는다.</summary>
    [Fact]
    public void IsolationRestoresPreviousOverride()
    {
        string? before = Environment.GetEnvironmentVariable(UserDataRoot.OverrideVariable);
        using (var temp = new EditorTempRoot(isolateUserData: true))
        {
            Assert.NotEqual(before, Environment.GetEnvironmentVariable(UserDataRoot.OverrideVariable));
        }

        Assert.Equal(before, Environment.GetEnvironmentVariable(UserDataRoot.OverrideVariable));
    }

    /// <summary>환경 변수를 지웠을 때의 실제 사용자 루트를 계산한다. 파일을 만들지 않는다.</summary>
    /// <returns>실제 사용자 루트다.</returns>
    private static string ResolveRealUserRoot()
    {
        string? saved = Environment.GetEnvironmentVariable(UserDataRoot.OverrideVariable);
        Environment.SetEnvironmentVariable(UserDataRoot.OverrideVariable, null);
        try
        {
            return UserDataRoot.Resolve().Root;
        }
        finally
        {
            Environment.SetEnvironmentVariable(UserDataRoot.OverrideVariable, saved);
        }
    }
}
