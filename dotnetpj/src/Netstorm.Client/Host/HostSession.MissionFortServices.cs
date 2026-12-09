// 미션 Fort 파일 선택·읽기 경계를 세션 생성자에 묶는 모듈이다.
using System.Buffers.Binary;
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

    /// <summary>첫 읽기에서 고른 논리 요새 이름이다. 상태 13의 미설치 Fort 다시 읽기가 같은 선택자로 다시 고른다.</summary>
    /// <remarks>2026-12-08 1.952에서 R6 SL-9d1 미설치 Fort 읽기 제품 결선용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSessionLogin.inc</c> 93~96행의 <c>Reload</c>는 현재 선택기로 다시 고른다.</remarks>
    private string? _missionFortLogical;

    /// <summary>묶은 미션 Fort 선택·읽기 장치다. 없으면 첫 읽기를 거부한다.</summary>
    /// <remarks>2026-12-08 1.917에서 추가했다.</remarks>
    public HostSessionMissionFortServices? MissionFortServices => _missionFortServices;

    /// <summary>제품 State7 부모가 설치한 미션 세션에 미션 Fort 선택·읽기 묶음을 뒤늦게 붙인다.</summary>
    /// <param name="services">같은 미션 대본의 실제 선택자와 읽기 경계다.</param>
    /// <remarks>2026-12-10 1.957에서 R6 SL-9d2b 제품 로그인 시작용으로 추가했다.
    /// 근거: cpppj <c>src/client/UberGump.cpp:1239</c>의 10.78 미션 월드 적재가 같은 부모에서
    /// <c>PrepareLocalConnectionForState</c>(=`Begin(true)`)로 미션 Fort 로그인을 시작하는 순서다.
    /// 메뉴 경로 제품 세션은 H-3a `BuildMissionSession`으로 먼저 월드를 설치하므로 생성자 묶음이 없고,
    /// 로그인 시작 직전에 같은 미션 대본의 선택자로 붙인다. 이미 묶었거나 로그인을 시작했으면 거부한다.
    /// 사용법: 제품 미션 로그인 시작(`StartOwnedNativeMissionFortLoginForState`)에서 첫 읽기 전에 한 번 부른다.</remarks>
    public void AttachMissionFortServicesForState(HostSessionMissionFortServices services)
    {
        // 묶음 없이 부착하지 않는다
        ArgumentNullException.ThrowIfNull(services);
        if (_missionFortServices is not null || _missionFortLogin is not null)
        {
            throw new InvalidOperationException("미션 Fort 묶음 중복 바인딩 또는 로그인 시작 뒤 부착");
        }

        _missionFortServices = services;
    }

    /// <summary>첫 읽기에서 보관한 실제 Fort 파일 원문이다. 읽기 전 조회는 거부한다.</summary>
    /// <remarks>2026-12-08 1.917에서 추가했다.</remarks>
    public byte[] MissionFortImage => _missionFortImage ?? throw new InvalidOperationException("미션 Fort 첫 읽기 미완료");

    /// <summary>첫 읽기에서 선택한 실제 파일 경로다. 읽기 전 조회는 거부한다.</summary>
    /// <remarks>2026-12-08 1.917에서 추가했다.</remarks>
    public string MissionFortFileName => _missionFortFileName ?? throw new InvalidOperationException("미션 Fort 첫 읽기 미완료");

    /// <summary>첫 읽기에서 고른 논리 요새 이름이다. 읽기 전 조회는 거부한다.</summary>
    /// <remarks>2026-12-08 1.952에서 R6 SL-9d1 미설치 Fort 읽기 제품 결선용으로 추가했다.
    /// 상태 13의 <c>LoadCurrentFort</c>가 같은 선택자로 다시 고를 때 쓴다.</remarks>
    public string MissionFortLogical => _missionFortLogical ?? throw new InvalidOperationException("미션 Fort 첫 읽기 미완료");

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
        _missionFortLogical = logicalFort;
        return new MissionFortSourceImage { Image = image, FileName = selection.FileName };
    }

    /// <summary>상태 13의 미설치 Fort 다시 읽기가 같은 선택자로 다시 고른 실제 선택이다.</summary>
    /// <returns>첫 읽기와 같은 논리 요새의 현재 파일 선택이다.</returns>
    /// <remarks>2026-12-08 1.952에서 R6 SL-9d1 미설치 Fort 읽기 제품 결선용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSessionLogin.inc</c> 93~94행의 <c>Reload</c> 앞부분(다시 선택·빈 이름 거부)이다.
    /// 읽기는 호출자(<c>ClientHostGame.ReloadNativeMissionFort</c>)가 실제 파일 장치로 수행하며 여기서는 선택만 다시 한다.</remarks>
    public MissionFortFileSelection MissionFortReloadSelection()
    {
        // 묶음·첫 읽기 없이 다시 선택하지 않는다
        HostSessionMissionFortServices services = _missionFortServices ?? throw new InvalidOperationException("미션 Fort 선택 장치 미연결");
        string logical = _missionFortLogical ?? throw new InvalidOperationException("미션 Fort 첫 읽기 미완료");
        MissionFortFileSelection selection = services.FileSelect(logical);
        if (string.IsNullOrEmpty(selection.FileName))
        {
            throw new InvalidDataException("미션 Fort 다시 선택의 실제 파일 이름 누락");
        }

        return selection;
    }

    /// <summary>미션 Fort 다시 읽기의 실제 서명 검사가 쓰는 현재 signed TYPE 개수다.</summary>
    /// <returns>지형 Pop 장치의 현재 TYPE 개수다.</returns>
    /// <remarks>2026-12-08 1.952에서 R6 SL-9d1 미설치 Fort 읽기 제품 결선용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSessionLogin.inc</c> 89행의 <c>typeCount</c>(<c>s.core.types.size()</c>)다.
    /// 세션 지형 Pop 장치와 같은 인스턴스의 개수를 그대로 쓴다.</remarks>
    public int MissionFortTypeCount()
    {
        return (_terrainPopTypes ?? throw new InvalidOperationException("미션 Fort 다시 읽기의 실제 TYPE 미연결")).Count;
    }

    /// <summary>상태 13의 미션 갱신을 같은 실제 Template 저장에 반영한다. 원문 진단은 표시 후 계속한다.</summary>
    /// <param name="slot">갱신할 실제 Template 슬롯이다.</param>
    /// <remarks>2026-12-08 1.953에서 R6 SL-9d1 미션 갱신 제품 결선용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSessionLogin.inc</c> 175행의 <c>touchFort</c>(<c>s.templateState-&gt;Changed(owner)</c>)와
    /// <c>src/o/RawPlayerTemplateState.cpp</c> 78~93행의 <c>NotifyPlayerTemplateChanged</c>다.
    /// 같은 실제 헤더·isMine·저장 억제 관문을 수행하되, 원문 <c>InMissionSave</c> 진단은 DN 예외 대신 표시 후 계속한다.
    /// 미션 세션은 <c>_fortState.Mission=true</c>라 일반 <c>NotifyPlayerTemplateState</c>가 항상 진단 예외를 던지므로 별도 몸체가 필요하다.
    /// 사용법: 상태 13 묶음의 <c>TouchFort</c>에서만 호출하며, 파일 저장 부모 미연결은 제품 경계로 거부된다.</remarks>
    public void TouchMissionFortTemplateState(uint slot)
    {
        // 실제 9슬롯 범위를 벗어난 갱신을 거부한다
        if (slot >= 9u)
        {
            throw new ArgumentOutOfRangeException(nameof(slot), "미션 갱신의 실제 Template 9슬롯 범위");
        }

        // 같은 실제 9헤더에서 현재 manager·isMine·저장 억제를 읽는다
        ReadOnlySpan<byte> headers = Templates.Headers.Span;
        if (headers.Length < 9 * 20)
        {
            throw new InvalidOperationException("미션 갱신의 실제 Template 9헤더 누락");
        }

        int at = unchecked((int)slot) * 20;
        uint manager = BinaryPrimitives.ReadUInt32LittleEndian(headers.Slice(at, 4));
        if (manager == 0u)
        {
            throw new InvalidDataException("미션 갱신의 실제 manager0 물리 경계");
        }

        uint mine = BinaryPrimitives.ReadUInt32LittleEndian(headers.Slice(at + 8, 4));
        if (mine != 0u)
        {
            // 원문은 isMine 자연 반환이며 MineTransientFlag 진단 뒤에도 저장하지 않고 돌아간다
            return;
        }

        // 원문 InMissionSave 진단은 표시 후 저장을 계속하므로 DN 예외로 바꾸지 않는다
        uint suppress = BinaryPrimitives.ReadUInt32LittleEndian(headers.Slice(at + 16, 4));
        if (suppress != 0u)
        {
            return;
        }

        // 실제 파일 저장 부모가 없으면 제품 경계로 거부된다
        Action<uint> save = _templateSave ?? throw new InvalidOperationException("미션 갱신의 실제Player Template파일저장부모미연결");
        save(slot);
        _playerTemplateMarks.Add(slot);
    }
}
