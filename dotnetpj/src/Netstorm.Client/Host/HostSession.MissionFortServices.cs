// 미션 Fort 파일 선택·읽기 경계를 세션 생성자에 묶는 모듈이다.
using Netstorm.Client.Mission;

// 미션 Fort 파일 선택·읽기 경계를 세션 생성자에 묶는 네임스페이스다. 2026-12-08 1.917에서 R6 SL-9 (a)용으로 추가했다.
namespace Netstorm.Client.Host;

/// <summary>미션 Fort 경로 선택과 Template 읽기 경계를 세션 수명에 빌리는 실제 서비스 묶음이다.</summary>
/// <remarks>2026-12-08 1.917에서 R6 SL-9 (a) 파일 선택·읽기 경계용으로 추가했다.
/// 근거: cpppj <c>src/client/RawCampaignSession.h</c> 220~225행의 <c>RawCampaignSessionServices</c> 중
/// <c>missionFortFileSelect</c>·<c>missionFortLoad</c>·<c>missionFortImage</c>·<c>missionFortFileName</c>·<c>missionFortRequest</c> 대목이다.
/// 선택은 파일을 열지 않고 읽기만 실제 선택 source에서 일어나며, 이후 로그인 단계(b~d)에서 같은 묶음을 소비한다.</remarks>
public sealed record HostSessionMissionFortServices
{
    /// <summary>논리 요새 이름으로 실제 파일 경로를 먼저 고르고 읽기는 늦추는 선택자다.</summary>
    /// <remarks>2026-12-08 1.917에서 추가했다. 파일을 미리 읽지 않으며 같은 이름 manager는 I/O 없이 보존한다.</remarks>
    public required MissionFortFileSelector FileSelect { get; init; }

    /// <summary>실제 파일의 권한·거부·진단 경계다.</summary>
    /// <remarks>2026-12-08 1.917에서 추가했다. 선택·읽기 단계에서는 연결만 보관하고 호출하지 않으며 설치 단계(b~d)에서 잇는다.</remarks>
    public required TemplateFileLoadHooks FileLoad { get; init; }
}

/// <summary>미션 Fort 선택·읽기 묶음의 실제 세션 바인딩과 첫 읽기 동작을 둔다.</summary>
public sealed partial class HostSession
{
    /// <summary>생성자에서 빌린 미션 Fort 선택·읽기 묶음이다. 없으면 첫 읽기를 거부한다.</summary>
    /// <remarks>2026-12-08 1.917에서 추가했다.</remarks>
    private HostSessionMissionFortServices? _missionFortServices;

    /// <summary>첫 읽기에서 보관한 실제 Fort 파일 원문이다. 이후 로그인 단계에서 설치한다.</summary>
    /// <remarks>2026-12-08 1.917에서 추가했다.</remarks>
    private byte[]? _missionFortImage;

    /// <summary>첫 읽기에서 선택한 실제 파일 경로다. 이후 로그인 단계에서 같은 읽기를 가리킨다.</summary>
    /// <remarks>2026-12-08 1.917에서 추가했다.</remarks>
    private string? _missionFortFileName;

    /// <summary>묶은 미션 Fort 선택·읽기 장치다. 없으면 첫 읽기를 거부한다.</summary>
    /// <remarks>2026-12-08 1.917에서 추가했다.</remarks>
    public HostSessionMissionFortServices? MissionFortServices => _missionFortServices;

    /// <summary>첫 읽기에서 보관한 실제 Fort 파일 원문이다. 읽기 전 조회는 거부한다.</summary>
    /// <remarks>2026-12-08 1.917에서 추가했다.</remarks>
    public byte[] MissionFortImage => _missionFortImage ?? throw new InvalidOperationException("미션 Fort 첫 읽기 미완료");

    /// <summary>첫 읽기에서 선택한 실제 파일 경로다. 읽기 전 조회는 거부한다.</summary>
    /// <remarks>2026-12-08 1.917에서 추가했다.</remarks>
    public string MissionFortFileName => _missionFortFileName ?? throw new InvalidOperationException("미션 Fort 첫 읽기 미완료");

    /// <summary>선택한 논리 요새의 실제 Fort 파일 이미지를 읽어 세션에 보관한다.</summary>
    /// <param name="logicalFort">선택할 논리 요새 이름이다.</param>
    /// <returns>같은 읽기의 파일 이미지와 실제 경로다.</returns>
    /// <remarks>2026-12-08 1.917에서 추가했다. 선택은 파일을 열지 않고 읽기는 실제 선택 source에서만 일어난다.
    /// 부재·빈 이미지·외부 I/O 예외는 그대로 전파하며 Template 저장소와 세션 상태를 바꾸지 않는다(무상태).
    /// Template 설치와 이후 로그인 단계는 R6 (b~d)에서 잇는다.</remarks>
    public MissionFortSourceImage PrepareMissionFortImage(string logicalFort)
    {
        // 묶음을 빌리지 않은 세션의 첫 읽기를 거부한다
        HostSessionMissionFortServices services = _missionFortServices ?? throw new InvalidOperationException("미션 Fort 선택 장치 미연결");
        // 경로를 먼저 고르고 파일을 열지 않는다
        MissionFortFileSelection selection = services.FileSelect(logicalFort);
        // 실제 읽기는 선택 source에서만 일어나며 예외를 그대로 전파한다
        byte[]? image = selection.Read();
        // 부재·빈 이미지를 원본 fallback이나 전역 공개로 바꾸지 않는다
        if (image is null || image.Length == 0)
        {
            throw new InvalidDataException("미션 Fort 선택 읽기 실패: " + selection.FileName);
        }

        // 성공한 읽기의 원문과 실제 경로를 이후 단계용으로 보관한다
        _missionFortImage = image;
        _missionFortFileName = selection.FileName;
        return new MissionFortSourceImage { Image = image, FileName = selection.FileName };
    }
}
