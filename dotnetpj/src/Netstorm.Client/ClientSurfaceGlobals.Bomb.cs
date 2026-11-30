using Netstorm.Core.Original;

// 장기 주문의 큰 효과만 현재 실제 Session과 전체 Runtime을 빌려 실행한다.
namespace Netstorm.Client;

/// <summary>같은 Client 수명의 약한 Native 주문 후단 등록이다.</summary>
public sealed partial class ClientSurfaceGlobals
{
    /// <summary>Storage가 약하게 빌리며 이전 Session을 직접 보유하지 않는 장기 묶음이다.</summary>
    private RawSurfaceBombBindings? _nativeBombBindings;
    /// <summary>현재 조회/대여만 최초 연결하며 시전·월드/권한·난수를 변경하지 않는다.</summary>
    public void BindNativeBombDevices()
    {
        if (_nativeBombBindings is not null) return;
        var bindings = new RawSurfaceBombBindings
        {
            Pin = () => Gameplay.PinCurrentRuntime(Gameplay.RequireSession()),
            Notice = (parent, count, ev) => Gameplay.RequireSession().WorldFlare.Spawn(parent, unchecked((int)count), ev),
            Targets = (parent, targets) =>
            {
                Memory<uint> memory = Storage.BombSearchBuffer();
                if (memory.Length != targets.Length || !memory.Span.Overlaps(targets, out int offset) || offset != 0) throw new InvalidOperationException("장기 주문의 같은 실제 검색 예약 필요");
                var list = new BombTargetList(memory, targets.Length); Gameplay.RequireSession().WorldBombTargets.Find(parent, list); return unchecked((uint)list.Count);
            },
            Receive = (_, _, packet) => Gameplay.RequireSession().ReceiveWorldBombEffect(packet.Span),
        };
        Storage.BindBombRuntime(bindings); _nativeBombBindings = bindings;
    }
}
