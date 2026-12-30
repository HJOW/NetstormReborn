using Netstorm.Client.Host;
using Netstorm.Client.Mission;
using Netstorm.Core.Original;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 HostSessionMissionFortServicesTests 형식이 있다.
namespace Netstorm.Client.Tests;

// R6 SL-9 (a) 미션 Fort 파일 선택·읽기 경계 바인딩을 검사하는 클래스다.
// 2026-12-08 1.917에서 추가했다.
// 근거: cpppj tests/CampaignMissionReloadSourceTests.inc의 SelectedMissingEmptyAndThrowKeepGlobalManagerAbsent다.
// 선택은 파일을 열지 않고 읽기만 실제 선택 source에서 일어나며, 부재·빈 이미지·외부 예외는 Template 저장소를 바꾸지 않고 전파한다.
public sealed class HostSessionMissionFortServicesTests
{
    /// <summary>선택 장치를 묶은 세션을 만든다. Template 저장소는 세션 기본 소유자를 쓴다.</summary>
    /// <param name="services">묶을 선택·읽기 장치다. null이면 묶지 않는다.</param>
    /// <returns>만든 세션이다.</returns>
    private static HostSession NewSession(HostSessionMissionFortServices? services = null)
    {
        return new HostSession(new Kernel(), new GameRandom(1u), new CrtRandom(), missionFortServices: services);
    }

    /// <summary>선택 장치를 묶은 세션의 선택·읽기 묶음을 만든다. 호출 수를 센다.</summary>
    /// <param name="calls">선택 호출 수를 세는 상자다.</param>
    /// <param name="mode">0이면 부재 예외, 1이면 빈 이미지, 2이면 외부 I/O 예외를 낸다.</param>
    /// <returns>만든 묶음이다.</returns>
    private static HostSessionMissionFortServices MakeServices(int[] calls, int mode)
    {
        return new HostSessionMissionFortServices
        {
            FileSelect = _ =>
            {
                calls[0]++;
                return new MissionFortFileSelection
                {
                    FileName = "missing/WorkingReload483.fort",
                    Read = () => mode switch
                    {
                        0 => throw new FileNotFoundException("선택한 작업본 없음"),
                        1 => [],
                        _ => throw new IOException("선택한 작업본 읽기 실패"),
                    },
                };
            },
            FileLoad = new TemplateFileLoadHooks(),
        };
    }

    /// <summary>묶지 않은 세션의 첫 읽기는 선택 source를 부르지 않고 거부한다.</summary>
    [Fact]
    public void PrepareWithoutServicesThrowsBeforeSelection()
    {
        int calls = 0;
        var session = NewSession();
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => session.PrepareMissionFortImage("WorkingReload483"));
        Assert.Contains("미연결", error.Message);
        Assert.Equal(0, calls);
        Assert.Null(session.MissionFortServices);
    }

    /// <summary>부재·빈 이미지·외부 예외는 Template 저장소를 바꾸지 않고 전파하며 무상태로 반복된다.</summary>
    /// <param name="mode">0이면 부재 예외, 1이면 빈 이미지, 2이면 외부 I/O 예외다.</param>
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void MissingEmptyAndThrowKeepTemplateAbsent(int mode)
    {
        int[] calls = [0];
        var session = NewSession(MakeServices(calls, mode));
        if (mode == 1)
        {
            Assert.Throws<InvalidDataException>(() => session.PrepareMissionFortImage("WorkingReload483"));
        }
        else
        {
            Assert.ThrowsAny<IOException>(() => session.PrepareMissionFortImage("WorkingReload483"));
        }

        Assert.Equal(1, calls[0]);
        Assert.Equal(0, session.Templates.OwnedImages);
        Assert.ThrowsAny<Exception>(() => session.PrepareMissionFortImage("WorkingReload483"));
        Assert.Equal(2, calls[0]);
        Assert.Equal(0, session.Templates.OwnedImages);
    }

    /// <summary>성공한 읽기는 같은 원문과 실제 경로를 보관하고 Template 설치는 하지 않는다.</summary>
    [Fact]
    public void SuccessStoresImageWithoutTemplateInstall()
    {
        byte[] image = [0x46, 0x4F, 0x52, 0x54];
        var services = new HostSessionMissionFortServices
        {
            FileSelect = _ => new MissionFortFileSelection { FileName = "maps/WorkingReload483.fort", Read = () => image },
            FileLoad = new TemplateFileLoadHooks(),
        };
        var session = NewSession(services);
        MissionFortSourceImage selected = session.PrepareMissionFortImage("WorkingReload483");
        Assert.Same(image, selected.Image);
        Assert.Equal("maps/WorkingReload483.fort", selected.FileName);
        Assert.Same(image, session.MissionFortImage);
        Assert.Equal("maps/WorkingReload483.fort", session.MissionFortFileName);
        Assert.Equal(0, session.Templates.OwnedImages);
    }
}
