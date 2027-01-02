using System.Buffers.Binary;

// 다이스 삭제 후 현재 Player 기록의 SID 쌍을 정리하고 공통 삭제 후처리로 이어간다.
namespace Netstorm.Core.Original;

/// <summary>다이스 후처리가 매번 빌리는 현재 Player 기록과 공통 부모다.</summary>
public sealed class DaisPostDestroyHooks
{
    /// <summary>현재 Player base와 그 수명을 빌린다.</summary>
    public Func<PlayerRecordAccess>? Players { get; set; }
    /// <summary>기록 대여가 끝난 뒤 호출할 실제 Damageable 후처리다.</summary>
    public Action<int, uint>? Post { get; set; }
}

/// <summary>패치판 다이스 삭제 후 Player SID 쌍의 현재 기록 정리다.</summary>
public static class RawDaisPostDestroy
{
    /// <summary>선택한 장치가 없으면 이미 수행한 쓰기를 유지하며 실패한다.</summary>
    private static T Need<T>(T? hook) where T : Delegate => hook ?? throw new InvalidOperationException("다이스 삭제 후처리의 선택 장치 미연결");
    /// <summary>각 필드 주소 계산에서 현재 다이스 owner BYTE를 다시 읽는다.</summary>
    private static int Offset(RawSidPool pool, int sid, int field) => pool.Slot(sid)[34] * 0xb4 + field;
    /// <summary>현재 Player base의 정확한 DWORD만 읽는다.</summary>
    private static uint Read(PlayerRecordAccess access, int at) => BinaryPrimitives.ReadUInt32LittleEndian(access.Records.Span.Slice(at, 4));
    /// <summary>현재 Player base의 정확한 DWORD만 쓴다.</summary>
    private static void Write(PlayerRecordAccess access, int at, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(access.Records.Span.Slice(at, 4), value);

    /// <summary>저장된 두 SID가 대상일 때만 현재 기록을 재조회하며 원본 복제 필드를 갱신한다.</summary>
    private static void ClearRecords(RawSidPool pool, int sid, DaisPostDestroyHooks hooks)
    {
        if (pool.Slot(sid)[34] == 0) return;
        PlayerRecordAccess access = Need(hooks.Players)();
        try
        {
            if (Read(access, Offset(pool, sid, 0x94)) == (uint)sid)
            {
                Write(access, Offset(pool, sid, 0x94), 0);
                GC.KeepAlive(access.Pin); access = Need(hooks.Players)();
                int primary = Offset(pool, sid, 0x94);
                Write(access, primary + 4, Read(access, primary));
                GC.KeepAlive(access.Pin); access = Need(hooks.Players)();
            }
            if (Read(access, Offset(pool, sid, 0x8c)) == (uint)sid)
            {
                Write(access, Offset(pool, sid, 0x8c), 0);
                GC.KeepAlive(access.Pin); access = Need(hooks.Players)();
                int primary = Offset(pool, sid, 0x8c);
                Write(access, primary + 4, Read(access, primary));
            }
        }
        finally { GC.KeepAlive(access.Pin); }
    }

    /// <summary>현재 Player 기록을 정리한 뒤 대여를 반납하고 같은 flags로 공통 후처리를 실행한다.</summary>
    public static void Run(RawSidPool pool, int sid, uint flags, DaisPostDestroyHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(hooks);
        if (pool.Edition != OriginalEdition.Patch1078) throw new ArgumentException("다이스 현재 Player 후처리는 패치판 전용이다", nameof(pool));
        ClearRecords(pool, sid, hooks);
        Need(hooks.Post)(sid, flags);
    }
}
