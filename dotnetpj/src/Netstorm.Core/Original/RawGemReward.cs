using System.Buffers.Binary;

// 오벨리스크의 현재 QA/가중 Deck 추첨과 실제 생성·배치·삭제 순서를 복원한다.
namespace Netstorm.Core.Original;

/// <summary>효과 뒤 다시 읽는 원문 TYPE 개수와 오벨리스크 역할이다.</summary>
public sealed class GemRewardState
{
    /// <summary>00541348의 현재 signed TYPE 개수다.</summary>
    public int TypeCount { get; set; } = 188;
    /// <summary>00541218의 현재 전체 오벨리스크 TYPE다.</summary>
    public uint BuriedType { get; set; } = 112;
}

/// <summary>추첨 계산과 구별한 현재 시각·진단·실제 월드 경계다.</summary>
public sealed class GemRewardHooks
{
    /// <summary>초기화 전 같은352BYTE 임시 Deck의 미정 바이트를 공급한다.</summary>
    public Action<Memory<byte>>? Fill { get; set; }
    /// <summary>실제 벽시각/Deck 진단·로그 경계다.</summary>
    public DeckDrawHooks Deck { get; set; } = new();
    /// <summary>Gem.cpp f6/104/10a의 정상 복귀 가능한 원문 진단이다.</summary>
    public Action<uint>? Assertion { get; set; }
    /// <summary>실제 항목 추가가 선택한 원문 축소/중복 진단이다.</summary>
    public Action<ProductionDeckAssertion>? DeckAssertion { get; set; }
    /// <summary>현재 선택 TYPE와 flags0의 실제 공장 생성이다.</summary>
    public Func<uint, uint, int>? Create { get; set; }
    /// <summary>생성 뒤 현재 좌표로 실행하는 실제 가상 Pop이다.</summary>
    public Action<int, float, float, uint>? Pop { get; set; }
    /// <summary>Pop 뒤 원 오벨리스크의 현재 가상 삭제다.</summary>
    public Action<int, uint>? Destroy { get; set; }
}

/// <summary>461f00/4620c0의 전체 보상/변환을 동일 풀·TYPE·난수·현재 제외 목록으로 실행한다.</summary>
public sealed class RawGemReward
{
    /// <summary>오벨리스크와 생성 결과가 공유하는 실제50BYTE 풀이다.</summary>
    private readonly RawSidPool _pool;
    /// <summary>진단/제외 조회 뒤 현재 수준·genus를 읽는188TYPE다.</summary>
    private readonly IReadOnlyList<OriginalTypeRecord> _types;
    /// <summary>Open의 seed만 소비하는 같은 전역 게임 난수다.</summary>
    private readonly GameRandom _random;
    /// <summary>건설과 같은 현재 목록이며 저장 항목의 낮은BYTE만 비교한다.</summary>
    private readonly RawPostPopList _excluded;
    /// <summary>다음 반복/공개 변환이 다시 읽는 실제 현재 상태다.</summary>
    private readonly GemRewardState _state;
    /// <summary>실제 선택된 큰 하위만 요구하는 장치다.</summary>
    private readonly GemRewardHooks _hooks;
    /// <summary>PATCH/188TYPE와 같은 장기 참조만 빌리며 추첨/초기화를 실행하지 않는다.</summary>
    public RawGemReward(RawSidPool pool, IReadOnlyList<OriginalTypeRecord> types, GameRandom random, RawPostPopList excluded, GemRewardState state, GemRewardHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(types); ArgumentNullException.ThrowIfNull(random); ArgumentNullException.ThrowIfNull(excluded); ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(hooks);
        if (pool.Edition != OriginalEdition.Patch1078 || types.Count != 188) throw new ArgumentException("오벨리스크 보상의 PATCH/188TYPE 필요");
        _pool = pool; _types = types; _random = random; _excluded = excluded; _state = state; _hooks = hooks;
    }
    /// <summary>현재 실제 풀 정체성만 빌리며 대상이나 TYPE를 복사하지 않는다.</summary>
    public RawSidPool Pool => _pool;
    /// <summary>선택된 큰 하위 누락을 빈 성공으로 바꾸지 않는다.</summary>
    private static T Need<T>(T? hook) where T : Delegate => hook ?? throw new InvalidOperationException("오벨리스크 보상의 실제 경계 미연결");
    /// <summary>손상된 QA/TYPE는 실제188행을 읽기 전에 거부한다.</summary>
    private OriginalTypeRecord Type(uint type) => type < _types.Count ? _types[(int)type] : throw new ArgumentOutOfRangeException(nameof(type), "오벨리스크 현재 TYPE 범위");
    /// <summary>현재 목록의 각 저장 BYTE와 전체DWORD 인자를 첫 일치까지만 비교한다.</summary>
    private bool Excluded(uint type)
    {
        // 원문과 같이 호출 당시 실제 목록을 순서대로 읽는다.
        foreach (uint entry in _excluded.Items()) if (unchecked((byte)entry) == type) return true; return false;
    }
    /// <summary>미사용 인자5와 구별해 현재 TYPE 전체로 실제 Deck을 만들고 별도 벽시각으로 추첨한다.</summary>
    public uint Choose(uint unused = 5)
    {
        byte[] raw = new byte[ProductionDeckLayout.Bytes]; Need(_hooks.Fill)(raw); RawDeckDraw.Initialize(raw);
        // 정상 복귀 진단이 바꾼 현재 signed 개수를 매 반복 끝에 다시 읽는다.
        for (int kind = 0; kind < _state.TypeCount; kind++)
        {
            uint current = (uint)kind; if ((Type(current).Flags2 & 0x100) == 0 || Excluded(current)) continue;
            int level = Type(current).Level, chance;
            switch (level)
            {
                case 0: chance = 20; break; case 1: chance = 30; break; case 2: chance = 50; break; case 3: chance = 100; break;
                case 98: case 99: continue; default: Need(_hooks.Assertion)(0xf6); continue;
            }
            RawDeckDraw.Append(raw, current, chance, _hooks.DeckAssertion);
        }
        uint selected = 0;
        if (BinaryPrimitives.ReadUInt32LittleEndian(raw.AsSpan(ProductionDeckLayout.Count)) != 0)
        {
            var deck = new RawDeckDraw(raw, _random, _hooks.Deck); deck.Open(_random.Next(10000)); selected = deck.Draw(); deck.Close(); if (selected != 0) return selected;
        }
        Need(_hooks.Assertion)(0x104); return selected;
    }
    /// <summary>현재 QA가 유효한 genus면 제외/수준과 무관하게 쓰고 아니면 실제 추첨 뒤 생성→현재좌표 Pop→삭제한다.</summary>
    public int Reveal(int buried)
    {
        ReadOnlySpan<byte> raw = _pool.Slot(buried); if (raw[10] != _state.BuriedType || (raw[11] & 1) != 0) Need(_hooks.Assertion)(0x10a);
        uint type = BinaryPrimitives.ReadUInt16LittleEndian(_pool.Slot(buried)[12..]); if (type == 0 || (Type(type).Flags2 & 0x100) == 0) type = Choose(5);
        int created = Need(_hooks.Create)(type, 0); raw = _pool.Slot(buried); Need(_hooks.Pop)(created, BinaryPrimitives.ReadSingleLittleEndian(raw[14..]), BinaryPrimitives.ReadSingleLittleEndian(raw[18..]), 0); Need(_hooks.Destroy)(buried, 0); return created;
    }
}
