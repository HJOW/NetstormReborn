using System.Buffers.Binary;

// 키보드와 마우스 입력을 다루는 네임스페이스다. 이 파일에는 RitualChoiceInputHooks, RitualChoiceInput 형식이 있다.
namespace Netstorm.Client.Input;

/// <summary><see cref="RitualChoiceInput"/>이 빌리는 현재 선택과 전송이다.</summary>
/// <remarks>2026-12-25 DN 2.460에서 추가했다.</remarks>
public sealed class RitualChoiceInputHooks
{
    /// <summary>방금 사제를 바친 제단 SID다.</summary>
    public required Func<uint> Dais { get; init; }
    /// <summary>황금(스톰 파워) TYPE이다.</summary>
    public required Func<uint> NuggetType { get; init; }
    /// <summary>제단 TYPE이다. 업그레이드 요청의 종류로 쓴다.</summary>
    public required Func<uint> DaisType { get; init; }
    /// <summary>제단이 0일 때의 원문 진단 줄 번호다. 진단 뒤에도 요청은 계속한다.</summary>
    public required Action<uint> Assertion { get; init; }
    /// <summary>서버 채널로 요청을 보낸다.</summary>
    public required Action<int, byte[]> Send { get; init; }
}

/// <summary>희생 보상 창에서 고른 기술·업그레이드·스톰 파워를 서버에 요청한다.</summary>
/// <remarks>
/// 사용법: 일반 입력마다 <see cref="Dispatch"/>를 부른다. 즉시 지급하지 않고 6B 요청만 보낸다.
/// cpppj client/RitualChoiceInput.cpp(원문 004d82ed·004d8351·004d83b7)와 같다. 2026-12-25 DN 2.460에서 추가했다.
/// </remarks>
public static class RitualChoiceInput
{
    /// <summary>요청 패킷의 크기다.</summary>
    private const int PacketLength = 10;

    /// <summary>세 보상 선택 명령인지 본다.</summary>
    /// <param name="code">수정 키와 뗌 표시를 뺀 명령이다.</param><returns>보상 선택이면 참이다.</returns>
    public static bool IsCommand(uint code) => code is GameMenuCommands.GetNewTechCommand
        or GameMenuCommands.RequestStormpowerCommand or GameMenuCommands.UpgradeAltarCommand;

    /// <summary>보상 선택이면 요청을 보내고 소비한다. 뗌은 보내지 않고 소비만 한다.</summary>
    /// <param name="input">일반 입력 사건이다.</param><param name="hooks">현재 선택과 전송이다.</param><returns>소비했으면 참이다.</returns>
    public static bool Dispatch(InputEvent input, RitualChoiceInputHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(hooks);
        uint code = input.Code & 0x03ffffffu;
        if (!IsCommand(code)) return false;
        if ((input.Code & InputCode.Release) != 0) return true;
        uint dais, kind;
        if (code == GameMenuCommands.UpgradeAltarCommand) { dais = unchecked((uint)input.Y); kind = hooks.DaisType(); }
        else
        {
            bool technology = code == GameMenuCommands.GetNewTechCommand;
            if (hooks.Dais() == 0) hooks.Assertion(technology ? 0x82fu : 0x838u);
            dais = hooks.Dais(); kind = technology ? unchecked((uint)input.Y) : hooks.NuggetType();
        }
        // 버전 1, 메시지 6B, 길이 10 뒤에 제단 WORD와 종류 DWORD가 온다.
        byte[] packet = new byte[PacketLength];
        packet[0] = 1; packet[1] = 0x6b;
        BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(2), PacketLength);
        BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(4), unchecked((ushort)dais));
        BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(6), kind);
        hooks.Send(9, packet);
        return true;
    }
}
