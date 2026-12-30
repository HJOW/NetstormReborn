using Netstorm.Client.Host;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 HostSessionMissionFortLoginTests 형식이 있다.
namespace Netstorm.Client.Tests;

// R6 SL-9 (b) 미션 Fort 로컬 로그인 시작·단계·완료 판정을 검사하는 클래스다.
// 2026-12-08 1.918에서 추가했다.
// 근거: cpppj src/client/RawCampaignSession.cpp의 BeginLocalConnection·LocalConnectionReady·LocalConnectionPhase·PollLocalConnectionState다.
// 전송·상태기계 본체가 붙기 전까지 단계는 0에 머물고 완료는 거짓이다.
public sealed class HostSessionMissionFortLoginTests
{
    /// <summary>선택 장치를 묶은 세션을 만든다. 로그인 본체는 시작하지 않는다.</summary>
    /// <returns>만든 세션이다.</returns>
    private static HostSession NewSession()
    {
        var services = new HostSessionMissionFortServices
        {
            FileSelect = _ => throw new InvalidOperationException("선택 미사용"),
            FileLoad = new TemplateFileLoadHooks(),
        };
        return new HostSession(new Kernel(), new GameRandom(1u), new CrtRandom(), missionFortServices: services);
    }

    /// <summary>묶음 없는 세션의 시작을 계약 오류로 거부하고 상태를 바꾸지 않는다.</summary>
    [Fact]
    public void BeginWithoutServicesThrowsContractError()
    {
        var session = new HostSession(new Kernel(), new GameRandom(1u), new CrtRandom());
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => session.BeginMissionFortLogin(false));
        Assert.Contains("새수명/장치 계약", error.Message);
        Assert.Equal(0u, session.LocalConnectionPhase);
        Assert.False(session.LocalConnectionReady());
        Assert.False(session.PollMissionFortLoginState());
    }

    /// <summary>시작하면 단계 0·알려진 owner 해제로 두고 완료·진행을 열지 않는다.</summary>
    [Fact]
    public void BeginInitializesPhaseZeroAndClearsPlayerKnown()
    {
        HostSession session = NewSession();
        session.MissionPlayer.PlayerKnown = 1u;
        session.BeginMissionFortLogin(false);
        Assert.Equal(0u, session.LocalConnectionPhase);
        Assert.Equal(0u, session.MissionPlayer.PlayerKnown);
        Assert.False(session.LocalConnectionReady());
        Assert.False(session.PollMissionFortLoginState());
    }

    /// <summary>중복 시작을 거부하고 첫 로그인 상태를 유지한다.</summary>
    [Fact]
    public void DoubleBeginThrowsAndKeepsFirstLogin()
    {
        HostSession session = NewSession();
        session.BeginMissionFortLogin(false);
        Assert.Throws<InvalidOperationException>(() => session.BeginMissionFortLogin(false));
        Assert.Equal(0u, session.LocalConnectionPhase);
        Assert.False(session.LocalConnectionReady());
    }

    /// <summary>적재 뒤 시작을 거부한다. 적재는 로그인 시작보다 먼저다.</summary>
    [Fact]
    public void BeginAfterLoadThrows()
    {
        HostSession session = NewSession();
        session.Load(new HostSessionLoadHooks
        {
            Building = () => { },
            Motion = () => { },
            RuntimeLoad = () => { },
            Devastation = () => { },
            CarrierDrop = () => { },
            PriestPrayer = () => { },
            Builder = () => { },
            Placement = () => { },
            Cursor = () => { },
        });
        Assert.Throws<InvalidOperationException>(() => session.BeginMissionFortLogin(false));
        Assert.Equal(0u, session.LocalConnectionPhase);
        Assert.False(session.LocalConnectionReady());
    }

    /// <summary>전송 본체가 붙기 전까지 완료는 거짓이다.</summary>
    [Fact]
    public void ReadyStaysFalseBeforeFourteen()
    {
        HostSession session = NewSession();
        session.BeginMissionFortLogin(false);
        session.MissionPlayer.PlayerKnown = 1u;
        Assert.False(session.LocalConnectionReady());
        Assert.False(session.PollMissionFortLoginState());
    }
}
