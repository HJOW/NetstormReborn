using System.Runtime.Versioning;

// 먼저 준비한 실제 Player Deck을 생산 장치가 그대로 사용하는지 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>메타 정리용 Deck과 생산 장치의 실제 소유권 경계를 검사한다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>기존 실제 Deck의 블록과 내용이 생산 장치 설치 후에도 유지된다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void PreparedStateDeckIsReusedByProduction()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BurningContext(); var session = scene.Session;
        session.PrepareNativeStatePlayerLinks(); var deck = session.WorldProductionDeck;
        uint token = deck.Get(1); deck.Bytes(token).Span[10] = 0x5a;
        session.BuildProductionWorldDevices(ProductionDevices());
        Assert.Same(deck, session.WorldProductionDeck); Assert.Equal(token, session.WorldProductionDeck.Get(1));
        Assert.Equal(0x5a, session.WorldProductionDeck.Bytes(token).Span[10]);
    }
}
