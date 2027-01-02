// 20차 개선 AI: 기존 10.78 AI의 합법 배치·다리·사격 기능을 그대로 쓰면서 "어디로 전진하고 무엇을 노릴지"만 다시 판단하는 순수 전략 계산이다.
// 월드 스냅샷(AiImprovedWorld)을 입력으로 받고 세션·UI·난수·벽시각에 의존하지 않는다. 같은 입력이면 항상 같은 결과를 낸다.
// 사용법: 세션이 AI마다 AiImprovedPlan 하나를 두고, 주기마다 EvaluateAiImprovedPlan으로 거점·표적 메모를 갱신한 뒤
//         AdjustAiDropScore(배치 표적 점수 보정)·AllowAiRepeat(반복 배치 허용)·NoteAiBridgeProgress(다리 진척)·NoteAiDeployment(예정 화력)를 호출한다.
// 근거: cpppj o/AiImprovedStrategy.h/.cpp(CP-AI20)다. 함수 이름·순서·산술(double)·고정 방위표·번호 오름차순 순회·동점 규칙을 그대로 옮겼다.
// 삼각함수를 쓰지 않으며(방위는 고정 표), std::min/std::max/std::clamp/std::lower_bound는 같은 비교식의 도우미로 옮겼다.
// (2026-12-24 신규: AGENTS.md 20차 목표의 dotnetpj 이식. 기존 AI는 AiPolicy.Legacy1078로 한 비트도 바뀌지 않는다.)
using System.Globalization;
using System.Text;

// 원본 게임의 규칙과 상태를 옮긴 코드의 네임스페이스다. 이 파일에는 AiPolicy, AiPolicyQuery, AiTargetKind 등 형식이 있다.
namespace Netstorm.Core.Original;

/// <summary>AI 전략 판본이다. Legacy1078은 원본 10.78 전략 그대로이고 Improved20은 이 파일의 전략 계층을 더한다.</summary>
/// <remarks>2026-12-24 cpppj <c>o/AiImprovedStrategy.h</c>의 AiPolicy를 옮겼다.</remarks>
public enum AiPolicy : uint
{
    /// <summary>기존(원본) 전략이다. 보통 이하 난이도와 데모·편집·멀티플레이가 쓴다.</summary>
    Legacy1078 = 0,
    /// <summary>20차 개선 전략이다. 어려움/아주 어려움의 적 AI와 테스트 자동 플레이의 아군 AI가 쓴다.</summary>
    Improved20 = 1,
}

/// <summary>AI 하나의 전략 판본을 정할 때 필요한 사실들이다. 생성 직전에 세션이 채운다.</summary>
/// <remarks>2026-12-24 cpppj AiPolicyQuery를 옮겼다.</remarks>
public sealed class AiPolicyQuery
{
    /// <summary>데모(자동 시연)이면 참이다. 원본 시연을 보존하려고 항상 기존 전략을 쓴다.</summary>
    public bool Demo { get; set; }
    /// <summary>편집 모드(Test Battle 포함)이면 참이다.</summary>
    public bool Editor { get; set; }
    /// <summary>LAN/메타 멀티플레이이면 참이다. 양쪽 클라이언트의 결정성을 위해 기존 전략을 쓴다.</summary>
    public bool Multiplayer { get; set; }
    /// <summary>이 AI가 로컬 플레이어의 적이면 참이다(AiAllianceSide의 판정).</summary>
    public bool EnemyOfLocal { get; set; }
    /// <summary>이 AI의 유효 난이도다(옵션·스커미시·테스트 지정이 반영된 값).</summary>
    public AiDifficultyLevel Level { get; set; } = AiDifficultyLevel.Normal;
    /// <summary>테스트 자동 플레이(--test-ally-ai)가 켜져 있고 이 AI가 로컬 자신이거나 로컬의 동맹이면 참이다.</summary>
    public bool TestAlly { get; set; }
    /// <summary>테스트 비교용 명시 지정(--test-ally-policy/--test-enemy-policy)이다. 일반 실행에는 없다.</summary>
    public AiPolicy? Forced { get; set; }
}

/// <summary>표적의 전략적 종류다. TYPE의 flags2만으로 정하며 표시 이름·언어에 의존하지 않는다.</summary>
/// <remarks>2026-12-24 cpppj AiTargetKind를 옮겼다.</remarks>
public enum AiTargetKind : byte
{
    /// <summary>섬·다리·간헐천·수정·투사체처럼 공격 계획의 표적이 아닌 것이다.</summary>
    Ignored,
    /// <summary>일반 시설(새집 등)이다.</summary>
    Generic,
    /// <summary>사격 시설(아처·캐논·펜스)이다.</summary>
    Gun,
    /// <summary>방어벽(블로커)이다.</summary>
    Blocker,
    /// <summary>공급 시설(배터리)이다.</summary>
    Supply,
    /// <summary>워크샾·아웃포스트(생산 시설)다. 핵심 표적이다.</summary>
    Workshop,
    /// <summary>신전이다. 핵심 표적이다.</summary>
    Temple,
    /// <summary>사제다. 핵심 표적이다.</summary>
    Priest,
    /// <summary>제단이다. 자기 사제를 억류했을 때 구출 표적이 된다.</summary>
    Altar,
    /// <summary>걸어 다니거나 떠다니는 운반체다. 자기 사제를 싣고 있을 때 구출 표적이 된다.</summary>
    Carrier,
}

/// <summary>점유 지도 한 칸의 상태다(AiImprovedWorld.Cell의 반환값).</summary>
/// <remarks>2026-12-24 cpppj AiCell을 옮겼다.</remarks>
public enum AiCell : byte
{
    /// <summary>아무것도 없는 열린 하늘이다. 다리 끝을 둘 수 있다.</summary>
    Open,
    /// <summary>이 AI의 섬·다리·시설이 있는 칸이다. 다리 끝을 둘 수는 없지만 다리가 출발하거나 지나온 자리일 수 있다.</summary>
    Own,
    /// <summary>적·동맹·중립의 섬·다리·시설이 있거나 지도 밖인 칸이다. 다리가 지나갈 수 없다.</summary>
    Foreign,
}

/// <summary>스냅샷의 객체 하나다. 세션이 현재 풀에서 읽어 채우며 전략 계산은 이 값만 본다.</summary>
/// <remarks>2026-12-24 cpppj AiImprovedUnit을 옮겼다. 목록 안에서 값을 고칠 수 있게 참조 형식으로 둔다(전략 계산은 읽기만 한다).</remarks>
public sealed class AiImprovedUnit
{
    /// <summary>객체 번호다. 스냅샷은 번호 오름차순으로 채운다.</summary>
    public uint Sid { get; set; }
    /// <summary>소유자 1..8이다(0은 중립).</summary>
    public uint Owner { get; set; }
    /// <summary>칸 단위 가로 위치다.</summary>
    public float X { get; set; }
    /// <summary>칸 단위 세로 위치다.</summary>
    public float Y { get; set; }
    /// <summary>현재 체력이다.</summary>
    public int Hp { get; set; }
    /// <summary>최대 체력이다.</summary>
    public int MaxHp { get; set; }
    /// <summary>TYPE의 초당 피해(hpPerSec)다. 사격 시설이 아니면 0이다.</summary>
    public float Dps { get; set; }
    /// <summary>TYPE의 사거리(칸)다.</summary>
    public float Range { get; set; }
    /// <summary>전략적 종류다.</summary>
    public AiTargetKind Kind { get; set; } = AiTargetKind.Ignored;
    /// <summary>이 AI의 사제를 싣고 있거나(운반체) 억류하고 있으면(제단) 참이다. 원래 소유자로 확인한 값이다.</summary>
    public bool HoldsOwnPriest { get; set; }
    /// <summary>땅 위의 사제를 공격할 수 있으면 참이다. 공중만 쏘는 밴더 타워와 두 시설 사이에만 작용하는 펜스는 거짓이다. 2026-12-29 DN 2.503에서 추가했다.</summary>
    public bool HitsGround { get; set; } = true;
    /// <summary>쏠 수 있는 방향의 모양이다. 사제 안전 판단만 읽는다. 2026-12-29 DN 2.503에서 추가했다.</summary>
    public AiGunArc Arc { get; set; } = AiGunArc.Any;
    /// <summary>놓인 방향 0..7이다(0은 위, 시계 방향으로 45도씩). Line과 Cone에서만 쓴다. 2026-12-29 DN 2.503에서 추가했다.</summary>
    public int Facing { get; set; }
}

/// <summary>전략 계산 한 번의 입력이다. AI 하나의 시점에서 본 현재 월드다.</summary>
/// <remarks>2026-12-24 cpppj AiImprovedWorld를 옮겼다.</remarks>
public sealed class AiImprovedWorld
{
    /// <summary>이 AI의 소유자 번호(+260)다.</summary>
    public uint Owner { get; set; }
    /// <summary>기존 AI가 고른 주 적(+264)이다. 0이면 아직 없다.</summary>
    public uint Enemy { get; set; }
    /// <summary>소유자별로 이 AI의 적(비동맹·참여 중)이면 참이다. 0번과 자기 자신은 거짓이다.</summary>
    public bool[] Hostile { get; } = new bool[9];
    /// <summary>살아 있는 실제 객체다(번호 오름차순).</summary>
    public List<AiImprovedUnit> Units { get; } = [];
    /// <summary>자기 다리·신전 위치다. 다리를 놓기 시작할 수 있는 곳의 표본이다.</summary>
    public List<RawPathPoint> Anchors { get; } = [];
    /// <summary>자기 신전(없으면 자기 지역 중심)의 가로 위치다.</summary>
    public float HomeX { get; set; }
    /// <summary>자기 신전(없으면 자기 지역 중심)의 세로 위치다.</summary>
    public float HomeY { get; set; }
    /// <summary>자기 기술로 놓을 수 있는 사격 시설의 대표 사거리(칸)다. 0이면 기본값을 쓴다.</summary>
    public float Reach { get; set; }
    /// <summary>다리 한 조각이 보충되는 주기(초, +220)다. 정체 판단의 기한에 쓴다.</summary>
    public float BridgePeriod { get; set; }
    /// <summary>다리 재고 목표 개수(+238)다.</summary>
    public int BridgeStock { get; set; }
    /// <summary>지도 한 변의 칸 수다.</summary>
    public int MapLimit { get; set; } = 256;
    /// <summary>게임 논리 시각(초)이다. 벽시각을 쓰지 않는다.</summary>
    public double Now { get; set; }
    /// <summary>미션이 허용한 기능(다리 건설 + 적 섬 접근 또는 포위)이 있으면 참이다.</summary>
    public bool MayAdvance { get; set; }
    /// <summary>기존 AI의 자원 연결 충족(+2d0)이다.</summary>
    public bool ResourcesReady { get; set; }
    /// <summary>기존 AI의 지갑(+2d8)이다.</summary>
    public int Wallet { get; set; }
    /// <summary>기존 AI의 기준 비용(+290)이다. 원본 목표 선택이 공격 여유를 잴 때 쓰는 값이다.</summary>
    public int BaseCost { get; set; }
    /// <summary>자원 연결 목표인데 시도할 간헐천이 없는 상태면 참이다(자원 다리 정체). 거점용으로 경로 상태를 쓰는 동안에는 의미가 없어 평가가 읽지 않는다.</summary>
    public bool GeyserIdle { get; set; }
    /// <summary>소유자별로 신전이 살아 있으면 참이다(신전을 잃은 사제만 취약하다고 본다).</summary>
    public bool[] TempleAlive { get; } = new bool[9];
    /// <summary>자기 사제가 포획/억류 상태면 참이다.</summary>
    public bool PriestCaptured { get; set; }
    /// <summary>살아 있는 자기 워크샾 수다. 신전과 워크샾이 하나도 없으면 사제가 더 위험한 자리도 감수한다. 2026-12-29 DN 2.503에서 추가했다.</summary>
    public uint OwnWorkshops { get; set; }
    /// <summary>적 섬에 다리를 직접 이을 때 향할 객체 번호다(주 적의 신전, 신전이 없고 사제 포획 기능이 있으면 주 적의 사제). 0이면 없다.</summary>
    public uint LinkTarget { get; set; }
    /// <summary>그 객체의 발자국 중심 가로다.</summary>
    public float LinkX { get; set; }
    /// <summary>그 객체의 발자국 중심 세로다.</summary>
    public float LinkY { get; set; }
    /// <summary>자기 신전의 지면 그래프가 이미 그 객체가 선 지면과 이어져 있으면 참이다(걷는 운반체가 건너갈 수 있다).</summary>
    public bool Linked { get; set; }
    /// <summary>칸 (x,y)의 점유 상태다. 비어 있으면 모든 칸이 열린 하늘이다.</summary>
    public Func<int, int, AiCell>? Cell { get; set; }
}

/// <summary>전략 가중치다. 반복 자동 플레이로 보정한 값이며 세 판본(cpppj·dotnetpj·webpj/elecpj)이 같은 값을 쓴다.</summary>
/// <remarks>2026-12-24 cpppj AiImprovedWeights를 옮겼다. 기본값은 cpppj와 완전히 같아야 하며 cpppj가 값을 고치면 이 표도 같이 고친다.</remarks>
public sealed record AiImprovedWeights
{
    /// <summary>전략을 다시 평가하는 주기(게임 초)다.</summary>
    public double EvaluationSeconds { get; init; } = 2.0;
    /// <summary>지금 받고 있는 피해율로 이 시간 안에 표적이 처리되면 충분하다고 본다.</summary>
    public double HorizonSeconds { get; init; } = 25.0;
    /// <summary>표적 체력 표본을 이 간격으로 갱신한다. 피해율은 이 간격~두 배 사이의 창에서 잰다.</summary>
    public double DamageWindowSeconds { get; init; } = 6.0;
    /// <summary>구출 표적은 더 짧은 시간 안에 처리해야 충분하다고 본다.</summary>
    public double RescueHorizonSeconds { get; init; } = 8.0;
    /// <summary>남은 필요 가치가 이보다 작은 표적은 새 거점의 목표로 삼지 않는다.</summary>
    public double MinimumNeed { get; init; } = 4.0;
    /// <summary>다리 끝이 거점에서 이 거리 안에 오면 도달로 본다.</summary>
    public double ArriveDistance { get; init; } = 4.0;
    /// <summary>지도 가장자리에서 이만큼 안쪽만 거점으로 쓴다(기존 다리 탐색의 가장자리 한계와 맞춘다).</summary>
    public double EdgeMargin { get; init; } = 12.0;
    /// <summary>다리로 가야 하는 거리 한 칸이 점수 분모에 더하는 값이다.</summary>
    public double DistanceScale { get; init; } = 2.5;
    /// <summary>거점이 받는 적 초당 피해 1이 깎는 점수다.</summary>
    public double ThreatWeight { get; init; } = 0.5;
    /// <summary>일반 표적 거점이 감수하는 적 초당 피해 상한이다.</summary>
    public double ThreatBudget { get; init; } = 35.0;
    /// <summary>핵심 표적 거점의 상한이다.</summary>
    public double CoreThreatBudget { get; init; } = 70.0;
    /// <summary>구출 거점의 상한이다(무한하지 않다).</summary>
    public double RescueThreatBudget { get; init; } = 140.0;
    /// <summary>새 거점 점수가 현재 거점의 이 배수를 넘어야 갈아탄다(진동 방지).</summary>
    public double SwitchRatio { get; init; } = 1.3;
    /// <summary>거점을 고른 뒤 이 시간 동안은 더 좋은 후보가 있어도 유지한다.</summary>
    public double MinimumHoldSeconds { get; init; } = 20.0;
    /// <summary>도달한 표적은 이 시간 동안 새 거점 후보에서 뺀다(배치가 화력을 채울 시간).</summary>
    public double ReachedHoldSeconds { get; init; } = 45.0;
    /// <summary>다리가 막히거나 정체한 표적은 이 시간 동안 뺀다.</summary>
    public double FailedHoldSeconds { get; init; } = 120.0;
    /// <summary>자원 다리가 이 시간 이상 할 일이 없으면 공격 거점에 다리를 쓴다.</summary>
    public double GeyserIdleSeconds { get; init; } = 20.0;
    /// <summary>자원 다리가 한가해서 연 공격 거점은 이 시간 뒤 한 번 자원 다리에 차례를 돌려준다(기존 재시도 목록이 다시 살아났는지 확인할 기회).</summary>
    public double IdleSliceSeconds { get; init; } = 90.0;
    /// <summary>지갑이 기준 비용보다 이만큼 넘으면 자원 연결이 덜 끝났어도 공격 거점을 연다(원본 목표 선택의 여유 1200과 같다).</summary>
    public int AttackReserve { get; init; } = 1200;
    /// <summary>무진척 판단 기한의 고정분이다.</summary>
    public double StallBaseSeconds { get; init; } = 45.0;
    /// <summary>무진척 기한에 (다리 주기 × 재고 개수)마다 곱해 더하는 배수다.</summary>
    public double StallPerPiece { get; init; } = 4.0;
    /// <summary>방금 배치한 시설의 예정 화력을 인정하는 시간이다.</summary>
    public double ReservationSeconds { get; init; } = 20.0;
    /// <summary>손실 창 안에 자기 사격 시설을 이만큼 잃으면 전진을 멈추고 후퇴 시간을 둔다.</summary>
    public int LossLimit { get; init; } = 3;
    /// <summary>손실을 세는 시간 창이다.</summary>
    public double LossWindowSeconds { get; init; } = 120.0;
    /// <summary>손실 한도를 넘은 뒤 새 거점(구출 제외)을 열지 않는 시간이다.</summary>
    public double RetreatSeconds { get; init; } = 180.0;
    /// <summary>적 사격 시설의 화력 합이 자기 화력 합의 이 배수(와 아래 하한)를 넘으면 열세로 보고 전진하지 않는다.</summary>
    public double ForceRatio { get; init; } = 1.5;
    /// <summary>적 화력 합이 이 값 이하면 자기 화력과 무관하게 열세로 보지 않는다(초반의 작은 적 방어를 상대로는 다리부터 보낸다).</summary>
    public double ForceFloor { get; init; } = 150.0;
    /// <summary>기존 다리 탐색이 연속으로 이만큼 실패하면 그 거점을 포기한다(한 번의 실패는 재고 조각이 바뀌면 풀릴 수 있다).</summary>
    public int SearchFailureLimit { get; init; } = 3;
    /// <summary>우회 경로가 거친 격자로 이 걸음(한 걸음 4칸)을 넘으면 그 거점을 포기한다.</summary>
    public int DetourLimitSteps { get; init; } = 60;
    /// <summary>자기 화력 합이 적 화력 합의 이 배수 이상일 때만 적 섬에 직접 잇는다(우세할 때의 마무리).</summary>
    public double LinkForceRatio { get; init; } = 1.0;
    /// <summary>연결 거점의 점수다. 통상 거점보다 항상 높고 구출 거점만 이를 앞선다.</summary>
    public double LinkScore { get; init; } = 1000.0;
    /// <summary>지금 피해율이 기간 안에 표적 체력의 이 배수를 넘게 줄 수 있으면 과잉으로 보고 추가 배치 점수를 최소(1)로 낮춘다.</summary>
    public double SaturationRatio { get; init; } = 2.0;
    /// <summary>기존 화력이 충분한 표적의 배치 점수를 나누는 값이다.</summary>
    public int CoveredDivisor { get; init; } = 4;
    /// <summary>부분적으로 덮인 표적의 배치 점수 감점 비율(덮인 정도에 곱한다)이다.</summary>
    public double PartialPenalty { get; init; } = 0.6;
    /// <summary>워크샾의 전략 가치다.</summary>
    public int WorkshopValue { get; init; } = 70;
    /// <summary>신전의 전략 가치다.</summary>
    public int TempleValue { get; init; } = 60;
    /// <summary>취약한(신전을 잃은) 사제의 전략 가치다.</summary>
    public int PriestValue { get; init; } = 90;
    /// <summary>신전이 살아 있어 아직 잡기 어려운 사제의 가치다.</summary>
    public int ShieldedPriestValue { get; init; } = 15;
    /// <summary>공급 시설의 가치다.</summary>
    public int SupplyValue { get; init; } = 20;
    /// <summary>제단의 가치다.</summary>
    public int AltarValue { get; init; } = 18;
    /// <summary>운반체의 가치다.</summary>
    public int CarrierValue { get; init; } = 12;
    /// <summary>일반 시설의 가치다(기존 AI의 기본 10과 같다).</summary>
    public int GenericValue { get; init; } = 10;
    /// <summary>방어벽의 가치다(기존 AI의 5와 같다).</summary>
    public int BlockerValue { get; init; } = 5;
    /// <summary>자기 신전을 사거리에 둔 적 사격 시설에 더하는 가치다(본진 방어 우선).</summary>
    public int HomeThreatValue { get; init; } = 80;
    /// <summary>자기 사제를 붙잡은 운반체/제단에 더하는 가치다.</summary>
    public int RescueValue { get; init; } = 400;
    /// <summary>배치 표적 점수에 더하는 워크샾 가산이다.</summary>
    public int WorkshopDropBonus { get; init; } = 40;
    /// <summary>신전 가산이다.</summary>
    public int TempleDropBonus { get; init; } = 40;
    /// <summary>취약한 사제 가산이다.</summary>
    public int PriestDropBonus { get; init; } = 50;
    /// <summary>공급 시설 가산이다.</summary>
    public int SupplyDropBonus { get; init; } = 10;
    /// <summary>구출 표적 가산이다. 중복 화력 감점을 받지 않는다.</summary>
    public int RescueDropBonus { get; init; } = 600;
}

/// <summary>전진 거점 하나다. 다리의 목적지 좌표와 그 거점이 노리는 표적이다.</summary>
/// <param name="Valid">거점이 정해져 있으면 참이다.</param>
/// <param name="Target">노리는 표적의 객체 번호다.</param>
/// <param name="X">다리를 보낼 가로 좌표다.</param>
/// <param name="Y">다리를 보낼 세로 좌표다.</param>
/// <param name="Score">고를 때의 점수다(추가 성과 × 거리 할인 − 위험).</param>
/// <param name="Rescue">자기 사제 구출 거점이면 참이다.</param>
/// <param name="WayX">지금 다리를 보낼 경유점의 가로다. 직선으로 닿는 거점이면 X와 같고, 우회 중이면 우회 경로 위에서 지금 직선으로 닿는 가장 먼 지점이다.</param>
/// <param name="WayY">지금 다리를 보낼 경유점의 세로다.</param>
/// <param name="Detour">자기 지면에서 거점까지의 직선이 막혀 우회 경로를 따르는 중이면 참이다.</param>
/// <param name="Link">적 섬에 다리를 직접 잇는 연결 거점이면 참이다. 좌표는 적 신전(또는 사제)의 중심이며 열린 하늘·사거리 조건을 보지 않는다.</param>
/// <remarks>2026-12-24 cpppj AiImprovedFoothold를 옮겼다. 기본값(default)이 cpppj의 빈 거점 <c>{}</c>과 같다. 같은 날 CP-AI20-T1의 경유점·우회 표식을 더했다.</remarks>
public readonly record struct AiImprovedFoothold(bool Valid, uint Target, float X, float Y, double Score, bool Rescue, float WayX = 0f, float WayY = 0f, bool Detour = false, bool Link = false);

/// <summary>우회 경로를 찾는 거친 격자다. 지도를 4칸 블록 64×64개로 나누고, 자기 다리·본진이 있는 블록에서 남의 섬·다리·시설이 없는 블록만 밟아 가는 걸음 수를 적는다.</summary>
/// <remarks>원본 다리 탐색은 목표와의 거리만 줄여 가므로 섬을 돌아가지 못한다. 이 격자의 경로를 경유점 삼아 한 구간씩 직선으로 이어 가게 한다.
/// 2026-12-24 cpppj CP-AI20-T1의 AiRouteField를 옮겼다.</remarks>
public sealed class AiRouteField
{
    /// <summary>블록 한 변의 칸 수다.</summary>
    public const int Cell = 4;
    /// <summary>한 변의 블록 수다(256칸 지도).</summary>
    public const int Size = 64;
    /// <summary>자기 지면에서의 걸음 수다. 닿지 못하면 -1이다.</summary>
    public short[] Steps { get; } = new short[Size * Size];
    /// <summary>한 걸음 앞 블록의 번호다. 출발 블록과 닿지 못한 블록은 -1이다.</summary>
    public short[] Parent { get; } = new short[Size * Size];
}

/// <summary>마지막 평가가 낸 결론이다. 관측(로그·덤프)용이며 게임 판단에는 쓰지 않는다.</summary>
/// <remarks>2026-12-24 cpppj AiImprovedReason을 옮겼다.</remarks>
public enum AiImprovedReason : byte
{
    /// <summary>아직 평가하지 않았다.</summary>
    None,
    /// <summary>주 적이 없다.</summary>
    NoEnemy,
    /// <summary>미션이 다리/접근 기능을 껐다.</summary>
    AbilityOff,
    /// <summary>자원 연결이 먼저다.</summary>
    EconomyFirst,
    /// <summary>노릴 표적이 없다.</summary>
    NoTarget,
    /// <summary>모든 표적을 기존 화력이 충분히 덮고 있다.</summary>
    AllCovered,
    /// <summary>남은 후보가 모두 손실 상한을 넘는다.</summary>
    TooDangerous,
    /// <summary>남은 후보 지점이 모두 섬·시설 위이거나, 자기 지면에서 그 지점까지 직선으로도 우회로도 닿을 수 없다.</summary>
    Blocked,
    /// <summary>적 화력이 자기 화력보다 훨씬 커서 전진하지 않고 본진에서 버틴다.</summary>
    Outgunned,
    /// <summary>이미 표적 가까이에 자기 지면이 있어 다리가 더 필요 없다.</summary>
    InPosition,
    /// <summary>새 거점을 골랐다.</summary>
    Selected,
    /// <summary>기존 거점을 유지했다.</summary>
    Kept,
    /// <summary>다리가 거점에 도달했다.</summary>
    Reached,
    /// <summary>다리가 막혔거나 정체해 거점을 포기했다.</summary>
    Failed,
    /// <summary>손실이 커서 거점을 포기했고 후퇴 시간 동안 새 거점을 열지 않는다.</summary>
    Losses,
}

/// <summary>다리 전략이 거점으로 한 번 진행한 결과다(RawAiBridgeStrategies.Foothold의 반환값과 같다).</summary>
/// <remarks>2026-12-24 cpppj AiFootholdStatus를 옮겼다.</remarks>
public enum AiFootholdStatus : byte
{
    /// <summary>신전·그래프·기능·디버그 관문에 막혀 아무것도 하지 않았다.</summary>
    Gated,
    /// <summary>다음 행동 기한 전이라 기다렸다.</summary>
    Waiting,
    /// <summary>기존 다리 진행(시작점 선택·탐색·배치·재고 대기)을 한 단계 실행했다.</summary>
    Advanced,
    /// <summary>기존 다리 진행이 시간 초과로 실패를 돌려주었다.</summary>
    Failed,
}

/// <summary>표적 하나에 대한 평가 메모다. 배치 표적 점수 보정이 번호로 찾아 쓴다.</summary>
/// <remarks>2026-12-24 cpppj AiImprovedTargetNote를 옮겼다. 평가가 새로 만들고 그 뒤에는 고치지 않는다.</remarks>
public sealed record AiImprovedTargetNote
{
    /// <summary>표적 번호다(오름차순으로 보관한다).</summary>
    public uint Sid { get; init; }
    /// <summary>전략적 종류다.</summary>
    public AiTargetKind Kind { get; init; }
    /// <summary>이 표적이 지금 받고 있는 실제 피해율(예정 화력 포함)이 기간 안에 체력을 덮는 정도 0..1이다.</summary>
    public double Coverage { get; init; }
    /// <summary>피해율이 과잉(SaturationRatio 이상)이면 참이다. 이 표적을 노리는 추가 배치는 점수를 최소(1)로 낮춘다.</summary>
    public bool Saturated { get; init; }
    /// <summary>전략 가치다.</summary>
    public int Value { get; init; }
    /// <summary>자기 사제를 붙잡고 있으면 참이다.</summary>
    public bool Rescue { get; init; }
    /// <summary>신전을 잃어 잡을 수 있는 사제면 참이다.</summary>
    public bool VulnerablePriest { get; init; }
}

/// <summary>방금 배치한 시설이 곧 낼 화력의 예약이다. 같은 표적에 대한 중복 투자를 줄인다.</summary>
/// <param name="Target">화력을 받을 표적 번호다.</param>
/// <param name="Dps">예정 초당 피해다.</param>
/// <param name="Until">이 시각까지만 인정한다.</param>
/// <remarks>2026-12-24 cpppj AiImprovedReservation을 옮겼다.</remarks>
public readonly record struct AiImprovedReservation(uint Target, float Dps, double Until);

/// <summary>표적 하나의 체력 표본이다. 두 시점의 체력으로 실제 피해율을 잰다(어느 화력이 누구를 쏘는지 추정하지 않고 결과를 본다).</summary>
/// <param name="Sid">표적 번호다(오름차순으로 보관한다).</param>
/// <param name="OlderHp">더 오래된 표본의 체력이다.</param>
/// <param name="OlderTime">더 오래된 표본의 시각이다.</param>
/// <param name="RecentHp">최근 표본의 체력이다.</param>
/// <param name="RecentTime">최근 표본의 시각이다.</param>
/// <remarks>2026-12-24 cpppj AiImprovedDamageSample을 옮겼다. ObserveAiDamage가 ref로 받아 창을 민다.</remarks>
public record struct AiImprovedDamageSample(uint Sid, int OlderHp, double OlderTime, int RecentHp, double RecentTime);

/// <summary>잠시 거점 후보에서 뺀 표적이다(도달했거나 실패한 경우).</summary>
/// <param name="Sid">표적 번호다.</param>
/// <param name="Until">이 시각까지 제외한다.</param>
/// <remarks>2026-12-24 cpppj AiImprovedHold를 옮겼다.</remarks>
public readonly record struct AiImprovedHold(uint Sid, double Until);

/// <summary>관측용 횟수 기록이다. 반복 비교(기존/개선)의 지표로 쓴다.</summary>
/// <remarks>2026-12-24 cpppj AiImprovedCounters를 옮겼다.</remarks>
public sealed class AiImprovedCounters
{
    /// <summary>전략 평가 횟수다.</summary>
    public uint Evaluations { get; set; }
    /// <summary>새 거점 선택 횟수다.</summary>
    public uint Selections { get; set; }
    /// <summary>거점 도달 횟수다.</summary>
    public uint Reached { get; set; }
    /// <summary>다리 실패/정체로 포기한 횟수다.</summary>
    public uint Failed { get; set; }
    /// <summary>손실 한도를 넘어 후퇴한 횟수다.</summary>
    public uint Losses { get; set; }
    /// <summary>거점용 다리 진행을 실행한 프레임 수다.</summary>
    public uint BridgeTicks { get; set; }
    /// <summary>배치 표적 점수를 바꾼 횟수다.</summary>
    public uint Adjusted { get; set; }
    /// <summary>충분히 덮인 표적으로 감점한 횟수다(과잉 화력으로 거부한 경우 포함).</summary>
    public uint Covered { get; set; }
    /// <summary>반복 배치를 막은 횟수다.</summary>
    public uint VetoedRepeats { get; set; }
    /// <summary>예정 화력을 기록한 배치 횟수다.</summary>
    public uint Deployments { get; set; }
}

/// <summary>AI 하나의 개선 전략 상태다. 세션이 AI 본체(0xb08)와 별도로 소유하며 AI가 사라지면 함께 버린다.</summary>
/// <remarks>2026-12-24 cpppj AiImprovedPlan을 옮겼다. 저장/복구 대상이 아니다. 불러온 뒤에는 현재 월드에서 다시 계산한다.</remarks>
public sealed class AiImprovedPlan
{
    /// <summary>이 AI의 전략 판본이다.</summary>
    public AiPolicy Policy { get; set; } = AiPolicy.Legacy1078;
    /// <summary>소유자 번호다.</summary>
    public uint Owner { get; set; }
    /// <summary>다음 평가 시각이다.</summary>
    public double NextEvaluation { get; set; }
    /// <summary>현재 거점이다.</summary>
    public AiImprovedFoothold Foothold { get; set; }
    /// <summary>기존 다리 경로 상태를 거점용으로 쓰는 중이면 참이다.</summary>
    public bool Overriding { get; set; }
    /// <summary>새 거점을 고를 때마다 1씩 오르는 번호다.</summary>
    public uint Generation { get; set; }
    /// <summary>기존 다리 경로 상태가 어느 거점 번호용으로 초기화되었는지다. 다르면 경로 상태를 다시 초기화한다.</summary>
    public uint PathGeneration { get; set; }
    /// <summary>현재 거점을 고른 시각이다.</summary>
    public double FootholdSince { get; set; }
    /// <summary>마지막으로 거점에 실제로 가까워진 시각이다.</summary>
    public double LastProgress { get; set; }
    /// <summary>다리 끝이 거점에 가장 가까웠던 거리다.</summary>
    public double BestDistance { get; set; }
    /// <summary>자원 다리가 할 일이 없어진 시각이다(-1이면 할 일이 있다).</summary>
    public double GeyserIdleSince { get; set; } = -1.0;
    /// <summary>자원 다리가 한가해서 공격 거점에 다리를 내준 기한이다(0이면 내주지 않았다).</summary>
    public double IdleGrantUntil { get; set; }
    /// <summary>지난 평가의 자기 사격 시설 수다.</summary>
    public int LastGuns { get; set; }
    /// <summary>최근 손실 창 안에 자기 사격 시설을 잃은 시각들이다(시설 하나에 한 칸).</summary>
    public List<double> LossTimes { get; } = [];
    /// <summary>이 시각까지는 새 거점(구출 제외)을 열지 않는다(0이면 후퇴 중이 아니다).</summary>
    public double RetreatUntil { get; set; }
    /// <summary>현재 거점에서 기존 다리 탐색이 연속으로 실패한 횟수다. 진척이 있으면 0으로 돌아간다.</summary>
    public int SearchFailures { get; set; }
    /// <summary>잠시 제외한 표적이다.</summary>
    public List<AiImprovedHold> Holds { get; } = [];
    /// <summary>예정 화력이다.</summary>
    public List<AiImprovedReservation> Reservations { get; } = [];
    /// <summary>지난 평가의 표적 메모다(번호 오름차순).</summary>
    public List<AiImprovedTargetNote> Targets { get; } = [];
    /// <summary>표적별 체력 표본이다(번호 오름차순). 사라진 표적의 표본은 다음 평가에서 버린다.</summary>
    public List<AiImprovedDamageSample> Samples { get; } = [];
    /// <summary>지난 평가의 결론이다.</summary>
    public AiImprovedReason Reason { get; set; } = AiImprovedReason.None;
    /// <summary>관측용 횟수다.</summary>
    public AiImprovedCounters Counters { get; } = new();
}

/// <summary>20차 개선 AI의 순수 전략 계산이다. 난수·벽시각·전역 상태를 쓰지 않으며 삼각함수도 쓰지 않는다(판본 사이의 결과 차이를 없애려고 방위는 고정 표를 쓴다).</summary>
/// <remarks>2026-12-24 cpppj <c>o/AiImprovedStrategy.cpp</c>(CP-AI20)를 함수 이름·순서 그대로 옮겼다. cpppj 쪽 후속 수정은 같은 이름의 함수에 그대로 반영한다.</remarks>
public static class AiImprovedStrategy
{
    /// <summary>공격 계획의 표적이 아닌 TYPE flags2 비트다(섬 2, 다리 4, 폭탄 0x100, guy 0x400, fringe 0x1000, 매장물 0x2000, 수정 0x8000, edgefarm 0x80000,
    /// 비행체 0x100000, 다이스 0x400000, 3x3 섬 0x1000000, 가짜 객체 0x2000000, 간헐천 0x10000000, 거주 구역 0x40000000).</summary>
    private const uint IgnoredFlags = 0x2u | 0x4u | 0x100u | 0x400u | 0x1000u | 0x2000u | 0x8000u | 0x80000u | 0x100000u | 0x400000u | 0x1000000u | 0x2000000u | 0x10000000u | 0x40000000u;
    /// <summary>거점 후보의 대각선 성분이다. 1/sqrt(2)의 고정 근삿값이며 세 판본이 같은 값을 쓴다.</summary>
    private const double Diagonal = 0.7071067811865476;
    /// <summary>거점 후보의 여덟 방위 단위 벡터다(동부터 45도 간격).</summary>
    private static readonly double[][] Directions =
    [
        [1.0, 0.0], [Diagonal, Diagonal], [0.0, 1.0], [-Diagonal, Diagonal], [-1.0, 0.0], [-Diagonal, -Diagonal], [0.0, -1.0], [Diagonal, -Diagonal],
    ];
    /// <summary>hpPerSec이 없는 새집(group 3)의 화력 대용값이다. 비행체 한 무리의 지속 피해를 낮게 잡은 값이다.</summary>
    private const float AviaryDps = 8.0f;
    /// <summary>TYPE group 번호 가운데 새집(aviary)이다.</summary>
    private const int AviaryGroup = 3;
    /// <summary>자기 기술의 대표 사거리를 모를 때 쓰는 기본값이다(썬 캐논 20과 아처 9 사이).</summary>
    private const double DefaultReach = 12.0;
    /// <summary>대표 사거리의 상한이다.</summary>
    private const double ReachCap = 20.0;
    /// <summary>사거리에서 빼는 여유다.</summary>
    private const double ReachMargin = 2.0;
    /// <summary>물러날 거리 후보 사이의 간격이다.</summary>
    private const double RadiusStep = 2.0;
    /// <summary>물러날 거리의 하한이다.</summary>
    private const double MinimumStandoff = 3.0;
    /// <summary>물러날 거리 후보의 개수다.</summary>
    private const int RadiusCount = 3;
    /// <summary>예정 화력이 끝없이 자라지 않게 하는 상한이다.</summary>
    private const int MaximumReservations = 64;
    /// <summary>제외 목록이 끝없이 자라지 않게 하는 상한이다.</summary>
    private const int MaximumHolds = 64;
    /// <summary>우회 격자의 네 이웃 방향이다(동·남·서·북 고정 순서).</summary>
    private static readonly int[][] RouteNeighbors = [[1, 0], [0, 1], [-1, 0], [0, -1]];
    /// <summary>아직 거점에 다가간 적이 없음을 뜻하는 거리다.</summary>
    private const double Far = 1.0e9;
    /// <summary>세 판본이 공유하는 기본 가중치다. 한 번 만든 기본값을 모든 호출이 공유한다.</summary>
    private static readonly AiImprovedWeights Weights = new();

    /// <summary>std::min과 같은 비교식(둘째가 더 작을 때만 둘째)이다. NaN 처리까지 cpppj와 같게 하려고 Math.Min을 쓰지 않는다.</summary>
    /// <param name="first">첫 값이다.</param><param name="second">둘째 값이다.</param>
    /// <returns>더 작은 값이다.</returns>
    private static double Min(double first, double second) => second < first ? second : first;

    /// <summary>std::max와 같은 비교식(첫째가 더 작을 때만 둘째)이다.</summary>
    /// <param name="first">첫 값이다.</param><param name="second">둘째 값이다.</param>
    /// <returns>더 큰 값이다.</returns>
    private static double Max(double first, double second) => first < second ? second : first;

    /// <summary>std::clamp와 같은 비교식(하한보다 작으면 하한, 상한이 더 작으면 상한)이다.</summary>
    /// <param name="value">자를 값이다.</param><param name="low">하한이다.</param><param name="high">상한이다.</param>
    /// <returns>범위 안으로 자른 값이다.</returns>
    private static double Clamp(double value, double low, double high) => value < low ? low : high < value ? high : value;

    /// <summary>번호 오름차순 목록에서 번호가 sid 이상인 첫 위치를 돌려준다(std::lower_bound와 같다).</summary>
    /// <typeparam name="T">목록 항목 형식이다.</typeparam>
    /// <param name="items">번호 오름차순 목록이다.</param><param name="sid">찾을 번호다.</param><param name="key">항목의 번호를 읽는 함수다.</param>
    /// <returns>첫 위치이며 없으면 목록 길이다.</returns>
    private static int LowerBound<T>(IReadOnlyList<T> items, uint sid, Func<T, uint> key)
    {
        int first = 0, count = items.Count;
        // 남은 구간을 절반씩 줄여 번호가 sid보다 작지 않은 첫 항목을 찾는다.
        while (count > 0)
        {
            int step = count / 2, middle = first + step;
            if (key(items[middle]) < sid)
            {
                first = middle + 1;
                count -= step + 1;
            }
            else
            {
                count = step;
            }
        }

        return first;
    }

    /// <summary>두 점 사이의 거리다.</summary>
    /// <param name="ax">첫 점의 가로다.</param><param name="ay">첫 점의 세로다.</param><param name="bx">둘째 점의 가로다.</param><param name="by">둘째 점의 세로다.</param>
    /// <returns>유클리드 거리다.</returns>
    private static double Distance(double ax, double ay, double bx, double by)
    {
        double dx = ax - bx, dy = ay - by;
        return Math.Sqrt(dx * dx + dy * dy);
    }

    /// <summary>번호 오름차순 메모에서 표적을 찾는다. 없으면 null이다.</summary>
    /// <param name="notes">번호 오름차순 메모다.</param><param name="sid">찾을 표적 번호다.</param>
    /// <returns>찾은 메모 또는 null이다.</returns>
    private static AiImprovedTargetNote? FindNote(List<AiImprovedTargetNote> notes, uint sid)
    {
        int found = LowerBound(notes, sid, static note => note.Sid);
        return found != notes.Count && notes[found].Sid == sid ? notes[found] : null;
    }

    /// <summary>번호 오름차순 스냅샷에서 객체를 찾는다. 없으면 null이다.</summary>
    /// <param name="world">현재 스냅샷이다.</param><param name="sid">찾을 객체 번호다.</param>
    /// <returns>찾은 객체 또는 null이다.</returns>
    private static AiImprovedUnit? FindUnit(AiImprovedWorld world, uint sid)
    {
        int found = LowerBound(world.Units, sid, static unit => unit.Sid);
        return found != world.Units.Count && world.Units[found].Sid == sid ? world.Units[found] : null;
    }

    /// <summary>이 AI가 공격 대상으로 삼을 수 있는 살아 있는 적 객체인지 돌려준다.</summary>
    /// <param name="world">현재 스냅샷이다.</param><param name="unit">검사할 객체다.</param>
    /// <returns>적대 소유자의 살아 있는 표적이면 참이다.</returns>
    private static bool IsHostileTarget(AiImprovedWorld world, AiImprovedUnit unit) =>
        unit.Owner < (uint)world.Hostile.Length && world.Hostile[unit.Owner] && unit.Kind != AiTargetKind.Ignored && unit.Hp > 0;

    /// <summary>표적이 지금 제외 중인지 돌려준다.</summary>
    /// <param name="plan">전략 상태다.</param><param name="sid">표적 번호다.</param><param name="now">게임 논리 시각이다.</param>
    /// <returns>기한이 남은 제외 항목이 있으면 참이다.</returns>
    private static bool IsHeld(AiImprovedPlan plan, uint sid, double now)
    {
        // 제외 목록에서 아직 기한이 남은 같은 번호를 찾는다.
        foreach (AiImprovedHold hold in plan.Holds)
        {
            if (hold.Sid == sid && hold.Until > now)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>표적을 지정 시간 동안 거점 후보에서 뺀다. 이미 있으면 기한만 늘린다.</summary>
    /// <param name="plan">전략 상태다.</param><param name="sid">표적 번호다.</param><param name="until">제외 기한이다.</param>
    private static void Hold(AiImprovedPlan plan, uint sid, double until)
    {
        // 같은 번호의 기존 항목을 먼저 찾는다.
        for (int index = 0; index < plan.Holds.Count; index++)
        {
            if (plan.Holds[index].Sid == sid)
            {
                plan.Holds[index] = plan.Holds[index] with { Until = Max(plan.Holds[index].Until, until) };
                return;
            }
        }

        if (plan.Holds.Count >= MaximumHolds)
        {
            plan.Holds.RemoveAt(0); // 가장 오래된 항목을 버려 상한을 지킨다.
        }

        plan.Holds.Add(new AiImprovedHold(sid, until));
    }

    /// <summary>거점을 해제한다. 기존 다리 경로 상태의 초기화는 세션 쪽(AiImprovedDirector)이 Overriding 변화를 보고 수행한다.</summary>
    /// <param name="plan">전략 상태다.</param>
    private static void ClearFoothold(AiImprovedPlan plan) => plan.Foothold = default;

    /// <summary>가장 가까운 자기 지면 표본(없으면 본진)까지의 거리와 그 위치를 돌려준다.</summary>
    /// <param name="world">현재 스냅샷이다.</param><param name="x">기준 가로다.</param><param name="y">기준 세로다.</param>
    /// <param name="ax">가장 가까운 표본의 가로다.</param><param name="ay">가장 가까운 표본의 세로다.</param>
    /// <returns>가장 가까운 표본까지의 거리다.</returns>
    private static double NearestAnchor(AiImprovedWorld world, double x, double y, out double ax, out double ay)
    {
        double best = Distance(x, y, world.HomeX, world.HomeY);
        ax = world.HomeX;
        ay = world.HomeY;
        // 모든 자기 다리·신전 표본을 견준다. 같은 거리면 먼저 나온 표본을 유지한다.
        foreach (RawPathPoint anchor in world.Anchors)
        {
            double current = Distance(x, y, anchor.X, anchor.Y);
            if (current < best)
            {
                best = current;
                ax = anchor.X;
                ay = anchor.Y;
            }
        }

        return best;
    }

    /// <summary>거점에서 표적까지 허용하는 가장 먼 거리다. 자기 대표 사거리(없으면 기본값)에서 여유를 뺀다. 자기 다리가 이 거리 안에 있으면 이미 사격 위치다.</summary>
    /// <param name="world">현재 스냅샷이다.</param>
    /// <returns>물러날 거리의 최댓값이다.</returns>
    private static double Standoff(AiImprovedWorld world)
    {
        double reach = world.Reach > 0.0f ? (double)world.Reach : DefaultReach;
        return Max(MinimumStandoff, Min(reach, ReachCap) - ReachMargin);
    }

    /// <summary>칸과 그 둘레 한 칸(3×3)이 모두 열린 하늘인지 돌려준다. 조회가 없으면 모두 열려 있다고 본다.</summary>
    /// <param name="world">현재 스냅샷이다.</param><param name="x">검사할 가로다.</param><param name="y">검사할 세로다.</param>
    /// <returns>아홉 칸이 모두 열려 있으면 참이다.</returns>
    private static bool OpenSky(AiImprovedWorld world, double x, double y)
    {
        if (world.Cell is null)
        {
            return true;
        }

        int cx = (int)x, cy = (int)y;
        // 3×3 칸 가운데 하나라도 막혀 있으면 다리 끝을 둘 수 없다.
        for (int dy = -1; dy <= 1; ++dy)
        {
            // 한 줄의 세 칸을 왼쪽부터 본다.
            for (int dx = -1; dx <= 1; ++dx)
            {
                if (world.Cell(cx + dx, cy + dy) != AiCell.Open)
                {
                    return false;
                }
            }
        }

        return true;
    }

    /// <summary>자기 지면 (ax,ay)에서 거점 (x,y)까지의 직선을 한 칸 간격으로 살펴 남의 섬·다리·시설에 가로막히는지 돌려준다.</summary>
    /// <remarks>기존 다리 탐색은 목표와의 거리만 줄여 가므로, 직선이 막힌 지점은 섬을 돌아가지 못하고 멈추기 쉽다. 자기 칸은 지나온 자리로 보고 허용한다.</remarks>
    /// <param name="world">현재 스냅샷이다.</param><param name="ax">출발 가로다.</param><param name="ay">출발 세로다.</param><param name="x">거점 가로다.</param><param name="y">거점 세로다.</param>
    /// <returns>가로막는 남의 칸이 없으면 참이다.</returns>
    private static bool ClearLine(AiImprovedWorld world, double ax, double ay, double x, double y)
    {
        if (world.Cell is null)
        {
            return true;
        }

        double distance = Distance(ax, ay, x, y);
        int steps = (int)Math.Ceiling(distance);
        // 양 끝을 뺀 사이 칸을 차례로 본다.
        for (int index = 1; index < steps; ++index)
        {
            double px = ax + (x - ax) * index / steps, py = ay + (y - ay) * index / steps;
            if (world.Cell((int)Math.Floor(px), (int)Math.Floor(py)) == AiCell.Foreign)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>표적의 남은 필요 가치(전략 가치 × 아직 덮이지 않은 비율)다.</summary>
    /// <param name="note">표적 메모다.</param>
    /// <returns>남은 필요 가치다.</returns>
    private static double Need(AiImprovedTargetNote note) => (double)note.Value * (1.0 - note.Coverage);

    /// <summary>한 번의 평가 안에서 우회 격자를 필요할 때 한 번만 만든다.</summary>
    /// <remarks>2026-12-24 cpppj CP-AI20-T1의 RouteCache를 옮겼다.</remarks>
    private sealed class RouteCache
    {
        /// <summary>만들어 둔 격자다. 아직 만들지 않았으면 null이다(cpppj의 built 표식에 해당한다).</summary>
        private AiRouteField? _field;

        /// <summary>처음 필요할 때 만들고 같은 격자를 돌려준다.</summary>
        /// <param name="world">현재 스냅샷이다.</param>
        /// <returns>이번 평가의 우회 격자다.</returns>
        public AiRouteField Get(AiImprovedWorld world) => _field ??= BuildAiRouteField(world);
    }

    /// <summary>좌표가 속한 블록 번호다. 지도 밖이면 -1이다.</summary>
    /// <param name="x">가로 좌표다.</param><param name="y">세로 좌표다.</param>
    /// <returns>블록 번호 또는 -1이다.</returns>
    private static int RouteBlock(double x, double y)
    {
        int bx = (int)Math.Floor(x) / AiRouteField.Cell, by = (int)Math.Floor(y) / AiRouteField.Cell;
        if (x < 0.0 || y < 0.0 || bx >= AiRouteField.Size || by >= AiRouteField.Size)
        {
            return -1;
        }

        return by * AiRouteField.Size + bx;
    }

    /// <summary>거점 (x,y)로 가는 우회 경로 위에서 지금 다리를 보낼 경유점을 정한다. 거점 쪽에서부터 거슬러 오며, 가장 가까운 자기 지면에서 직선으로 닿는 첫 블록 중심을 고른다.
    /// 그런 블록이 없으면 출발 쪽에서 아직 자기 지면이 닿지 않은 첫 블록 중심을 쓴다(원본 탐색이 시도하고, 못 가면 정체 판단이 포기한다).</summary>
    /// <param name="world">현재 스냅샷이다.</param><param name="field">이번 평가의 우회 격자다.</param><param name="x">거점 가로다.</param><param name="y">거점 세로다.</param>
    /// <param name="weights">전략 가중치다.</param><param name="wayX">경유점 가로를 받는 곳이다.</param><param name="wayY">경유점 세로를 받는 곳이다.</param>
    private static void RouteWaypoint(AiImprovedWorld world, AiRouteField field, double x, double y, AiImprovedWeights weights, out double wayX, out double wayY)
    {
        wayX = x;
        wayY = y;
        int block = RouteBlock(x, y);
        double fallbackX = x, fallbackY = y;
        // 부모 사슬을 따라 출발 블록까지 거슬러 간다. 사슬 길이는 걸음 수를 넘지 않는다.
        for (int guard = 0; block >= 0 && guard <= AiRouteField.Size * AiRouteField.Size; ++guard)
        {
            double cx = (block % AiRouteField.Size) * AiRouteField.Cell + AiRouteField.Cell / 2, cy = (block / AiRouteField.Size) * AiRouteField.Cell + AiRouteField.Cell / 2;
            double distance = NearestAnchor(world, cx, cy, out double ax, out double ay);
            if (distance >= weights.ArriveDistance)
            {
                if (ClearLine(world, ax, ay, cx, cy))
                {
                    wayX = cx;
                    wayY = cy;
                    return;
                }

                // 출발 쪽에 더 가까운 미도달 블록으로 계속 바꿔 간다.
                fallbackX = cx;
                fallbackY = cy;
            }

            block = field.Parent[block];
        }

        wayX = fallbackX;
        wayY = fallbackY;
    }

    /// <summary>거점을 포기하고 표적을 실패 기한만큼 제외한다.</summary>
    /// <param name="plan">전략 상태다.</param><param name="now">게임 논리 시각이다.</param><param name="weights">전략 가중치다.</param>
    private static void FailFoothold(AiImprovedPlan plan, double now, AiImprovedWeights weights)
    {
        Hold(plan, plan.Foothold.Target, now + weights.FailedHoldSeconds);
        ClearFoothold(plan);
        ++plan.Counters.Failed;
        plan.Reason = AiImprovedReason.Failed;
    }

    /// <summary>전략 판본을 고른다. 데모·편집·멀티플레이는 항상 기존, 명시 지정이 있으면 그 값, 테스트 아군은 개선,
    /// 그 밖에는 적 AI의 난이도가 어려움 또는 아주 어려움이거나 동맹 AI의 난이도가 아주 쉬움일 때만 개선이다(아주 쉬움 4를 <c>&gt;= 3</c>으로 잘못 켜지 않도록 명시 비교한다).</summary>
    /// <remarks>데모·편집·멀티플레이는 명시 지정보다 먼저 기존 전략으로 고정한다.</remarks>
    /// <param name="query">생성 직전에 세션이 채운 사실들이다.</param>
    /// <returns>이 AI가 쓸 전략 판본이다.</returns>
    public static AiPolicy SelectAiPolicy(AiPolicyQuery query)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (query.Demo || query.Editor || query.Multiplayer)
        {
            return AiPolicy.Legacy1078;
        }

        if (query.Forced.HasValue)
        {
            return query.Forced.Value;
        }

        if (query.TestAlly)
        {
            return AiPolicy.Improved20;
        }

        if (query.EnemyOfLocal && (query.Level == AiDifficultyLevel.Hard || query.Level == AiDifficultyLevel.VeryHard))
        {
            return AiPolicy.Improved20;
        }

        // 아주 쉬움에서는 플레이어의 동맹 AI가 개선 전략을 쓴다. 2026-12-27 2.487(AGENTS.md 11차 변경)
        if (!query.EnemyOfLocal && query.Level == AiDifficultyLevel.VeryEasy)
        {
            return AiPolicy.Improved20;
        }

        return AiPolicy.Legacy1078;
    }

    /// <summary>전략 판본의 영어 이름("legacy"/"improved")이다. 로그·덤프·테스트 인자가 같은 이름을 쓴다.</summary>
    /// <param name="policy">전략 판본이다.</param>
    /// <returns>영어 이름이다.</returns>
    public static string AiPolicyName(AiPolicy policy) => policy == AiPolicy.Improved20 ? "improved" : "legacy";

    /// <summary>TYPE flags2와 group 번호에서 표적 종류를 정한다. 사제는 걷는 유닛 비트도 함께 가지므로 운반체보다 먼저 검사한다.
    /// group 3(aviary, 비행체를 날려 공격하는 새집)은 사격 시설로 본다. group을 모르면 -1을 준다.</summary>
    /// <remarks>제외 비트를 먼저 보고, 사제→신전→워크샾→제단→운반체→공급→방어벽→사격 시설→일반 시설 순으로 정한다.</remarks>
    /// <param name="flags2">TYPE의 flags2다.</param><param name="group">TYPE의 group 번호다.</param>
    /// <returns>전략적 종류다.</returns>
    public static AiTargetKind ClassifyAiTarget(uint flags2, int group = -1)
    {
        if ((flags2 & IgnoredFlags) != 0) return AiTargetKind.Ignored;
        if ((flags2 & 0x200000u) != 0) return AiTargetKind.Priest;
        if ((flags2 & 0x200u) != 0) return AiTargetKind.Temple;
        if ((flags2 & 0x4000u) != 0) return AiTargetKind.Workshop;
        if ((flags2 & 0x80000000u) != 0) return AiTargetKind.Altar;
        if ((flags2 & 0x30000u) != 0) return AiTargetKind.Carrier;
        if ((flags2 & 0x800u) != 0) return AiTargetKind.Supply;
        if ((flags2 & 0x4000000u) != 0) return AiTargetKind.Blocker;
        if ((flags2 & 0x28000000u) != 0) return AiTargetKind.Gun;
        if ((flags2 & 0x40000u) != 0) return group == AviaryGroup ? AiTargetKind.Gun : AiTargetKind.Generic; // 새집은 비행체로 공격하므로 화력·위협 계산에 넣는다.
        return AiTargetKind.Ignored;
    }

    /// <summary>화력 계산에 쓰는 초당 피해다. TYPE의 hpPerSec을 그대로 쓰되, 값이 없는 새집(group 3)은 비행체 공격을 대신하는 고정값을 쓴다.</summary>
    /// <param name="group">TYPE의 group 번호다.</param><param name="typeDps">TYPE의 초당 피해다.</param>
    /// <returns>화력 계산용 초당 피해다.</returns>
    public static float AiUnitDps(int group, float typeDps) => group == AviaryGroup && !(typeDps > 0.0f) ? AviaryDps : typeDps;

    /// <summary>워크샾·신전·사제인지 돌려준다(일반 유닛보다 높은 전략 가치를 주는 세 종류).</summary>
    /// <param name="kind">전략적 종류다.</param>
    /// <returns>세 핵심 종류면 참이다.</returns>
    public static bool IsAiCoreTarget(AiTargetKind kind) => kind == AiTargetKind.Workshop || kind == AiTargetKind.Temple || kind == AiTargetKind.Priest;

    /// <summary>세 판본이 공유하는 기본 가중치다.</summary>
    /// <returns>공유 기본값이다.</returns>
    public static AiImprovedWeights DefaultAiImprovedWeights() => Weights;

    /// <summary>AiImprovedReason의 영어 이름이다(로그·덤프용). 결론 이름은 덤프와 반복 비교 도구가 그대로 읽는다.</summary>
    /// <param name="reason">평가 결론이다.</param>
    /// <returns>영어 이름이다.</returns>
    public static string AiImprovedReasonName(AiImprovedReason reason) => reason switch
    {
        AiImprovedReason.NoEnemy => "no-enemy",
        AiImprovedReason.AbilityOff => "ability-off",
        AiImprovedReason.EconomyFirst => "economy-first",
        AiImprovedReason.NoTarget => "no-target",
        AiImprovedReason.AllCovered => "all-covered",
        AiImprovedReason.TooDangerous => "too-dangerous",
        AiImprovedReason.Blocked => "blocked",
        AiImprovedReason.Outgunned => "outgunned",
        AiImprovedReason.InPosition => "in-position",
        AiImprovedReason.Selected => "selected",
        AiImprovedReason.Kept => "kept",
        AiImprovedReason.Reached => "reached",
        AiImprovedReason.Failed => "failed",
        AiImprovedReason.Losses => "losses",
        _ => "none",
    };

    /// <summary>표적의 전략 가치를 돌려준다. 종류별 기본값에 사격 시설의 위협(초당 피해), 본진 위협, 구출 가산을 더하고 주 적이 아니면 절반으로 줄인다(구출은 줄이지 않는다).</summary>
    /// <remarks>가산은 모두 유한하며 손실 상한과 함께 비교된다.</remarks>
    /// <param name="world">현재 스냅샷이다.</param><param name="target">평가할 표적이다.</param><param name="weights">전략 가중치다.</param>
    /// <returns>전략 가치다.</returns>
    public static int AiTargetValue(AiImprovedWorld world, AiImprovedUnit target, AiImprovedWeights weights)
    {
        int value;
        switch (target.Kind)
        {
            case AiTargetKind.Workshop: value = weights.WorkshopValue; break;
            case AiTargetKind.Temple: value = weights.TempleValue; break;
            case AiTargetKind.Priest: value = target.Owner < (uint)world.TempleAlive.Length && world.TempleAlive[target.Owner] ? weights.ShieldedPriestValue : weights.PriestValue; break;
            case AiTargetKind.Supply: value = weights.SupplyValue; break;
            case AiTargetKind.Altar: value = weights.AltarValue; break;
            case AiTargetKind.Carrier: value = weights.CarrierValue; break;
            case AiTargetKind.Blocker: value = weights.BlockerValue; break;
            case AiTargetKind.Gun:
                value = weights.GenericValue + (int)Clamp((double)target.Dps, 0.0, 1000.0); // 위협이 큰 사격 시설일수록 가치가 높다.
                if (target.Range > 0.0f && Distance(target.X, target.Y, world.HomeX, world.HomeY) <= (double)target.Range)
                {
                    value += weights.HomeThreatValue; // 본진을 사거리에 둔 시설의 제거가 먼저다.
                }

                break;
            case AiTargetKind.Generic: value = weights.GenericValue; break;
            default: return 0;
        }

        if (target.HoldsOwnPriest)
        {
            return value + weights.RescueValue; // 구출 표적은 주 적이 아니어도 줄이지 않는다.
        }

        if (world.Enemy != 0 && target.Owner != world.Enemy)
        {
            value /= 2; // 기존 AI와 같이 주 적이 아닌 소유자의 표적은 절반이다.
        }

        return value;
    }

    /// <summary>표적의 체력 표본을 갱신하고 지금까지 관측한 실제 피해율(초당 체력 감소, 음수면 0)을 돌려준다. 표본이 없던 표적은 0이다.
    /// 같은 번호가 다른 객체로 바뀌어 체력이 늘었으면 피해율은 0이고 표본은 창 간격 뒤 새 값으로 넘어간다.</summary>
    /// <remarks>관측은 결과(체력 감소)만 본다. 어느 시설이 어느 표적을 쏘는지 추정하면 실제 사격 규칙과 어긋나 덮임을 과대평가하게 된다.</remarks>
    /// <param name="sample">갱신할 표본이다.</param><param name="hp">표적의 현재 체력이다.</param><param name="now">게임 논리 시각이다.</param><param name="weights">전략 가중치다.</param>
    /// <returns>관측한 초당 피해다.</returns>
    public static double ObserveAiDamage(ref AiImprovedDamageSample sample, int hp, double now, AiImprovedWeights weights)
    {
        ArgumentNullException.ThrowIfNull(weights);
        double rate = 0.0;
        if (now > sample.OlderTime && sample.OlderHp > hp)
        {
            rate = (double)(sample.OlderHp - hp) / (now - sample.OlderTime);
        }

        if (now - sample.RecentTime >= weights.DamageWindowSeconds)
        {
            // 창을 한 칸 민다.
            sample.OlderHp = sample.RecentHp;
            sample.OlderTime = sample.RecentTime;
            sample.RecentHp = hp;
            sample.RecentTime = now;
        }

        return rate;
    }

    /// <summary>아직 기한이 남은 예정 화력 가운데 이 표적 몫의 합이다. 기한이 지난 예약은 세지 않는다.</summary>
    /// <param name="reservations">예정 화력이다.</param><param name="target">표적 번호다.</param><param name="now">게임 논리 시각이다.</param>
    /// <returns>이 표적의 예정 초당 피해 합이다.</returns>
    public static double AiReservedDps(IReadOnlyList<AiImprovedReservation> reservations, uint target, double now)
    {
        ArgumentNullException.ThrowIfNull(reservations);
        double total = 0.0;
        // 같은 표적의 유효한 예약을 모두 더한다.
        foreach (AiImprovedReservation reservation in reservations)
        {
            if (reservation.Target == target && reservation.Until > now && reservation.Dps > 0.0f)
            {
                total += (double)reservation.Dps;
            }
        }

        return total;
    }

    /// <summary>피해율이 기간 안에 표적 체력을 얼마나 덮는지 0..1로 돌려준다. 체력이 1 미만이면 1로 본다.</summary>
    /// <remarks>화력×시간을 체력으로 나눈 값을 1에서 자른다.</remarks>
    /// <param name="hp">표적의 현재 체력이다.</param><param name="dps">표적이 받는 초당 피해다.</param><param name="horizonSeconds">처리 기한(초)이다.</param>
    /// <returns>덮임 0..1이다.</returns>
    public static double AiCoverage(int hp, double dps, double horizonSeconds)
    {
        if (!(dps > 0.0) || !(horizonSeconds > 0.0))
        {
            return 0.0;
        }

        double health = hp < 1 ? 1.0 : (double)hp;
        return Min(1.0, dps * horizonSeconds / health);
    }

    /// <summary>우회 격자를 만든다. 출발 블록은 번호 오름차순으로 넣고 이웃은 동·남·서·북 순서로 넓혀 같은 입력이면 같은 경로가 나온다.
    /// 점유 조회(world.Cell)가 없으면 모든 블록을 지날 수 있다.</summary>
    /// <remarks>출발 블록(자기 다리·본진)에서 너비 우선으로 넓힌다. 블록 16칸 가운데 하나라도 남의 것이면 지날 수 없다. 2026-12-24 cpppj CP-AI20-T1의 BuildAiRouteField를 옮겼다.</remarks>
    /// <param name="world">현재 스냅샷이다.</param>
    /// <returns>걸음 수와 부모 블록을 채운 격자다.</returns>
    public static AiRouteField BuildAiRouteField(AiImprovedWorld world)
    {
        ArgumentNullException.ThrowIfNull(world);
        var field = new AiRouteField();
        Array.Fill(field.Steps, (short)-1);
        Array.Fill(field.Parent, (short)-1);
        // 경로 탐색장의 한 변 칸 수와 칸 크기다.
        const int size = AiRouteField.Size, cell = AiRouteField.Cell;
        var passable = new sbyte[size * size]; // 0 미확인, 1 지날 수 있음, 2 막힘이다. 필요한 블록만 점유를 읽는다.
        // 블록의 16칸을 처음 볼 때만 읽어 둔다.
        bool Open(int block)
        {
            if (passable[block] != 0)
            {
                return passable[block] == 1;
            }

            passable[block] = 1;
            if (world.Cell is not null)
            {
                int left = (block % size) * cell, top = (block / size) * cell;
                // 한 칸이라도 남의 섬·다리·시설이면 막힌 블록이다.
                for (int dy = 0; dy < cell && passable[block] == 1; ++dy)
                {
                    // 한 줄의 네 칸을 왼쪽부터 본다.
                    for (int dx = 0; dx < cell; ++dx)
                    {
                        if (world.Cell(left + dx, top + dy) == AiCell.Foreign)
                        {
                            passable[block] = 2;
                            break;
                        }
                    }
                }
            }

            return passable[block] == 1;
        }

        var queue = new List<int>(size * size);
        // 자기 지면이 있는 블록을 걸음 0의 출발점으로 넣는다.
        void Seed(double x, double y)
        {
            int block = RouteBlock(x, y);
            if (block >= 0 && field.Steps[block] < 0)
            {
                field.Steps[block] = 0;
                queue.Add(block);
            }
        }

        Seed(world.HomeX, world.HomeY);
        // 자기 다리 표본을 스냅샷 순서로 넣은 뒤 블록 번호 순서로 정렬해 출발 순서를 고정한다.
        foreach (RawPathPoint anchor in world.Anchors)
        {
            Seed(anchor.X, anchor.Y);
        }

        queue.Sort();
        // 들어간 순서대로 꺼내며 이웃을 넓힌다.
        for (int head = 0; head < queue.Count; ++head)
        {
            int block = queue[head];
            int bx = block % size, by = block / size;
            // 네 이웃을 고정 순서(동·남·서·북)로 본다.
            foreach (int[] step in RouteNeighbors)
            {
                int nx = bx + step[0], ny = by + step[1];
                if (nx < 0 || ny < 0 || nx >= size || ny >= size)
                {
                    continue;
                }

                int next = ny * size + nx;
                if (field.Steps[next] >= 0 || !Open(next))
                {
                    continue;
                }

                field.Steps[next] = (short)(field.Steps[block] + 1);
                field.Parent[next] = (short)block;
                queue.Add(next);
            }
        }

        return field;
    }

    /// <summary>거점 좌표 하나를 평가한다. 지도 밖·막힌 칸·이미 자기 지면 가까이·손실 상한 초과·직선 경로 차단이면 값이 없고, 아니면 점수를 돌려준다.
    /// 직선이 막혀 있으면 우회 격자의 걸음 수(×4칸)를 다리 거리로 쓰며, 우회로도 닿지 못하거나 걸음 한도를 넘으면 값이 없다.
    /// reason에는 값이 없는 이유(TooDangerous/Blocked/InPosition)를 적는다. 지도 가장자리 밖이면 reason을 바꾸지 않는다.</summary>
    /// <remarks>공개 평가는 자기만의 우회 격자를 쓴다(여러 지점을 견주는 선택 함수는 격자 하나를 나눠 쓴다).</remarks>
    /// <param name="world">현재 스냅샷이다.</param><param name="note">표적 메모다.</param><param name="target">표적 객체다(현재 계산에는 쓰지 않는다).</param>
    /// <param name="x">거점 가로다.</param><param name="y">거점 세로다.</param><param name="weights">전략 가중치다.</param><param name="reason">값이 없는 이유를 받는 곳이다.</param>
    /// <returns>점수 또는 null이다.</returns>
    public static double? ScoreAiFootholdPoint(AiImprovedWorld world, AiImprovedTargetNote note, AiImprovedUnit target, double x, double y, AiImprovedWeights weights, ref AiImprovedReason reason)
    {
        _ = target;
        return ScorePoint(world, note, x, y, weights, ref reason, new RouteCache(), out _);
    }

    /// <summary>거점 좌표 평가의 본체다. 우회가 필요하면 detour에 참을 적는다(경유점은 고른 뒤에 한 번만 계산한다).</summary>
    /// <remarks>지도 가장자리·이미 확보한 위치·손실 상한·경로를 차례로 걸러 낸 뒤 점수를 계산한다. 2026-12-24 cpppj CP-AI20-T1의 ScorePoint를 옮겼다.</remarks>
    /// <param name="world">현재 스냅샷이다.</param><param name="note">표적 메모다.</param><param name="x">거점 가로다.</param><param name="y">거점 세로다.</param><param name="weights">전략 가중치다.</param>
    /// <param name="reason">값이 없는 이유를 받는 곳이다.</param><param name="route">이번 평가가 나눠 쓰는 우회 격자다.</param><param name="detour">우회가 필요하면 참을 받는 곳이다.</param>
    /// <returns>점수 또는 null이다.</returns>
    private static double? ScorePoint(AiImprovedWorld world, AiImprovedTargetNote note, double x, double y, AiImprovedWeights weights, ref AiImprovedReason reason, RouteCache route, out bool detour)
    {
        detour = false;
        double limit = (double)world.MapLimit;
        if (!(x > weights.EdgeMargin && y > weights.EdgeMargin && x < limit - weights.EdgeMargin && y < limit - weights.EdgeMargin))
        {
            return null;
        }

        if (!OpenSky(world, x, y))
        {
            reason = AiImprovedReason.Blocked;
            return null;
        }

        double distance = NearestAnchor(world, x, y, out double ax, out double ay);
        if (distance < weights.ArriveDistance)
        {
            reason = AiImprovedReason.InPosition;
            return null;
        }

        double threat = 0.0;
        // 이 지점을 사거리(여유 1칸)에 둔 살아 있는 적 사격 시설의 화력을 모두 더한다.
        foreach (AiImprovedUnit gun in world.Units)
        {
            if (!IsHostileTarget(world, gun) || gun.Kind != AiTargetKind.Gun || !(gun.Dps > 0.0f))
            {
                continue;
            }

            if (Distance(x, y, gun.X, gun.Y) <= (double)gun.Range + 1.0)
            {
                threat += (double)gun.Dps;
            }
        }

        double budget = note.Rescue ? weights.RescueThreatBudget : IsAiCoreTarget(note.Kind) ? weights.CoreThreatBudget : weights.ThreatBudget;
        if (threat > budget)
        {
            reason = AiImprovedReason.TooDangerous;
            return null;
        }

        double travel = distance; // 다리로 가야 하는 거리다.
        if (!ClearLine(world, ax, ay, x, y))
        {
            // 직선이 막혔으면 우회 격자로 닿는지 본다.
            int block = RouteBlock(x, y);
            short steps = block < 0 ? (short)-1 : route.Get(world).Steps[block];
            if (steps < 0 || steps > weights.DetourLimitSteps)
            {
                reason = AiImprovedReason.Blocked;
                return null;
            }

            travel = Max(distance, (double)steps * AiRouteField.Cell);
            detour = true;
        }

        double score = Need(note) * 100.0 / (100.0 + travel * weights.DistanceScale) - threat * weights.ThreatWeight;
        if (!(score > 0.0))
        {
            reason = AiImprovedReason.TooDangerous;
            return null;
        }

        return score;
    }

    /// <summary>표적 메모에서 가장 점수가 높은 거점을 고른다. 표적마다 "가장 가까운 자기 지면 방향"과 여덟 방위로, 사거리 안의 세 가지 거리만큼 물러난 열린 하늘 지점을 견준다(우회·측면 후보).
    /// 자기 다리가 이미 사거리 안에 닿은 표적은 다리 대신 배치에 맡긴다(InPosition).
    /// 제외 중인 표적과 필요 가치가 작은 표적은 건너뛴다. 동점은 표적 번호가 작은 쪽, 그다음 방향 번호가 작은 쪽이다.
    /// rescueOnly가 참이면(자원 연결이 아직 먼저일 때) 자기 사제 구출 표적만 후보로 삼는다.</summary>
    /// <param name="world">현재 스냅샷이다.</param><param name="plan">전략 상태(표적 메모·제외 목록)다.</param><param name="weights">전략 가중치다.</param>
    /// <param name="reason">고른 이유 또는 고르지 못한 이유다.</param><param name="rescueOnly">구출 표적만 후보로 삼을지다.</param>
    /// <returns>고른 거점이며 없으면 Valid가 거짓이다.</returns>
    public static AiImprovedFoothold ChooseAiFoothold(AiImprovedWorld world, AiImprovedPlan plan, AiImprovedWeights weights, out AiImprovedReason reason, bool rescueOnly = false)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(weights);
        AiImprovedFoothold best = default;
        bool anyTarget = false, anyNeed = false, anyDanger = false, anyInPosition = false, anyBlocked = false;
        double standoff = Standoff(world);
        var route = new RouteCache();
        // 표적 메모를 번호 순서로 방문한다. 동점은 먼저 나온 후보가 유지된다.
        foreach (AiImprovedTargetNote note in plan.Targets)
        {
            if (rescueOnly && !note.Rescue)
            {
                continue; // 자원이 먼저일 때는 구출만 예외다.
            }

            anyTarget = true;
            if (Need(note) < weights.MinimumNeed)
            {
                continue;
            }

            anyNeed = true;
            if (IsHeld(plan, note.Sid, world.Now))
            {
                continue;
            }

            AiImprovedUnit? target = FindUnit(world, note.Sid);
            if (target is null)
            {
                continue;
            }

            double anchorDistance = NearestAnchor(world, target.X, target.Y, out double ax, out double ay);
            if (anchorDistance <= standoff)
            {
                anyInPosition = true; // 자기 다리가 이미 사거리 안에 닿은 표적은 다리 대신 배치가 맡는다.
                continue;
            }

            // 물러날 거리는 사거리 끝에서부터 안쪽으로 세 단계다. 바깥쪽 후보를 먼저 보므로 동점이면 더 안전한 바깥쪽이 남는다.
            for (int step = 0; step < RadiusCount; ++step)
            {
                double radius = Max(MinimumStandoff, standoff - RadiusStep * step);
                if (step > 0 && radius >= standoff - RadiusStep * (step - 1))
                {
                    break; // 하한에 걸려 같은 거리를 되풀이하지 않는다.
                }

                // 후보 0은 정면(자기 지면 방향), 1..8은 고정 방위다.
                for (int index = 0; index <= Directions.Length; ++index)
                {
                    double dx, dy;
                    if (index == 0)
                    {
                        dx = (ax - target.X) / anchorDistance;
                        dy = (ay - target.Y) / anchorDistance;
                    }
                    else
                    {
                        dx = Directions[index - 1][0];
                        dy = Directions[index - 1][1];
                    }

                    double x = Math.Floor(target.X + dx * radius), y = Math.Floor(target.Y + dy * radius); // 칸 좌표로 내려 판본 사이의 소수 차이를 없앤다.
                    AiImprovedReason local = AiImprovedReason.None;
                    double? score = ScorePoint(world, note, x, y, weights, ref local, route, out bool detour);
                    if (!score.HasValue)
                    {
                        if (local == AiImprovedReason.TooDangerous) anyDanger = true;
                        else if (local == AiImprovedReason.InPosition) anyInPosition = true;
                        else if (local == AiImprovedReason.Blocked) anyBlocked = true;
                        continue;
                    }

                    if (!best.Valid || score.Value > best.Score)
                    {
                        best = new AiImprovedFoothold(true, note.Sid, (float)x, (float)y, score.Value, note.Rescue, (float)x, (float)y, detour);
                    }
                }
            }
        }

        if (best.Valid && best.Detour)
        {
            // 고른 거점이 우회 거점이면 지금 보낼 경유점을 한 번 계산한다.
            RouteWaypoint(world, route.Get(world), best.X, best.Y, weights, out double wayX, out double wayY);
            best = best with { WayX = (float)wayX, WayY = (float)wayY };
        }

        if (best.Valid) reason = AiImprovedReason.Selected;
        else if (anyDanger) reason = AiImprovedReason.TooDangerous;
        else if (anyBlocked) reason = AiImprovedReason.Blocked;
        else if (anyInPosition) reason = AiImprovedReason.InPosition;
        else if (anyTarget && !anyNeed) reason = AiImprovedReason.AllCovered;
        else if (anyTarget) reason = AiImprovedReason.AllCovered; // 필요는 있으나 모두 제외 중이면 기다린다.
        else reason = AiImprovedReason.NoTarget;
        return best;
    }

    /// <summary>전략을 한 번 평가한다. 표적 메모·예정 화력·제외 목록을 갱신하고 거점을 유지/교체/해제한다. 평가 주기와 무관하게 호출 즉시 계산한다.</summary>
    /// <remarks>표적 메모 갱신 → 관문(주 적·기능·자원) → 손실 창과 후퇴·전력 열세 → 연결 거점(마무리) → 현재 거점 재평가 → 새 거점 선택 순서다.</remarks>
    /// <param name="plan">갱신할 전략 상태다.</param><param name="world">현재 스냅샷이다.</param><param name="weights">전략 가중치다.</param>
    public static void EvaluateAiImprovedPlan(AiImprovedPlan plan, AiImprovedWorld world, AiImprovedWeights weights)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(weights);
        ++plan.Counters.Evaluations;
        double now = world.Now;
        plan.Holds.RemoveAll(hold => !(hold.Until > now));
        plan.Reservations.RemoveAll(reservation => !(reservation.Until > now));
        int guns = 0;
        double ownPower = 0.0, enemyPower = 0.0;
        // 살아 있는 자기 사격 시설 수(손실 추적용)와 양쪽의 화력 합(전력 비교용)을 센다.
        foreach (AiImprovedUnit unit in world.Units)
        {
            if (unit.Kind != AiTargetKind.Gun || unit.Hp <= 0)
            {
                continue;
            }

            if (unit.Owner == world.Owner)
            {
                ++guns;
                ownPower += unit.Dps > 0.0f ? (double)unit.Dps : 0.0;
            }
            else if (IsHostileTarget(world, unit))
            {
                enemyPower += unit.Dps > 0.0f ? (double)unit.Dps : 0.0;
            }
        }

        // 지난 평가보다 줄어든 시설 하나마다 손실 시각을 적고, 창을 벗어난 기록은 버린다.
        for (int lost = plan.LastGuns - guns; lost > 0; --lost)
        {
            plan.LossTimes.Add(now);
        }

        plan.LossTimes.RemoveAll(time => now - time > weights.LossWindowSeconds);
        plan.LastGuns = guns;
        var samples = new List<AiImprovedDamageSample>(plan.Samples.Count); // 이번 평가에 살아 있는 표적의 표본만 남긴다.
        plan.Targets.Clear();
        bool rescueActive = false;
        // 살아 있는 적 표적마다 가치와 덮임을 적는다. 스냅샷이 번호 순서이므로 메모도 번호 순서다.
        foreach (AiImprovedUnit unit in world.Units)
        {
            if (!IsHostileTarget(world, unit))
            {
                continue;
            }

            bool rescue = unit.HoldsOwnPriest;
            int found = LowerBound(plan.Samples, unit.Sid, static item => item.Sid);
            AiImprovedDamageSample sample = found != plan.Samples.Count && plan.Samples[found].Sid == unit.Sid ? plan.Samples[found] : new AiImprovedDamageSample(unit.Sid, unit.Hp, now, unit.Hp, now);
            double dps = ObserveAiDamage(ref sample, unit.Hp, now, weights) + AiReservedDps(plan.Reservations, unit.Sid, now); // 실제 피해율 + 방금 배치한 시설의 예정 화력이다.
            samples.Add(sample);
            double horizon = rescue ? weights.RescueHorizonSeconds : weights.HorizonSeconds;
            var note = new AiImprovedTargetNote
            {
                Sid = unit.Sid,
                Kind = unit.Kind,
                Value = AiTargetValue(world, unit, weights),
                Rescue = rescue,
                VulnerablePriest = unit.Kind == AiTargetKind.Priest && !(unit.Owner < (uint)world.TempleAlive.Length && world.TempleAlive[unit.Owner]),
                Coverage = AiCoverage(unit.Hp, dps, horizon),
                Saturated = !rescue && dps * horizon >= weights.SaturationRatio * (unit.Hp < 1 ? 1.0 : (double)unit.Hp), // 과잉 피해는 추가 이득이 아니다.
            };
            rescueActive = rescueActive || note.Rescue;
            plan.Targets.Add(note);
        }

        plan.Samples.Clear();
        plan.Samples.AddRange(samples);
        if (plan.IdleGrantUntil > 0.0 && now >= plan.IdleGrantUntil)
        {
            // 내준 시간이 끝나면 자원 다리가 다시 한가한지부터 새로 잰다.
            plan.IdleGrantUntil = 0.0;
            plan.GeyserIdleSince = -1.0;
        }

        if (!plan.Overriding)
        {
            // 거점용으로 경로 상태를 쓰는 동안에는 자원 다리의 한가함을 관측할 수 없다.
            if (world.GeyserIdle)
            {
                if (plan.GeyserIdleSince < 0.0)
                {
                    plan.GeyserIdleSince = now;
                }
            }
            else
            {
                plan.GeyserIdleSince = -1.0;
            }

            if (plan.GeyserIdleSince >= 0.0 && now - plan.GeyserIdleSince >= weights.GeyserIdleSeconds)
            {
                plan.IdleGrantUntil = now + weights.IdleSliceSeconds;
            }
        }

        if (world.Enemy == 0)
        {
            ClearFoothold(plan);
            plan.Reason = AiImprovedReason.NoEnemy;
            return;
        }

        if (!world.MayAdvance)
        {
            ClearFoothold(plan);
            plan.Reason = AiImprovedReason.AbilityOff;
            return;
        }

        // 자원 연결이 끝났거나, 쓸 돈이 충분히 쌓였거나(거점이 이미 있으면 기준 비용만 넘어도 유지한다), 자원 다리가 오래 할 일이 없으면 공격 거점을 연다.
        long spare = (long)world.Wallet - world.BaseCost;
        bool rich = spare > weights.AttackReserve || (plan.Foothold.Valid && !plan.Foothold.Rescue && spare > 0);
        bool economyReady = world.ResourcesReady || rich || now < plan.IdleGrantUntil;
        if (!economyReady && !rescueActive)
        {
            ClearFoothold(plan);
            plan.Reason = AiImprovedReason.EconomyFirst;
            return;
        }

        if (plan.LossTimes.Count >= weights.LossLimit)
        {
            // 손해가 이어지면 전진을 멈추고 한동안 본진을 지킨다.
            if (plan.Foothold.Valid && !plan.Foothold.Rescue)
            {
                Hold(plan, plan.Foothold.Target, now + weights.FailedHoldSeconds);
            }

            plan.RetreatUntil = now + weights.RetreatSeconds;
            plan.LossTimes.Clear();
            ++plan.Counters.Losses;
        }

        bool retreating = now < plan.RetreatUntil;
        bool outgunned = enemyPower > Max(weights.ForceFloor, ownPower * weights.ForceRatio); // 훨씬 강한 적에게 다리를 대 주지 않는다.
        if ((retreating || outgunned) && !rescueActive)
        {
            ClearFoothold(plan);
            plan.Reason = retreating ? AiImprovedReason.Losses : AiImprovedReason.Outgunned;
            return;
        }

        bool rescueOnly = !economyReady || retreating || outgunned; // 자원이 먼저이거나 후퇴 중이거나 열세인 동안에는 구출 표적만 다리를 쓴다.
        AiImprovedFoothold candidate = ChooseAiFoothold(world, plan, weights, out AiImprovedReason chooseReason, rescueOnly);
        // 마무리: 사격 시설로 적을 깎아도 사제를 잡으려면 걷는 운반체가 건너갈 지면 연결이 필요하다. 우세할 때 적 신전(없으면 사제) 쪽으로 원본의 신전 연결 목표처럼 다리를 직접 잇는다.
        bool linkPossible = !rescueOnly && world.LinkTarget != 0 && !world.Linked && guns > 0 && ownPower >= enemyPower * weights.LinkForceRatio;
        bool rescueCandidate = candidate.Valid && candidate.Rescue;
        if (plan.Foothold.Valid && plan.Foothold.Link)
        {
            // 연결 거점은 표적 메모·지점 평가 대신 연결 여부만 본다.
            if (world.Linked && plan.Foothold.Target == world.LinkTarget)
            {
                Hold(plan, plan.Foothold.Target, now + weights.ReachedHoldSeconds);
                ClearFoothold(plan);
                ++plan.Counters.Reached;
                plan.Reason = AiImprovedReason.Reached;
                return;
            }

            if (linkPossible && plan.Foothold.Target == world.LinkTarget && !rescueCandidate)
            {
                // 표적이 움직였으면(사제) 좌표만 따라간다.
                plan.Foothold = plan.Foothold with { X = world.LinkX, WayX = world.LinkX, Y = world.LinkY, WayY = world.LinkY };
                plan.Reason = AiImprovedReason.Kept;
                return;
            }

            ClearFoothold(plan); // 우세를 잃었거나 표적이 사라졌다.
        }

        if (linkPossible && !rescueCandidate && !IsHeld(plan, world.LinkTarget, now))
        {
            candidate = new AiImprovedFoothold(true, world.LinkTarget, world.LinkX, world.LinkY, weights.LinkScore, false, world.LinkX, world.LinkY, false, true);
        }

        if (plan.Foothold.Valid)
        {
            AiImprovedTargetNote? note = FindNote(plan.Targets, plan.Foothold.Target);
            AiImprovedUnit? target = FindUnit(world, plan.Foothold.Target);
            if (note is null || target is null || Need(note) < weights.MinimumNeed)
            {
                ClearFoothold(plan); // 표적이 사라졌거나 이제 충분히 덮였다.
            }
            else if (plan.Foothold.Rescue != note.Rescue || (rescueOnly && !note.Rescue))
            {
                ClearFoothold(plan); // 사제가 풀려났거나 넘겨졌으면(또는 자원이 다시 먼저가 되면) 새로 고른다.
            }
            else
            {
                AiImprovedReason local = AiImprovedReason.None;
                var route = new RouteCache();
                double? rescored = ScorePoint(world, note, plan.Foothold.X, plan.Foothold.Y, weights, ref local, route, out bool detour);
                if (NearestAnchor(world, target.X, target.Y, out _, out _) <= Standoff(world))
                {
                    // 자기 다리가 표적을 사거리 안에 두었다.
                    rescored = null;
                    local = AiImprovedReason.InPosition;
                }

                if (!rescored.HasValue && local == AiImprovedReason.InPosition)
                {
                    // 자기 지면이 거점 가까이(또는 표적 사거리 안)에 닿았다.
                    Hold(plan, plan.Foothold.Target, now + weights.ReachedHoldSeconds);
                    ClearFoothold(plan);
                    ++plan.Counters.Reached;
                    plan.Reason = AiImprovedReason.Reached;
                    return;
                }

                if (!rescored.HasValue)
                {
                    ClearFoothold(plan); // 거점이 너무 위험해졌다.
                }
                else
                {
                    bool rescueSwitch = candidate.Valid && candidate.Rescue && !plan.Foothold.Rescue; // 구출은 유지 시간과 무관하게 바로 갈아탄다.
                    bool betterSwitch = candidate.Valid && (candidate.Link || (candidate.Target != plan.Foothold.Target && now - plan.FootholdSince >= weights.MinimumHoldSeconds && candidate.Score > rescored.Value * weights.SwitchRatio)); // 연결 거점은 바로 갈아탄다.
                    if (!rescueSwitch && !betterSwitch)
                    {
                        double wayX = plan.Foothold.X, wayY = plan.Foothold.Y;
                        if (detour)
                        {
                            RouteWaypoint(world, route.Get(world), plan.Foothold.X, plan.Foothold.Y, weights, out wayX, out wayY);
                        }

                        if ((float)wayX != plan.Foothold.WayX || (float)wayY != plan.Foothold.WayY)
                        {
                            // 경유점이 앞으로 옮겨 갔으면 다리가 우회로를 따라 나아간 것이다.
                            plan.LastProgress = now;
                            plan.SearchFailures = 0;
                        }

                        plan.Foothold = plan.Foothold with { WayX = (float)wayX, WayY = (float)wayY, Detour = detour, Score = rescored.Value };
                        plan.Reason = AiImprovedReason.Kept;
                        return;
                    }
                }
            }
        }

        if (candidate.Valid)
        {
            plan.Foothold = candidate;
            plan.FootholdSince = now;
            plan.LastProgress = now;
            plan.BestDistance = Far;
            plan.SearchFailures = 0;
            ++plan.Generation;
            ++plan.Counters.Selections;
            plan.Reason = AiImprovedReason.Selected;
            return;
        }

        ClearFoothold(plan);
        plan.Reason = rescueOnly && chooseReason == AiImprovedReason.NoTarget
            ? (retreating ? AiImprovedReason.Losses : outgunned ? AiImprovedReason.Outgunned : AiImprovedReason.EconomyFirst)
            : chooseReason;
    }

    /// <summary>기존 AI의 배치 표적 점수를 보정한다. 구출 표적은 크게 올리고, 핵심 표적은 유한하게 올리며, 이미 충분한 피해를 받고 있는 표적은 낮춘다.
    /// 피해율이 과잉인 표적(구출 제외)은 최소 점수 1을 돌려준다. 기존 전략이거나 메모에 없는 표적이거나 점수가 0 이하면 입력을 그대로 돌려준다.</summary>
    /// <remarks>구출 → 핵심 가산 → 중복 화력 감점 순서다.</remarks>
    /// <param name="plan">전략 상태다.</param><param name="target">표적 번호다.</param><param name="score">기존 AI의 원본 점수다.</param><param name="weights">전략 가중치다.</param>
    /// <returns>보정한 점수다.</returns>
    public static int AdjustAiDropScore(AiImprovedPlan plan, uint target, int score, AiImprovedWeights weights)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(weights);
        if (plan.Policy != AiPolicy.Improved20 || score <= 0)
        {
            return score;
        }

        AiImprovedTargetNote? note = FindNote(plan.Targets, target);
        if (note is null)
        {
            return score;
        }

        // 넘침 없이 양수 범위로 자른다.
        static int ClampScore(long value) => (int)Math.Clamp(value, 1L, int.MaxValue);
        if (note.Rescue)
        {
            ++plan.Counters.Adjusted;
            return ClampScore((long)score + weights.RescueDropBonus);
        }

        long value = score;
        if (note.Kind == AiTargetKind.Workshop) value += weights.WorkshopDropBonus;
        else if (note.Kind == AiTargetKind.Temple) value += weights.TempleDropBonus;
        else if (note.Kind == AiTargetKind.Priest && note.VulnerablePriest) value += weights.PriestDropBonus;
        else if (note.Kind == AiTargetKind.Supply) value += weights.SupplyDropBonus;
        if (note.Saturated)
        {
            // 이미 넘치게 피해를 받는 표적을 노리는 후보는 최소 점수다(다른 후보가 있으면 그쪽이 남는다).
            ++plan.Counters.Covered;
            ++plan.Counters.Adjusted;
            return 1;
        }

        if (note.Coverage >= 1.0)
        {
            // 이미 처리 가능한 표적에 대한 추가 건설은 낮게 본다.
            value /= Math.Max(1, weights.CoveredDivisor);
            ++plan.Counters.Covered;
        }
        else if (note.Coverage > 0.0)
        {
            value = (long)Math.Floor((double)value * (1.0 - weights.PartialPenalty * note.Coverage)); // 부족한 화력의 보강은 일부만 깎는다.
        }

        int result = ClampScore(value);
        if (result != score)
        {
            ++plan.Counters.Adjusted;
        }

        return result;
    }

    /// <summary>기존 AI가 "방금 성공한 배치를 한 번 더" 하려 할 때 허용할지 돌려준다. 표적이 이미 충분히 덮였으면(구출 표적 제외) 막는다.</summary>
    /// <remarks>충분히 덮인 표적에 같은 배치를 되풀이하지 않는다.</remarks>
    /// <param name="plan">전략 상태다.</param><param name="target">지난 배치의 표적 번호다.</param>
    /// <returns>허용하면 참이다.</returns>
    public static bool AllowAiRepeat(AiImprovedPlan plan, uint target)
    {
        ArgumentNullException.ThrowIfNull(plan);
        if (plan.Policy != AiPolicy.Improved20)
        {
            return true;
        }

        AiImprovedTargetNote? note = FindNote(plan.Targets, target);
        if (note is not null && !note.Rescue && note.Coverage >= 1.0)
        {
            ++plan.Counters.VetoedRepeats;
            return false;
        }

        return true;
    }

    /// <summary>거점용 다리 진행의 결과와 현재 다리 끝 좌표를 기록한다. 도달·실패·무진척 기한 초과를 판단해 거점을 해제하고 표적을 잠시 제외한다.
    /// pathValid가 거짓이면 아직 시작점이 없다는 뜻이며 진척으로 세지 않는다.</summary>
    /// <remarks>함수의 성공 반환이 아니라 다리 끝이 실제로 거점에 가까워졌는지를 진척으로 센다.</remarks>
    /// <param name="plan">전략 상태다.</param><param name="status">이번 다리 진행의 결과다.</param><param name="pathValid">다리 끝 좌표가 유효한지다.</param>
    /// <param name="pathX">다리 끝 가로다.</param><param name="pathY">다리 끝 세로다.</param><param name="now">게임 논리 시각이다.</param>
    /// <param name="bridgePeriod">다리 보충 주기(초)다.</param><param name="bridgeStock">다리 재고 목표 개수다.</param><param name="weights">전략 가중치다.</param>
    public static void NoteAiBridgeProgress(AiImprovedPlan plan, AiFootholdStatus status, bool pathValid, double pathX, double pathY, double now, double bridgePeriod, int bridgeStock, AiImprovedWeights weights)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(weights);
        if (!plan.Foothold.Valid)
        {
            return;
        }

        if (status == AiFootholdStatus.Advanced)
        {
            ++plan.Counters.BridgeTicks;
        }

        if (status == AiFootholdStatus.Failed)
        {
            // 기존 탐색의 한 번 실패는 다음 호출이 시작점부터 다시 시도한다. 연속 실패가 쌓일 때만 포기한다.
            if (++plan.SearchFailures >= weights.SearchFailureLimit)
            {
                FailFoothold(plan, now, weights);
            }

            return;
        }

        if (status == AiFootholdStatus.Advanced && pathValid)
        {
            double distance = Distance(pathX, pathY, plan.Foothold.X, plan.Foothold.Y);
            if (distance <= weights.ArriveDistance)
            {
                Hold(plan, plan.Foothold.Target, now + weights.ReachedHoldSeconds);
                ClearFoothold(plan);
                ++plan.Counters.Reached;
                plan.Reason = AiImprovedReason.Reached;
                return;
            }

            if (distance < plan.BestDistance - 0.5)
            {
                plan.BestDistance = distance;
                plan.LastProgress = now;
                plan.SearchFailures = 0;
            }
        }

        double period = bridgePeriod > 1.0 ? bridgePeriod : 1.0;
        double stock = bridgeStock > 1 ? (double)bridgeStock : 1.0;
        if (now - plan.LastProgress > weights.StallBaseSeconds + weights.StallPerPiece * period * stock)
        {
            FailFoothold(plan, now, weights); // 재고 보충을 기다리는 시간보다 길게 멈추면 정체다.
        }
    }

    /// <summary>방금 배치한 시설의 예정 화력을 표적에 예약한다. 다음 평가부터 같은 표적의 덮임에 반영된다.</summary>
    /// <remarks>상한을 넘으면 가장 오래된 예약부터 버린다.</remarks>
    /// <param name="plan">전략 상태다.</param><param name="target">표적 번호다.</param><param name="dps">예정 초당 피해다.</param><param name="now">게임 논리 시각이다.</param><param name="weights">전략 가중치다.</param>
    public static void NoteAiDeployment(AiImprovedPlan plan, uint target, float dps, double now, AiImprovedWeights weights)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(weights);
        if (plan.Policy != AiPolicy.Improved20 || target == 0 || !(dps > 0.0f))
        {
            return;
        }

        if (plan.Reservations.Count >= MaximumReservations)
        {
            plan.Reservations.RemoveAt(0);
        }

        plan.Reservations.Add(new AiImprovedReservation(target, dps, now + weights.ReservationSeconds));
        ++plan.Counters.Deployments;
    }

    /// <summary>관측용 한 줄 요약이다(정책·결론·거점·횟수). 탭으로 구분하며 로그와 상태 덤프가 같은 형식을 쓴다.</summary>
    /// <remarks>소수는 내림한 정수로만 적어 판본·플랫폼의 서식 차이를 피한다.</remarks>
    /// <param name="plan">전략 상태다.</param>
    /// <returns>탭으로 구분한 20칸 한 줄이다.</returns>
    public static string DescribeAiImprovedPlan(AiImprovedPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        var text = new StringBuilder(AiPolicyName(plan.Policy));
        // 탭과 십진 정수 한 칸을 붙인다.
        void Add(long value) => text.Append('\t').Append(value.ToString(CultureInfo.InvariantCulture));
        text.Append('\t').Append(AiImprovedReasonName(plan.Reason));
        Add(plan.Foothold.Valid ? 1 : 0);
        Add(plan.Foothold.Target);
        Add((long)Math.Floor(plan.Foothold.X));
        Add((long)Math.Floor(plan.Foothold.Y));
        Add((long)Math.Floor(plan.Foothold.Score));
        Add(plan.Foothold.Rescue ? 1 : 0);
        Add(plan.Counters.Evaluations);
        Add(plan.Counters.Selections);
        Add(plan.Counters.Reached);
        Add(plan.Counters.Failed);
        Add(plan.Counters.Losses);
        Add(plan.Counters.BridgeTicks);
        Add(plan.Counters.Adjusted);
        Add(plan.Counters.Covered);
        Add(plan.Counters.VetoedRepeats);
        Add(plan.Counters.Deployments);
        Add(plan.Targets.Count);
        Add(plan.Holds.Count);
        return text.ToString();
    }
}
