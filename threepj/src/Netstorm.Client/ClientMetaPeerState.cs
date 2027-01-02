using System.Buffers.Binary;
using Netstorm.Core.Original;

// 메타 전투방의 현재 Master와 실제 연결 상태를 원문 순서로 감시한다.
namespace Netstorm.Client;

/// <summary>NativeMetaConnectedState.cpp의 State33이 선택하는 실제 연결 장치다.</summary>
public sealed class ClientMetaPeerHooks
{
    /// <summary>현재 연결의 열린 상태를 조회한다.</summary>
    public Func<uint, bool>? Open { get; init; }
    /// <summary>현재 연결의 실제 접속 상태를 조회한다.</summary>
    public Func<uint, int>? Status { get; init; }
    /// <summary>현재 미배정 연결을 모두 정리한다.</summary>
    public Action? ClosePending { get; init; }
    /// <summary>현재 지정 게임 연결을 닫는다.</summary>
    public Action<uint>? CloseConnection { get; init; }
    /// <summary>현재 자신이 Master임을 통지한다.</summary>
    public Action? NotifyMaster { get; init; }
    /// <summary>현재 Master의 실제 주소 물리와 포트로 접속한다.</summary>
    public Action<uint, ReadOnlyMemory<byte>, uint>? Connect { get; init; }
    /// <summary>현재 게임 로그인 패킷을 보낸다.</summary>
    public Action? SendLogin { get; init; }
    /// <summary>현재 언어로 접속 실패를 번역한다.</summary>
    public Func<string, string>? Translate { get; init; }
    /// <summary>번역된 현재 접속 실패를 표시한다.</summary>
    public Action<string>? Progress { get; init; }
}

/// <summary>메타 State33의 실제 Master·연결·캐시 수명을 실행한다.</summary>
public static class ClientMetaPeerState
{
    /// <summary>원문이 도달한 위치의 실제 장치만 요구한다.</summary>
    private static T Need<T>(T? value) where T : class => value ?? throw new InvalidOperationException("메타 전투 연결의 실제 선택 장치 미연결");
    /// <summary>현재 물리의 선택한 DWORD를 읽는다.</summary>
    private static uint Read(ReadOnlyMemory<byte> bytes, int offset = 0) => BinaryPrimitives.ReadUInt32LittleEndian(bytes.Span[offset..]);
    /// <summary>현재 상태 블록의 첫 DWORD만 쓴다.</summary>
    private static void Next(Memory<byte> bytes, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(bytes.Span, value);
    /// <summary>캡처한 기존 CS의 실제 참가자 기록을 범위 내에서 빌린다.</summary>
    private static ReadOnlyMemory<byte> Participant(ReadOnlyMemory<byte> bytes, uint index)
    {
        if (index >= RawChallengeState.ParticipantCount) throw new ArgumentOutOfRangeException(nameof(index), "메타 연결의 실제 참가자40칸 범위");
        return bytes.Slice(checked(RawChallengeState.ParticipantOffset + (int)index * RawChallengeState.ParticipantBytes), RawChallengeState.ParticipantBytes);
    }
    /// <summary>현재 네 캐시를 원문 순서로 무효화하고 통지를 지운다.</summary>
    private static void Invalidate(ClientMetaConnectedGlobals globals)
    {
        globals.PeerIndex.Value = uint.MaxValue; globals.PeerValue.Value = uint.MaxValue;
        globals.Battle.Value = uint.MaxValue; globals.Seat.Value = uint.MaxValue; globals.Notified.Value = 0;
    }
    /// <summary>현재 대기 연결 뒤 게임 연결1~9를 순서대로 닫는다.</summary>
    private static void ClosePeers(ClientMetaPeerHooks hooks)
    {
        Need(hooks.ClosePending)();
        // 실제 연결1부터9까지 모두 닫으며 Root·Challenge는 유지한다.
        for (uint id = 1; id <= 9; id++) Need(hooks.CloseConnection)(id);
    }
    /// <summary>닫기 callback 뒤 같은 현재 CS 참가자와 현재 포트로 Master에 접속한다.</summary>
    private static void ConnectMaster(ClientMetaConnectedGlobals globals, ClientChallengeGlobals challenge, ClientMetaPeerHooks hooks, int master)
    {
        uint port = globals.GamePort.Value; var record = challenge.Participant(unchecked((uint)master));
        Need(hooks.Connect)(9, record[0x1a0..], port);
    }

    /// <summary>방장 주소가 127.0.0.1인데 서버는 다른 PC에 있으면 서버 주소로 바꾼다. 그 밖에는 받은 주소를 그대로 돌려준다.</summary>
    /// <param name="address">참가자 기록의 주소 문자열이다. 뒤에 NUL이 이어질 수 있다.</param>
    /// <param name="server">현재 메타 서버 연결(11)의 20바이트 주소다. 앞 두 바이트가 2이고 4~7번이 IPv4다.</param>
    /// <returns>접속할 주소 문자열이다.</returns>
    /// <remarks>cpppj의 R.exe는 자기 PC의 방장이 127.0.0.1로 들어오면(CP1547) 그 주소를 다른 PC의 참가자에게 그대로 알린다. (2026-12-28 2.493)</remarks>
    public static string ReachableMaster(string address, ReadOnlySpan<byte> server)
    {
        ArgumentNullException.ThrowIfNull(address);
        int end = address.IndexOf('\0'); string text = end < 0 ? address : address[..end];
        if (text != "127.0.0.1" || server.Length < 8 || server[0] != 2 || server[4] is 0 or 127) return address;
        return $"{server[4]}.{server[5]}.{server[6]}.{server[7]}";
    }

    /// <summary>현재 자기 참가자의 전투에서 첫 Master 표시 참가자를 찾는다.</summary>
    /// <param name="challenge">현재 실제 CS 소유자다.</param>
    /// <param name="owner">현재 자기 참가자 번호다.</param>
    /// <returns>첫 Master 번호 또는 -1이다.</returns>
    public static int FindMaster(ClientChallengeGlobals challenge, uint owner)
    {
        ArgumentNullException.ThrowIfNull(challenge);
        uint battle = Read(challenge.Participant(owner), 0xa4); if (battle == 0) return -1;
        var record = challenge.Battle(battle);
        // 원문은 0칸만 건너뛰고 현재 참가자의 Master 비트4를 확인한다.
        for (int slot = 0; slot < 8; slot++)
        {
            uint candidate = Read(record, 0x38 + slot * 4); if (candidate == 0) continue;
            if ((challenge.Participant(candidate).Span[0x64] & 4) != 0) return unchecked((int)candidate);
        }
        return -1;
    }

    /// <summary>현재 State33의 Challenge와 게임 Master 연결을 한 번 감시한다.</summary>
    /// <param name="globals">같은 Client 상태·캐시·포트다.</param>
    /// <param name="challenge">현재 CS의 실제 장기 소유자다.</param>
    /// <param name="player">같은 현재 Player 상태다.</param>
    /// <param name="hooks">선택한 위치에서 사용할 실제 장치다.</param>
    /// <returns>공통 상태 확정이다.</returns>
    public static LocalMissionParentResult Run(ClientMetaConnectedGlobals globals, ClientChallengeGlobals challenge, PlayerWorldState player, ClientMetaPeerHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(globals); ArgumentNullException.ThrowIfNull(challenge); ArgumentNullException.ThrowIfNull(player); ArgumentNullException.ThrowIfNull(hooks);
        var state = globals.State;
        if (Read(state.Current) != 33) throw new InvalidOperationException("메타 State33의 실제 current 계약");
        if (!Need(hooks.Open)(11)) { Need(hooks.Progress)(Need(hooks.Translate)("Challenge Server connection lost.")); Next(state.Next, 3); return LocalMissionParentResult.Commit; }
        if (player.PlayerKnown == 0) return LocalMissionParentResult.Commit;
        ReadOnlyMemory<byte> captured = challenge.Bytes; var own = Participant(captured, player.BattleOwner); uint battle = Read(own, 0xa4);
        if (battle == 0) { ClosePeers(hooks); Invalidate(globals); }
        else
        {
            int master = FindMaster(challenge, player.BattleOwner);
            uint value = master < 0 ? uint.MaxValue : Read(Participant(captured, unchecked((uint)master)), 0xa8);
            if (globals.PeerIndex.Value != unchecked((uint)master) || globals.PeerValue.Value != value || globals.Battle.Value != battle || globals.Seat.Value != Read(own, 0xa8))
            {
                globals.PeerIndex.Value = unchecked((uint)master); globals.PeerValue.Value = value;
                globals.Battle.Value = Read(own, 0xa4); globals.Seat.Value = Read(own, 0xa8); globals.Notified.Value = 0;
                ClosePeers(hooks);
                if (unchecked((uint)master) == player.BattleOwner) Need(hooks.NotifyMaster)();
                // master 부재(-1)에는 참가자 주소를 읽거나 접속하지 않고 다음 State33 갱신을 기다린다. 원본10.78은 참가자 배열 앞을 읽을 수 있고
                // cpppj CP1549(`NativeMetaConnectedState.cpp`)가 이 읽기·접속만 생략한 11.01 의도적 차이와 같다. 캐시/통지 갱신·연결 정리·다음33은 유지한다.
                // (2026-12-24 2.407, DN-CP1549-1)
                else if (master >= 0) ConnectMaster(globals, challenge, hooks, master);
            }
            if (unchecked((uint)master) != player.BattleOwner && master != -1)
            {
                if (!Need(hooks.Open)(9)) ConnectMaster(globals, challenge, hooks, master);
                if (Need(hooks.Status)(9) != 0 && globals.Notified.Value == 0)
                {
                    globals.Notified.Value = 1; Need(hooks.SendLogin)(); Next(state.Next, 33); return LocalMissionParentResult.Commit;
                }
            }
        }
        Next(state.Next, 33); return LocalMissionParentResult.Commit;
    }
}
