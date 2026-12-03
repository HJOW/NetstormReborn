using System.Buffers.Binary;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;

// 메타맵의 현재 참가자·전투·구역을 원본 주기 순서로 갱신한다.
namespace Netstorm.Client;

/// <summary>주기 표시가 빌리는 현재 CS·화면·구역 상태다.</summary>
public sealed class NativeMetaPollGlobals
{
    /// <summary>같은 현재 CS 기록과 장기 투영이다.</summary>
    public required ClientChallengeGlobals Challenge { get; init; }
    /// <summary>호출 시점에 선택된 현재 화면 경계다.</summary>
    public required MetaProjectionView View { get; init; }
    /// <summary>같은 51개 현재 구역 기록이다.</summary>
    public required Memory<byte> Zones { get; init; }
    /// <summary>현재 PlayerKnown이다.</summary>
    public required Func<uint> PlayerKnown { get; init; }
    /// <summary>현재 화면 플래그다.</summary>
    public required Func<uint> ScreenFlags { get; init; }
    /// <summary>현재 자기 구역이다.</summary>
    public required Func<uint> Zone { get; init; }
    /// <summary>현재 Gump 부착 부모다.</summary>
    public required Func<uint> AttachParent { get; init; }
}
/// <summary>선택된 실제 객체·UI·표시 장치다.</summary>
public sealed class NativeMetaPollHooks
{
    /// <summary>같은 참가자·전투 객체와 UI 효과다.</summary>
    public required NativeMetaParticipantHooks Display { get; init; }
    /// <summary>같은 구역 객체의 실제 Form finder다.</summary>
    public required NativeIslandRigGumpHooks Finder { get; init; }
    /// <summary>현재 카메라 배경 분모를 설정한다.</summary>
    public Action<int>? Denominator { get; init; }
    /// <summary>실제 화면 변경 영역을 등록한다.</summary>
    public Action<ScreenRect,uint>? Dirty { get; init; }
}
/// <summary>00479760의 참가자·전투·구역 주기 갱신이다.</summary>
public static class NativeMetaPoll
{
    /// <summary>선택된 실제 효과만 호출 위치에서 요구한다.</summary>
    private static T Need<T>(T? callback) where T:Delegate => callback??throw new InvalidOperationException("메타 주기의 선택된 실제 장치 미연결");
    /// <summary>원문 비정렬 필드를 현재 물리에서 읽는다.</summary>
    private static uint Read(ReadOnlyMemory<byte> raw,int at,int width=4)=>width switch {1=>raw.Span[at],2=>BinaryPrimitives.ReadUInt16LittleEndian(raw.Span.Slice(at,2)),4=>BinaryPrimitives.ReadUInt32LittleEndian(raw.Span.Slice(at,4)),_=>throw new ArgumentOutOfRangeException(nameof(width))};
    /// <summary>원문 DWORD를 현재 물리에 쓴다.</summary>
    private static void Put(Memory<byte> raw,int at,uint value)=>BinaryPrimitives.WriteUInt32LittleEndian(raw.Span.Slice(at,4),value);
    /// <summary>원문 DWORD의 단정도 비트를 읽는다.</summary>
    private static float Float(ReadOnlyMemory<byte> raw,int at)=>BitConverter.UInt32BitsToSingle(Read(raw,at));
    /// <summary>현재 애니메이터 또는 화면 모드의 이동 관문이다.</summary>
    private static bool Moving(NativeMetaPollGlobals g)=>g.Challenge.Projection.Camera.Animating!=0||(g.ScreenFlags()&0x10)!=0;
    /// <summary>현재 표면과 표시 장치에서 참가자·전투·원격 구역을 순서대로 갱신한다.</summary>
    public static void Poll(NativeMetaPollGlobals g,NativeMetaPollHooks hooks)
    {
        if(g.PlayerKnown()==0)return;var state=g.Challenge.Projection;var view=g.View;var h=hooks.Display;
        NativeMetaProjection.Calibrate(state,view,(expression,line)=>Need(h.Assertion)(expression,".\\Metadisplay.cpp",line));
        Need(hooks.Denominator)(NativeMetaProjection.Denominator(state.Camera));if(!Moving(g))return;
        if((g.ScreenFlags()&2)!=0)Need(hooks.Dirty)(view.Viewport,0);
        // 원본은 참가자 1..39만 현재 기록에서 다시 읽는다.
        for(uint participant=1;participant<40;participant++)
        {
            Memory<byte> record=g.Challenge.Participant(participant);if((record.Span[0x64]&1)==0)continue;
            uint sid=Read(record,0xb8);Memory<byte> raw=Need(h.Raw)(sid);uint clipped=0;
            if((raw.Span[0x28]&8)==0)
            {
                bool placed=(raw.Span[0x0b]&4)==0;if(placed)Need(h.Unpop)(sid,0);Need(h.SetKind)(sid,participant);
                if((raw.Span[0x0b]&4)==0)Need(h.Assertion)("isVoid()","c:\\ns\\o\\squid.h",0x282);
                raw.Span[0x28]&=0xfe;Put(raw,0x1a,0);Need(h.PaintOwner)(sid,participant);
                var point=NativeMetaProjection.ProjectObject(raw,state,view,0,Float(record,0x9c),Float(record,0xa0),0,false);clipped=point.Clipped;
                if(placed)Need(h.Move)(sid,point.X,point.Y,0);
            }
            uint token=Read(record,0xd4);GumpCreateNode label=Need(h.Gump)(token);
            if(Read(record,0xd0)!=label.Serial)Need(h.Assertion)("c->gumpHandle == tg->uniqueHandle",".\\Metadisplay.cpp",0x491);
            Need(h.Push)(token);if(clipped!=0)label.Flags&=~1u;else label.Flags|=1;Need(h.Attach)(token,label.X,label.Y,g.AttachParent(),1);
        }
        // 전투 1..9의 주기 경로는 단일 갱신의 특수 BYTE10을 쓰지 않는다.
        for(uint battle=1;battle<10;battle++)
        {
            Memory<byte> record=g.Challenge.Battle(battle);if((record.Span[0]&1)==0)continue;uint sid=Read(record,0x20);Memory<byte> raw=Need(h.Raw)(sid);if((raw.Span[0x28]&8)!=0)continue;
            bool placed=(raw.Span[0x0b]&4)==0;if(placed)Need(h.Unpop)(sid,0);Need(h.SetKind)(sid,battle);
            BinaryPrimitives.WriteUInt16LittleEndian(raw.Span.Slice(8,2),0);Put(raw,0x1a,0);
            var point=NativeMetaProjection.ProjectObject(raw,state,view,0,Float(record,0x10),Float(record,0x14),0,false);if(placed)Need(h.Move)(sid,point.X,point.Y,0);
        }
        if(!Moving(g))return;
        // 현재 양수·자기 구역 아님·마커 비영인 원격 구역 1..50만 투영한다.
        for(int index=1;index<51;index++)
        {
            Memory<byte> record=g.Zones.Slice(index*144,144);uint zone=Read(record,0);if(unchecked((int)zone)<=0||zone==g.Zone())continue;uint sid=Read(record,0x4c);if(sid==0)continue;
            Memory<byte> raw=Need(h.Raw)(sid);Need(h.SetKind)(sid,(uint)index);Need(h.Unpop)(sid,0);uint flags=g.ScreenFlags();float height=(flags&0x10)!=0?4:0;
            var point=NativeMetaProjection.ProjectObject(raw,state,view,flags,Float(record,0x88),Float(record,0x8c),height,true);Need(h.Move)(sid,point.X,point.Y,0);
            NativeIslandRigGumps.Apply(sid,point.Clipped==0?1:0,hooks.Finder);
        }
    }
}
