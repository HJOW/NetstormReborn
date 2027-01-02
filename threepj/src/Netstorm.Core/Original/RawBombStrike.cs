using System.Buffers.Binary;

// 원문 네 직접 피해 주문의 현재 자격/효과와 공유 난수 소비 순서를 복원한다.
namespace Netstorm.Core.Original;

/// <summary>큰 효과 뒤 같은 원문 위치에서 다시 읽는 현재 권한/특별 대상/생성 TYPE다.</summary>
public sealed class BombStrikeState
{
    /// <summary>독립 입력의 현재 권한 DWORD다.</summary>
    public uint Boss { get; set; }
    /// <summary>독립 입력의 특별 삭제 대상 TYPE다.</summary>
    public uint SpecialType { get; set; } = 138;
    /// <summary>독립 입력의 첫 생성 효과 TYPE다.</summary>
    public uint FirstEffectType { get; set; } = 174;
    /// <summary>독립 입력의 미티어 반복 생성 TYPE다.</summary>
    public uint HailEffectType { get; set; } = 177;
    /// <summary>Native의 같은 현재540bc4를 소비 위치에서 읽는다.</summary>
    public Func<uint>? CurrentBoss { get; set; }
    /// <summary>현재 대상 비교 위치에서 같은541280을 읽는다.</summary>
    public Func<uint>? CurrentSpecialType { get; set; }
    /// <summary>첫 생성 직전에 같은541310을 읽는다.</summary>
    public Func<uint>? CurrentFirstEffectType { get; set; }
    /// <summary>반복의 각 생성 직전에 같은54131c를 읽는다.</summary>
    public Func<uint>? CurrentHailEffectType { get; set; }
    /// <summary>생성/Pop 뒤 현재 권한 또는 독립 입력을 읽는다.</summary>
    public uint ReadBoss() => CurrentBoss?.Invoke() ?? Boss;
    /// <summary>실제 대상 비교 때 현재 특별 TYPE를 읽는다.</summary>
    public uint ReadSpecialType() => CurrentSpecialType?.Invoke() ?? SpecialType;
    /// <summary>그라비테이션 생성 직전 현재 TYPE를 읽는다.</summary>
    public uint ReadFirstEffectType() => CurrentFirstEffectType?.Invoke() ?? FirstEffectType;
    /// <summary>미티어 각 생성 직전 현재 TYPE를 읽는다.</summary>
    public uint ReadHailEffectType() => CurrentHailEffectType?.Invoke() ?? HailEffectType;
}

/// <summary>같은 실제 월드/음향/빔/투영 장치의 선택된 경계다.</summary>
public sealed class BombStrikeHooks
{
    /// <summary>현재 TYPE/flags2의 실제 공장 생성이다.</summary>
    public Func<uint, uint, int>? Create { get; set; }
    /// <summary>생성 뒤 대상 중심과 새 객체의 현재 표로 실제 Pop을 실행한다.</summary>
    public Action<int, uint, float, float, uint>? Pop { get; set; }
    /// <summary>현재 대상 표/피해량/현재 owner BYTE/부모의 실제 가상98이다.</summary>
    public Action<int, uint, int, byte, int>? Damage { get; set; }
    /// <summary>특별 대상의 현재 표/flags100008 삭제다.</summary>
    public Action<int, uint, uint>? Destroy { get; set; }
    /// <summary>현재 부모 중심의 thunderCrack.wav/flags0 음향이다.</summary>
    public Action<float, float>? Sound { get; set; }
    /// <summary>현재 QA와 대상 사이의 실제 빔이다.</summary>
    public Action<int, int>? Beam { get; set; }
    /// <summary>같은 캡처 중심으로 두 번 호출할 실제 화면 투영이다.</summary>
    public Func<float, float, (int X, int Y)>? Project { get; set; }
    /// <summary>첫 투영 x/y0·둘째 투영점/수명5의 실제 기둥이다.</summary>
    public Action<int, (int X, int Y), (int X, int Y), float>? Column { get; set; }
}

/// <summary>정확한 네 현재 가상 표의 자격/직접 피해를 현재 TYPE·공유 게임 난수로 실행한다.</summary>
public sealed class RawBombStrike
{
    /// <summary>부모/대상/QA/생성물의 실제50BYTE 풀이다.</summary>
    private readonly RawSidPool _pool;
    /// <summary>현재 genus/HP 보유/발자국을 읽는188TYPE다.</summary>
    private readonly IReadOnlyList<OriginalTypeRecord> _types;
    /// <summary>다른 효과와 같은 실제 게임 난수다.</summary>
    private readonly GameRandom _random;
    /// <summary>외부 효과 뒤 읽는 현재 전역이다.</summary>
    private readonly BombStrikeState _state;
    /// <summary>실제 도달한 하위만 요구하는 장치다.</summary>
    private readonly BombStrikeHooks _hooks;
    /// <summary>같은10.78/188TYPE·게임 난수/전역을 빌리며 효과를 실행하지 않는다.</summary>
    public RawBombStrike(RawSidPool pool, IReadOnlyList<OriginalTypeRecord> types, GameRandom random, BombStrikeState state, BombStrikeHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(types); ArgumentNullException.ThrowIfNull(random); ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(hooks);
        if (pool.Edition != OriginalEdition.Patch1078 || types.Count != 188) throw new ArgumentException("직접 피해 주문 판본/TYPE 오류");
        _pool = pool; _types = types; _random = random; _state = state; _hooks = hooks;
    }
    /// <summary>상위 결선이 같은 실제 저장소인지 확인한다.</summary>
    public RawSidPool Pool => _pool;
    /// <summary>선택된 실제 하위 누락을 빈 성공으로 바꾸지 않는다.</summary>
    private static T Need<T>(T? hook) where T : Delegate => hook ?? throw new InvalidOperationException("직접 피해 주문 실제 하위 미연결");
    /// <summary>현재 물리 필드의 지정 BYTE/WORD/DWORD만 읽는다.</summary>
    private uint Read(int sid, int offset, int width = 4) => width switch { 1 => _pool.Slot(sid)[offset], 2 => BinaryPrimitives.ReadUInt16LittleEndian(_pool.Slot(sid)[offset..]), _ => BinaryPrimitives.ReadUInt32LittleEndian(_pool.Slot(sid)[offset..]) };
    /// <summary>큰 효과 뒤 바뀐 종류를 이전 TYPE로 고정하지 않는다.</summary>
    private OriginalTypeRecord Type(int sid)
    {
        int kind = (int)Read(sid, 10, 1); if (kind >= _types.Count) throw new ArgumentOutOfRangeException(nameof(sid), "직접 피해 주문 현재TYPE 범위"); return _types[kind];
    }
    /// <summary>현재 발자국 중심의 double 계산 뒤 float 저장이다.</summary>
    private (float X, float Y) Center(int sid)
    {
        OriginalTypeRecord type = Type(sid); return ((float)((double)BitConverter.UInt32BitsToSingle(Read(sid, 14)) - type.FootX * .5), (float)((double)BitConverter.UInt32BitsToSingle(Read(sid, 18)) - type.FootY * .5));
    }
    /// <summary>현재 표가 원문의 네 직접 피해 계열인지 확인한다.</summary>
    public bool Handles(int parent) => Read(parent, 0) is 0x502908 or 0x5029d0 or 0x502aa8 or 0x502b70;
    /// <summary>첫 계열의 마스크 전체와 나머지 HP 보유/genus의0/1을 구별해 반환한다.</summary>
    public uint MayTarget(int parent, int target)
    {
        uint table = Read(parent, 0); if (!Handles(parent)) throw new ArgumentException("직접 피해 주문 자격 가상 표 오류");
        OriginalTypeRecord type = Type(target); if (table == 0x502908) return type.Flags2 & 0x120000;
        bool hasHp = (type.Flags2 & 0x400000) != 0 ? (Read(target, 40, 1) & 1) != 0 : (type.Flags1 & 0x10) != 0;
        return hasHp && (type.Flags2 & 0x80074200) != 0 ? 1u : 0;
    }
    /// <summary>실제 피해 직전 현재 대상 표와 현재 부모 owner를 읽는다.</summary>
    private void Hit(int parent, int target, int amount) => Need(_hooks.Damage)(target, Read(target, 0), amount, (byte)Read(parent, 34, 1), parent);
    /// <summary>실제 생성 뒤 현재 대상 중심/새 객체 표를 읽어 Pop한다.</summary>
    private void Spawn(int target, uint kind)
    {
        int created = Need(_hooks.Create)(kind, 2); var center = Center(target); Need(_hooks.Pop)(created, Read(created, 0), center.X, center.Y, 0);
    }
    /// <summary>기둥/빔 효과 뒤 현재 부모 중심으로 음향을 요청한다.</summary>
    private void Sound(int parent) { var center = Center(parent); Need(_hooks.Sound)(center.X, center.Y); }
    /// <summary>각 계열의 죽음/QA·현재 HP·현재 역할과 난수 소비/효과 순서를 독립적으로 보존한다.</summary>
    public void Apply(int parent, int target)
    {
        uint table = Read(parent, 0); if (!Handles(parent)) throw new ArgumentException("직접 피해 주문 효과 가상 표 오류");
        if (target == Read(parent, 12, 2)) return;
        if (table == 0x502908)
        {
            Spawn(target, _state.ReadFirstEffectType());
            if (Read(target, 10, 1) != _state.ReadSpecialType()) Hit(parent, target, 2000);
            else if (_state.ReadBoss() != 0) Need(_hooks.Destroy)(target, Read(target, 0), 0x100008);
            return;
        }
        if (table == 0x5029d0)
        {
            int savedSource = (ushort)Read(parent, 12, 2); if ((Read(target, 11, 1) & 2) != 0) return;
            Sound(parent);
            if (savedSource != 0 && (Read(savedSource, 11, 1) & 3) == 0) Need(_hooks.Beam)((ushort)Read(parent, 12, 2), target);
            Hit(parent, target, 500); return;
        }
        if (table == 0x502aa8)
        {
            if ((Read(target, 11, 1) & 2) != 0) return;
            var center = Center(target); var from = Need(_hooks.Project)(center.X, center.Y); var to = Need(_hooks.Project)(center.X, center.Y);
            Need(_hooks.Column)(target, (from.X, 0), to, 5f); Sound(parent); uint count = _random.Next(4) + 1;
            // 반복 수는 최초 난수이며 HP는 피해량 난수를 소비한 뒤 읽는다.
            for (uint i = 0; i < count; i++)
            {
                uint choice = _random.Next(3);
                if (choice < 2)
                {
                    int amount = (int)(_random.Next(400) + 100), hp = unchecked((int)Read(target, 26));
                    if (hp < 1) return; Hit(parent, target, amount); if (hp < amount) return;
                }
            }
            return;
        }
        uint repeats = _random.Next(49) + 1;
        // 미티어는 초기 dead 관문 없이 매 성공 난수의 생성/Pop 뒤에 피해량과 현재 HP를 읽는다.
        for (uint i = 0; i < repeats; i++)
        {
            if (_random.Next(2) != 0)
            {
                Spawn(target, _state.ReadHailEffectType()); int amount = (int)(_random.Next(30) + 20), hp = unchecked((int)Read(target, 26));
                if (hp < 1) return; Hit(parent, target, amount); if (hp < amount) return;
            }
        }
    }
}
