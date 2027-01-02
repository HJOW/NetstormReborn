using System.Buffers.Binary;
using Netstorm.Client.Display;
using Netstorm.Core.Original;

// 같은 Pool의 메타 섬과 커널 프로세스가 실제 Rig 필드를 공유한다.
namespace Netstorm.Client;

/// <summary>한 번의 Rig 실행에 필요한 현재 화면과 장기 전역이다.</summary>
public sealed class NativeIslandRigGlobals
{
    /// <summary>Client 수명의 실제 CS 및 이미지 소유자다.</summary>
    public required ClientChallengeGlobals Challenge { get; init; }
    /// <summary>같은 Client의 장기 투영 상태다.</summary>
    public required MetaProjectionState Projection { get; init; }
    /// <summary>현재 렌더러와 화면 경계다.</summary>
    public required MetaProjectionView View { get; init; }
    /// <summary>현재 Pool 상한이다.</summary>
    public required uint Capacity { get; init; }
    /// <summary>현재 게임 시각 조회다.</summary>
    public required Func<double> Now { get; init; }
    /// <summary>현재 빠른 Spring 선택 조회다.</summary>
    public required Func<uint> Fast { get; init; }
}

/// <summary>선택한 실제 객체·화면 요소의 수명 장치다.</summary>
public sealed class NativeIslandRigHooks
{
    /// <summary>같은 현재 객체와 Gump 조회 장치다.</summary>
    public required NativeIslandRigGumpHooks Gumps { get; init; }
    /// <summary>현재 객체의 Unpop이다.</summary>
    public required Action<uint, uint> Unpop { get; init; }
    /// <summary>현재 객체 종류의 실제 설정이다.</summary>
    public required Action<uint, uint> SetKind { get; init; }
    /// <summary>현재 객체의 가상 삭제다.</summary>
    public required Action<uint, uint> Destroy { get; init; }
    /// <summary>현재 객체의 위치 변경과 공간 등록이다.</summary>
    public required Action<uint, float, float, uint> Move { get; init; }
}

/// <summary>원본 0x90바이트와 같은 Form·부모를 가진 섬 애니메이터다.</summary>
public sealed class NativeIslandRig : SquidProcess
{
    /// <summary>원본 필드와 내장 이미지의 실제 저장소다.</summary>
    private readonly byte[] _fields = new byte[0x90];
    /// <summary>현재 화면과 시계의 조회다.</summary>
    private readonly Func<NativeIslandRigGlobals> _globals;
    /// <summary>선택된 실제 객체 장치다.</summary>
    private readonly NativeIslandRigHooks _hooks;
    /// <summary>소멸 때까지 유지하는 같은 이미지 할당 소유자다.</summary>
    private readonly ClientChallengeGlobals _challenge;

    /// <summary>부착 전 필드와 좌표를 초기화하고 kill이면 기존 Gump를 지운다.</summary>
    public NativeIslandRig(uint obj, float height, uint kill, Func<NativeIslandRigGlobals> globals, NativeIslandRigHooks hooks)
    {
        _globals = globals ?? throw new ArgumentNullException(nameof(globals)); _hooks = hooks ?? throw new ArgumentNullException(nameof(hooks));
        _challenge = _globals().Challenge;
        Put(_fields, 8, 0); Put(_fields, 4, 0); Put(_fields, 0, 0x501ab0); Spring().Initialize();
        Put(_fields, 0x78, 0); Put(_fields, 0x7c, 0); Put(_fields, 0x84, 0); Put(_fields, 0x80, 0);
        Memory<byte> raw = CheckObject(obj, 0x1d4); uint x = Read(raw, 0x0e), y = Read(raw, 0x12);
        Put(_fields, 0x70, 0); Put(_fields, 0x74, (Read(_fields, 0x74) & 0xfffffff8u) | (kill & 1));
        Put(_fields, 0x1c, x); Put(_fields, 0x10, x); Put(_fields, 0x20, y); Put(_fields, 0x14, y);
        Put(_fields, 0x24, BitConverter.SingleToUInt32Bits(height)); Put(_fields, 0x18, BitConverter.SingleToUInt32Bits(height));
        if ((Read(_fields, 0x74, 1) & 1) != 0) NativeIslandRigGumps.Apply(obj, -1, _hooks.Gumps);
    }

    /// <summary>원본의 비정렬 필드를 지정 폭으로 읽는다.</summary>
    private static uint Read(ReadOnlyMemory<byte> data, int offset, int width = 4) => width switch
    {
        1 => data.Span[offset], 2 => BinaryPrimitives.ReadUInt16LittleEndian(data.Span.Slice(offset, 2)),
        4 => BinaryPrimitives.ReadUInt32LittleEndian(data.Span.Slice(offset, 4)), _ => throw new ArgumentOutOfRangeException(nameof(width)),
    };
    /// <summary>같은 필드의 지정 폭만 낮은 바이트부터 저장한다.</summary>
    private static void Put(Memory<byte> data, int offset, uint value, int width = 4)
    {
        // 범위를 먼저 확인한 뒤 원문 쓰기 하나를 수행한다.
        Span<byte> target = data.Span.Slice(offset, width);
        // 값을 width바이트의 리틀 엔디언으로 쓴다.
        for (int i = 0; i < width; i++) target[i] = (byte)(value >> (8 * i));
    }
    /// <summary>현재 단정도 비트를 읽는다.</summary>
    private static float Float(ReadOnlyMemory<byte> data, int offset) => BitConverter.UInt32BitsToSingle(Read(data, offset));
    /// <summary>같은 내장 바이트와 현재 시각·카메라 전역을 빌린다.</summary>
    private NativeSpring3d Spring()
    {
        NativeIslandRigGlobals current = _globals();
        return new(_fields.AsMemory(0x10, 0x5c), current.Now, current.Fast, () => current.Projection.Camera.Height);
    }
    /// <summary>현재 SID와 두 섬 TYPE의 복귀형 진단 뒤 같은 객체를 반환한다.</summary>
    private Memory<byte> CheckObject(uint obj, uint line)
    {
        NativeIslandRigGlobals globals = _globals();
        if (obj < 1 || obj >= globals.Capacity) _hooks.Gumps.Assertion("s.isValid()", ".\\Animator3d.cpp", line);
        Memory<byte> raw = _hooks.Gumps.Raw(obj); uint type = Read(raw, 10, 1);
        if (type != globals.Challenge.BattleType && type != globals.Challenge.ParticipantType)
            _hooks.Gumps.Assertion("s.getType() == battleIslandType || s.getType() == playerIslandType", ".\\Animator3d.cpp", line + 1);
        return raw;
    }
    /// <summary>현재 실제 필드와 그림용 이미지다.</summary>
    public ReadOnlyMemory<byte> Fields => _fields;
    /// <summary>현재 Rig가 소유한 20바이트 이미지다.</summary>
    public ReadOnlyMemory<byte> Image => _fields.AsMemory(0x78, 20);
    /// <summary>소유한 두 이미지 배열을 같은 장기 할당자에게 반납한다.</summary>
    public override void Dispose() { _challenge.ClearArray(_fields.AsMemory(0x78, 16)); base.Dispose(); }
    /// <summary>원본 가상 통지는 아무 효과가 없다.</summary>
    public override void Notify(uint ev, uint info, uint value) { }
    /// <summary>같은 내장 Spring의 목표를 설정한다.</summary>
    public void Target(float x, float y, float z, uint flags) => Spring().Target(x, y, z, flags);
    /// <summary>완료 시 객체의 BYTE로 복사할 지연 비트를 저장한다.</summary>
    public void SetDelay(uint value) => Put(_fields, 0x70, value);

    /// <summary>부착된 실제 부모의 이미지를 독립 복사하고 공간에 다시 등록한다.</summary>
    public override void OnAttached()
    {
        Put(_fields, 4, unchecked((uint)Form())); Put(_fields, 8, unchecked((uint)Parent())); uint obj = Read(_fields, 8);
        Memory<byte> raw = _hooks.Gumps.Raw(obj); uint type = Read(raw, 10, 1); ReadOnlyMemory<byte> source;
        if (type == _challenge.BattleType) source = _challenge.Battle(Read(raw, 0x0c, 2)).Slice(0x24, 20);
        else if (type == _challenge.ParticipantType) source = _challenge.Participant(Read(raw, 0x0c, 2)).Slice(0xbc, 20);
        else
        {
            if ((Read(_fields, 0x74, 1) & 1) != 0) _hooks.Destroy(obj, 0);
            else (Host() ?? throw new InvalidOperationException("IslandRig Host 미연결")).Kill(this, 0);
            return;
        }
        _challenge.CopyImage(_fields.AsMemory(0x78, 20), source, (expression, line) => _hooks.Gumps.Assertion(expression, ".\\Image.cpp", line));
        _hooks.Unpop(obj, 0); Put(raw, 8, 0, 2);
        if ((Read(_fields, 0x74, 1) & 1) == 0) Put(raw, 0x1a, 1);
        else { Put(raw, 0x1a, 0x8001); _hooks.SetKind(obj, Read(_fields, 4)); }
        Put(raw, 0x28, Read(raw, 0x28, 1) | 8, 1); float y = Float(raw, 0x12), x = Float(raw, 0x0e); _hooks.Move(obj, x, y, 0);
    }

    /// <summary>kill 전환을 한 번만 처리하고 Gump 삭제와 객체 kind를 먼저 적용한다.</summary>
    public void SetKill(uint value)
    {
        if ((Read(_fields, 0x74, 1) & 1) != 0) return;
        if (value != 0)
        {
            uint obj = Read(_fields, 8); Memory<byte> raw = CheckObject(obj, 0x200);
            NativeIslandRigGumps.Apply(obj, -1, _hooks.Gumps); Put(raw, 0x1a, Read(raw, 0x1a) | 0x8000); _hooks.SetKind(obj, Read(_fields, 4));
        }
        uint flags = Read(_fields, 0x74); Put(_fields, 0x74, flags ^ ((flags ^ value) & 1));
    }

    /// <summary>진행 전 완료 관문과 투영·Gump·객체 위치의 원문 순서를 실행한다.</summary>
    public override void RunFrame()
    {
        uint obj = Read(_fields, 8); Memory<byte> raw = _hooks.Gumps.Raw(obj);
        if ((Read(_fields, 0x28) & 0x60000000u) == 0x60000000u)
        {
            if ((Read(_fields, 0x74, 1) & 1) != 0) { _hooks.Destroy(obj, 0); return; }
            _hooks.Unpop(obj, 0); Put(raw, 0x23, Read(_fields, 0x70, 1), 1); Put(raw, 8, 0, 2); Put(raw, 0x1a, 0);
            Put(raw, 0x28, Read(raw, 0x28, 1) & 0xf7, 1); _hooks.Move(obj, Float(_fields, 0x1c), Float(_fields, 0x20), 0);
            (Host() ?? throw new InvalidOperationException("IslandRig Host 미연결")).Kill(this, 0); return;
        }
        Spring().Advance(); float z = Float(_fields, 0x24); NativeIslandRigGlobals current = _globals();
        var point = NativeMetaProjection.Project(current.Projection.Camera, current.View, Float(_fields, 0x1c), Float(_fields, 0x20), z);
        uint scaleClipped = (point.Scale < .9 || point.Scale > 1.1) && point.Scale != 0 ? 1u : 0u;
        uint flags = Read(_fields, 0x74), oldClipped = (flags & 2) != 0 ? uint.MaxValue : 0, oldScaleClipped = (flags & 4) != 0 ? uint.MaxValue : 0;
        if (oldClipped != point.Clipped || oldScaleClipped != scaleClipped) NativeIslandRigGumps.Apply(obj, point.Clipped == 0 && scaleClipped == 0 ? 1 : 0, _hooks.Gumps);
        Put(_fields, 0x74, (((scaleClipped & 1) << 1) | (point.Clipped & 1)) << 1 | (Read(_fields, 0x74) & 0xfffffff9u));
        _hooks.Unpop(obj, 0); double scaled = (double)point.Scale * 65536; Put(raw, 8, unchecked((uint)RawCameraView.FtolLow(scaled)), 2);
        uint currentFlags = Read(_fields, 0x74), fixedScale = unchecked((uint)RawCameraView.FtolLow(scaled));
        Put(raw, 0x1a, ((((currentFlags & 1) << 2) | (currentFlags & 2)) << 13) | ((fixedScale >> 16) & 0x3fff));
        if (z > 0) Put(raw, 0x23, 30, 1); _hooks.Move(obj, point.X, point.Y, 0);
    }
}

/// <summary>현재 커널의 섬 Rig 검색·부착과 원문 진입 명령이다.</summary>
public static class NativeIslandRigFactory
{
    /// <summary>현재 Form TYPE와 부모가 일치하는 첫 Rig를 재사용하고 없으면 실제 Host에 부착한다.</summary>
    public static NativeIslandRig? FindOrCreate(SquidProcessHost host, Kernel kernel, uint obj, float height, uint kill,
        Func<NativeIslandRigGlobals> globals, NativeIslandRigHooks hooks)
    {
        // 사용 중인 프로세스의 현재 Form TYPE와 부모만 원본 순서로 검사한다.
        for (uint pid = 0; pid <= kernel.Capacity(); pid++)
        {
            if (kernel.Get(pid) is not SquidProcess process) continue;
            Memory<byte> form = hooks.Gumps.Raw(unchecked((uint)process.Form()));
            if (form.Span[10] != globals().Challenge.IslandAnimatorType) continue;
            BaseProcess? selected = kernel.Get(pid);
            if (selected is null) hooks.Gumps.Assertion("p != NULL", ".\\Animator3d.cpp", 0x327);
            if (selected is not NativeIslandRig rig) throw new InvalidOperationException("현재 IslandAnimator TYPE의 실제 Rig 클래스 미연결");
            if (unchecked((uint)rig.Parent()) == obj) return rig;
        }
        var created = new NativeIslandRig(obj, height, kill, globals, hooks);
        uint type;
        try { type = globals().Challenge.IslandAnimatorType; }
        catch { created.Dispose(); throw; }
        return (NativeIslandRig?)host.Attach(created, type, unchecked((int)obj), 0x10);
    }

    /// <summary>전투 섬의 높이 목표와 지연을 설정한다.</summary>
    public static void EnterBattle(NativeIslandRig rig, uint delay) { rig.Target(0, 0, 0, 8); rig.SetDelay(delay); rig.SetKill(0); }
    /// <summary>참가 섬의 자기 카메라 여부에 따른 높이 목표를 설정한다.</summary>
    public static void EnterParticipant(NativeIslandRig rig, bool self, uint delay) { rig.Target(0, 0, 0, self ? 0x18u : 8u); rig.SetDelay(delay); rig.SetKill(0); }
    /// <summary>위 또는 아래 이탈 목표와 부호 있는 지연 비트를 설정한다.</summary>
    public static void Leave(NativeIslandRig rig, bool downward) { rig.Target(0, 0, downward ? -12 : 12, 8); rig.SetDelay(downward ? 0xffffffe1u : 30u); rig.SetKill(1); }
    /// <summary>현재 참가 기록의 좌표로 수평 이동한다.</summary>
    public static void MoveParticipant(NativeIslandRig rig, ReadOnlyMemory<byte> participant)
    {
        float y = BinaryPrimitives.ReadSingleLittleEndian(participant.Span.Slice(0xa0, 4));
        float x = BinaryPrimitives.ReadSingleLittleEndian(participant.Span.Slice(0x9c, 4));
        rig.Target(x, y, 0, 4); rig.SetDelay(0); rig.SetKill(0);
    }
}
