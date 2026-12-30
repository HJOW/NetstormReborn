using Netstorm.Client.Input;
using Netstorm.Core.Original;

// 게임 클라이언트(세션·메뉴·대전)의 네임스페이스다. 이 파일에는 RawIntroMenu 형식이 있다.
namespace Netstorm.Client;

// 원본 Intro 존재 감지와 PlayIntro 일반 입력을 실제 Native 영상 상태에 연결한다.
public static class RawIntroMenu
{
    /// <summary>00543248의 PlayIntro→00542a54 초기 명령 DWORD다.</summary>
    public const uint PlayIntroCommand = 0x020000d8u;

    /// <summary>다음 Poll 요청 블록이 수용하는 바이트 수다. next[35] 쓰기에 쓴다.</summary>
    private const int NextBlockSize = 0x90;
    /// <summary>0쓰기→현재 introMovie→비어 있지 않으면 존재 조회→비영이면 1쓰기다.</summary>
    /// <param name="available">현재 Intro 표시값이다.</param>
    /// <param name="path">현재 introMovie 경로를 읽는 장치다.</param>
    /// <param name="probe">파일 존재를 조회하는 장치다. 비영이면 존재한다.</param>
    /// <returns>같은 표시값이다.</returns>
    /// <remarks>2026-11-26 1.052에서 SL-2a intro 감지용으로 추가했다. 근거: cpppj IntroMenu.cpp의 DetectIntroMovie(00435de0)다. 영상 파일이나 창은 열지 않고 존재 장치만 빌린다.</remarks>
    public static uint DetectIntroMovie(UIntBox available, Func<string> path, Func<string, uint> probe)
    {
        ArgumentNullException.ThrowIfNull(available); ArgumentNullException.ThrowIfNull(path); ArgumentNullException.ThrowIfNull(probe);
        available.Value = 0;
        string name = path();
        int nul = name.IndexOf('\0');
        if (nul >= 0) name = name.Substring(0, nul);
        if (name.Length == 0) return available.Value;
        if (probe(name) != 0) available.Value = 1;
        return available.Value;
    }

    /// <summary>CD 인트로 파일 이름의 공통 뒷부분이다. 앞부분이 언어 이름이다.</summary>
    private const string MovieSuffix = "intro2x.smk";
    /// <summary>현재 언어의 영상이 없으면 같은 폴더의 영어 영상 경로를, 그 밖에는 받은 경로를 그대로 돌려준다.</summary>
    /// <param name="path">현재 introMovie 경로다.</param>
    /// <param name="exists">파일 존재를 조회하는 장치다. 바꿀 대상인 언어일 때만 부른다.</param>
    /// <returns>실제로 감지하고 재생할 경로다.</returns>
    /// <remarks>영어·독일어와 다른 이름의 사용자 지정 영상은 바꾸지 않는다. 2026-12-26 2.480에서 추가했다(사용자 결정 D14, cpppj CP1584의 ResolveIntroMovie). 원본 CD에는 영어·독일어 영상만 있다.</remarks>
    public static string ResolveIntroMovie(string path, Func<string, bool> exists)
    {
        ArgumentNullException.ThrowIfNull(path); ArgumentNullException.ThrowIfNull(exists);
        int nul = path.IndexOf('\0');
        string actual = nul >= 0 ? path[..nul] : path;
        int start = actual.LastIndexOfAny(['\\', '/']) + 1;
        string name = actual[start..].ToLowerInvariant();
        if (name.Length <= MovieSuffix.Length || !name.EndsWith(MovieSuffix, StringComparison.Ordinal)) return path;
        if (name[..^MovieSuffix.Length] is "english" or "german" || exists(actual)) return path;
        string english = actual[..start] + "englishintro2x.smk";
        return exists(english) ? english : path;
    }

    /// <summary>일반 입력의 현재 두 인자는 원문처럼 사용하지 않는다. release는 소비만 하고 나머지는 next[0]=39·next[35]=1을 쓴다.</summary>
    /// <param name="input">소비할 입력 사건이다.</param>
    /// <param name="state">같은 실제 로컬 상태 저장소다.</param>
    /// <returns>PlayIntro 명령이면 참이다.</returns>
    /// <remarks>2026-11-26 1.053에서 SL-2b PlayIntro 분배용으로 추가했다. 근거: cpppj IntroMenu.cpp의 DispatchPlayIntroInput이다. 버튼 노출·State39·영상 재생은 여기서 처리하지 않는다.</remarks>
    public static bool DispatchPlayIntroInput(InputEvent input, LocalMissionStateStorage state)
    {
        ArgumentNullException.ThrowIfNull(state);
        if ((input.Code & 0x03ffffffu) != PlayIntroCommand) return false;
        if ((input.Code & InputCode.Release) == 0)
        {
            if (state.Next.Length < NextBlockSize) throw new ArgumentOutOfRangeException(nameof(state), "PlayIntro 다음 블록 0x90 누락");
            System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span, 39);
            System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span.Slice(35 * 4), 1);
        }
        return true;
    }
}
