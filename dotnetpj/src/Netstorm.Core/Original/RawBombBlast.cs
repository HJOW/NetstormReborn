using System.Buffers.Binary;

// 원문502370 폭발의 현재 자격/HP 보유·캡처 기하/피해와 경계 변환 순서를 복원한다.
namespace Netstorm.Core.Original;

/// <summary>외부 효과 뒤 읽는 같은 현재 권한/특별 대상/동맹 전역이다.</summary>
public sealed class BombBlastState
{
    /// <summary>원문540bc4의 현재 권한 DWORD다.</summary>
    public uint Boss { get; set; }
    /// <summary>실제 Native 권한의 현재 DWORD를 소비 위치에서 읽는다.</summary>
    public Func<uint>? CurrentBoss { get; set; }
    /// <summary>현재 성장 중인 레인 블러커 TYPE다.</summary>
    public uint GrowingRainBlockerType { get; set; } = 150;
    /// <summary>실제 Native 성장 중인 레인 블러커의 전체 DWORD 역할이다.</summary>
    public Func<uint>? CurrentGrowingRainBlockerType { get; set; }
    /// <summary>현재 사제 TYPE다.</summary>
    public uint PriestType { get; set; } = 158;
    /// <summary>실제 Native 사제의 전체 DWORD 역할이다.</summary>
    public Func<uint>? CurrentPriestType { get; set; }
    /// <summary>owner*9+owner로 읽는81DWORD의 현재 동맹 자료다.</summary>
    public uint[] Alliances { get; set; } = new uint[81];
    /// <summary>현재 Native 권한 또는 독립 관측 입력을 선택한다.</summary>
    public uint ReadBoss() => CurrentBoss?.Invoke() ?? Boss;
    /// <summary>현재 Native 특별 대상 또는 독립 관측 입력을 선택한다.</summary>
    public uint ReadGrowingRainBlockerType() => CurrentGrowingRainBlockerType?.Invoke() ?? GrowingRainBlockerType;
    /// <summary>현재 Native 사제 또는 독립 관측 입력을 선택한다.</summary>
    public uint ReadPriestType() => CurrentPriestType?.Invoke() ?? PriestType;
}

/// <summary>같은 실제 월드의 가상 반경/피해/삭제·지면 효과/다리 끝 칸 변환이다.</summary>
public sealed class BombBlastHooks
{
    /// <summary>현재 부모 가상 표+b4의 signed 반경이다.</summary>
    public Func<int, uint, int>? Radius { get; set; }
    /// <summary>현재 대상 가상98의1000 피해/부모 owner BYTE/부모 SID다.</summary>
    public Action<int, uint, int, byte, int>? Damage { get; set; }
    /// <summary>현재 대상 가상10의 정확한 flags 삭제다.</summary>
    public Action<int, uint, uint>? Destroy { get; set; }
    /// <summary>피해 전 대상 중심의 실제 Dude/난수/시각 효과다.</summary>
    public Action<float, float>? Ground { get; set; }
    /// <summary>부모 중심에 따른421f70→4215d0의 실제 다리 끝 칸 변환이다.</summary>
    public Action<int, float, float>? Edge { get; set; }
}

/// <summary>RawBombBlast.cpp의 자격과 직접 효과를 같은 풀/좌표 본체에서 실행한다.</summary>
public sealed class RawBombBlast
{
    /// <summary>이 공통 폭발 계열의 실제 가상 표다.</summary>
    private const uint BlastTable = 0x502370;
    /// <summary>표면 genus 비트다.</summary>
    private const uint Surface = 4;
    /// <summary>추상 여부로 HP 보유를 판단하는 제단 genus다.</summary>
    private const uint Dais = 0x400000;
    /// <summary>일반 TYPE의 HP 보유 비트다.</summary>
    private const uint HasHp = 0x10;
    /// <summary>비표면 자격이 허용하는 실제 genus 마스크다.</summary>
    private const uint AllowedGenus = 0x80074200;
    /// <summary>원문 코드의 보호 프레임 비트다.</summary>
    private const uint Protected = 0x40;
    /// <summary>부모/대상의 현재50BYTE 물리 풀이다.</summary>
    private readonly RawSidPool _pool;
    /// <summary>현재 genus/발자국/HP 보유 자료다.</summary>
    private readonly IReadOnlyList<OriginalTypeRecord> _types;
    /// <summary>현재 프레임의 원문4BYTE 코드 배열이다.</summary>
    private readonly IReadOnlyList<RiftTypeFrames> _frames;
    /// <summary>같은 풀을 빌린 원문 부모 중심/반경 계산이다.</summary>
    private readonly RawBombTargets _coordinates;
    /// <summary>원문 위치에서 다시 읽는 현재 전역이다.</summary>
    private readonly BombBlastState _state;
    /// <summary>실제 도달한 효과만 요구하는 월드 장치다.</summary>
    private readonly BombBlastHooks _hooks;
    /// <summary>같은10.78 풀/188TYPE/프레임/좌표를 빌리며 외부 효과를 실행하지 않는다.</summary>
    public RawBombBlast(RawSidPool pool, IReadOnlyList<OriginalTypeRecord> types, IReadOnlyList<RiftTypeFrames> frames, RawBombTargets coordinates, BombBlastState state, BombBlastHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(types); ArgumentNullException.ThrowIfNull(frames); ArgumentNullException.ThrowIfNull(coordinates); ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(hooks);
        if (pool.Edition != OriginalEdition.Patch1078 || types.Count != 188 || frames.Count != 188 || !ReferenceEquals(coordinates.Pool, pool)) throw new ArgumentException("Bomb 폭발 판본/TYPE/Pool 오류");
        _pool = pool; _types = types; _frames = frames; _coordinates = coordinates; _state = state; _hooks = hooks;
    }
    /// <summary>다른 Session의 연결이 섞이지 않도록 실제 풀을 확인한다.</summary>
    public RawSidPool Pool => _pool;
    /// <summary>선택된 하위 누락을 빈 성공으로 바꾸지 않는다.</summary>
    private static T Need<T>(T? hook) where T : Delegate => hook ?? throw new InvalidOperationException("Bomb 폭발 실제 하위 미연결");
    /// <summary>현재 물리 필드의 원문 폭만 읽는다.</summary>
    private uint Read(int sid, int offset, int width = 4) => width switch { 1 => _pool.Slot(sid)[offset], 2 => BinaryPrimitives.ReadUInt16LittleEndian(_pool.Slot(sid)[offset..]), _ => BinaryPrimitives.ReadUInt32LittleEndian(_pool.Slot(sid)[offset..]) };
    /// <summary>외부 효과 뒤 현재 TYPE를 다시 읽는다.</summary>
    private OriginalTypeRecord Type(int sid)
    {
        uint kind = Read(sid, 10, 1); if (kind >= _types.Count) throw new ArgumentOutOfRangeException(nameof(sid), "Bomb 폭발 현재TYPE 범위"); return _types[(int)kind];
    }
    /// <summary>현재 HP26을 읽지 않고 실제 HP 보유 형태/제단 추상 비트를 판단한다.</summary>
    private bool HasHitPoints(int sid)
    {
        OriginalTypeRecord type = Type(sid); return (type.Flags2 & Dais) != 0 ? (Read(sid, 40, 1) & 1) != 0 : (type.Flags1 & HasHp) != 0;
    }
    /// <summary>부모의 스냅/보드 제한과 구별한 현재 대상의 발자국 중심이다.</summary>
    private (float X, float Y) TargetCenter(int sid)
    {
        OriginalTypeRecord type = Type(sid); return ((float)((double)BitConverter.UInt32BitsToSingle(Read(sid, 14)) - type.FootX * .5), (float)((double)BitConverter.UInt32BitsToSingle(Read(sid, 18)) - type.FootY * .5));
    }
    /// <summary>유효한0..8 owner만 현재9×9 동맹 DWORD를 읽는다.</summary>
    private bool Allied(uint first, uint second)
    {
        if (first >= 9 || second >= 9 || _state.Alliances.Length != 81) throw new ArgumentOutOfRangeException(nameof(first), "Bomb 폭발 동맹 owner 범위");
        return _state.Alliances[first * 9 + second] != 0;
    }
    /// <summary>정확한 원문 가상 표로만 이 계열을 분배한다.</summary>
    public bool Handles(int parent) => Read(parent, 0) == BlastTable;
    /// <summary>표면 보호 프레임 또는 특별 TYPE/HP 보유·허용 genus를 원문 순서로 검사한다.</summary>
    public bool MayTarget(int target)
    {
        uint genus = Type(target).Flags2;
        if ((genus & Surface) != 0)
        {
            if (target == 0) return true;
            int kind = (int)Read(target, 10, 1), frame = unchecked((int)Read(target, 36)); IReadOnlyList<RiftFrameCode> codes = _frames[kind].Codes;
            if (frame < 0 || frame >= codes.Count) throw new ArgumentOutOfRangeException(nameof(target), "Bomb 보호 프레임 범위");
            return (codes[frame].Flags & Protected) == 0;
        }
        if (Read(target, 10, 1) == _state.ReadGrowingRainBlockerType()) return true;
        return HasHitPoints(target) && (genus & AllowedGenus) != 0;
    }
    /// <summary>자격과 독립된 실제 효과로 free/dead/현재 HP 관문을 추가하지 않는다.</summary>
    public void Apply(int parent, int target)
    {
        if (target == Read(parent, 12, 2)) return;
        uint genus = Type(target).Flags2;
        if ((genus & Surface) != 0)
        {
            var center = _coordinates.Center(parent); var victim = TargetCenter(target); float halfWidth = (float)(Type(target).FootX * .5);
            int radius = Need(_hooks.Radius)(parent, Read(parent, 0)); float sum = (float)((double)radius + halfWidth);
            double dx = (double)center.X - victim.X, dy = (double)center.Y - victim.Y, distance = Math.Sqrt(dx * dx + dy * dy), limit = (double)sum - 1.0;
            if (!(limit < distance)) Need(_hooks.Destroy)(target, Read(target, 0), 0x100048);
            else if (_state.ReadBoss() != 0) Need(_hooks.Edge)(target, center.X, center.Y);
            return;
        }
        var position = TargetCenter(target); uint kindNow = Read(target, 10, 1);
        if (kindNow == _state.ReadPriestType() && Allied(Read(parent, 34, 1), Read(target, 34, 1))) return;
        if (kindNow == _state.ReadGrowingRainBlockerType())
        {
            if (_state.ReadBoss() != 0) Need(_hooks.Destroy)(target, Read(target, 0), 0x8100008);
        }
        else Need(_hooks.Damage)(target, Read(target, 0), 1000, (byte)Read(parent, 34, 1), parent);
        Need(_hooks.Ground)(position.X, position.Y);
    }
}
