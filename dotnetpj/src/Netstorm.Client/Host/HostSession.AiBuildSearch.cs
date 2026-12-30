using Netstorm.Core.Original;

// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 HostSession 형식이 있다.
namespace Netstorm.Client.Host;

// AI 배치·사제 탐색을 같은 실제 본체·TYPE·spots에 연결한다.
public sealed partial class HostSession
{
    /// <summary>같은 본체·TYPE·spots를 빌리는 실제 배치 탐색 본체다.</summary>
    private RawAiBuildSearch? _aiBuildSearch;

    /// <summary>조립한 배치 탐색 본체를 빌려준다. 조립 전에는 명시 오류다.</summary>
    public RawAiBuildSearch AiBuildSearch => _aiBuildSearch ?? throw new InvalidOperationException("AI 배치 탐색 미연결");

    /// <summary>같은 본체·TYPE·spots에 배치 탐색 본체를 연결한다.</summary>
    /// <param name="types">같은 실제 TYPE 표다. 지형 Pop 장치와 같은 인스턴스여야 한다.</param>
    /// <remarks>2026-12-10 1.967에서 R6-live4c 배치 탐색 결선용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSession.cpp</c> 2975행의 <c>AiBuildSearchHooks</c> 조립과 367행의 <c>kAiSearchTypeBase</c>(0x6b000000)다.
    /// 벽시각은 DN 런타임과 같이 게임 시각(<c>ProcessTime.Value</c>)을 쓴다. MayPlace 갈래는 장기 owner가 호출마다 새로고침하므로 별도 준비가 없고, 원문 배치 직전 <c>PrepareConstruction</c>의 요청 행은 2026-12-13 R6-G3에서 <c>PrepareWorldConstructionRequest</c>로 이었다.</remarks>
    private void BuildAiBuildSearchDevice(IReadOnlyList<OriginalTypeRecord> types)
    {
        if (_aiBuildSearch is not null)
        {
            throw new InvalidOperationException("AI 배치 탐색 장치 중복 연결");
        }

        byte[] spots = _terrainSpots ?? throw new InvalidOperationException("AI 배치 탐색 지형 spots 미연결");
        _aiBuildSearch = new RawAiBuildSearch(AiBrainMemory, types, spots, 0x6b000000u,
            new AiBuildSearchHooks
            {
                Wall = () => ProcessTime.Value,
                // 개선 AI의 건설 탐색 중이면 후보마다 사제 안전 판단을 거친다. 2026-12-29 DN 2.503
                MayPlace = query => _aiSafetySearch != 0 ? PriestGuard.Candidate(_aiSafetySearch, AiImprovedRead(AiBrainMemory.Bytes(_aiSafetySearch), 0x29c), query.X, query.Y, () => MayPlaceMissionFortGameplay(query)) : MayPlaceMissionFortGameplay(query),
            });
    }
}
