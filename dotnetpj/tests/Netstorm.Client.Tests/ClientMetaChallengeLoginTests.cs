using System.Buffers.Binary;

// Challenge 요청의 실제 선택 순서와 바이트를 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>Challenge 로그인 요청의 현재 입력과 실패 접두를 검사한다.</summary>
public sealed class ClientMetaChallengeLoginTests
{
    /// <summary>현재 상태·두 번 조회한 Core·언어·진단과 이름을 순서대로 쓴다.</summary>
    [Fact]
    public void WritesCurrentFieldsAndRereadsCoreBeforeWeight()
    {
        var calls = new List<string>(); byte[] state = new byte[144], first = new byte[10], second = new byte[10];
        BinaryPrimitives.WriteUInt32LittleEndian(state.AsSpan(0x34), 0x123); BinaryPrimitives.WriteUInt32LittleEndian(state.AsSpan(0x48), 0x76543210);
        BinaryPrimitives.WriteUInt32LittleEndian(state.AsSpan(0x4c), 0x11223344); first[0] = 9; int reads = 0; byte[]? sent = null;
        ClientMetaChallengeLogin.Send(new()
        {
            InitializeChat = () => calls.Add("채팅"), Allocation = bytes => { calls.Add("할당"); bytes.Span.Fill(0xa5); },
            Subscriber = () => { calls.Add("구독자"); return 0; }, CurrentState = () => { calls.Add("상태"); return state; },
            Core = () => { calls.Add("Core"); return reads++ == 0 ? first : second; },
            Weight = core => { Assert.True(core.Equals((Memory<byte>)second)); calls.Add("가중치"); return 7; },
            Language = () => { calls.Add("언어"); return 3; }, CdPresent = () => { calls.Add("CD"); return false; },
            PassedDiagnostics = () => { calls.Add("진단"); return false; }, Handle = () => { calls.Add("이름"); return "HJOW\0"u8.ToArray(); },
            Send = (target, bytes) => { Assert.Equal(11, target); calls.Add("송신"); sent = bytes.ToArray(); return true; },
        });
        Assert.Equal(["채팅", "할당", "구독자", "상태", "Core", "Core", "가중치", "언어", "CD", "진단", "이름", "송신"], calls);
        Assert.NotNull(sent); Assert.Equal(300, sent.Length); Assert.Equal(new byte[] { 1, 0x1c, 0, 0, 10, 0, 78, 0, 78, 0, 3 }, sent[..11]);
        Assert.Equal(uint.MaxValue, BinaryPrimitives.ReadUInt32LittleEndian(sent.AsSpan(11)));
        Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(sent.AsSpan(15))); Assert.Equal(0x23, sent[19]);
        Assert.Equal(0x76543210u, BinaryPrimitives.ReadUInt32LittleEndian(sent.AsSpan(20)));
        Assert.Equal(0x3344, BinaryPrimitives.ReadUInt16LittleEndian(sent.AsSpan(24)));
        Assert.Equal(first, sent[26..36]); Assert.Equal(7, sent[36]);
        Assert.Equal(0xa00u, BinaryPrimitives.ReadUInt32LittleEndian(sent.AsSpan(37)));
        Assert.Equal(new byte[] { 0xa5, 0xa5, 0xa5, 0xa5 }, sent[41..45]);
        Assert.Equal(5, sent[45]); Assert.Equal("HJOW\0"u8.ToArray(), sent[46..51]); Assert.Equal(0xa5, sent[51]);
    }

    /// <summary>이름에 NUL이 없으면 앞서 쓴 플래그는 보존하고 송신은 실행하지 않는다.</summary>
    [Fact]
    public void MissingNameTerminatorPreservesEarlierFlagsWithoutSending()
    {
        Memory<byte> packet = default; bool sent = false; byte[] core = new byte[10];
        Assert.Throws<ArgumentOutOfRangeException>(() => ClientMetaChallengeLogin.Send(new()
        {
            InitializeChat = () => { }, Allocation = bytes => { packet = bytes; bytes.Span.Fill(0xcc); }, Subscriber = () => 99,
            CurrentState = () => new byte[144], Core = () => core, Weight = _ => 0, Language = () => 0,
            CdPresent = () => false, PassedDiagnostics = () => true, Handle = () => "abc"u8.ToArray(),
            Send = (_, _) => { sent = true; return true; },
        }));
        Assert.False(sent); Assert.Equal(0x200u, BinaryPrimitives.ReadUInt32LittleEndian(packet.Span[37..]));
        Assert.Equal(0xcc, packet.Span[45]);
    }
}
