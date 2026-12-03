using Netstorm.Core.Original;

// 참가자 생성의 그림 진단이 실제 호출자 경로를 전달하는지 확인한다.
namespace Netstorm.Client.Tests;

/// <summary>원문 그림 진단의 표현식과 파일 및 줄을 검증한다.</summary>
public sealed class ClientMetaParticipantConstructDiagnosticTests
{
    /// <summary>그림이 없으면 현재 진단 장치에 Ch.cpp 경로를 그대로 보낸다.</summary>
    [Fact]
    public void MissingImageUsesOriginalDiagnosticPath()
    {
        var calls = new List<(string Expression, string File, uint Line)>();
        var hooks = new ClientMetaParticipantConstructHooks
        {
            GameAux = new(), Subscriber = new UIntBox { Value = 1 }, GuildChanged = _ => false,
            RefreshCore = () => { }, Image = (_, _) => { },
            Display = new() { Assertion = (expression, file, line) => { calls.Add((expression, file, line)); throw new InvalidOperationException("진단 도달"); } },
        };
        byte[] packet = new byte[0x36]; packet[5] = 2;
        Assert.Equal("진단 도달", Assert.Throws<InvalidOperationException>(() => ClientMetaParticipantConstruct.Construct(new byte[460], packet, hooks)).Message);
        Assert.Equal(("image.shape != NULL", @"\Ns\O\Ch.cpp", 0x2eeu), Assert.Single(calls));
    }
}
