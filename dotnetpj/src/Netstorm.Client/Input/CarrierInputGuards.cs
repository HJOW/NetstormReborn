// 운반체 입력의 내용물 범위·희생 시기·이동 난수·이동 음향 이름 판정을 같은 원문 순서에 연결한다.
namespace Netstorm.Client.Input;

// 원문 MakeCarrierInput의 갈고리 가운데 세션 장치 없이 판정하는 부분을 모은다.
public static class CarrierInputGuards
{
    /// <summary>원문 priests 이동 음향 이름표다.</summary>
    /// <remarks>사용법은 이동 확인 음향 때 조회한다. 실제 531690 표이며 파일 번호를 연속이라고 가정하지 않는다. cpppj client/RawCampaignCarrierInput.inc와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static readonly string[] PriestMoveSounds = ["priestMove1.wav", "priestMove3.wav"];

    /// <summary>원문 golems 이동 음향 이름표다.</summary>
    /// <remarks>사용법은 이동 확인 음향 때 조회한다. 실제 53169c 표이며 파일 번호를 연속이라고 가정하지 않는다. cpppj client/RawCampaignCarrierInput.inc와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static readonly string[] GolemMoveSounds = ["golemMove1.wav", "golemMove2.wav", "golemMove4.wav", "golemMove5.wav"];

    /// <summary>원문 Cast/Drop 내용물 WORD 범위다.</summary>
    /// <remarks>사용법은 하역 분배 때 검사한다. 넘으면 원문처럼 거부한다. cpppj client/RawCampaignCarrierInput.inc와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public const uint MaxDropContent = 65535u;

    /// <summary>원문 내용물 WORD 범위 검사다.</summary>
    /// <param name="content">검사할 내용물 값이다.</param>
    /// <remarks>사용법은 하역 요청 전에 호출한다. 넘으면 실제 전송을 실행하지 않는다. cpppj client/RawCampaignCarrierInput.inc와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static void CheckDropContent(uint content)
    {
        if (content > MaxDropContent) throw new ArgumentOutOfRangeException(nameof(content), "운반체 내용물 WORD 범위");
    }

    /// <summary>원문 조기 희생 제한시간 부모 판정이다.</summary>
    /// <param name="missionPost">현재 임무 게시 여부다.</param>
    /// <param name="wallSeconds">현재 벽시계다. 대전에서만 읽는다.</param>
    /// <param name="captureEnd">희생을 허용하기 시작하는 벽시각(005c8618)이다. 대전에서만 읽는다.</param>
    /// <returns>대전이고 기한 전이면 참이다.</returns>
    /// <remarks>사용법은 희생 분배 때 읽는다. 원문 00447a50과 같다. 2026-12-07 H-1f3a3c에서 미션 갈래만 추가했고 2026-12-25 DN 2.460에서 대전 기한을 넣었다.</remarks>
    public static bool ResolveEarlySacrifice(bool missionPost, Func<double> wallSeconds, Func<double> captureEnd)
    {
        ArgumentNullException.ThrowIfNull(wallSeconds); ArgumentNullException.ThrowIfNull(captureEnd);
        return !missionPost && wallSeconds() < captureEnd();
    }

    /// <summary>원문 희생 메뉴 표시 여부다.</summary>
    /// <param name="missionPost">현재 임무 게시 여부다.</param>
    /// <returns>보여주면 참이다.</returns>
    /// <remarks>사용법은 희생 분배 때 읽는다. 의식 이동 요청은 앞선 Commit에서 그대로 보내므로 여기서 보내지 않는다. cpppj client/RawCampaignCarrierInput.inc와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static bool ShouldShowSacrifice(bool missionPost) => !missionPost;

    /// <summary>원문 이동 음향 정수 난수다.</summary>
    /// <param name="low">포함 하한이다.</param>
    /// <param name="high">제외 상한이다.</param>
    /// <param name="next">현재 게임 난수이며 구간 폭을 받아 다음 값을 돌려준다.</param>
    /// <returns>구간 안의 값이다.</returns>
    /// <remarks>사용법은 이동 확인 음향 때 호출한다. 구간이 비었으면 원문처럼 거부한다. cpppj client/RawCampaignCarrierInput.inc와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static int NextCarrierRandom(int low, int high, Func<uint, uint> next)
    {
        ArgumentNullException.ThrowIfNull(next);
        if (high <= low) throw new ArgumentOutOfRangeException(nameof(high), "이동 음향 정수 난수 구간");
        return low + (int)next(unchecked((uint)(high - low)));
    }

    /// <summary>원문 이동 음향 이름 조회다.</summary>
    /// <param name="priest">사제이면 참이다.</param>
    /// <param name="index">인접 DWORD 직접 인덱스다.</param>
    /// <returns>실제 파일 이름이다.</returns>
    /// <remarks>사용법은 이동 확인 음향 때 호출한다. 자연 -1 선택은 원문처럼 0..1/0..3이다. cpppj client/RawCampaignCarrierInput.inc와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static string MoveSoundName(bool priest, uint index)
    {
        string[] table = priest ? PriestMoveSounds : GolemMoveSounds;
        if (index >= (uint)table.Length) throw new ArgumentOutOfRangeException(nameof(index), "원문 음향 이름 표 밖 인접 DWORD 직접 인덱스");
        return table[(int)index];
    }
}
