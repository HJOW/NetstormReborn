using System.Buffers.Binary;
using System.Globalization;
using System.Text;

// cpppj/src/o/RawBattleReconnect.cpp(004b8cb0)다. 서버가 끊기면 저장 상태를 다시 읽고 다음 서버를 고른다.
// 2026-12-20 2.352에서 추가했다. 그전에는 주최자가 나가면 남은 참가자가 서버를 넘겨받지 못했다.
namespace Netstorm.Core.Original;

/// <summary>재접속이 읽고 쓰는 현재 전역이다. 2026-12-20 2.352에서 추가했다.</summary>
public sealed class BattleReconnectGlobals
{
    /// <summary>현재/다음 상태 블록이다.</summary>
    public required LocalMissionStateStorage State { get; init; }

    /// <summary>중단 예약, 대본 중단, 진입 출처 DWORD다.</summary>
    public required UIntBox AbortPending { get; init; }

    /// <summary>대본 중단 DWORD다.</summary>
    public required UIntBox ScriptBreak { get; init; }

    /// <summary>진입 출처 DWORD다.</summary>
    public required UIntBox SourceType { get; init; }

    /// <summary>자기 구독자 번호다.</summary>
    public required UIntBox MySubscriber { get; init; }

    /// <summary>저장 상태가 되살린 소유자와 구독자다.</summary>
    public required UIntBox RestoreOwner { get; init; }

    /// <summary>저장 상태가 되살린 구독자다.</summary>
    public required UIntBox RestoreSubscriber { get; init; }

    /// <summary>자동 재접속 안 함 안내의 생존 번호(005c893c)다.</summary>
    public required UIntBox NoRestartSerial { get; init; }

    /// <summary>이전 이름과 현재 이름의 NUL 종료 물리다.</summary>
    public required ReadOnlyMemory<byte> PreviousHandle { get; init; }

    /// <summary>현재 이름 물리다.</summary>
    public required Memory<byte> Handle { get; init; }

    /// <summary>저장 상태를 읽은 뒤의 현재 9행 플레이어 기록이다.</summary>
    public required Func<ReadOnlyMemory<byte>> Players { get; init; }
}

/// <summary>재접속의 실제 효과다. 2026-12-20 2.352에서 추가했다.</summary>
public sealed class BattleReconnectHooks
{
    /// <summary>전투가 끝났는지다.</summary>
    public required Func<bool> BattleFinished { get; init; }

    /// <summary>진단 검사 중인지다.</summary>
    public required Func<bool> Checking { get; init; }

    /// <summary>모든 연결을 닫는다.</summary>
    public required Action CloseAll { get; init; }

    /// <summary>저장 상태를 다시 읽는다.</summary>
    public required Action ReadSaved { get; init; }

    /// <summary>원격 후보를 골랐을 때 그 구독자 ID를 알린다. 상태·연결은 바꾸지 않는다. 2026-12-23 DN 2.398에서 추가했다.</summary>
    public Action<uint>? RemoteSelected { get; init; }

    /// <summary>현재 상태 15(서버 인수)를 동기로 실행한다.</summary>
    public required Action TakeServer { get; init; }

    /// <summary>저장 상태를 지운다.</summary>
    public required Action DeleteSaved { get; init; }

    /// <summary>현재 이름을 설정에 반영한다.</summary>
    public required Action<string> SetHandle { get; init; }

    /// <summary>진단 1d에 남긴다.</summary>
    public required Action<string> Log { get; init; }

    /// <summary>원격 서버에 접속할 게임 포트다.</summary>
    public required Func<uint> GamePort { get; init; }

    /// <summary>현재 로컬 SP다.</summary>
    public required Func<float> LocalSp { get; init; }

    /// <summary>복귀하는 원문 진단이다.</summary>
    public required Action<string, uint> Assertion { get; init; }

    /// <summary>안내 창이 살아 있는지다.</summary>
    public required Func<uint, bool> SerialAlive { get; init; }

    /// <summary>자동 재접속을 하지 않는다는 안내를 띄우고 번호를 돌려준다.</summary>
    public required Func<uint> TellNotRestart { get; init; }
}

/// <summary>서버 후보를 고른다. 2026-12-20 2.352에서 추가했다.</summary>
public static class RawBattleReconnect
{
    /// <summary>자기 차례면 상태 15를 실행해 서버를 인수하고, 다른 후보면 다음 상태 7을 써 참을 돌려준다.</summary>
    /// <param name="reloadFile">저장 파일로 되살리는 수동 복구면 참이다.</param>
    /// <param name="g">현재 전역이다.</param>
    /// <param name="h">실제 효과다.</param>
    /// <returns>원격 후보를 골라 다음 상태를 썼으면 참이다.</returns>
    public static bool Reconnect(bool reloadFile, BattleReconnectGlobals g, BattleReconnectHooks h)
    {
        ArgumentNullException.ThrowIfNull(g);
        ArgumentNullException.ThrowIfNull(h);
        if (g.AbortPending.Value != 0 || h.BattleFinished()) return false;
        g.ScriptBreak.Value = 1;
        h.CloseAll();
        h.ReadSaved();
        // 플레이어 기록의 지정 위치에서 32비트 값을 읽는다.
        uint Field(uint owner, int offset) => BinaryPrimitives.ReadUInt32LittleEndian(g.Players().Span[((int)owner * 180 + offset)..]);
        uint serverCount = 0, serverOwner = 0;
        // 서버 표시(비트 8)는 접속 여부와 무관하게 센다.
        for (uint owner = 1; owner < 9; owner++)
            if ((Field(owner, 0x50) & 8) != 0) { ++serverCount; serverOwner = owner; }
        if (serverCount != 1 || serverOwner == 0)
        {
            g.SourceType.Value = 0;
            BinaryPrimitives.WriteUInt32LittleEndian(g.State.Next.Span, 3);
            return false;
        }

        uint activeCount = 0, activeOwner = 0;
        // 접속 비트가 남은 참가자를 센다.
        for (uint owner = 1; owner < 9; owner++)
            if ((Field(owner, 0x50) & 1) != 0) { ++activeCount; activeOwner = owner; }
        // 상태를 15로 바꾸고 서버 역할을 넘겨받는다.
        void TakeOver()
        {
            BinaryPrimitives.WriteUInt32LittleEndian(g.State.Current.Span, 15);
            h.TakeServer();
        }

        if (activeCount == 1 && !reloadFile && Field(activeOwner, 0x2c) == g.MySubscriber.Value)
        {
            TakeOver();
            return false;
        }

        uint attempt = reloadFile ? 0u : 1u, index = unchecked(serverOwner + attempt - 1);
        // 서버 소유자부터 한 바퀴 안에서 다음 후보를 찾는다.
        for (; attempt < 8; ++attempt, ++index)
        {
            uint owner = index % 8 + 1;
            uint flags = Field(owner, 0x50);
            if ((flags & 1) == 0 || (flags & 0x200) != 0 || (reloadFile && owner == g.RestoreOwner.Value)) continue;
            uint candidate = Field(owner, 0x2c);
            if (candidate == g.MySubscriber.Value)
            {
                if (h.Checking() && reloadFile) h.Assertion("!reloadFile", 0xf24);
                TakeOver();
                return false;
            }

            h.RemoteSelected?.Invoke(candidate);
            g.MySubscriber.Value = g.RestoreSubscriber.Value;
            ReadOnlySpan<byte> previous = g.PreviousHandle.Span;
            int length = previous.IndexOf((byte)0);
            if (length < 0 || length >= g.Handle.Length) throw new InvalidOperationException("재접속 이전 이름의 NUL 누락");
            previous[..(length + 1)].CopyTo(g.Handle.Span);
            h.SetHandle(Encoding.Latin1.GetString(previous[..length]));
            ReadOnlySpan<byte> address = g.Players().Span.Slice((int)owner * 180 + 0x30, 30);
            int end = address.IndexOf((byte)0);
            if (end < 0) throw new InvalidOperationException("재접속 주소의 NUL 누락");
            Span<byte> next = g.State.Next.Span;
            address[..(end + 1)].CopyTo(next[0x54..]);
            BinaryPrimitives.WriteUInt32LittleEndian(next[(31 * 4)..], h.GamePort());
            BinaryPrimitives.WriteUInt32LittleEndian(next, 7);
            BinaryPrimitives.WriteUInt32LittleEndian(next[(33 * 4)..], 1);
            float sp = h.LocalSp();
            BinaryPrimitives.WriteUInt32LittleEndian(next[(34 * 4)..], float.IsFinite(sp) ? unchecked((uint)(long)sp) : 0u);
            h.Log(string.Create(CultureInfo.InvariantCulture, $"Server down, reconnecting to new server {Encoding.Latin1.GetString(address[..end])}\n"));
            return true;
        }

        if (!reloadFile)
        {
            if (h.SerialAlive(g.NoRestartSerial.Value)) return false;
            g.NoRestartSerial.Value = h.TellNotRestart();
        }

        h.DeleteSaved();
        return false;
    }
}
