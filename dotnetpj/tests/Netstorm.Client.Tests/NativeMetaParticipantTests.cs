using System.Buffers.Binary;
using Netstorm.Client;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Tests;

// cpppj 참가자 섬의 현재 물리·화면 효과를 비교한다.
namespace Netstorm.Client.Tests;

/// <summary>메타 참가자 갱신과 이름표 문맥을 검증한다.</summary>
public sealed class NativeMetaParticipantTests
{
 /// <summary>독립 cpppj 1728행의 전체 필드와 효과 순서를 비교한다.</summary>
 [Fact]
 public void MatchesCppParticipantObservations()
 {
 string[][] rows=X86Fixture.ReadFile("native-meta-participant-cpp.tsv"); Assert.Equal(1728,rows.Length);
 // 각 입력마다 새 실제 CS와 객체·Gump를 준비한다.
 for(int i=0;i<rows.Length;i++){
 int gate=i%6,mask=(i/6)%8,seat=(i/48)%9,style=(i/432)%4;
 var challenge=new ClientChallengeGlobals();challenge.Prepare();var record=challenge.Participant(2);record.Span.Clear();byte[] raw=new byte[50];
 var label=new GumpCreateNode { Flags=0x80,Serial=77,X=3.5f,Y=-2.5f,BaseWidth=21,BaseHeight=11 };Array.Fill(label.TextContext,0xa5a5a5a5u);
 uint flags=gate==1?0u:1u;if(style==1)flags|=0x1000;if(style==2)flags|=0x100;if(style==3)flags|=4;
 // 참가자 기록의 지정 오프셋에 DWORD를 쓴다.
 void Put(int offset,uint n)=>BinaryPrimitives.WriteUInt32LittleEndian(record.Span[offset..],n);
 Put(0x64,flags);Put(0xb8,gate==2?0u:50u);Put(0x9c,BitConverter.SingleToUInt32Bits((i%13-6)*.5f));Put(0xa0,BitConverter.SingleToUInt32Bits((i%11-5)*.25f));
 Put(0xa4,seat==8?0u:1u);Put(0xa8,(uint)seat);Put(0xc4,27);Put(0xc8,19);Put(0xd0,77);Put(0xd4,72);"Oracle"u8.CopyTo(record.Span[0xd8..]);
 raw[0x0b]=(byte)(gate==3?1:(i/48)%2!=0?4:0);raw[0x28]=(byte)(gate==4?8:0);raw[0x22]=(byte)((i/96)%2!=0?7:3);
 var renderer=new RawCameraViewState();renderer.Pixels[0]=i%11-5;renderer.Pixels[1]=i%13-6;renderer.CellFloatBits[0]=BitConverter.SingleToUInt32Bits(16);renderer.CellFloatBits[1]=BitConverter.SingleToUInt32Bits(11);
 var view=new MetaProjectionView(renderer,new(0,0,640,480),1024,768);var proj=new MetaProjectionState();proj.Camera.Height=(i%9-4)*.25f;
 var globals=new NativeMetaParticipantGlobals{Challenge=challenge,Projection=proj,View=()=>view,PlayerKnown=()=>gate==0?0u:1u,Capacity=()=>100,LocalOwner=()=>7,MetadataMode=()=>(uint)((i/192)%2),AttachParent=()=>88,OwnColor=()=>5,NormalColor=()=>7,NoticeColor=()=>1,TextColor=()=>42};
 var events=new List<string>();var hooks=new NativeMetaParticipantHooks{
 Raw=sid=>{events.Add("R"+sid);return raw;},Unpop=(sid,_)=>events.Add("U"+sid),SetKind=(sid,n)=>{events.Add("K"+sid);BinaryPrimitives.WriteUInt16LittleEndian(raw.AsSpan(12),(ushort)n);},
 Assertion=(expression,_,line)=>events.Add("!"+line+":"+expression),PaintOwner=(sid,n)=>{events.Add("O"+sid+":"+n);raw[0x22]=(byte)n;},
 Move=(sid,x,y,_)=>events.Add($"M{sid}:{BitConverter.SingleToUInt32Bits(x)}:{BitConverter.SingleToUInt32Bits(y)}"),
 Gump=id=>{events.Add("G"+id);return label;},Push=id=>events.Add("P"+id),ReplaceText=(id,_,_)=>events.Add("T"+id),
 AppendText=(id,text,_,_,_)=>events.Add("A"+id+":"+text),ParseName=(id,text)=>events.Add("N"+id+":"+text),Fit=(id,_,_)=>events.Add("F"+id),Scroll=(id,_)=>events.Add("S"+id),
 Translate=text=>{events.Add("L");return text=="BATTLEMASTER\n"?"BM":text;},
 Attach=(id,x,y,p,m)=>events.Add($"V{id}:{BitConverter.SingleToUInt32Bits(x)}:{BitConverter.SingleToUInt32Bits(y)}:{p}:{m}"),
 };
 NativeMetaParticipant.Update(2,(byte)mask,globals,hooks);
 string state=label.Flags+","+string.Join(',',label.TextContext);
 Assert.Equal("P"+i,rows[i][0]); Assert.Equal(rows[i][1],Convert.ToHexStringLower(raw));
 Assert.Equal(rows[i][2],Convert.ToHexStringLower(record.Span)); Assert.Equal(rows[i][3],state);
 Assert.Equal(rows[i][4],events.Count==0?"-":string.Join(';',events));
 }
 }

 /// <summary>선행 효과가 바꾼 화면·색상·글자 크기를 각각 실제 사용 시점에 읽는다.</summary>
 [Fact]
 public void EffectsUseCurrentViewColorsAndLabelSize()
 {
  var challenge=new ClientChallengeGlobals();Assert.True(challenge.Prepare());Memory<byte> record=challenge.Participant(2);
  record.Span[0x64]=1;BinaryPrimitives.WriteUInt32LittleEndian(record.Span[0xb8..],50);
  BinaryPrimitives.WriteUInt32LittleEndian(record.Span[0xc4..],20);BinaryPrimitives.WriteUInt32LittleEndian(record.Span[0xc8..],20);
  BinaryPrimitives.WriteUInt32LittleEndian(record.Span[0xd0..],77);BinaryPrimitives.WriteUInt32LittleEndian(record.Span[0xd4..],72);
  record.Span[0xd8]=(byte)'x';byte[] raw=new byte[50];raw[0x0b]=4;raw[0x22]=7;
  var renderer=new RawCameraViewState();RawCameraView.Initialize(renderer);var view=new MetaProjectionView(renderer,new(0,0,640,480),1024,768);
  var projection=new MetaProjectionState();projection.Camera.Height=1;uint ownColor=5,textColor=6;
  var globals=new NativeMetaParticipantGlobals { Challenge=challenge,Projection=projection,View=()=>view,PlayerKnown=()=>1,Capacity=()=>100,
   LocalOwner=()=>7,MetadataMode=()=>1,AttachParent=()=>88,OwnColor=()=>ownColor,NormalColor=()=>7,NoticeColor=()=>1,TextColor=()=>textColor };
  var label=new GumpCreateNode { Serial=77,BaseWidth=1,BaseHeight=1 };float attachX=0,attachY=0;
  var hooks=new NativeMetaParticipantHooks {
   Raw=_=>raw,SetKind=(_,_)=>{ },PaintOwner=(_,_)=>{
    view=new(renderer,new(0,0,320,240),800,600);
    BinaryPrimitives.WriteSingleLittleEndian(record.Span[0x9c..],5);BinaryPrimitives.WriteSingleLittleEndian(record.Span[0xa0..],3);
   },Gump=_=>label,Push=_=>{ownColor=22;textColor=33;},ReplaceText=(_,_,_)=>{ },ParseName=(_,_)=>{ },
   Fit=(_,_,_)=>{label.BaseWidth=30;label.BaseHeight=10;},Scroll=(_,_)=>{ },
   Attach=(_,x,y,_,_)=>{attachX=x;attachY=y;},
  };
  NativeMetaParticipant.Update(2,5,globals,hooks);
  byte[] expectedRaw=new byte[50];NativeMetaProjection.ProjectObject(expectedRaw,projection,view,0,5,3,0,false);
  Assert.Equal(expectedRaw[8..10],raw[8..10]);Assert.Equal(expectedRaw[26..30],raw[26..30]);
  Assert.Equal(new uint[] {2,0,22,0,33,0,1,1},label.TextContext);Assert.Equal(-25,attachX);Assert.Equal(-15,attachY);
 }
}
