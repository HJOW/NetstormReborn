using System.Runtime.CompilerServices;
using Netstorm.Client.Host;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 TestUserDataDefaults 형식이 있다.
namespace Netstorm.Client.Tests;

// 시험 전체가 실제 사용자 폴더를 쓰지 않도록 기본값을 강제한다. 2026-12-16 DN-ISO-1b에서 추가했다.
internal static class TestUserDataDefaults
{
    /// <summary>시험 격리용 임시 사용자 루트의 상위 폴더다.</summary>
    private static readonly string FallbackParent = Path.Combine(Path.GetTempPath(), "NetstormIsolatedTestUser");

    /// <summary>시험 격리용 임시 사용자 루트다. 실제 사용자 폴더를 대신한다.</summary>
    internal static string FallbackRoot { get; } = Path.Combine(FallbackParent, "fallback");

    /// <summary>검사 실행 전에 실제 사용자 폴더 대신 임시 폴더를 쓰게 한다. 이미 격리된 검사는 덮지 않는다.</summary>
    /// <remarks>2026-12-16 DN-ISO-1b에서 추가했다. 격리를 잊은 검사가 실제 Saves에 !state.dat를 만드는 것을 막기 위한 것이며 병렬 검사는 이 값을 읽지 않는다.</remarks>
    [ModuleInitializer]
    internal static void EnsureIsolatedUserData()
    {
        // 이미 격리된 검사는 그대로 둔다.
        string? current = Environment.GetEnvironmentVariable(UserDataRoot.OverrideVariable);
        if (!string.IsNullOrEmpty(current))
        {
            return;
        }

        // 시험 프로세스 전체의 기본값을 임시 폴더로 고정한다.
        Directory.CreateDirectory(FallbackRoot);
        Environment.SetEnvironmentVariable(UserDataRoot.OverrideVariable, FallbackRoot);
    }
}
