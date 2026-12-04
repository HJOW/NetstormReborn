using System.Buffers.Binary;

// 같은 Pool·현재 전송 전역·공간 부모에 참가자별 월드 동기화 순서를 적용한다.
namespace Netstorm.Core.Original;

/// <summary>현재 공유 Regular TYPE와 실제 walker 공간 재등록 장치를 빌린다.</summary>
public sealed record PeerWorldSyncHooks
{
    /// <summary>클라이언트 Form 후보마다 현재 전체 DWORD를 읽는다.</summary>
    public Func<uint>? SharedRegularType { get; init; }
    /// <summary>현재 가상 공간 해제 부모에 원문 인자0을 전달한다.</summary>
    public Action<int, uint>? Unpop { get; init; }
    /// <summary>해제 뒤 같은 현재 좌표의 실제 공간 부모에 원문 인자0을 전달한다.</summary>
    public Action<int, uint>? Repop { get; init; }
}

/// <summary>004a7350/004a6d00의 지형→나머지 서버/종속→walker 순서를 현재 물리에 실행한다.</summary>
public sealed class RawPeerWorldSync
{
    /// <summary>두 서버 순회의 포함 첫 번호다.</summary>
    private const int FirstServer = 15000;
    /// <summary>두 서버 순회의 포함 끝 번호다.</summary>
    private const int LastServer = 23000;
    /// <summary>사본 없이 현재 free·TYPE·종속을 읽는 단일 풀이다.</summary>
    private readonly RawSidPool _pool;
    /// <summary>같은 월드에서 변경하는 현재 TYPE 레코드 표다.</summary>
    private readonly IReadOnlyList<OriginalTypeRecord> _types;
    /// <summary>clientSidAllowed·대상·압축 owner 캐시의 실제 장기 전역이다.</summary>
    private readonly RawSquidTransmissionState _state;
    /// <summary>현재 writer·대상 연결 관문·실제 송신을 실행하는 공통 전송기다.</summary>
    private readonly RawSquidTransmission _transmission;
    /// <summary>원문 함수 값으로 복사한 현재 타입/공간 조회 장치다.</summary>
    private readonly PeerWorldSyncHooks _hooks;

    /// <summary>동기 순회보다 오래 사는 실제 다섯 소유자를 빌리며 상태는 변경하지 않는다.</summary>
    public RawPeerWorldSync(RawSidPool pool, IReadOnlyList<OriginalTypeRecord> types,
        RawSquidTransmissionState state, RawSquidTransmission transmission, PeerWorldSyncHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(types);
        ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(transmission); ArgumentNullException.ThrowIfNull(hooks);
        if (pool.Edition != OriginalEdition.Patch1078) throw new ArgumentException("현재 월드 동기화는10.78 전용");
        _pool = pool; _types = types; _state = state; _transmission = transmission; _hooks = hooks with { };
    }
    /// <summary>선택된 장치만 요구하며 callback 교체 중에도 선택된 함수의 수명을 유지한다.</summary>
    private static T Need<T>(T? hook) where T : Delegate => hook ?? throw new InvalidOperationException("월드 동기화의 선택된 실제 장치 미연결");
    /// <summary>현재 슬롯의 비정렬 child/sibling WORD 하나를 읽는다.</summary>
    private ushort Word(int sid, int offset) => BinaryPrimitives.ReadUInt16LittleEndian(_pool.Slot(sid).Slice(offset, 2));
    /// <summary>전송 뒤 현재 child와 sibling을 재조회하며 서버 종속과 허용된 공유 Regular를 보낸다.</summary>
    private void Children(int parent, uint depth)
    {
        if (depth > (uint)_pool.Capacity) throw new ArgumentOutOfRangeException(nameof(depth), "동기화 종속 깊이의 실제 Pool 범위");
        ushort child = Word(parent, 6); uint visited = 0;
        // 현재 사슬만 순회하며 free/owner 관문을 추가하지 않는다. 순환은 실제 풀의 물리 경계로 거부한다.
        while (child != 0)
        {
            if (++visited > (uint)_pool.Capacity) throw new ArgumentOutOfRangeException(nameof(parent), "동기화 종속 sibling 순환");
            if (child >= FirstServer && child <= LastServer)
            {
                _transmission.SendTo(child, unchecked((int)_state.SyncTarget), 1);
                if (Word(child, 6) != 0) Children(child, depth + 1);
            }
            else if (child >= 5 && child < FirstServer && _pool.Slot(child)[10] < 70
                && _pool.Slot(child)[10] == Need(_hooks.SharedRegularType)())
                _transmission.SendTo(child, unchecked((int)_state.SyncTarget), 1);
            child = Word(child, 4);
        }
    }
    /// <summary>세 단계와 전역 쓰기 순서를 보존하며 실패 시 원문 전역을 임의 정상화하지 않는다.</summary>
    public void Synchronize(uint owner)
    {
        _state.ClientSidAllowed = 1; _transmission.SameOwnerMode(1); _state.SyncTarget = owner;
        // TYPE.flags1의 surface 비트가 있는 서버 객체를 먼저 보내고 그 밖의 서버 객체를 뒤에 보낸다.
        foreach (bool surface in new[] { true, false })
        {
            // 실제 capacity 대신 원문의 포함 범위15000..23000을 각 단계에서 한 번씩 순회한다.
            for (int number = FirstServer; number <= LastServer; number++)
            {
                ReadOnlySpan<byte> raw = _pool.Slot(number); if ((raw[11] & 1) != 0 || raw[10] <= 69) continue;
                if (raw[10] >= _types.Count) throw new ArgumentOutOfRangeException(nameof(owner), "동기화 현재 TYPE 범위");
                if (((_types[raw[10]].Flags1 & 0x800) != 0) != surface) continue;
                _transmission.SendTo(number, unchecked((int)_state.SyncTarget), 1); Children(number, 0);
            }
        }
        _transmission.SameOwnerMode(0); int limit = _pool.Capacity, current = 2;
        // 처음 살아 있는 슬롯은 원문처럼2번부터 찾고 최초 capacity를 free 건너뛰기 상한으로 유지한다.
        while (current < limit && (_pool.Slot(current)[11] & 1) != 0) current++;
        // 각 반복의 현재 Pool 끝과 TYPE를 읽으며 두 공간 호출 뒤 다음 free 상태를 조회한다.
        for (;;)
        {
            if (current < 1 || current >= _pool.Capacity) { _state.ClientSidAllowed = 0; return; }
            byte type = _pool.Slot(current)[10];
            if (type >= _types.Count) throw new ArgumentOutOfRangeException(nameof(owner), "동기화 walker의 현재 TYPE 범위");
            if ((_types[type].Flags2 & 0x10000) != 0) { Need(_hooks.Unpop)(current, 0); Need(_hooks.Repop)(current, 0); }
            current++;
            // 두 가상 호출의 변경을 반영하고 처음 저장한 상한 밖의 free 상태는 읽지 않는다.
            while (current < limit && (_pool.Slot(current)[11] & 1) != 0) current++;
        }
    }
}
