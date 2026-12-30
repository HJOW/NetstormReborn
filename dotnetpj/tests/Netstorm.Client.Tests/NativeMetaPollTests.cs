using System.Buffers.Binary;
using Netstorm.Client;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Tests;

// 실제 cpppj 주기 표시의 독립 관측을 같은 바이트·호출 순서로 대조한다.
namespace Netstorm.Client.Tests;

/// <summary>메타맵 주기 표시의 원본 관측 검사다.</summary>
public sealed class NativeMetaPollTests
{
    /// <summary>256개 관문 조합의 실제 객체와 가상 효과 순서를 비교한다.</summary>
    [Fact]
    public void MatchesCppObservations()
    {
string[][] rows=X86Fixture.ReadFile("native-meta-poll-cpp.tsv");Assert.Equal(256,rows.Length);
// 각 원본 관측을 독립된 현재 기록에서 재생한다.
for(int i=0;i<256;i++)
{
    var challenge=new ClientChallengeGlobals();challenge.Prepare();
    // 참가자와 전투 기록 전체를 원본의 초기 상태로 되돌린다.
    for(uint p=0;p<40;p++)challenge.Participant(p).Span.Clear();
    // 각 전투 기록도 독립 입력에 맞게 초기화한다.
    for(uint b=0;b<10;b++)challenge.Battle(b).Span.Clear();
    var objects=Enumerable.Range(0,100).Select(_=>new byte[50]).ToArray();byte[] zones=new byte[7344];var labels=Enumerable.Range(0,4).Select(_=>new GumpCreateNode()).ToArray();
    challenge.Projection.Camera.Height=(i&4)!=0?0.5f:0;challenge.Projection.Camera.Animating=(i&2)!=0?1u:0u;
    // 첫·마지막 참가자 경계를 기록한다.
    for(int j=0;j<2;j++)
    {
        int n=j!=0?39:1,sid=j!=0?11:10;Span<byte> p=challenge.Participant((uint)n).Span;p[0x64]=(byte)(j!=0?((i&32)!=0?1:0):1);
        Put(p,0xb8,(uint)sid);Put(p,0x9c,Bits(j+3));Put(p,0xa0,Bits(j+2));Put(p,0xd0,(uint)(1000+j));Put(p,0xd4,(uint)(40+j));
        objects[sid][10]=108;objects[sid][11]=(byte)((i&16)!=0?4:0);objects[sid][0x28]=(byte)((i&32)!=0?8:0);
        labels[j].Serial=(uint)(1000+j);labels[j].Flags=0x80;labels[j].X=j+3;labels[j].Y=j+7;
    }
    // 첫·마지막 전투 경계를 기록한다.
    for(int j=0;j<2;j++)
    {
        int n=j!=0?9:1,sid=j!=0?21:20;Span<byte>b=challenge.Battle((uint)n).Span;b[0]=(byte)((i&64)!=0?1:0);Put(b,0x20,(uint)sid);Put(b,0x10,Bits(j+4));Put(b,0x14,Bits(j+1));
        objects[sid][10]=109;objects[sid][11]=(byte)((i&16)!=0?4:0);objects[sid][0x28]=(byte)((i&32)!=0?8:0);
    }
    // 첫 범위와 마지막 원격 구역·Form을 기록한다.
    for(int j=0;j<2;j++)
    {
        int n=j!=0?50:2,sid=j!=0?31:30,form=j!=0?71:70;Span<byte>z=zones.AsSpan(n*144,144);Put(z,0,(uint)((i&128)!=0?n:0));Put(z,0x4c,(uint)sid);Put(z,0x88,Bits(j+2));Put(z,0x8c,Bits(j+5));
        objects[sid][10]=161;objects[sid][11]=0;BinaryPrimitives.WriteUInt16LittleEndian(objects[sid].AsSpan(6),(ushort)form);objects[form][10]=2;Put(objects[form],0x12,(uint)(7+j));labels[2+j].Flags=0x80;
    }
    var renderer=new RawCameraViewState();renderer.Pixels[0]=3;renderer.Pixels[1]=5;renderer.CellFloatBits[0]=Bits(16);renderer.CellFloatBits[1]=Bits(11);
    uint screen=(uint)(((i&4)!=0?16:0)|((i&8)!=0?2:0));var events=new List<string>();
    // 객체 SID의 원시 메모리를 돌려주고 접근을 기록한다.
    Memory<byte> Raw(uint sid){events.Add("R"+sid);return objects[sid];}
    // 단언 실패가 나면 줄 번호를 사건 목록에 기록한다.
    void AssertEvent(string _,string __,uint line)=>events.Add("!"+line);
    var display=new NativeMetaParticipantHooks
    {
        Raw=Raw,Unpop=(sid,_)=>{events.Add("U"+sid);objects[sid][11]|=4;},
        SetKind=(sid,kind)=>{events.Add($"K{sid}:{kind}");BinaryPrimitives.WriteUInt16LittleEndian(objects[sid].AsSpan(12),(ushort)kind);},
        PaintOwner=(sid,owner)=>{events.Add($"O{sid}:{owner}");objects[sid][0x22]=(byte)owner;},
        Move=(sid,x,y,_)=>{events.Add($"M{sid}:{Bits(x)}:{Bits(y)}");objects[sid][11]&=0xfb;Put(objects[sid],14,Bits(x));Put(objects[sid],18,Bits(y));},
        Gump=token=>{events.Add("G"+token);return labels[token-40];},Push=token=>events.Add("P"+token),
        Attach=(token,x,y,parent,mode)=>events.Add($"A{token}:{Bits(x)}:{Bits(y)}:{parent}:{mode}"),Assertion=AssertEvent,
    };
    var finder=new NativeIslandRigGumpHooks { Raw=Raw,Checking=()=>false,Metamap=()=>true,Boss=()=>false,ExcludedType=()=>1,ProcessTypeEnd=()=>70,
        FindGump=id=>{events.Add("F"+id);return labels[2+id-7];},KillGump=_=>throw new Exception("예상 밖 삭제"),Assertion=AssertEvent };
    var g=new NativeMetaPollGlobals { Challenge=challenge,View=new(renderer,new(0,0,640,480),1024,768),Zones=zones,PlayerKnown=()=>(i&1)!=0?1u:0u,ScreenFlags=()=>screen,Zone=()=>9,AttachParent=()=>1 };
    var h=new NativeMetaPollHooks {Display=display,Finder=finder,Denominator=n=>events.Add("D"+n),Dirty=(r,flags)=>events.Add($"V{r.Left}:{r.Top}:{r.Right}:{r.Bottom}:{flags}")};
    NativeMetaPoll.Poll(g,h);string raws=string.Concat(new[]{10,11,20,21,30,31}.Select(sid=>Convert.ToHexStringLower(objects[sid])));
    string flags=string.Concat(labels.Select(label=>label.Flags+","));string state=$"{challenge.Projection.Calibrated},{Bits(challenge.Projection.ReferenceHeight)},{Bits(challenge.Projection.ReferenceScale)}";
    string line=$"Q{i}\t{raws}\t{flags}\t{state}\t{(events.Count==0?"-":string.Join(';',events))}";
    Assert.Equal(string.Join('\t',rows[i]),line);
}
    }
    /// <summary>분모 효과 뒤 바뀐 화면 플래그로 이동과 전체 dirty를 선택한다.</summary>
    [Fact]
    public void DenominatorEffectChangesCurrentMovingGate()
    {
        var challenge=new ClientChallengeGlobals();Assert.True(challenge.Prepare());var camera=new RawCameraViewState();RawCameraView.Initialize(camera);
        uint flags=0;int denominator=0,dirty=0;var display=new NativeMetaParticipantHooks();
        var finder=new NativeIslandRigGumpHooks { Raw=_=>throw new InvalidOperationException(),Checking=()=>false,Metamap=()=>true,Boss=()=>false,
            ExcludedType=()=>1,ProcessTypeEnd=()=>70,FindGump=_=>throw new InvalidOperationException(),KillGump=_=>throw new InvalidOperationException(),Assertion=(_,_,_)=>throw new InvalidOperationException() };
        var globals=new NativeMetaPollGlobals {Challenge=challenge,View=new(camera,new(0,0,640,480),640,480),Zones=new byte[7344],PlayerKnown=()=>1,ScreenFlags=()=>flags,Zone=()=>9,AttachParent=()=>1};
        NativeMetaPoll.Poll(globals,new NativeMetaPollHooks {Display=display,Finder=finder,Denominator=_=>{denominator++;flags=18;},Dirty=(rect,mode)=>{Assert.Equal(new ScreenRect(0,0,640,480),rect);Assert.Equal(0u,mode);dirty++;}});
        Assert.Equal(1,denominator);Assert.Equal(1,dirty);Assert.Equal(1u,challenge.Projection.Calibrated);
    }
    /// <summary>참가자 UI 효과로 이동이 끝나면 원격 구역을 방문하지 않는다.</summary>
    [Fact]
    public void ParticipantEffectCanStopBeforeZonePass()
    {
        var challenge=new ClientChallengeGlobals();Assert.True(challenge.Prepare());var camera=new RawCameraViewState();RawCameraView.Initialize(camera);
        Memory<byte> record=challenge.Participant(1);record.Span[0x64]=1;Put(record.Span,0xb8,10);Put(record.Span,0xd0,7);Put(record.Span,0xd4,5);
        byte[] raw=new byte[50];raw[0x28]=8;byte[] zones=new byte[7344];Put(zones.AsSpan(2*144),0,2);Put(zones.AsSpan(2*144),0x4c,30);
        uint flags=16;int rawReads=0,attached=0;var label=new GumpCreateNode {Serial=7,X=2,Y=3};
        var display=new NativeMetaParticipantHooks {Raw=sid=>{Assert.Equal(10u,sid);rawReads++;return raw;},Gump=token=>{Assert.Equal(5u,token);return label;},
            Push=_=>flags=0,Attach=(token,x,y,parent,mode)=>{Assert.Equal(5u,token);attached++;}};
        var finder=new NativeIslandRigGumpHooks {Raw=_=>throw new InvalidOperationException("구역을 방문하면 안 됨"),Checking=()=>false,Metamap=()=>true,Boss=()=>false,
            ExcludedType=()=>1,ProcessTypeEnd=()=>70,FindGump=_=>throw new InvalidOperationException(),KillGump=_=>throw new InvalidOperationException(),Assertion=(_,_,_)=>throw new InvalidOperationException()};
        var globals=new NativeMetaPollGlobals {Challenge=challenge,View=new(camera,new(0,0,640,480),640,480),Zones=zones,PlayerKnown=()=>1,ScreenFlags=()=>flags,Zone=()=>9,AttachParent=()=>1};
        NativeMetaPoll.Poll(globals,new NativeMetaPollHooks {Display=display,Finder=finder,Denominator=_=>{}});
        Assert.Equal(1,rawReads);Assert.Equal(1,attached);Assert.NotEqual(0u,label.Flags&1);
    }
    /// <summary>현재 비정렬 DWORD를 기록한다.</summary>
    private static void Put(Span<byte> b,int at,uint n)=>BinaryPrimitives.WriteUInt32LittleEndian(b.Slice(at,4),n);
    /// <summary>원본 단정도 비트를 얻는다.</summary>
    private static uint Bits(float n)=>BitConverter.SingleToUInt32Bits(n);
}
