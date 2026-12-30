// 원본71h 전투 설명 수신의 부분 복사·정제·실제 표시 갱신 순서를 복원한다.
// cpppj/src/client/NativeMetaBattleDescription.cpp 의 ReceiveNativeMetaBattleDescription(0042cad0)/ConfirmNativeMetaBattleDescription 을 이식한다.
// 0.941에서 R4-6 전송·수신 묶음용으로 추가됐다.
namespace Netstorm.Client.Gump;

// 0042cad0 전투 설명 수신이 선택한 효과의 실제 외부 장치다.
public sealed class NativeMetaBattleDescriptionHooks
{
    /// <summary>수준9의 무효 전투·설명 길이 진단이다.</summary>
    public Action<string>? Log { get; set; }

    /// <summary>현재 전투 기록+20H SID의 실제 가상88이며 복사·정제 뒤에 호출한다.</summary>
    public Action<uint>? RefreshObject { get; set; }

    /// <summary>00479c40의 현재 packet 전투 번호 갱신이다.</summary>
    public Action<uint>? UpdateBattle { get; set; }
}

// 0042cad0 전체이며 길이0의 f8 NUL 쓰기도 보존한다. 메뉴·세션을 요구하지 않는다.
public static class NativeMetaBattleDescription
{
    /// <summary>원문 전투 설명 길이 상한29h이며 마지막 복사 BYTE를 NUL로 덮어쓴다. 0.941에서 추가됐다.</summary>
    public const uint DescriptionCapacity = 41;

    /// <summary>선택된 실제 장치만 요구하며 가짜 성공으로 대신하지 않는다. 0.941에서 추가됐다.</summary>
    private static T Need<T>(T? value) where T : Delegate => value ?? throw new InvalidOperationException("전투 설명 수신의 선택된 실제 장치 미연결");

    /// <summary>원문 비정렬 BYTE 폭을 낮은 자리부터 조립한다. 0.941에서 추가됐다.</summary>
    private static uint Read(ReadOnlySpan<byte> bytes, int offset, int width = 4)
    {
        // 원문 폭 밖 접근은 그 위치에서 거부한다.
        if (offset < 0 || offset > bytes.Length || width > bytes.Length - offset)
        {
            throw new ArgumentOutOfRangeException(nameof(bytes), "전투 설명 수신의 실제 읽기 범위");
        }

        uint value = 0;
        // width바이트를 리틀 엔디언으로 합쳐 정수값을 만든다.
        for (int index = 0; index < width; index++)
        {
            value |= (uint)bytes[offset + index] << (8 * index);
        }

        return value;
    }

    /// <summary>부분 효과를 보존하고 원문 폭만큼 낮은 자리부터 쓴다. 0.941에서 추가됐다.</summary>
    private static void Put(Span<byte> bytes, int offset, uint value, int width = 4)
    {
        // 원문 폭 밖 접근은 그 위치에서 거부한다.
        if (offset < 0 || offset > bytes.Length || width > bytes.Length - offset)
        {
            throw new ArgumentOutOfRangeException(nameof(bytes), "전투 설명 수신의 실제 쓰기 범위");
        }

        // 값을 width바이트의 리틀 엔디언으로 버퍼에 쓴다.
        for (int index = 0; index < width; index++)
        {
            bytes[offset + index] = (byte)(value >> (8 * index));
        }
    }

    /// <summary>무효 전투는 로그만, 초과 길이는 로그 뒤 현재 번호 갱신만 수행한다. 0.941에서 추가됐다.</summary>
    /// <param name="challenge">같은 실제 CS 전투10 기록이다.</param>
    /// <param name="packet">원문 설명 패킷이다.</param>
    /// <param name="hooks">실제 진단·표시 장치다.</param>
    public static void Receive(ClientChallengeGlobals challenge, ReadOnlyMemory<byte> packet, NativeMetaBattleDescriptionHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(challenge);
        ArgumentNullException.ThrowIfNull(hooks);
        Memory<byte> battle = challenge.Battle(Read(packet.Span, 4, 1));
        if ((Read(battle.Span, 0, 1) & 1u) == 0)
        {
            Need(hooks.Log)("ERROR in handleChatBattleUpdate: battle " + Read(packet.Span, 4, 1).ToString(System.Globalization.CultureInfo.InvariantCulture) + " is not valid!\n");
            return;
        }

        uint length = Read(packet.Span, 9, 1);
        if (length > DescriptionCapacity)
        {
            Need(hooks.Log)("ERROR in handleChatBattleUpdate: desc too long\n[bufferLen == 41, optionLen == " + length.ToString(System.Globalization.CultureInfo.InvariantCulture) + "]\n");
            Need(hooks.UpdateBattle)(Read(packet.Span, 4, 1));
            return;
        }

        int at = 0;
        // 설명 바이트를 4바이트 단위로 전투 기록에 복사한다.
        for (uint words = length >> 2; words != 0; --words, at += 4)
        {
            Put(battle.Span, 0xf9 + at, Read(packet.Span, 10 + at));
        }

        // 4바이트에 못 미치는 나머지 바이트를 하나씩 복사한다.
        for (uint bytes = length & 3u; bytes != 0; --bytes, ++at)
        {
            Put(battle.Span, 0xf9 + at, Read(packet.Span, 10 + at, 1), 1);
        }

        Put(battle.Span, 0xf8 + unchecked((int)Read(packet.Span, 9, 1)), 0, 1);
        at = 0xf9;
        uint value = Read(battle.Span, at, 1);
        // 복사한 문자열을 NUL까지 한 바이트씩 검사해 허용하지 않는 제어 문자를 정리한다.
        while (value != 0)
        {
            switch (value)
            {
                case 7:
                case 8:
                case 12:
                case 10:
                case 13:
                case 9:
                case 11:
                    Put(battle.Span, at, 0x20, 1);
                    break;
                default:
                    break;
            }

            ++at;
            value = Read(battle.Span, at, 1);
        }

        Need(hooks.RefreshObject)(Read(battle.Span, 0x20));
        Need(hooks.UpdateBattle)(Read(packet.Span, 4, 1));
    }

    /// <summary>원문 확정은 첫 LF를 자르고 NUL부터 isspace를 검사하므로 후행 공백은 남긴다. 0.941에서 추가됐다.</summary>
    /// <param name="copied">256BYTE 실제 복사 버퍼다.</param>
    public static string Confirm(ReadOnlySpan<char> copied)
    {
        if (copied.Length < 256)
        {
            throw new ArgumentOutOfRangeException(nameof(copied), "설명 확정의 256BYTE 실제 복사 버퍼 부족");
        }

        Span<char> text = stackalloc char[256];
        copied.Slice(0, 256).CopyTo(text);
        text[255] = '\0';
        int end = text.IndexOf('\0');
        int line = text.Slice(0, end).IndexOf('\n');
        return new string(text.Slice(0, line < 0 ? end : line));
    }

    /// <summary>내가 연 전투의 설명을 메타 서버에 보낸다. 전투를 연 사람이 아니면 거절 안내만 한다.</summary>
    /// <param name="challenge">같은 실제 CS 참가자 기록이다.</param>
    /// <param name="localOwner">현재 내 참가자 번호다.</param>
    /// <param name="description">표시 바이트를 Latin-1로 담은 새 설명이다. 앞 40바이트만 보낸다.</param>
    /// <param name="denied">거절 안내를 여는 처리다.</param>
    /// <param name="send">완성한 패킷을 보내는 처리다.</param>
    /// <remarks>근거: cpppj NativeMetaBattleDescription.cpp의 SendNativeMetaBattleDescription(0042cc30)을 전투 번호 -1(내 전투)로 부르는 경로다. 2026-12-25 DN 2.471에서 추가했다.</remarks>
    public static void Send(ClientChallengeGlobals challenge, uint localOwner, string description, Action denied, Action<byte[]> send)
    {
        ArgumentNullException.ThrowIfNull(challenge);
        ArgumentNullException.ThrowIfNull(description);
        ArgumentNullException.ThrowIfNull(denied);
        ArgumentNullException.ThrowIfNull(send);
        ReadOnlySpan<byte> own = challenge.Participant(localOwner).Span;
        uint battle = Read(own, 0xa4);
        if (battle == 0 || (Read(own, 0x64, 1) & 4u) == 0) { denied(); return; }
        int end = description.IndexOf('\0');
        byte[] text = System.Text.Encoding.Latin1.GetBytes(end < 0 ? description : description[..end]);
        int length = Math.Min(text.Length, 40);
        byte[] packet = new byte[11 + length];
        packet[0] = 1;
        packet[1] = 0x71;
        Put(packet, 2, unchecked((uint)packet.Length), 2);
        packet[4] = unchecked((byte)battle);
        packet[9] = unchecked((byte)(length + 1));
        text.AsSpan(0, length).CopyTo(packet.AsSpan(10));
        send(packet);
    }
}
