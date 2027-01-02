using System.Buffers.Binary;
using Netstorm.Core.Original;

// Root 로그인 요청에 현재 Game의 실제 장기 전역을 연결한다.
namespace Netstorm.Client.Host;

/// <summary>메타 Root 로그인 요청의 Game 장치 경계다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>현재 Game의 할당·서버·구독자·Core와 호출자가 소유한 실제 송신 장치를 연결한다.</summary>
    public ClientMetaRootLoginHooks BindNativeMetaRootLoginHooks(Func<int, Memory<byte>, bool> send)
    {
        ArgumentNullException.ThrowIfNull(send);
        return new()
        {
            Allocation = memory => ClientAllocationBytes.ReadCurrent(memory.Span),
            ServerIndex = () => BinaryPrimitives.ReadInt32LittleEndian(_localState.State.Phase.Span[0x44..]),
            ServerSubscriber = index => { var value = new IntBox(); _nsInfoGlobals.ReadServerFields(index, [], [], value); return value.Value; },
            Subscriber = () => CurrentSubscriber,
            Weight = () =>
            {
                var core = _gameplay.CoreData.Read(_gameplay.Player, _surfaceGlobals.Storage.OwnerMode.Challenge ? 1u : 0u,
                    new() { Assertion = line => ErrorLog.RecordAssertion("Core 원문 진단", @".\Player.cpp", line) });
                var types = _surfaceGlobals.Storage.Types;
                return ClientMetaCoreWeight.Weight(core.Span, () => types.Count, index => (types[index].TechBitIndex, types[index].Level));
            },
            Send = send,
        };
    }
}
