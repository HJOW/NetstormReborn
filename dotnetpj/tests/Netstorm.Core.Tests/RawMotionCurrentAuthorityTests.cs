using Netstorm.Core.Original;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 RawMotionCurrentAuthorityTests 형식이 있다.
namespace Netstorm.Core.Tests;

// 운반체·사제 이동의 현재 권한·모드 대조를 고정한다. 2026-12-16 DN-CP1467~1471에서 추가했다.
public sealed class RawMotionCurrentAuthorityTests
{
    /// <summary>운반체 도착의 현재 권한이 낡은 사본을 덮어쓴다.</summary>
    /// <remarks>CP1468 CarrierArrival_CurrentAuthorityOverridesStaleSnapshot 대응이다. DN 도착은 CurrentBoss로 읽어 같은 결함이 없다.</remarks>
    [Fact]
    public void CarrierArrivalCurrentAuthorityOverridesStaleSnapshot()
    {
        // 낡은 true 사본과 현재 false 조회를 둔다.
        bool boss = false;
        var state = new CarrierArrivalState { Boss = true, SharedBoss = () => boss };
        Assert.False(state.CurrentBoss());
        // 현재 권한이 바뀌면 생성 없이도 다음 관문에서 다시 읽는다.
        boss = true;
        Assert.True(state.CurrentBoss());
        // 낡은 사본을 반대로 바꿔도 현재 조회가 우선한다.
        state.Boss = false;
        Assert.True(state.CurrentBoss());
    }

    /// <summary>운반체 도착이 선행 효과 뒤 현재 권한을 다시 읽는다.</summary>
    /// <remarks>CP1468 CarrierArrival_RequeriesAuthorityAfterCurrentPlayerEffect 대응이다. 서버 전용 생성 생략의 전제다.</remarks>
    [Fact]
    public void CarrierArrivalRequeriesAuthorityAfterEffect()
    {
        // 선행 Player 효과를 같은 변수로 흉내 낸다.
        bool boss = true;
        var state = new CarrierArrivalState { Boss = true, SharedBoss = () => boss };
        Assert.True(state.CurrentBoss());
        boss = false;
        Assert.False(state.CurrentBoss());
        boss = true;
        Assert.True(state.CurrentBoss());
    }

    /// <summary>사제 정지·경로 정리의 현재 권한이 낡은 사본을 덮어쓴다.</summary>
    /// <remarks>CP1470 PriestHaltTests·PathCleanupTests 대응이다. DN 세 상태는 각 관문에서 CurrentBoss를 읽는다.</remarks>
    [Fact]
    public void PriestHaltAndPathCleanupCurrentAuthorityOverridesStale()
    {
        bool boss = false;
        var halt = new PriestHaltState { Boss = true, SharedBoss = () => boss };
        var cleanup = new PathCleanupState { Boss = true, SharedBoss = () => boss };
        Assert.False(halt.CurrentBoss());
        Assert.False(cleanup.CurrentBoss());
        // 선행 효과 뒤 재조회를 확인한다.
        boss = true;
        Assert.True(halt.CurrentBoss());
        Assert.True(cleanup.CurrentBoss());
        // 낡은 사본을 바꿔도 현재 조회가 우선한다.
        halt.Boss = false; cleanup.Boss = false;
        Assert.True(halt.CurrentBoss());
        Assert.True(cleanup.CurrentBoss());
    }

    /// <summary>사제 정지의 전투 모드와 두 운반체 TYPE가 현재값을 읽는다.</summary>
    /// <remarks>CP1471 정지 battle·carrierType·nuggetCarrierType 대응이다. DN HostSession.PathParents가 현재 owner를 건다.</remarks>
    [Fact]
    public void PriestHaltCurrentModesOverrideStale()
    {
        // 낡은 사본과 반대의 현재값을 둔다.
        bool battle = true;
        var carrierBox = new UIntBox { Value = 111 };
        var nuggetBox = new UIntBox { Value = 222 };
        var state = new PriestHaltState { Battle = false, CarrierType = 156, NuggetCarrierType = 187, SharedBattle = () => battle, SharedCarrierType = carrierBox, SharedNuggetCarrierType = nuggetBox };
        Assert.True(state.CurrentBattle());
        Assert.Equal(111u, state.CurrentCarrierType());
        Assert.Equal(222u, state.CurrentNuggetCarrierType());
        // 현재값이 바뀌면 생성 없이도 다시 읽는다.
        battle = false; carrierBox.Value = 133; nuggetBox.Value = 135;
        Assert.False(state.CurrentBattle());
        Assert.Equal(133u, state.CurrentCarrierType());
        Assert.Equal(135u, state.CurrentNuggetCarrierType());
    }

    /// <summary>사제 도착의 적재·중립 억제·권한이 현재값을 읽는다.</summary>
    /// <remarks>CP1471 도착 loading·suppressNeutralReturn 대응이다. 도착 권한은 기존 PriestArrivalNeutralReturn 사례와 함께 고정한다.</remarks>
    [Fact]
    public void PriestArrivalCurrentModesOverrideStale()
    {
        // 낡은 사본과 반대의 현재값을 둔다.
        bool loading = true, suppress = true, boss = false;
        var state = new PriestArrivalState { Boss = true, Loading = false, SuppressNeutralReturn = false, SharedBoss = () => boss, SharedLoading = () => loading, SharedSuppressNeutralReturn = () => suppress };
        Assert.False(state.CurrentBoss());
        Assert.True(state.CurrentLoading());
        Assert.True(state.CurrentSuppressNeutralReturn());
        // 선행 효과 뒤 재조회를 확인한다.
        boss = true; loading = false; suppress = false;
        Assert.True(state.CurrentBoss());
        Assert.False(state.CurrentLoading());
        Assert.False(state.CurrentSuppressNeutralReturn());
    }
}
