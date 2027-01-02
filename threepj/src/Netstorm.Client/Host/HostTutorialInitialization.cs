using Netstorm.Client.Mission;
using Netstorm.Core.Original;

// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 HostTutorialInitialization 형식이 있다.
namespace Netstorm.Client.Host;

/// <summary>미션 초기화가 빌리는 실제 Client 저장소와 파일·상태 소유자다.</summary>
public sealed class HostTutorialInitialization
{
    /// <summary>튜토리얼 안내 미션을 관리하는 객체다.</summary>
    private readonly GuideMissionOwner _guide;
    /// <summary>미션 요새 요청에 쓰는 전역 값이다.</summary>
    private readonly MissionFortRequestGlobals _requestGlobals;
    /// <summary>전투 옵션 바이트 블록이다.</summary>
    private readonly byte[] _options;
    /// <summary>플레이어에게 금지할 항목을 담는 배열이다.</summary>
    private readonly uint[] _restrictions;
    /// <summary>남아 있는 템플릿을 비우는 동작이다.</summary>
    private readonly Action _clearTemplates;
    /// <summary>지정한 이름의 요새 파일을 고르는 함수다.</summary>
    private readonly Func<string, string> _selectFort;
    /// <summary>이름으로 타입 번호를 찾는 함수다.</summary>
    private readonly Func<string, int> _findType;
    /// <summary>처리를 기다리는 요청이 있는지 알려 주는 함수다.</summary>
    private readonly Func<bool> _pending;
    /// <summary>지정한 요새의 적재를 요청하는 동작이다.</summary>
    private readonly Action<string> _postFort;

    /// <summary>다음 State가 설치하기 전까지 소유하는 현재 요청이다.</summary>
    public MissionFortLoadRequest? Request { get; private set; }

    /// <summary>Guide·현재 저장소 및 실제 하위 효과를 같은 Client 수명으로 빌린다.</summary>
    public HostTutorialInitialization(GuideMissionOwner guide, MissionFortRequestGlobals requestGlobals, byte[] options,
        uint[] restrictions, Action clearTemplates, Func<string, string> selectFort, Func<string, int> findType,
        Func<bool> pending, Action<string> postFort)
    {
        _guide = guide; _requestGlobals = requestGlobals; _options = options; _restrictions = restrictions;
        _clearTemplates = clearTemplates; _selectFort = selectFort; _findType = findType; _pending = pending; _postFort = postFort;
        ArgumentNullException.ThrowIfNull(guide); ArgumentNullException.ThrowIfNull(requestGlobals); ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(restrictions); ArgumentNullException.ThrowIfNull(clearTemplates); ArgumentNullException.ThrowIfNull(selectFort);
        ArgumentNullException.ThrowIfNull(findType); ArgumentNullException.ThrowIfNull(pending); ArgumentNullException.ThrowIfNull(postFort);
    }

    /// <summary>실제 Guide 설정·옵션·Fort 요청·기술 표를 원본 순서로 갱신한다.</summary>
    public void Initialize()
    {
        _guide.InitializeTutorial(new TutorialInitHooks
        {
            ClearTemplates = _clearTemplates,
            ResetOptions = () => RawMissionBattleOptions.Reset(OriginalEdition.Patch1078, _options),
            RequestFort = name =>
            {
                if (_pending() || Request != null) throw new InvalidOperationException("Init 요새 로드 요청 전 다른 전환/이미지가 남아 있음");
                var request = new MissionFortLoadRequest();
                MissionFortRequest.Write(name, _requestGlobals, new MissionFortRequestHooks
                {
                    SelectFort = selected => request.Fort = _selectFort(selected),
                    Duplicate = packet => MissionFortRequest.CaptureZone(request, packet)
                });
                _requestGlobals.CopyNextTo(request.NextSnapshot); request.Sequence = _requestGlobals.Sequence;
                Request = request; _postFort(request.Fort);
            },
            Header = () => MissionTechnology.Apply(_guide.Mission ?? throw new InvalidOperationException("현재 미션 없음"), _findType, _restrictions)
        });
    }

    /// <summary>살아 있는 같은 Guide에서 실제 세션 Subscriber/handle과 현재 Fort 이름으로 새 요청만 보관한다.</summary>
    public MissionFortLoadRequest RequestCurrentGuideFort(HostSession session, ClientFortGlobals fort)
    {
        ArgumentNullException.ThrowIfNull(session); ArgumentNullException.ThrowIfNull(fort);
        if (_guide.Mission is null || _pending() || Request is { Consumed: false })
            throw new InvalidOperationException("현재 Guide Fort 요청의 수명·지연 큐 중복");
        var request = new MissionFortLoadRequest();
        MissionFortRequest.WriteCurrentGuide(_requestGlobals, new()
        {
            Subscriber = (id, name) => session.ChangeFortSubscriber(id, System.Text.Encoding.Latin1.GetBytes(name + '\0')),
            Handle = () =>
            {
                int end = Array.IndexOf(session.HandleBuffer, (byte)0);
                if (end < 0) throw new ArgumentException("현재 Guide handle의 NUL 누락");
                return System.Text.Encoding.Latin1.GetString(session.HandleBuffer, 0, end);
            },
            Duplicate = packet => MissionFortRequest.CaptureZone(request, packet),
        });
        _requestGlobals.CopyNextTo(request.NextSnapshot); request.Sequence = _requestGlobals.Sequence;
        request.Fort = ExtendedText.DecodeDisplayText(System.Text.Encoding.Latin1.GetBytes(fort.Current()));
        Request = request; return request;
    }

    /// <summary>호스트가 자신의 지연 전환을 취소한 뒤 현재 요청을 반납한다.</summary>
    public void ReleaseRequest() => Request = null;
}
