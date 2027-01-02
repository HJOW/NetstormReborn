using System.Buffers.Binary;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// 원본 커서 내려놓기의 월드·GUI 분기와 실제 효과 순서를 보존한다.
namespace Netstorm.Client.Input;

/// <summary>내려놓기가 같은 실제 월드·GUI·표시 장치에 요청하는 효과다.</summary>
public sealed class CursorDropHooks
{
    /// <summary>현재 배치 허용을 조회한다.</summary>
    public Action? QueryCursor { get; set; }
    /// <summary>현재 미리보기 위치와 변경 영역을 준비한다.</summary>
    public Action? PrepareCursor { get; set; }
    /// <summary>현재 선택 강조를 변경한다.</summary>
    public Action<uint>? Highlight { get; set; }
    /// <summary>내려놓기 효과음을 재생한다.</summary>
    public Action? PlayDrop { get; set; }
    /// <summary>미리보기의 현재 연관 객체 번호를 조회한다.</summary>
    public Func<int, uint>? PreviewSource { get; set; }
    /// <summary>같은 풀의 실제 가상 삭제다.</summary>
    public Action<int, uint>? Destroy { get; set; }
    /// <summary>연관 월드 객체를 현재 좌표에 배치한다.</summary>
    public Action<int, float, float, uint>? Pop { get; set; }
    /// <summary>현재 입력·타입·위치·인자와 방향을 기록한다.</summary>
    public Action<uint, string, float, float, uint, uint>? Record { get; set; }
    /// <summary>같은 미리보기의 실제 로컬 건설을 요청한다.</summary>
    public Action<ConstructionLocalRequest>? PlaceLocal { get; set; }
    /// <summary>현재 로컬 플레이어의 SP를 변경한다.</summary>
    public Action<float>? AddLocalSp { get; set; }
    /// <summary>현재 화면 좌표에 절삭된 비용을 표시한다.</summary>
    public Action<int, int, int, uint>? ShowSp { get; set; }
    /// <summary>전투 비용 차감 뒤 현재 재접속 상태를 저장한다.</summary>
    public Action? BattleRefresh { get; set; }
    /// <summary>GUI가 허용하지 않은 내려놓기 피드백이다.</summary>
    public Action? InvalidGui { get; set; }
    /// <summary>현재 GUI의 전체 허용 플래그를 조회한다.</summary>
    public Func<uint, uint>? GuiFlags { get; set; }
    /// <summary>현재 GUI가 소유한 부모 SID를 조회한다.</summary>
    public Func<uint, uint>? GuiParent { get; set; }
    /// <summary>현재 Form의 부착을 해제한다.</summary>
    public Action<int, uint>? Detach { get; set; }
    /// <summary>현재 Form을 부모에 부착한다.</summary>
    public Action<int, uint, uint>? Attach { get; set; }
    /// <summary>현재 GUI에 내려놓은 Form을 알린다.</summary>
    public Action<uint, int>? GuiReceive { get; set; }
    /// <summary>기존 WORD 플래그·두 번째 연관 번호·품질로 조각을 반환한다.</summary>
    public Action<uint, uint, uint>? ReturnPiece { get; set; }
    /// <summary>현재 미리보기를 활성화하거나 정리한다.</summary>
    public Action<uint>? ActivatePreview { get; set; }
    /// <summary>실제 하드웨어 커서 번호를 선택한다.</summary>
    public Action<uint>? SelectCursor { get; set; }
    /// <summary>내려놓기 뒤 현재 선택을 갱신한다.</summary>
    public Action<uint, uint, uint>? Refresh { get; set; }
    /// <summary>현재 마나·사정거리 프로세스에 닫기 사건을 보낸다.</summary>
    public Action<uint, uint, uint, uint>? CloseGump { get; set; }
    /// <summary>원문의 함수 객체 값 보관처럼 연결 목록을 복사한다.</summary>
    internal CursorDropHooks Copy() => (CursorDropHooks)MemberwiseClone();
}

/// <summary>cpppj/src/client/RawCursorDrop.cpp의 10.78·10.72 커서 내려놓기 본체다.</summary>
public sealed class RawCursorDrop
{
    /// <summary>Form WORD 플래그의 비정렬 위치다.</summary>
    private const int FlagsOffset = 20;
    /// <summary>같은 실제 Form과 부모를 보유하는 풀이다.</summary>
    private readonly RawSidPool _pool;
    /// <summary>소비 시점의 비용·발자국·이름을 읽는 타입 표다.</summary>
    private readonly IReadOnlyList<OriginalTypeRecord> _types;
    /// <summary>같은 현재 커서 전역이다.</summary>
    private readonly CursorDropState _state;
    /// <summary>같은 실제 하위 효과 목록이다.</summary>
    private readonly CursorDropHooks _hooks;
    /// <summary>같은 풀·현재 TYPE·커서와 모든 원문 하위 효과를 보관한다.</summary>
    public RawCursorDrop(RawSidPool pool, IReadOnlyList<OriginalTypeRecord> types, CursorDropState state, CursorDropHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(types); ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(hooks);
        if (types.Count == 0 || hooks.QueryCursor is null || hooks.PrepareCursor is null || hooks.Highlight is null || hooks.PlayDrop is null || hooks.PreviewSource is null ||
            hooks.Destroy is null || hooks.Pop is null || hooks.Record is null || hooks.PlaceLocal is null || hooks.AddLocalSp is null || hooks.ShowSp is null || hooks.BattleRefresh is null ||
            hooks.InvalidGui is null || hooks.GuiFlags is null || hooks.GuiParent is null || hooks.Detach is null || hooks.Attach is null || hooks.GuiReceive is null || hooks.ReturnPiece is null ||
            hooks.ActivatePreview is null || hooks.SelectCursor is null || hooks.Refresh is null || hooks.CloseGump is null) throw new ArgumentException("커서 내려놓기 자료/효과 연결 오류", nameof(hooks));
        _pool = pool; _types = types; _state = state; _hooks = hooks.Copy();
    }
    /// <summary>같은 실제 풀의 정체성을 확인한다.</summary>
    public RawSidPool Pool => _pool;
    /// <summary>double 중간값 floor(x+0.5)을 단정도로 저장한다.</summary>
    private static float Round(float value)
    {
        if (!float.IsFinite(value)) throw new ArgumentException("커서 좌표가 유한하지 않습니다", nameof(value));
        return (float)Math.Floor((double)value + 0.5);
    }
    /// <summary>현재 TYPE를 소비할 때 실제 범위를 확인한다.</summary>
    private OriginalTypeRecord Type() => _state.Type < _types.Count ? _types[(int)_state.Type] : throw new ArgumentOutOfRangeException(nameof(_state.Type));
    /// <summary>연관 DWORD를 실제 풀과 SID16 범위에서 소비한다.</summary>
    private int SourceSid(uint value) => value != 0 && value < _pool.Capacity && value <= ushort.MaxValue ? (int)value : throw new ArgumentOutOfRangeException(nameof(value), "커서 연관 SID 오류");
    /// <summary>미리보기 DWORD를 실제 소비 위치에서만 풀과 SID16 범위로 확인한다.</summary>
    private int PreviewSid(uint value) => value >= 5 && value < _pool.Capacity && value <= ushort.MaxValue ? (int)value : throw new ArgumentOutOfRangeException(nameof(value), "커서 미리보기 DWORD의 실제 Pool/SID16 범위");
    /// <summary>처음 잠글 때 표시를 정리하고 현재 깊이를 DWORD로 증가한다.</summary>
    private void Lock()
    {
        if (_state.LockDepth == 0) { _hooks.ActivatePreview!(0); _hooks.SelectCursor!(1); }
        _state.LockDepth = unchecked(_state.LockDepth + 1);
    }
    /// <summary>월드 비용만 차감하고 변경 이후 현재 비용·위치·전투 상태를 다시 읽는다.</summary>
    private void Charge()
    {
        if ((_state.CostFlags & 0x40) == 0) return;
        _hooks.AddLocalSp!(-Type().Cost);
        OriginalTypeRecord type = Type(); int pixels = unchecked(type.FootX << 4);
        int x = unchecked(_state.ScreenX - pixels / 2 - _state.CursorWidth / 2);
        _hooks.ShowSp!(RawCursorLifecycle.TruncateCost(type.Cost), x, _state.ScreenY, 0);
        if (_state.Battle != 0 && _state.Blocked == 0) _hooks.BattleRefresh!();
    }
    /// <summary>현재 커서를 월드 또는 GUI에 내려놓고 원문 순서대로 후처리한다.</summary>
    public void Drop()
    {
        if (_state.LockDepth != 0) return;
        _hooks.QueryCursor!(); if (_state.Legal == 0) return;
        uint preview = _state.Preview;
        _hooks.PrepareCursor!(); _state.X = Round(_state.X); _state.Y = Round(_state.Y); _hooks.PrepareCursor!();
        _hooks.Highlight!(0); _hooks.PlayDrop!();
        if (_state.LegalGump == 0)
        {
            if ((_state.InputFlags & 0x80) != 0)
            {
                int captured = PreviewSid(preview), source = SourceSid(_hooks.PreviewSource!(captured));
                _hooks.Pop!(source, _state.X, _state.Y, 0); _hooks.Destroy!(captured, 0);
            }
            else
            {
                if (_state.Recording != 0) _hooks.Record!(_state.Recorder, Type().Name, _state.X, _state.Y, _state.Argument, _state.Direction);
                float x = Round(_state.X), y = Round(_state.Y); Lock();
                _hooks.PlaceLocal!(new ConstructionLocalRequest(PreviewSid(preview), x, y, _state.Argument, _state.Direction));
            }
            Charge();
        }
        else
        {
            uint allowed = _hooks.GuiFlags!(_state.LegalGump); int captured = PreviewSid(preview);
            uint first = _hooks.PreviewSource!(captured), second = _hooks.PreviewSource!(captured);
            ReadOnlySpan<byte> raw = _pool.Slot(captured); uint flags = BinaryPrimitives.ReadUInt16LittleEndian(raw[FlagsOffset..]);
            uint quality = raw[_pool.Edition == OriginalEdition.Patch1078 ? 30 : 26];
            if ((allowed & flags) != 0) { _hooks.InvalidGui!(); return; }
            _hooks.Detach!(captured, 0); BinaryPrimitives.WriteUInt16LittleEndian(_pool.AllocatedBytes(captured)[FlagsOffset..], unchecked((ushort)allowed));
            uint parent = _hooks.GuiParent!(_state.LegalGump); if (parent == 0) throw new InvalidOperationException("cursorLegalGump->parentSid 원본 assert 계약 위반");
            _hooks.Attach!(captured, parent, 0x10); _hooks.GuiReceive!(_state.LegalGump, captured);
            if ((_state.InputFlags & 0x80) != 0) _hooks.Destroy!(SourceSid(first), 0);
            else if ((flags & 8) != 0) _hooks.ReturnPiece!(flags, second, quality);
        }
        Lock(); _hooks.Refresh!(0, 0, 1);
        if (_state.CursorGump != 0) { _hooks.CloseGump!(_state.CursorGump, 3, 0, 0); _state.CursorGump = 0; }
        _state.Preview = 0; _hooks.ActivatePreview!(1);
    }
}
