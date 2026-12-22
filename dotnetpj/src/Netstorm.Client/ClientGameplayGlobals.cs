using Netstorm.Core.Original;

// 현재 미션이 빌리는 장기 게임 전역의 주소를 유지한다.
namespace Netstorm.Client;

/// <summary>사제 회복·HP·이동이 공유하는 ClientGameplayGlobals의 전역 소유 부분이다.</summary>
/// <remarks>cpppj client/ClientGameplayGlobals의 GameAux/Authority/PatchSample/PatchDiagnostic 대응이다.
/// 커서·선택·Runtime 대여 등 나머지 부분은 해당 규칙 이식 시 추가한다.</remarks>
public sealed partial class ClientGameplayGlobals
{
    /// <summary>세션을 교체해도 섬 미리보기 최초 팔레트 분류를 보존한다.</summary>
    public TerrainBitmapState TerrainBitmaps { get; } = new();

    /// <summary>같은 현재 사제TYPE·1/4HP·이동 역할을 소유한다.</summary>
    public RawGameAuxState GameAux { get; } = new();

    /// <summary>현재 서버와 boss를 같은 주소에서 읽고 쓰는 소유자다.</summary>
    public RawAuthorityState Authority { get; } = new();
    /// <summary>00595078의 최초 BSS0 회수 제한 signed DWORD다. World 반납으로 초기화하지 않는다.</summary>
    public IntBox DenySalvageBox { get; } = new();
    /// <summary>0059507c의 최초 BSS0 승천 제한 signed DWORD다. Start/메뉴/Guide 소멸이 공유한다.</summary>
    public IntBox DenyAscendBox { get; } = new();

    /// <summary>선택·강조·P/R 입력과 State 목록 정리가 공유하는 장기 실제 전역이다.</summary>
    public ClientUserSelectionGlobals Selection { get; } = new();

    /// <summary>00541250의 최초126이며 공장 고정프레임과 연구/업그레이드가 공유하는 현재 아웃포스트 TYPE다.</summary>
    public UIntBox OutpostTypeBox { get; } = new() { Value = 126 };

    /// <summary>World가 바뀌어도 되감지 않는 Player Deck의 장기 주소/블록 저장소다.</summary>
    public RawProductionDeckStorage ProductionDeckStorage { get; } = new();
    /// <summary>현재 메뉴/튜토리얼/생산이 공유하는256DWORD 금지 표다.0은 허용이다.</summary>
    public uint[] ProductionRestrictions { get; } = new uint[256];
    /// <summary>0054db14의 현재 전체 Deck 모드 DWORD다.</summary>
    public UIntBox FullDeckBox { get; } = new();
    /// <summary>00542640의 현재 Fort 적재 genus 마스크다. 최초 PE 값이며 Editor 공통 진입이 전체 허용으로 쓴다.</summary>
    public UIntBox FortKeepGenus { get; } = new() { Value = 0x40480002 };
    /// <summary>005453ac의 현재 다리 수명 숫자 표시 및 붕괴 갱신 진단 DWORD다.</summary>
    public UIntBox BridgeLifeNumbers { get; } = new();
    /// <summary>0052f964의 현재 signed 다리 대피 경계이며 최초7을 미션 교체 뒤에도 보존한다.</summary>
    public IntBox BridgeAvoidLife { get; } = new() { Value = 7 };
    /// <summary>005412bc의 무료 기술 역할이며 최초 Mog153이다.</summary>
    public UIntBox FreeTechnologyTypeBox { get; } = new() { Value = 153 };
    /// <summary>00541088의 현재 내용물 Form 역할이며 최초6이다.</summary>
    public UIntBox ContentFormTypeBox => ProductionFinder.ContainedTypeBox;
    /// <summary>0054107c의 현재 GumpForm 역할이며 최초3이다.</summary>
    public UIntBox GumpFormTypeBox { get; } = new() { Value = 3 };
    /// <summary>005427bc의 현재 Player 내용물 통지 사건이다.</summary>
    public UIntBox ContentEventBox { get; } = new() { Value = 0x02000031 };
    /// <summary>종속 해제 UI가 원문 입력 큐에 넣는 현재 사건이다.</summary>
    public UIntBox ContentRemovalEventBox { get; } = new() { Value = 0x02000039 };
    /// <summary>005c89c4의 현재 조건부 SP 검사 횟수다.</summary>
    public UIntBox ContentMoneyChecksBox { get; } = new();
    /// <summary>005c85d4의 현재 저장 게임 관문이다.복원 흐름과 내용물 통지가 공유한다.</summary>
    public BoolBox SavedGameBox { get; } = new();
    /// <summary>005453e8의 현재 폭탄 획득 시각 효과 억제 DWORD다.</summary>
    public UIntBox ContentBombBlockedBox { get; } = new();
    /// <summary>00595450의 이전 소유자별 사제 포획 안내 기한이다. 세션 교체에서 초기화하지 않는다.</summary>
    public double[] PriestTakenDeadlines { get; } = new double[9];
    /// <summary>내용물 화면 투영이 읽는 현재59a91c/920의 두 픽셀 원점이다.</summary>
    public int[] ContentScreenOrigin => Camera.Snapshot.Pixels;

    /// <summary>00540cb8의 최초 DWORD6이다. 사제 표본 쓰기 후 마지막 값을 미션 반납 뒤에도 보존한다.</summary>
    public UIntBox PatchSample { get; } = new() { Value = 6 };

    /// <summary>005318ec의 최초 DWORD6이다. 회복 추적 쓰기와 후속 정책이 같은 현재값을 빌린다.</summary>
    public UIntBox PatchDiagnostic { get; } = new() { Value = 6 };

    /// <summary>미션 교체 뒤에도 같은 원문 최근실패비트/TYPE를 보존하는 SID 진단 owner다.</summary>
    public RawSidRobustDiagnostics SidRobustDiagnostics { get; } = new();

    /// <summary>0052f488의 실제 공급 반경이다. 옵션·커서·AI가 같은 주소에서 읽고 쓴다.</summary>
    /// <remarks>2026-11-24 0.959에서 R4-6 0x67 전투 옵션 공급 범위 결선용으로 추가했다. 근거: cpppj client/ClientGameplayGlobals.h ManaRadius(최초 22).</remarks>
    public float ManaRadius { get; set; } = 22.0f;

    /// <summary>005425f4의 현재 4float 선택표다. 옵션 해석이 같은 표를 읽는다.</summary>
    /// <remarks>2026-11-24 0.959에서 추가했다. 근거: cpppj client/ClientGameplayGlobals.h ManaRanges(최초 14/22/30/38).</remarks>
    public float[] ManaRanges { get; } = [14f, 22f, 30f, 38f];

    /// <summary>같은 공급 제곱 반경이다(energy.radiusSquared). 옵션 해석이 같은 값을 쓴다.</summary>
    /// <remarks>2026-11-24 0.959에서 추가했다. 근거: cpppj o/RawMissionBattleOptions.cpp UpdateMissionOptionSupplyRange의 squared 쓰기.</remarks>
    public float ManaRadiusSquared { get => Energy.RadiusSquared; set => Energy.RadiusSquared = value; }

    /// <summary>005318e8의 현재 게임 포트 DWORD다. 상태/일반 로그인/메타 listener가 같은 주소에서 읽는다.</summary>
    /// <remarks>2026-11-24 0.951에서 R4-6 배틀 시작 수신 결선용으로 추가했다. 근거: cpppj client/ClientGameplayGlobals.h GameServerPort(최초 6799).</remarks>
    public UIntBox GameServerPort { get; } = new() { Value = 6799 };

    /// <summary>00594fc4의 별도 현재 DWORD다. battle과 fort bool과 합치지 않는다. 최초 BSS0이다.</summary>
    /// <remarks>2026-11-25 0.987에서 RU-3b NSInfo 플레이어 입력 결선용으로 추가했다. 근거: cpppj client/ClientGameplayGlobals.h stateAuxFC4_. 자기 특수 슬롯 변경 때만 쓴다.</remarks>
    public UIntBox StateAuxFC4 { get; } = new();

    /// <summary>간헐천 기본 자원량을 현재 미션 난이도·범위에 맞춰 조정하는 현재 호출자다.</summary>
    /// <remarks>2026-12-22 2.356에서 CPP1493의 DifficultyGeyserCapacity 연결용으로 추가했다.
    /// 연결되지 않은 검사·독립 장면은 원래 옵션 값을 그대로 사용한다.</remarks>
    public Func<int, int>? DifficultyGeyserCapacity { get; set; }
}
