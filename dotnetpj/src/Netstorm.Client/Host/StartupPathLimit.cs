using System.Text;

// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 StartupPathLimit 형식이 있다.
namespace Netstorm.Client.Host;

/// <summary>
/// 게임 폴더와 사용자 폴더의 경로가 원문 파일 이름 버퍼(256바이트)에 들어가는지 시작할 때 확인한다.
/// 사용법: 창을 만들기 전에 <see cref="Describe"/>를 부르고 값이 있으면 그 글로 안내한 뒤 끝낸다.
/// </summary>
/// <remarks>
/// 2026-12-25 DN 2.465에서 추가했다. 한글은 한 글자가 3바이트라 80자쯤 되는 폴더에서도 넘칠 수 있고, 전에는 자료를 읽다가
/// 알아보기 어려운 내부 오류로 끝났다. cpppj도 그런 경로에서는 실행되지 않는다.
/// </remarks>
public static class StartupPathLimit
{
    /// <summary>자료 폴더 경로의 최대 UTF-8 바이트 수다. 가장 긴 자료 이름(35바이트)과 구분자·끝 0을 뺀 값이다.</summary>
    public const int DataBytes = 215;
    /// <summary>사용자 폴더 경로의 최대 UTF-8 바이트 수다. <c>CustomMaps\D\</c>와 맵 이름이 들어갈 자리를 뺀 값이다.</summary>
    public const int UserBytes = 200;

    /// <summary>너무 긴 경로가 있으면 플레이어에게 보일 안내를 만든다.</summary>
    /// <param name="data">게임 자료 폴더의 전체 경로. 없으면 null이다.</param>
    /// <param name="user">사용자 폴더의 전체 경로. 정하지 못했으면 null이다.</param>
    /// <returns>한국어와 영어 안내. 두 경로가 모두 맞으면 null이다.</returns>
    public static string? Describe(string? data, string? user)
    {
        if (data != null && Encoding.UTF8.GetByteCount(data) > DataBytes)
            return "게임 폴더의 경로가 너무 깁니다. 더 짧은 폴더로 옮긴 뒤 실행하세요.\nThe game folder path is too long. Move the game to a shorter folder, then run it again.\n" + data;
        if (user != null && Encoding.UTF8.GetByteCount(user) > UserBytes)
            return "저장 폴더의 경로가 너무 길어 게임을 시작할 수 없습니다.\nThe save folder path is too long to start the game.\n" + user;
        return null;
    }
}
