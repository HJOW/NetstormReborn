// Challenge 로그인 요청에 현재 Game의 실제 장기 전역을 연결한다.
namespace Netstorm.Client.Host;

/// <summary>Challenge 로그인 요청의 Game 장치 경계다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>현재 Core 포인터를 진단 뒤 다시 읽어 반환한다.</summary>
    private Memory<byte> CurrentNativeMetaCore() => _gameplay.CoreData.Read(_gameplay.Player,
        _surfaceGlobals.Storage.OwnerMode.Challenge ? 1u : 0u,
        new() { Assertion = line => ErrorLog.RecordAssertion("Core 원문 진단", @".\Player.cpp", line) });

    /// <summary>현재 Chat·상태·Core·언어·CD·이름과 호출자가 소유한 실제 송신 장치를 연결한다.</summary>
    public ClientMetaChallengeLoginHooks BindNativeMetaChallengeLoginHooks(Func<int, Memory<byte>, bool> send)
    {
        ArgumentNullException.ThrowIfNull(send);
        return new()
        {
            InitializeChat = () => ClientChatRuntime.InitializeClientChatManager(_chatManagerGlobals, _dotCommandGlobals,
                _subscriberGlobals, _gameplay.CoreData.ActiveBox,
                (_startup ?? throw new InvalidOperationException("Challenge 로그인 실제 설정 없음")).Configuration,
                line => ErrorLog.RecordAssertion("Chat 원문 진단", @".\Chat.cpp", line)),
            Allocation = memory => ClientAllocationBytes.ReadCurrent(memory.Span), Subscriber = () => CurrentSubscriber,
            CurrentState = () => _localState.State.Current, Core = CurrentNativeMetaCore,
            Weight = core => ClientMetaCoreWeight.Weight(core.Span, () => _surfaceGlobals.Storage.Types.Count,
                index => (_surfaceGlobals.Storage.Types[index].TechBitIndex, _surfaceGlobals.Storage.Types[index].Level)),
            Language = () => _nativeLanguageGlobals.Current.Value, CdPresent = () => CheckNativeCdPresence() != 0,
            PassedDiagnostics = () => _nsInfoGlobals.PassedDiags.Value != 0, Handle = () => _subscriberGlobals.Handle,
            Send = send,
        };
    }
}
