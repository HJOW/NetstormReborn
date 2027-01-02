using System.Globalization;
using Netstorm.Core.Original;

// 참가자 생성의 길드 설정 조회를 원문 scratch 비교 순서로 연결한다.
namespace Netstorm.Client;

/// <summary>현재 설정과 할당 바이트를 빌려 참가자의 길드 값을 조회한다.</summary>
public sealed class ClientMetaParticipantGuild
{
    /// <summary>같은 현재 설정 저장소다.</summary>
    private readonly ConfigInterface _configuration;
    /// <summary>호출마다 실제 임시 할당 바이트를 채운다.</summary>
    private readonly Action<byte[]> _allocation;

    /// <summary>현재 설정과 선택 가능한 할당 바이트 공급자를 묶는다.</summary>
    public ClientMetaParticipantGuild(ConfigInterface configuration, Action<byte[]>? allocation = null)
    {
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        _allocation = allocation ?? (bytes => ClientAllocationBytes.ReadCurrent(bytes));
    }

    /// <summary>구독자를 부호 있는 십진수로 변환해 원문의 설정 키를 만든다.</summary>
    private static string Key(uint subscriber) => "M" + unchecked((int)subscriber).ToString(CultureInfo.InvariantCulture);

    /// <summary>새 80바이트 scratch에 현재 설정을 비교해 변경 여부를 반환한다.</summary>
    public bool Changed(uint subscriber)
    {
        byte[] scratch = new byte[80]; _allocation(scratch);
        return _configuration.ReadStringBytes(Key(subscriber), scratch);
    }

    /// <summary>별도 scratch를 다시 비교하고 변경된 경우에만 실제 목적지에 현재 설정을 읽는다.</summary>
    public void Read(uint subscriber, Memory<byte> destination)
    {
        byte[] scratch = new byte[80]; _allocation(scratch);
        if (_configuration.ReadStringBytes(Key(subscriber), scratch))
            _ = _configuration.ReadStringBytes(Key(subscriber), destination.Span);
    }
}
