using System.Buffers.Binary;

// 제네레이터 Meltdown의 요청/대상 선택·효과 수신/피해와 원문 패킷 폭을 복원한다.
namespace Netstorm.Core.Original;

/// <summary>수신 위치까지 같은 현재 권한/로컬owner·동맹과 정적 패킷 헤더를 빌린다.</summary>
public sealed class MeltdownState
{
    /// <summary>현재540bc4 전체DWORD를 읽는다.</summary>
    public Func<uint>? Boss { get; set; }
    /// <summary>배포 뒤 현재540c70 전체DWORD를 읽는다.</summary>
    public Func<uint>? LocalOwner { get; set; }
    /// <summary>공격자*9+대상의 현재81DWORD다.</summary>
    public IReadOnlyList<uint> Alliances { get; set; } = new uint[81];
    /// <summary>정적76h/프로토콜1/6BYTE 요청 헤더다.</summary>
    public FormPacketHeader Request { get; set; } = new(0x76, 1, 6);
    /// <summary>정적75h/프로토콜1/최초BSS 선언 길이0이다.</summary>
    public FormPacketHeader Effect { get; set; } = new(0x75, 1, 0);
}

/// <summary>원문이 선택한 검색/전송·월드·시청각 효과의 실제 연결 경계다.</summary>
public sealed class MeltdownHooks
{
    /// <summary>실제4adc60의 HP 보유 여부이며 현재 HP 값과 구별한다.</summary>
    public Func<int, bool>? HasHitPoints { get; set; }
    /// <summary>Bomb.cpp664/6c3의 정상 복귀 가능한 권한 진단이다.</summary>
    public Action<uint>? Assertion { get; set; }
    /// <summary>동일 본체의 실제4203a0에 최초 중심/반경과 실제 대상 배열을 전달한다.</summary>
    public Action<float, float, int, BombTargetList>? Find { get; set; }
    /// <summary>실제4e2dc0(9,6BYTE) 요청 송신이다.</summary>
    public Action<int, ReadOnlyMemory<byte>>? Send { get; set; }
    /// <summary>동일220BYTE에 송신 observer의 길이 쓰기를 허용하는 실제 배포다.</summary>
    public Action<Memory<byte>>? Broadcast { get; set; }
    /// <summary>배포 뒤 현재 로컬owner/0과 같은75h 패킷을 전달한다.</summary>
    public Action<uint, uint, ReadOnlyMemory<byte>>? Receive { get; set; }
    /// <summary>현재 대상의 실제 가상10 삭제다.</summary>
    public Action<int, uint>? Destroy { get; set; }
    /// <summary>비동맹 대상의 실제 가상98(100,owner,parent)다.</summary>
    public Action<int, int, uint, int>? Damage { get; set; }
    /// <summary>피해 전 캡처한 대상 중심의470ac0 지면 효과다.</summary>
    public Action<float, float>? Ground { get; set; }
    /// <summary>현재 서버의421f70 다리 끝 칸 변환이다.</summary>
    public Action<int, float, float>? Edge { get; set; }
    /// <summary>45a750의 세 위치/variant1/0.04 시각 효과다.</summary>
    public Action<float, float, uint, float>? Visual { get; set; }
    /// <summary>전역 whirligigFire-1000.wav의 실제 재생이다.</summary>
    public Action<string>? Sound { get; set; }
}

/// <summary>10.78의41c290/420340..420919를 같은 물리 세계에서 실행한다.</summary>
public sealed class RawMeltdown
{
    /// <summary>원문_ftol의 유효 signed64 상한이다.</summary>
    private const double Signed64Limit = 9223372036854775808.0;
    /// <summary>41d7a0의 배정도 스냅 보정이다.</summary>
    private const double SnapBias = 0.9999899864196777;
    /// <summary>현재 비정렬50BYTE 물리 풀이다.</summary>
    private readonly RawSidPool _pool;
    /// <summary>같은 현재 네 단계 해시다.</summary>
    private readonly RawSquidHash _hash;
    /// <summary>효과 뒤 현재 TYPE를 읽는188행이다.</summary>
    private readonly IReadOnlyList<OriginalTypeRecord> _types;
    /// <summary>다리 보호 프레임의 현재188행이다.</summary>
    private readonly IReadOnlyList<RiftTypeFrames> _frames;
    /// <summary>현재 권한·동맹·헤더 owner다.</summary>
    private readonly MeltdownState _state;
    /// <summary>도달한 실제 외부 효과다.</summary>
    private readonly MeltdownHooks _hooks;
    /// <summary>현재 PATCH 풀/해시·188TYPE/프레임·81동맹을 확인하고 빌린다.</summary>
    public RawMeltdown(RawSidPool pool, RawSquidHash hash, IReadOnlyList<OriginalTypeRecord> types, IReadOnlyList<RiftTypeFrames> frames, MeltdownState state, MeltdownHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(hash); ArgumentNullException.ThrowIfNull(types); ArgumentNullException.ThrowIfNull(frames); ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(hooks);
        if (pool.Edition != OriginalEdition.Patch1078 || types.Count != 188 || frames.Count != 188 || state.Alliances.Count != 81) throw new ArgumentException("Meltdown 현재10.78 물리/TYPE/동맹 계약");
        _pool = pool; _hash = hash; _types = types; _frames = frames; _state = state; _hooks = hooks;
    }
    /// <summary>같은 실제 Runtime 풀을 빌리는지 확인한다.</summary>
    public RawSidPool Pool => _pool;
    /// <summary>선택된 하위 누락을 빈 성공으로 바꾸지 않는다.</summary>
    private static T Need<T>(T? hook) where T : Delegate => hook ?? throw new InvalidOperationException("Meltdown 실제 하위 미연결");
    /// <summary>현재 패킷/슬롯의 지정 BYTE/WORD/DWORD만 읽고 물리 범위는 그 위치에서 검사한다.</summary>
    private static uint Get(ReadOnlySpan<byte> bytes, int at, int width = 4)
    {
        if (at < 0 || at > bytes.Length || width > bytes.Length - at) throw new ArgumentOutOfRangeException(nameof(at), "Meltdown 패킷 읽기 범위");
        return width switch { 1 => bytes[at], 2 => BinaryPrimitives.ReadUInt16LittleEndian(bytes[at..]), _ => BinaryPrimitives.ReadUInt32LittleEndian(bytes[at..]) };
    }
    /// <summary>실제 지정 폭만 쓰고 ff padding을 보존한다.</summary>
    private static void Put(Span<byte> bytes, int at, uint value, int width = 4)
    {
        if (at < 0 || at > bytes.Length || width > bytes.Length - at) throw new ArgumentOutOfRangeException(nameof(at), "Meltdown 패킷 쓰기 범위");
        if (width == 1) bytes[at] = unchecked((byte)value); else if (width == 2) BinaryPrimitives.WriteUInt16LittleEndian(bytes[at..], unchecked((ushort)value)); else BinaryPrimitives.WriteUInt32LittleEndian(bytes[at..], value);
    }
    /// <summary>실제 df590/df230처럼 프로토콜 상위bit 제거·최소 길이4를 기록한다.</summary>
    private static void Header(Span<byte> packet, FormPacketHeader header) { Put(packet, 0, (uint)(header.Protocol & 0x7f), 1); Put(packet, 1, header.Message, 1); Put(packet, 2, (uint)Math.Max(4, (int)header.Length), 2); }
    /// <summary>signed64 절삭의 하위DWORD·범위 밖0을 원문 위치에서 float로 저장한다.</summary>
    private static float Snap(float value, bool upper)
    {
        double adjusted = (double)value + (upper ? SnapBias : 0); return adjusted >= -Signed64Limit && adjusted < Signed64Limit ? unchecked((int)(long)adjusted) : 0f;
    }
    /// <summary>현재 물리 필드를 원문 폭으로 읽는다.</summary>
    private uint Read(int sid, int at, int width = 4) => Get(_pool.Slot(sid), at, width);
    /// <summary>외부 효과 뒤 현재 종류의 실제 행을 선택한다.</summary>
    private OriginalTypeRecord Type(int sid)
    {
        int kind = (int)Read(sid, 10, 1); if (kind >= _types.Count) throw new ArgumentOutOfRangeException(nameof(sid), "Meltdown 현재 TYPE 범위"); return _types[kind];
    }
    /// <summary>4adea0의 현재 좌표−발자국 절반을 float에 저장한다.</summary>
    private (float X, float Y) Center(int sid)
    {
        OriginalTypeRecord type = Type(sid); return ((float)((double)BitConverter.UInt32BitsToSingle(Read(sid, 14)) - type.FootX * .5), (float)((double)BitConverter.UInt32BitsToSingle(Read(sid, 18)) - type.FootY * .5));
    }
    /// <summary>release를 추가 거부하지 않고 f8 요청 송신 뒤에도 같은 공통 부모를 호출한다.</summary>
    public void Command(int parent, uint code, Action<int, uint>? common)
    {
        if ((code & 0x03ffffff) == 0x030000f8) { byte[] packet = new byte[6]; Header(packet, _state.Request); Put(packet, 4, (uint)parent, 2); Need(_hooks.Send)(9, packet); }
        Need(common)(parent, code);
    }
    /// <summary>다리는 보호 프레임40만 제외하고 다른 대상은 HP 보유/genus로 판단한다.</summary>
    public bool MayTarget(int target)
    {
        uint genus = Type(target).Flags2;
        if ((genus & 4) != 0)
        {
            if (target == 0) return true; int frame = unchecked((int)Read(target, 36)); var codes = _frames[(int)Read(target, 10, 1)].Codes;
            if (frame < 0 || frame >= codes.Count) throw new ArgumentOutOfRangeException(nameof(target), "Meltdown 보호 프레임 범위"); return (codes[frame].Flags & 0x40) == 0;
        }
        return Need(_hooks.HasHitPoints)(target) && (genus & 0x80074200) != 0;
    }
    /// <summary>같은 실제 해시로 검색하며 dead를 거르지 않고 거리 등호는 제외한다.</summary>
    public void Find(float x, float y, int radius, BombTargetList output)
    {
        ArgumentNullException.ThrowIfNull(output); if (Need(_state.Boss)() == 0) Need(_hooks.Assertion)(0x664);
        float r = radius; var low = RawGunImpact.Clamp((float)((double)x - r), (float)((double)y - r)); var high = RawGunImpact.Clamp((float)((double)r + x), (float)((double)r + y));
        var area = new SquidSearchArea((int)Snap(low.X, false), (int)Snap(low.Y, false), (int)Snap(high.X, true), (int)Snap(high.Y, true)); var finder = new RawSquidFinder(_pool, _hash, _types);
        // 실제 네 단계의 선저장 next를 사용하고 자격 효과 뒤 현재 출력 헤더/메모리를 읽는다.
        for (int sid = finder.Begin(area); sid != 0; sid = finder.Next())
        {
            if (sid >= 5 && sid < 15000) continue; float limit = (float)((double)Type(sid).FootX * .5 + r);
            if ((Read(sid, 40, 1) & 1) != 0) continue; var center = Center(sid); double dx = (double)x - center.X, dy = (double)y - center.Y;
            if (!(Math.Sqrt(dx * dx + dy * dy) < (double)limit) || !MayTarget(sid)) continue;
            if (output.Count < output.Capacity)
            {
                if (output.Count < 0 || output.Count >= output.Storage.Length) throw new ArgumentOutOfRangeException(nameof(output), "Meltdown 실제 대상 버퍼 범위"); output.Storage.Span[output.Count++] = (uint)sid;
            }
        }
    }
    /// <summary>현재 dead를 제외하고 피해 전 중심 캡처와 동맹/다리 경계·현재 권한을 보존한다.</summary>
    public void Apply(float x, float y, int radius, uint owner, int target, int parent)
    {
        if ((Read(target, 11, 1) & 2) != 0) return; uint genus = Type(target).Flags2; var center = Center(target);
        if ((genus & 4) == 0)
        {
            uint victim = Read(target, 34, 1); if (owner >= 9 || victim >= 9) throw new ArgumentOutOfRangeException(nameof(owner), "Meltdown 동맹 owner 범위");
            if (_state.Alliances[(int)(owner * 9 + victim)] == 0) { Need(_hooks.Damage)(target, 100, owner, parent); Need(_hooks.Ground)(center.X, center.Y); } return;
        }
        float sum = (float)((double)Type(target).FootX * .5 + (double)radius); double dx = (double)x - center.X, dy = (double)y - center.Y;
        if (Math.Sqrt(dx * dx + dy * dy) <= (double)sum - 1.0) { Need(_hooks.Destroy)(target, 0x100048); return; }
        if (Need(_state.Boss)() != 0) Need(_hooks.Edge)(target, x, y);
    }
    /// <summary>최초 중심으로 검색하고 현재 중심/owner·전체 목록을 배포→현재 로컬 수신→부모 삭제한다.</summary>
    public void ReceiveRequest(ReadOnlySpan<byte> packet)
    {
        int parent = (ushort)Get(packet, 4, 2); if ((Read(parent, 11, 1) & 2) != 0) return;
        if (Need(_state.Boss)() == 0) Need(_hooks.Assertion)(0x6c3);
        uint[] storage = new uint[100]; var list = new BombTargetList(storage, 100); var initial = Center(parent); Need(_hooks.Find)(initial.X, initial.Y, 4, list);
        byte[] effect = new byte[220]; Array.Fill(effect, (byte)255); Header(effect, _state.Effect); var center = Center(parent);
        Put(effect, 4, BitConverter.SingleToUInt32Bits(center.X)); Put(effect, 8, BitConverter.SingleToUInt32Bits(center.Y)); Put(effect, 12, 4, 1); Put(effect, 13, Read(parent, 34, 1), 1); Put(effect, 14, (uint)parent, 2); Put(effect, 16, unchecked((uint)list.Count));
        // 최초 실제100DWORD 배열의 낮은WORD만 복사하며 검색 뒤 현재 signed count를 읽는다.
        for (int index = 0; index < list.Count; index++) { if (index >= storage.Length) throw new ArgumentOutOfRangeException(nameof(packet), "Meltdown 검색 뒤 대상 수 범위"); Put(effect, 20 + index * 2, storage[index], 2); }
        Need(_hooks.Broadcast)(effect); Need(_hooks.Receive)(Need(_state.LocalOwner)(), 0, effect); Need(_hooks.Destroy)(parent, 0);
    }
    /// <summary>세 시각효과/음향 뒤 현재 수·대상WORD·owner/반경을 매 원문 위치에서 다시 읽는다.</summary>
    public void ReceiveEffect(ReadOnlySpan<byte> packet)
    {
        float x = (float)((double)Snap(BitConverter.UInt32BitsToSingle(Get(packet, 4)), true) - .5), y = (float)((double)Snap(BitConverter.UInt32BitsToSingle(Get(packet, 8)), true) - .5);
        var first = RawGunImpact.Clamp((float)((double)x - Get(packet, 12, 1)), (float)((double)y - Get(packet, 12, 1))); Need(_hooks.Visual)(first.X, first.Y, 1, BitConverter.UInt32BitsToSingle(0x3d23d70a));
        var second = RawGunImpact.Clamp((float)((double)Get(packet, 12, 1) + x), y); Need(_hooks.Visual)(second.X, second.Y, 1, BitConverter.UInt32BitsToSingle(0x3d23d70a));
        var third = RawGunImpact.Clamp(x, (float)((double)Get(packet, 12, 1) + y)); Need(_hooks.Visual)(third.X, third.Y, 1, BitConverter.UInt32BitsToSingle(0x3d23d70a)); Need(_hooks.Sound)("whirligigFire-1000.wav");
        // 앞선 효과가 바꾼 현재 signed count/대상 상태와 각 필드를 동일한 패킷에서 읽는다.
        for (int index = 0; index < unchecked((int)Get(packet, 16)); index++)
        {
            int target = (ushort)Get(packet, 20 + index * 2, 2); if ((Read(target, 11, 1) & 3) != 0) continue;
            Apply(x, y, (int)Get(packet, 12, 1), Get(packet, 13, 1), target, (ushort)Get(packet, 14, 2));
        }
    }
    /// <summary>쓰기에만 count=-1 진단 뒤 현재 count의 낮은WORD로 선언 길이를 확정한다.</summary>
    public static void FinalizePacket(Span<byte> packet, bool writing, Action? invalidCount = null)
    {
        if (!writing) return; if (Get(packet, 16) == uint.MaxValue) (invalidCount ?? throw new InvalidOperationException("원본 Meltdown count 진단b23"))(); Put(packet, 2, (Get(packet, 16, 2) + 10) * 2, 2);
    }
}
