using Netstorm.Net;

// Native State7 정리 뒤 다음 World로 인계할 실제 장치를 준비한다.
namespace Netstorm.Client.Host;

/// <summary>기존 Editor Source와 현재 사용자 이름을 새 전투에 인계한다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>이전 World 반납을 확인하고 Editor 전송·Fort 파일·현재 이름을 원문 순서로 준비한다.</summary>
    /// <param name="request">앞부분이 캡처한 같은 전투 진입 요청이다.</param>
    /// <param name="source">현재 배송이 실제로 빌린 기존 Source이며 없을 수 있다.</param>
    public void PrepareOwnedNativeBattleWorldHandoff(ClientNativeBattleStartingRequest request, NativeBattleSource? source)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.Starting is null) throw new InvalidOperationException("전투 World 인계의 실제 State7 캡처 없음");
        MissionNetwork? network = source?.Network;
        if (_missionSession is not null || _missionRuntime is not null || _gameplay.Borrowed() || _surfaceGlobals.Storage.Borrowed())
            throw new InvalidOperationException("전투 정리 뒤 이전 World 대여 잔류");
        if (_nativeEditorTransport is { } editor)
        {
            if (!ReferenceEquals(editor, network?.Composite) && !ReferenceEquals(editor.EditorTransport, network?.Editor)) editor.CloseRoom();
            _nativeEditorTransport = null; editor.Dispose();
        }
        _ = NativeMetaFortFiles();
        request.CaptureCurrentHandle(_subscriberGlobals.Handle);
    }
}
