using Netstorm.Client.Input;

// 메타 영역의 실제 명령과 확인 요청 경계를 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>cpppj/src/client/NativeMetaObjectInput.cpp의 영역 명령을 검사한다.</summary>
public sealed class NativeMetaObjectInputTests
{
    /// <summary>원문 네 주소만 해당 명령값으로 해석한다.</summary>
    [Theory]
    [InlineData(0x542754u, 0x02000017u)]
    [InlineData(0x542ac0u, 0x020000f3u)]
    [InlineData(0x5428a4u, 0x0200006bu)]
    [InlineData(0x542a94u, 0x020000e8u)]
    public void RecognizesOriginalCommand(uint address, uint command)
    {
        Assert.Equal(command, NativeMetaObjectInput.CommandValue(address));
        Assert.Null(NativeMetaObjectInput.CommandValue(0));
    }

    /// <summary>입력 마스크와 부호 있는 현재 영역 번호를 보존하고 실제 확인 요청만 보낸다.</summary>
    [Fact]
    public void RequestsCurrentSignedZoneOnlyOnPress()
    {
        var calls = new List<string>();
        Assert.False(NativeMetaObjectInput.DispatchZoneRequest(new(0x020000e7, 0, 3), null));
        Assert.True(NativeMetaObjectInput.DispatchZoneRequest(new(0x120000e8, 0, -12), calls.Add));
        Assert.Equal(["QueryDecendToChalLevel(-12)"], calls);
        Assert.True(NativeMetaObjectInput.DispatchZoneRequest(new(0x820000e8, 0, 4), null));
        Assert.Single(calls);
        Assert.Throws<InvalidOperationException>(() => NativeMetaObjectInput.DispatchZoneRequest(new(0x020000e8, 0, 7), null));
    }
}
