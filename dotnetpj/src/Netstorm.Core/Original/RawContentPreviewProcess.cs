using System.Buffers.Binary;

namespace Netstorm.Core.Original; // 내용물 미리보기의 실제 만료와 부모 삭제를 처리한다.

/// <summary>원본 24바이트 미리보기 프로세스 필드다.</summary>
public sealed class ContentPreviewFields
{
    /// <summary>가상 표·Form·부모·패딩·double 기한의 현재 바이트다.</summary>
    public byte[] Bytes { get; } = new byte[24];
    /// <summary>현재 만료 시각을 읽는다.</summary>
    public double Deadline => BitConverter.Int64BitsToDouble(BinaryPrimitives.ReadInt64LittleEndian(Bytes.AsSpan(16)));
    /// <summary>현재 부모 DWORD를 물리 SID로 검증한다.</summary>
    public int Parent => BinaryPrimitives.ReadUInt32LittleEndian(Bytes.AsSpan(8)) is uint parent && parent <= ushort.MaxValue
        ? (int)parent : throw new ArgumentOutOfRangeException(nameof(Parent), "내용물 미리보기 부모 SID 범위 오류");
}

/// <summary>미리보기 생성·만료·해제에서 선택한 실제 하위 효과다.</summary>
public sealed class ContentPreviewHooks
{
    /// <summary>같은 필드의 프로세스를 현재 부모에 부착한다.</summary>
    public Action<ContentPreviewFields, int, uint, uint>? Attach { get; set; }
    /// <summary>만료된 실제 부모를 가상 삭제한다.</summary>
    public Action<int, uint>? Destroy { get; set; }
    /// <summary>부모 종속 머리가 없을 때 원본 진단을 전달한다.</summary>
    public Action? Assertion { get; set; }
    /// <summary>스칼라 소멸자의 하위 비트가 지정한 할당을 해제한다.</summary>
    public Action<ContentPreviewFields>? Release { get; set; }
}

/// <summary>428700/428770의 현재 시각과 실제 풀·효과를 보존한다.</summary>
public sealed class RawContentPreviewProcess
{
    /// <summary>부모를 읽는 같은 물리 풀이다.</summary>
    private readonly RawSidPool _pool;
    /// <summary>현재 게임 시각을 매번 읽는다.</summary>
    private readonly Func<double> _now;
    /// <summary>현재 사운드 프로세스 타입을 생성 때 읽는다.</summary>
    private readonly Func<uint> _processType;
    /// <summary>선택된 실제 부착·삭제·진단·해제 장치다.</summary>
    private readonly ContentPreviewHooks _hooks;
    /// <summary>같은 Host와 부모가 공유해야 하는 실제 풀이다.</summary>
    public RawSidPool Pool => _pool;
    /// <summary>같은 PATCH 풀과 시계·타입·효과를 빌린다.</summary>
    public RawContentPreviewProcess(RawSidPool pool, Func<double> now, Func<uint> processType, ContentPreviewHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(now); ArgumentNullException.ThrowIfNull(processType); ArgumentNullException.ThrowIfNull(hooks);
        if (pool.Edition != OriginalEdition.Patch1078) throw new ArgumentException("내용물 미리보기는 PATCH 풀이 필요합니다");
        _pool = pool; _now = now; _processType = processType; _hooks = hooks;
    }
    /// <summary>선택한 하위가 없으면 실제 호출 위치에서 거부한다.</summary>
    private static T Need<T>(T? callback) where T : Delegate => callback ?? throw new InvalidOperationException("내용물 미리보기의 실제 하위 미연결");
    /// <summary>초기 필드와 현재 double 기한을 기록한 후 같은 프로세스를 부착한다.</summary>
    public void Construct(ContentPreviewFields fields, int parent, float duration)
    {
        ArgumentNullException.ThrowIfNull(fields);
        Span<byte> raw = fields.Bytes; BinaryPrimitives.WriteUInt32LittleEndian(raw, 0x503c1c); BinaryPrimitives.WriteUInt32LittleEndian(raw[4..], 0); BinaryPrimitives.WriteUInt32LittleEndian(raw[8..], 0);
        BinaryPrimitives.WriteInt64LittleEndian(raw[16..], BitConverter.DoubleToInt64Bits((double)duration + _now()));
        Need(_hooks.Attach)(fields, parent, _processType(), 0x10);
    }
    /// <summary>기한에 도달하면 캡처한 실제 부모의 종속을 진단하고 삭제한다.</summary>
    public void Run(ContentPreviewFields fields)
    {
        ArgumentNullException.ThrowIfNull(fields); if (!(_now() >= fields.Deadline)) return;
        int parent = fields.Parent; ReadOnlySpan<byte> raw = _pool.Slot(parent);
        if ((raw[6] | raw[7]) == 0) Need(_hooks.Assertion)();
        Need(_hooks.Destroy)(parent, 0x400000);
    }
    /// <summary>원본 빈 통지는 필드와 인자를 변경하지 않는다.</summary>
    public static void Notify(ContentPreviewFields fields, uint code, uint info, uint value) => ArgumentNullException.ThrowIfNull(fields);
    /// <summary>기본 가상 표와 진단 필드를 쓴 뒤 하위 비트가 지정한 할당을 해제한다.</summary>
    public void Destruct(ContentPreviewFields fields, uint flags)
    {
        ArgumentNullException.ThrowIfNull(fields); Span<byte> raw = fields.Bytes;
        BinaryPrimitives.WriteUInt32LittleEndian(raw, 0x5019ec); BinaryPrimitives.WriteUInt32LittleEndian(raw[4..], 0xffffcfc7); BinaryPrimitives.WriteUInt32LittleEndian(raw[8..], 0xffffcfc7);
        if ((flags & 1) != 0) Need(_hooks.Release)(fields);
    }
}

/// <summary>같은 Host의 내용물 그림을 기한에 삭제하는 실제 프로세스다.</summary>
public sealed class ContentPreviewProcess : SquidProcess
{
    /// <summary>같은 현재 풀·시각·하위 장치를 사용하는 원본 몸체다.</summary>
    private readonly RawContentPreviewProcess _logic;
    /// <summary>생성·부착·실행·소멸이 공유하는 유일한 필드다.</summary>
    public ContentPreviewFields Fields { get; } = new();
    /// <summary>확보한 객체를 초기화하며 생성과 부착은 호출자가 별도로 실행한다.</summary>
    public ContentPreviewProcess(RawContentPreviewProcess logic) => _logic = logic ?? throw new ArgumentNullException(nameof(logic));
    /// <summary>실제 Host가 확정한 Form과 부모를 같은 원본 필드에 쓴다.</summary>
    public override void OnAttached()
    {
        SquidProcessHost host = Host() ?? throw new InvalidOperationException("내용물 미리보기의 실제 Host 미부착");
        if (!ReferenceEquals(host.Pool(), _logic.Pool)) throw new InvalidOperationException("내용물 미리보기의 Host/풀 불일치");
        BinaryPrimitives.WriteUInt32LittleEndian(Fields.Bytes.AsSpan(4), checked((uint)Form()));
        BinaryPrimitives.WriteUInt32LittleEndian(Fields.Bytes.AsSpan(8), checked((uint)Parent()));
    }
    /// <summary>현재 기한에 도달하면 같은 부모를 삭제하며 그 뒤 자기 필드를 읽지 않는다.</summary>
    public override void RunFrame() { if (Host() is not null) _logic.Run(Fields); }
    /// <summary>원본의 빈 가상 통지를 전달한다.</summary>
    public override void Notify(uint code, uint info, uint value) => RawContentPreviewProcess.Notify(Fields, code, info, value);
    /// <summary>Kernel 소유권 반납에서 원본 기본 소멸 필드를 쓴다.</summary>
    public override void Dispose() => _logic.Destruct(Fields, 0);
}
