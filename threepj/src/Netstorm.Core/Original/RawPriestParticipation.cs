using System.Buffers.Binary;

// 같은 실제 사제 목록/종속/공간과 현재 타입 전역에서 참여 상태를 판정한다.
namespace Netstorm.Core.Original;

/// <summary>원문 세 타입 DWORD의 현재 주소를 빌리며 초기값 사본을 만들지 않는다.</summary>
public sealed record PriestParticipationState
{
    /// <summary>현재 사제 타입 주소다.</summary>
    public required UIntBox PriestType { get; init; }
    /// <summary>현재 제단 타입 주소다.</summary>
    public required UIntBox AltarType { get; init; }
    /// <summary>현재 다이스 타입 주소다.</summary>
    public required UIntBox DaisType { get; init; }
}
/// <summary>RawPriestParticipation.cpp의00494f10/00495060과 Native가 사용하는 typed DaisAt 부모다.</summary>
public sealed class RawPriestParticipation
{
    /// <summary>후보와 종속의 현재 raw를 공급하는 유일한 풀이다.</summary>
    public RawSidPool Pool { get; }
    /// <summary>사제 등록/제거와 결과9DWORD를 공유하는 같은 상태다.</summary>
    public PriestPostPopState Priests { get; }
    /// <summary>같은 실제 네 단계 버킷이다.</summary>
    private readonly RawSquidHash _hash;
    /// <summary>각 후보의 현재 genus/발자국 표다.</summary>
    private readonly IReadOnlyList<OriginalTypeRecord> _types;
    /// <summary>가짜 포획 판정 대신 실제 종속 사슬을 조회한다.</summary>
    private readonly RawCarrierPreDestroy _carrier;
    /// <summary>같은 현재 타입 주소를 함수 값처럼 복사한 뷰다.</summary>
    private readonly PriestParticipationState _state;
    /// <summary>판본의 실제 표 폭과 같은 Carrier 풀만 검사하고 현재 타입/목록은 읽지 않는다.</summary>
    public RawPriestParticipation(RawSidPool pool, RawSquidHash hash, IReadOnlyList<OriginalTypeRecord> types,
        PriestPostPopState priests, RawCarrierPreDestroy carrier, PriestParticipationState state)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(hash); ArgumentNullException.ThrowIfNull(types);
        ArgumentNullException.ThrowIfNull(priests); ArgumentNullException.ThrowIfNull(carrier); ArgumentNullException.ThrowIfNull(state);
        if (!ReferenceEquals(pool, carrier.Pool) || types.Count != (pool.Edition == OriginalEdition.Patch1078 ? 188 : 171)
            || state.PriestType is null || state.AltarType is null || state.DaisType is null) throw new ArgumentException("사제 참여의 같은 풀/현재 타입 표와 전역 필요");
        Pool = pool; Priests = priests; _hash = hash; _types = types; _carrier = carrier; _state = state with { };
    }
    /// <summary>원문0방향 절삭이며 유한/signed32 물리 범위 밖 좌표는 거부한다.</summary>
    private static int Cell(float value) => !float.IsFinite(value) || (double)value < -2147483648.0 || (double)value >= 2147483648.0
        ? throw new ArgumentOutOfRangeException(nameof(value), "사제 참여 typed 좌표 절삭 범위") : (int)value;
    /// <summary>현재 다이스 타입/좌표와 실제 일반 finder를 사용하며 owner/free/dead 필터를 추가하지 않는다.</summary>
    private int DaisAt(int altar)
    {
        ReadOnlySpan<byte> raw = Pool.Slot(altar); uint type = _state.DaisType.Value;
        if (type >= _types.Count) throw new ArgumentOutOfRangeException(nameof(altar), "사제 참여의 현재 다이스 타입 범위");
        int x = Cell(BinaryPrimitives.ReadSingleLittleEndian(raw[14..])), y = Cell(BinaryPrimitives.ReadSingleLittleEndian(raw[18..]));
        var finder = new RawSquidFinder(Pool, _hash, _types);
        // 같은 버킷/체인에서 처음 일치하는 현재 TYPE만 선택한다.
        for (int sid = finder.Begin(new(x, y, x, y), (_types[(int)type].Flags2 & 6) == 0 ? 1u : 0u); sid != 0; sid = finder.Next())
            if (Pool.Slot(sid)[10] == type) return sid;
        return 0;
    }
    /// <summary>live 첫 일치→첫 Carrier→마지막 유효 Altar이며 실제 풀 순회는2번부터 free만 건너뛴다.</summary>
    public uint Find(uint player)
    {
        uint live = new RawPriestLookup(Pool, Priests).Find(player); if (live != 0) return live;
        int end = Pool.Capacity, candidate = 2; uint savedAltar = 0;
        // 최초 상한까지 free를 건너뛰며 다음 바깥 반복에서는 현재 capacity를 확인한다.
        while (candidate < end && (Pool.Slot(candidate)[11] & 1) != 0) candidate++;
        // 죽음/허공/예측 슬롯을 별도 제외하지 않고 각 하위 뒤 현재 필드를 다시 읽는다.
        for (;;)
        {
            if (candidate < 1 || candidate >= Pool.Capacity) return savedAltar;
            byte type = Pool.Slot(candidate)[10]; if (type >= _types.Count) throw new ArgumentOutOfRangeException(nameof(player), "사제 참여의 현재 후보 타입 범위");
            if ((_types[type].Flags2 & 0x30000) != 0)
            {
                int captured = _carrier.FindContained(candidate, 0x20, _state.PriestType.Value, 0);
                if (captured != 0 && (uint)(Pool.Slot(captured)[12] & 0x7f) == player) return (uint)candidate;
            }
            if (Pool.Slot(candidate)[10] == _state.AltarType.Value)
            {
                int dais = DaisAt(candidate);
                if (dais != 0 && (Pool.Slot(dais)[11] & 2) == 0 && BinaryPrimitives.ReadUInt16LittleEndian(Pool.Slot(candidate)[12..]) == player) savedAltar = (uint)candidate;
            }
            candidate++;
            // 처음 저장한 상한까지의 free만 건너뛰고 다음 반복에서 현재 풀 끝을 읽는다.
            while (candidate < end && (Pool.Slot(candidate)[11] & 1) != 0) candidate++;
        }
    }
    /// <summary>유효하지 않은 owner도 Find를 먼저 실행하고 결과 뒤1..8의 같은 현재9DWORD만 갱신한다.</summary>
    public void Refresh(uint player)
    {
        uint sid = Find(player); uint value = sid == 0 ? 2u : Pool.Slot((int)sid)[10] == _state.PriestType.Value ? 0u : 1u;
        uint[] current = Priests.GetOwnerState(); if (player > 0 && player < current.Length) current[player] = value;
    }
}
