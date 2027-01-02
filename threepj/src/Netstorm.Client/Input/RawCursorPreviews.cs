using System.Buffers.Binary;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// 같은 실제 풀과 커서 전역을 사용해 임시 미리보기를 생성·재사용한다.
namespace Netstorm.Client.Input;

/// <summary>현재 미리보기 목록의 남은 구간에 실제 연결 객체를 쓰는 동기 장치다.</summary>
public delegate int CursorPreviewConnect(int sid, Memory<uint> output);

/// <summary>미리보기 생성에 필요한 실제 위치·공장·소유자·연결 경계다.</summary>
public sealed class CursorPreviewHooks
{
    /// <summary>생성 전 같은 커서의 현재 배치 판정이다.</summary>
    public Action? QueryCursor { get; set; }
    /// <summary>생성 뒤 같은 커서의 화면 갱신 준비다.</summary>
    public Action? PrepareCursor { get; set; }
    /// <summary>현재 Canon 칸을 원문 순서로 순회한다.</summary>
    public Action<CanonTypeQuery, Func<CursorCanonCell, bool>>? Walk { get; set; }
    /// <summary>같은 실제 풀의 타입과 플래그로 객체를 만든다.</summary>
    public Func<uint, uint, int>? Create { get; set; }
    /// <summary>현재 객체의 인자 WORD를 쓴다.</summary>
    public Action<int, uint>? SetWord { get; set; }
    /// <summary>현재 객체의 소유자를 실제 가상 경로로 쓴다.</summary>
    public Action<int, uint>? SetOwner { get; set; }
    /// <summary>현재 객체가 체력을 갖는지 조회한다.</summary>
    public Func<int, bool>? HasHitPoints { get; set; }
    /// <summary>현재 객체의 실제 체력을 쓴다.</summary>
    public Action<int, int>? SetHitPoints { get; set; }
    /// <summary>현재 다리 타입의 프레임 코드 표다.</summary>
    public Func<uint, RiftTypeFrames>? Frames { get; set; }
    /// <summary>다리의 실제 연결 객체를 남은 목록 구간에 생성한다.</summary>
    public CursorPreviewConnect? Connect { get; set; }
    /// <summary>원문 함수 객체처럼 연결 당시의 값 사본을 보관한다.</summary>
    internal CursorPreviewHooks Copy() => (CursorPreviewHooks)MemberwiseClone();
}

/// <summary>00445b30의 미리보기 생성·재사용과 다리 연결 보정을 수행한다.</summary>
public sealed class RawCursorPreviews
{
    /// <summary>모든 임시 객체의 같은 실제 풀이다.</summary>
    private readonly RawSidPool _pool;
    /// <summary>현재 추상 타입을 매번 다시 읽는 실제 타입 표다.</summary>
    private readonly IReadOnlyList<OriginalTypeRecord> _types;
    /// <summary>현재 미리보기 인자·위치·소유자다.</summary>
    private readonly CursorDropState _drop;
    /// <summary>현재 30개 SID와 개수를 보관하는 같은 수명 전역이다.</summary>
    private readonly CursorLifecycleState _life;
    /// <summary>현재 다리와 섬 받침 타입이다.</summary>
    private readonly BridgeConnectState _surfaces;
    /// <summary>연결 당시의 실제 외부 효과다.</summary>
    private readonly CursorPreviewHooks _hooks;

    /// <summary>10.78의 같은 풀·타입·커서·표면 상태를 빌린다.</summary>
    public RawCursorPreviews(RawSidPool pool, IReadOnlyList<OriginalTypeRecord> types, CursorDropState drop,
        CursorLifecycleState life, BridgeConnectState surfaces, CursorPreviewHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(types); ArgumentNullException.ThrowIfNull(drop);
        ArgumentNullException.ThrowIfNull(life); ArgumentNullException.ThrowIfNull(surfaces); ArgumentNullException.ThrowIfNull(hooks);
        if (pool.Edition != OriginalEdition.Patch1078) throw new ArgumentException("커서 미리보기 10.78 판본 계약 오류");
        _pool = pool; _types = types; _drop = drop; _life = life; _surfaces = surfaces; _hooks = hooks.Copy();
    }

    /// <summary>동일 월드 결합 검사가 사용하는 실제 풀이다.</summary>
    public RawSidPool Pool => _pool;
    /// <summary>도달한 선택 효과의 누락만 실제 위치에서 거부한다.</summary>
    private static T Need<T>(T? value) where T : Delegate => value ?? throw new InvalidOperationException("커서 미리보기 의존 동작 누락");
    /// <summary>외부 효과 뒤에도 현재 추상 타입을 다시 읽는다.</summary>
    private OriginalTypeRecord Type() => _life.AbstractType < _types.Count ? _types[(int)_life.AbstractType] : throw new ArgumentOutOfRangeException(nameof(_life.AbstractType));
    /// <summary>원문 signed 인덱스를 실제 목록 범위에서 읽는다.</summary>
    private uint At(int index) => index >= 0 && index < _life.Previews.Length ? _life.Previews[index] : throw new ArgumentOutOfRangeException(nameof(index), "커서 미리보기 목록 인덱스");
    /// <summary>현재 개수 위치에 객체를 쓰고 원문 순서로 개수를 증가시킨다.</summary>
    private void Append(int sid) { _ = At(_life.PreviewCount); _life.Previews[_life.PreviewCount] = unchecked((uint)sid); _life.PreviewCount++; }
    /// <summary>원문 signed64 절삭 결과의 하위 WORD를 계산한다.</summary>
    private static ushort FtolWord(double value) => !double.IsFinite(value) || value < -9223372036854775808.0 || value >= 9223372036854775808.0 ? (ushort)0 : unchecked((ushort)(long)value);
    /// <summary>같은 객체에 월드 float 위치와 정수 화면 캐시를 쓴다.</summary>
    private void Position(int sid, float x, float y)
    {
        Span<byte> raw = _pool.AllocatedBytes(sid);
        BinaryPrimitives.WriteUInt32LittleEndian(raw[14..], BitConverter.SingleToUInt32Bits(x));
        BinaryPrimitives.WriteUInt32LittleEndian(raw[18..], BitConverter.SingleToUInt32Bits(y));
        BinaryPrimitives.WriteUInt16LittleEndian(raw[22..], FtolWord((double)x * 16.0 + 0.5));
        BinaryPrimitives.WriteUInt16LittleEndian(raw[24..], FtolWord((double)y * 11.0 + 0.5));
    }

    /// <summary>현재 Canon 칸과 연결 객체를 생성 또는 재사용하고 화면 준비를 실행한다.</summary>
    public void Create()
    {
        Need(_hooks.QueryCursor)(); bool create = _life.Previews[0] == 0; int ordinal = 0;
        // 외부 효과 뒤 현재 커서 인자와 목록 개수를 원문 위치마다 다시 읽는다.
        Need(_hooks.Walk)(new(_drop.Type, unchecked((int)_drop.Argument), unchecked((int)_drop.Direction), _drop.X, _drop.Y), cell =>
        {
            uint number = At(ordinal++); int sid = create ? 0 : RawCursorLifecycle.PreviewSid(number);
            if (create) { sid = Need(_hooks.Create)(_drop.Type, 2); Append(sid); }
            Span<byte> raw = _pool.AllocatedBytes(sid); raw[40] |= 8;
            BinaryPrimitives.WriteUInt32LittleEndian(raw[36..], unchecked((uint)cell.Frame));
            Need(_hooks.SetWord)(sid, _drop.Argument); Need(_hooks.SetOwner)(sid, _drop.LocalPlayer);
            if (Need(_hooks.HasHitPoints)(sid)) Need(_hooks.SetHitPoints)(sid, 0);
            Position(sid, cell.X, cell.Y);
            if ((Type().Flags2 & 4) != 0)
            {
                byte quality = _pool.Slot(RawCursorLifecycle.PreviewSid(_drop.Preview))[30];
                int qualityFlags = quality == 1 ? 0x20 : quality == 3 ? 0x40 : 0;
                RiftTypeFrames frames = Need(_hooks.Frames)(_surfaces.BridgeType);
                if (cell.Frame < 0 || cell.Frame >= frames.Codes.Count) throw new ArgumentOutOfRangeException(nameof(cell), "커서 다리 코드 프레임 범위");
                RiftFrameCode code = frames.Codes[cell.Frame];
                int signedFlags = unchecked((sbyte)code.Flags);
                int frame = frames.FindFlags(code.Side, code.Variant, signedFlags | qualityFlags);
                raw = _pool.AllocatedBytes(sid); BinaryPrimitives.WriteUInt32LittleEndian(raw[36..], unchecked((uint)frame));
                float oldX = BitConverter.UInt32BitsToSingle(BinaryPrimitives.ReadUInt32LittleEndian(raw[14..]));
                float oldY = BitConverter.UInt32BitsToSingle(BinaryPrimitives.ReadUInt32LittleEndian(raw[18..]));
                float x = (float)Math.Floor((double)oldX + 0.5), y = (float)Math.Floor((double)oldY + 0.5);
                float deltaX = x - oldX, deltaY = y - oldY; Position(sid, x, y);
                if (_life.PreviewCount < 0 || _life.PreviewCount > 30) throw new ArgumentOutOfRangeException(nameof(_life.PreviewCount), "커서 연결 객체 꼬리 범위");
                int count = Need(_hooks.Connect)(sid, _life.Previews.AsMemory(_life.PreviewCount));
                // 연결 객체는 임시 정수 위치의 차이만큼 보정하고 본래 다리 위치를 복원한다.
                for (int index = 0; index < count; index++)
                {
                    int connector = RawCursorLifecycle.PreviewSid(At(_life.PreviewCount + index)); ReadOnlySpan<byte> data = _pool.Slot(connector);
                    float px = BitConverter.UInt32BitsToSingle(BinaryPrimitives.ReadUInt32LittleEndian(data[14..])) - deltaX;
                    float py = BitConverter.UInt32BitsToSingle(BinaryPrimitives.ReadUInt32LittleEndian(data[18..])) - deltaY; Position(connector, px, py);
                }
                Position(sid, oldX, oldY);
                if (count > 6) throw new InvalidOperationException("sidCount <= NUM_CONNECTORS 원본 진단");
                _life.PreviewCount = unchecked(_life.PreviewCount + count);
            }
            if (_life.PreviewCount >= 30) throw new InvalidOperationException("cursorNumSids < MAX_CURSOR_SIDS 원본 진단");
            return true;
        });
        if ((Type().Flags1 & 0x400) != 0)
        {
            // 연결 객체 수 대신 실제 Canon 칸 수로 재사용 슬롯을 선택한다.
            for (uint part = 0; part < 2; part++)
            {
                uint number = At(ordinal++); int sid = create ? 0 : RawCursorLifecycle.PreviewSid(number);
                if (create) { sid = Need(_hooks.Create)(part != 0 ? _surfaces.StalagType : _surfaces.IslandType, 2); Append(sid); }
                Span<byte> raw = _pool.AllocatedBytes(sid); raw[40] |= 8; BinaryPrimitives.WriteUInt32LittleEndian(raw[36..], 8); Position(sid, _drop.X, _drop.Y);
            }
        }
        Need(_hooks.PrepareCursor)();
    }

    /// <summary>같은 수명 장치의 미리보기 생성 경계만 실제 본체로 연결한다.</summary>
    public void BindLifecycle(CursorLifecycleHooks hooks) { ArgumentNullException.ThrowIfNull(hooks); hooks.CreatePreviews = Create; }

    /// <summary>같은 풀의 실제 배치 판정·준비와 Canon 순회를 미리보기 장치에 연결한다.</summary>
    public static void BindPlacement(CursorPreviewHooks hooks, RawSidPool pool, RawCursorPlacement placement, CursorPlacementHooks placementHooks)
    {
        ArgumentNullException.ThrowIfNull(hooks); ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(placement); ArgumentNullException.ThrowIfNull(placementHooks);
        if (!ReferenceEquals(pool, placement.Pool) || placementHooks.Walk is null) throw new ArgumentException("커서 미리보기/위치 단일 풀 또는 Canon 연결 오류");
        hooks.QueryCursor = placement.Query; hooks.PrepareCursor = placement.Prepare; hooks.Walk = placementHooks.Walk;
    }
    /// <summary>같은 실제 월드의 공장·체력·연결기와 현재 프레임을 미리보기에 연결한다.</summary>
    public static void BindWorld(CursorPreviewHooks hooks, RawSidPool pool, RawSquidFactory factory,
        RawSquidReward reward, RawBridgeConnect connect, IReadOnlyList<RiftTypeFrames> frames,
        BridgeConnectState surfaces, Action<int> notifySurface)
    {
        ArgumentNullException.ThrowIfNull(hooks); ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(factory);
        ArgumentNullException.ThrowIfNull(reward); ArgumentNullException.ThrowIfNull(connect); ArgumentNullException.ThrowIfNull(frames);
        ArgumentNullException.ThrowIfNull(surfaces); ArgumentNullException.ThrowIfNull(notifySurface);
        if (pool.Edition != OriginalEdition.Patch1078 || !ReferenceEquals(pool, factory.Pool) || !ReferenceEquals(pool, reward.Pool) || !ReferenceEquals(pool, connect.Pool))
            throw new ArgumentException("커서 미리보기 실제 월드 단일 풀 계약 오류");
        hooks.Create = (type, flags) => factory.Create(type, (SidAllocation)flags);
        hooks.SetWord = (sid, word) => RawSquidWord.Set(pool, sid, unchecked((ushort)word), () => surfaces.BridgeType, notifySurface);
        hooks.HasHitPoints = reward.HasHitPoints;
        hooks.SetHitPoints = (sid, value) => RawSquidHitPoints.Set(pool, sid, value);
        hooks.Frames = type => type < frames.Count ? frames[(int)type] : throw new ArgumentOutOfRangeException(nameof(type), "커서 실제 bridge 프레임 표 범위");
        hooks.Connect = (sid, output) =>
        {
            int count = 0;
            connect.ConnectPreview(sid, born =>
            {
                if (count >= output.Length) throw new ArgumentOutOfRangeException(nameof(output), "커서 실제 연결 객체 꼬리 넘침");
                output.Span[count++] = unchecked((uint)born);
            });
            return count;
        };
    }

}
