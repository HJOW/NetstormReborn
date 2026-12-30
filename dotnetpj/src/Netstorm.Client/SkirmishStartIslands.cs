// 게임 클라이언트(세션·메뉴·대전)의 네임스페이스다. 이 파일에는 SkirmishStartIslands 형식이 있다.
namespace Netstorm.Client;

/// <summary>스커미시 시작 섬 후보 표다. cpppj client/SkirmishStartIslands.inc에서 만든 자동 생성 자료다.</summary>
/// <remarks>사제 1명만 있는 단일 소유자 영역 가운데 3×3 이하 패턴이며 원본 d/*.fort를 그대로 쓴다. 2026-12-19 2.318에서 추가했다.
/// 2026-12-19 2.320에서 sh3_n_2 4번과 tnron51 4번을 뺐다. 두 영역은 전투 섬으로 만들면 사제가 지면 밖(다리를 싣지 않는 자리)에
/// 놓여 움직이지 못한다(22개 전수 검사).</remarks>
public static class SkirmishStartIslands
{
    /// <summary>fort 이름(확장자 없음)과 그 안의 영역 번호다.</summary>
    public static readonly (string Fort, int Territory)[] Pool =
    [
        ("FWOS9", 3),
        ("Imp1", 0),
        ("Imp1", 1),
        ("Imp1", 2),
        ("Imp1", 4),
        ("Imp1", 5),
        ("Imp1", 6),
        ("Imp1", 7),
        ("Imp3", 5),
        ("LCA", 0),
        ("LCA", 1),
        ("Razorianwar6", 5),
        ("Thundere", 1),
        ("Thundere", 2),
        ("TpVpath", 0),
        ("school5", 0),
        ("school5", 1),
        ("school5", 2),
        ("sw_m2", 2),
        ("tnron42", 5),
    ];
}
