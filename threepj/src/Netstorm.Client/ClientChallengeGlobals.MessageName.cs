namespace Netstorm.Client; // 원문42bbb0의 현재 참가자 이름 주소 조회 영역이다.

/// <summary>메시지 이름은 현재 고정 기록의 주소를 빌리고 번역 앞에서 복제하지 않는다.</summary>
public sealed partial class ClientChallengeGlobals
{
    /// <summary>비활성 참가자의 원문 빈 NUL 주소를 같은 Client 수명으로 보존한다.</summary>
    private static readonly byte[] EmptyMessageName = [0];
    /// <summary>원문 참가자 범위 진단→현재 기록→active BYTE→40BYTE 이름 주소 순서다.</summary>
    public ReadOnlyMemory<byte> ParticipantNameBytes(int participant, Action<string, uint>? assertion = null)
    {
        if (participant is < 1 or >= 40) (assertion ?? throw new InvalidOperationException("참가자 이름 원문 진단 미연결"))("pId > 0 && pId < CL_NUM_CHAL_PLAYERS", 0x48c);
        Memory<byte> record = Participant(unchecked((uint)participant));
        return (record.Span[0x64] & 1) != 0 ? record.Slice(0x26, 40) : EmptyMessageName;
    }
}
