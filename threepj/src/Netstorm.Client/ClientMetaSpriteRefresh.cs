using System.Buffers.Binary;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Core.Original;

// 실제 Client의 현재 카메라·Pool·Renderer·UI를 메타 Sprite 갱신에 연결한다.
namespace Netstorm.Client;

/// <summary>장기 Client 표시와 같은 현재 장치에서 메타 Sprite를 갱신한다.</summary>
public sealed class ClientMetaSpriteRefresh
{
    /// <summary>동일 장기 객체·TYPE·시계 소유자다.</summary>
    private readonly ClientSurfaceGlobals _surface;
    /// <summary>같은 Client의 전투·참가자 TYPE이다.</summary>
    private readonly ClientChallengeGlobals _challenge;
    /// <summary>사용 시점의 실제 Gump 트리다.</summary>
    private readonly Func<GumpButtonTree> _tree;
    /// <summary>사용 시점의 실제 지도 영역이다.</summary>
    private readonly Func<ScreenRect> _map;
    /// <summary>사용 시점의 실제 렌더러다.</summary>
    private readonly Func<Renderer> _renderer;
    /// <summary>현재 owner와 장치 getter만 빌리고 표시를 실행하지 않는다.</summary>
    public ClientMetaSpriteRefresh(ClientSurfaceGlobals surface, ClientChallengeGlobals challenge, Func<GumpButtonTree> tree, Func<ScreenRect> map, Func<Renderer> renderer)
    {
        _surface=surface??throw new ArgumentNullException(nameof(surface));_challenge=challenge??throw new ArgumentNullException(nameof(challenge));
        _tree=tree??throw new ArgumentNullException(nameof(tree));_map=map??throw new ArgumentNullException(nameof(map));_renderer=renderer??throw new ArgumentNullException(nameof(renderer));
    }
    /// <summary>원본 비정렬 DWORD를 읽는다.</summary>
    private static uint Read(ReadOnlySpan<byte> bytes,int offset)=>BinaryPrimitives.ReadUInt32LittleEndian(bytes.Slice(offset,4));
    /// <summary>signed WORD와 현재 배율의 하위 DWORD를 산술 우측 이동한다.</summary>
    private static int Scale(short value,uint zoom)=>unchecked((int)((uint)(int)value*zoom))>>16;
    /// <summary>현재 SHP 진단·카메라와 프레임의 실제 기본 영역이다.</summary>
    public ScreenRect Bounds(ReadOnlySpan<byte> raw)
    {
        uint type=raw[10];int frame=unchecked((int)Read(raw,0x24));float x=BitConverter.UInt32BitsToSingle(Read(raw,0x0e)),y=BitConverter.UInt32BitsToSingle(Read(raw,0x12));
        var storage=_surface.Storage;var camera=_surface.Gameplay.Camera.Snapshot;ScreenPoint position=RawCameraView.Project(camera,x,y);
        if(type>=storage.Types.Count||type>=storage.Shapes.Count)throw new ArgumentOutOfRangeException(nameof(raw),"메타 dirty의 실제 TYPE/SHP 범위");
        OriginalTypeRecord selected=storage.Types[(int)type];SquidDisplayShape shape=storage.Shapes[(int)type];if(!shape.Loaded)return default;
        SquidDisplayFrame? header=null;var hooks=new RiftShapeAccessHooks
        {
            TypeNumber=current=>current.Token,FrameError=storage.RecordDisplayFrameError,Assertion=storage.AssertDisplay,
            Shape=(selectedType,index)=>{
                SquidDisplayShape current=storage.Shapes[checked((int)selectedType)];
                if(!current.Loaded||index<0||index>=current.Frames.Count)throw new ArgumentOutOfRangeException(nameof(index),"메타 dirty 진단 복귀 뒤 SHP 물리 범위");
                header=current.Frames[index];return [header.Width,header.Height];
            },
        };
        _=RawRiftShapeAccess.ReadFrame(new(type,selected.Flags1,shape.FrameCount,shape.Loaded,selected.MaxHitPoints),frame,0,hooks);
        SquidDisplayFrame actual=header??throw new InvalidOperationException("메타 dirty 실제 프레임 미선택");uint zoom=_surface.Gameplay.Camera.Snapshot.Zoom;
        int left=unchecked(position.X-Scale(actual.HotspotX,zoom)),top=unchecked(position.Y-Scale(actual.HotspotY,zoom));
        return new(left,top,unchecked(left+Scale(actual.Width,zoom)+1),unchecked(top+Scale(actual.Height,zoom)+1));
    }
    /// <summary>현재 지도 경계로 좌표를 제한하고 양의 영역만 Renderer에 등록한다.</summary>
    private void Dirty(ScreenRect rect)
    {
        rect=GumpRedraw.ClampRectangle(rect,_map());
        if(rect.Right!=rect.Left&&unchecked(rect.Right-rect.Left)>=0&&rect.Bottom!=rect.Top&&unchecked(rect.Bottom-rect.Top)>=0)_renderer().Invalidate(rect,0);
    }
    /// <summary>현재 실제 풀의 Form 물리만 빌린다.</summary>
    private ReadOnlyMemory<byte> Raw(uint sid)
    {
        RawSidPool pool=_surface.Storage.Pool;if(sid>ushort.MaxValue||sid>=pool.Capacity)throw new ArgumentOutOfRangeException(nameof(sid),"메타 dirty Form SID 물리 범위");
        _=pool.Slot((int)sid);return pool.PhysicalMemory.Slice(checked((int)sid*pool.SlotStride),pool.SlotStride);
    }
    /// <summary>현재 등록된 Gump에만 실제 파생 redraw 분배를 호출한다.</summary>
    private void Redraw(uint id)
    {
        GumpButtonTree tree=_tree();if(id>=tree.Create.Entries.Length)throw new ArgumentOutOfRangeException(nameof(id),"메타 dirty Gump 등록 ID 물리 범위");
        uint token=tree.Create.Entries[id];if(token==0)return;if(tree.Node(token) is null)throw new InvalidOperationException("메타 dirty 비영 Gump 토큰의 실제 노드 누락");
        (tree.FrameHooks.Redraw??throw new InvalidOperationException("메타 dirty Gump 가상 redraw 미연결"))(token,false);
    }
    /// <summary>일반 Sprite의 원본 쓰기를 위해 같은 Pool 슬롯을 실제 주소로 확인한다.</summary>
    private Memory<byte> OwnedSprite(ReadOnlySpan<byte> raw)
    {
        RawSidPool pool=_surface.Storage.Pool;Memory<byte> bytes=pool.PhysicalMemory;
        if(raw.Length!=50||bytes.Length<50)throw new ArgumentException("Sprite 표시 장치의 같은 실제 Pool 슬롯 계약 오류",nameof(raw));
        ref byte first=ref MemoryMarshal.GetReference(bytes.Span);ref byte selected=ref MemoryMarshal.GetReference(raw);
        nint offset=Unsafe.ByteOffset(ref first,ref selected);
        if(offset<0||offset>bytes.Length-50||offset%pool.SlotStride!=0)throw new ArgumentException("Sprite 표시 장치의 같은 실제 Pool 슬롯 계약 오류",nameof(raw));
        return bytes.Slice((int)offset,50);
    }
    /// <summary>현재 UI가 준비된 상태에서 실제 VT의 메타 또는 일반 Sprite 경로를 선택한다.</summary>
    public void Refresh(ReadOnlySpan<byte> raw)
    {
        _=_tree();var hooks=new NativeMetaSpriteRefreshHooks{Bounds=Bounds,Dirty=Dirty,Raw=Raw,RedrawGump=Redraw,Assertion=_surface.Storage.AssertDisplay};
        var globals=new NativeMetaSpriteRefreshGlobals { Challenge=_challenge,ExcludedType=()=>_surface.Gameplay.GameAux.DependFormType,
            ProcessTypeEnd=()=>_surface.Gameplay.GameAux.ProcessTypeEnd,Checking=()=>_surface.Storage.Checking().Read()!=0,
            Metamap=()=>_surface.Storage.OwnerMode.Challenge,Boss=()=>_surface.Gameplay.Authority.Boss };
        if(Read(raw,0)==0x50cc08)NativeMetaSpriteRefresh.Sprite(OwnedSprite(raw).Span,globals,hooks);else NativeMetaSpriteRefresh.Meta(raw,globals,hooks);
    }
}
