using System.Text;
using Netstorm.Core.Original;

// 참가자 길드 설정의 현재 scratch와 실제 Config 호출 순서를 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>부호 있는 구독자 키와 두 독립 임시 비교를 검사한다.</summary>
public sealed class ClientMetaParticipantGuildTests
{
    /// <summary>상위 비트가 켜진 구독자는 부호 있는 십진수 키를 사용한다.</summary>
    [Fact]
    public void UsesSignedSubscriberKey()
    {
        var config = new ConfigInterface(null); config.Set("M-1", "TAG"); int calls = 0;
        var guild = new ClientMetaParticipantGuild(config, scratch => { calls++; Array.Fill(scratch, (byte)0xcc); });
        Assert.True(guild.Changed(uint.MaxValue)); byte[] destination = new byte[60]; guild.Read(uint.MaxValue, destination);
        Assert.Equal(2, calls); Assert.Equal("TAG\0", Encoding.Latin1.GetString(destination, 0, 4));
    }

    /// <summary>두 번째 scratch가 이미 같으면 실제 목적지는 읽거나 덮지 않는다.</summary>
    [Fact]
    public void SecondEqualScratchPreservesDestination()
    {
        var config = new ConfigInterface(null); config.Set("M2", "TAG"); int calls = 0;
        var guild = new ClientMetaParticipantGuild(config, scratch => { calls++; Array.Fill(scratch, (byte)0xcc); if (calls == 2) Encoding.ASCII.GetBytes("TAG\0").CopyTo(scratch, 0); });
        Assert.True(guild.Changed(2)); byte[] destination = [0x42]; guild.Read(2, destination);
        Assert.Equal(2, calls); Assert.Equal(new byte[] { 0x42 }, destination);
    }

    /// <summary>두 번째 할당 사이에 바뀐 설정을 다시 읽고 실제 목적지에 반영한다.</summary>
    [Fact]
    public void ReadsCurrentConfigurationAgain()
    {
        var config = new ConfigInterface(null); config.Set("M2", "OLD"); int calls = 0;
        var guild = new ClientMetaParticipantGuild(config, scratch => { calls++; Array.Fill(scratch, (byte)0xcc); if (calls == 2) config.Set("M2", "NEW"); });
        Assert.True(guild.Changed(2)); byte[] destination = new byte[60]; guild.Read(2, destination);
        Assert.Equal("NEW\0", Encoding.ASCII.GetString(destination, 0, 4));
    }

    /// <summary>설정이 없으면 임시 비교 뒤 목적지를 보존한다.</summary>
    [Fact]
    public void MissingSettingPreservesDestination()
    {
        var config = new ConfigInterface(null); int calls = 0;
        var guild = new ClientMetaParticipantGuild(config, scratch => calls++);
        Assert.False(guild.Changed(3)); guild.Read(3, Memory<byte>.Empty); Assert.Equal(2, calls);
    }
}
