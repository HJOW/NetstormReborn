using Netstorm.Core.Original;

// 폭발/Meltdown도 같은 Native 장기 끝 칸 변환을 현재 Session 수명에서 빌린다.
namespace Netstorm.Client.Host;

/// <summary>같은 실제 풀·역할·이웃/공장/공간을 사용하는 다리 사건 조회와 변환이다.</summary>
public sealed partial class HostSession
{
    /// <summary>현재 Session의 Regular 사슬에 같은 장기 다리 본문을 설치했는지 나타낸다.</summary>
    private bool _worldBridgeRegularBound;
    /// <summary>World가 덮어쓴 Regular에도 현재 다리 VT를 실제 장기 본문으로 연결한다.</summary>
    public void BuildBridgeEventWorldDevices()
    {
        RequireWorldEffectLifetime();
        if (_worldBridgeRegularBound) throw new InvalidOperationException("다리 사건 실제 World 중복 연결");
        RawBridgeEvents body = WorldBridgeEvents;
        RegularHandler previous = PlayerProcesses.Regular() ?? throw new InvalidOperationException("다리 사건 외 실제 World Regular 미연결");
        PlayerProcesses.SetRegularHandler(RawBridgeEvents.MakeBridgeRegularHandler(Pool, body, previous));
        _worldBridgeRegularBound = true;
    }
    /// <summary>현재 Session 수명을 확인하고 같은 장기 본체를 반환한다.</summary>
    public RawBridgeEvents WorldBridgeEvents
    {
        get { RequireWorldEffectLifetime(); return (_surfaceStorage ?? throw new InvalidOperationException("다리 사건의 실제 Native Surface 미연결")).BridgeRegular(); }
    }
    /// <summary>폭발의 캡처한 중심으로 실제 현재 다리 끝 칸 변환을 실행한다.</summary>
    public void ConvertWorldBridgeEnd(int sid, float x, float y) => WorldBridgeEvents.ConvertEnd(sid, x, y);
}
