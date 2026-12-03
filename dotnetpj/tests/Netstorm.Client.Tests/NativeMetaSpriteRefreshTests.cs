using System.Buffers.Binary;
using Netstorm.Client;
using Netstorm.Client.Display;
using Netstorm.Tests;

// 실제 cpppj 메타·일반 Sprite 갱신의 관측을 비교한다.
namespace Netstorm.Client.Tests;

/// <summary>현재 dirty 및 종속 Gump 갱신 검사다.</summary>
public sealed class NativeMetaSpriteRefreshTests
{
 /// <summary>원본 1920개 독립 입력의 전체 객체와 선택된 효과 순서를 비교한다.</summary>
 [Fact]
 public void MatchesCppRefreshObservations()
 {
 string[][] rows=X86Fixture.ReadFile("native-meta-sprite-refresh-cpp.tsv");Assert.Equal(1920,rows.Length);
 // 각 독립 입력마다 실제 객체·Form과 전역을 다시 준비한다.
 for(int i=0;i<rows.Length;i++){
 int mode=i%2,typeIndex=(i/2)%3,scaleIndex=(i/6)%5,rectIndex=(i/30)%4;
 bool checking=(i/120)%2!=0,dead=(i/240)%2!=0,metamap=(i/480)%2!=0,boss=(i/960)%2!=0;
 uint[] scales=[0,0x10000,0x20000,0x17fff,0x3fffffff];byte[] types=[109,108,70];
 ScreenRect[] rects=[new(10,20,100,80),new(-20,-5,20,11),new(2147483600,20,2147483640,80),new(-2147483640,-100,2147483600,100)];
 byte[] obj=new byte[50];Array.Fill(obj,(byte)0xa5);obj[10]=types[typeIndex];obj[11]=dead?(byte)2:(byte)0;
 BinaryPrimitives.WriteUInt16LittleEndian(obj.AsSpan(6),2);BinaryPrimitives.WriteUInt16LittleEndian(obj.AsSpan(8),(ushort)scales[scaleIndex]);BinaryPrimitives.WriteUInt32LittleEndian(obj.AsSpan(26),scales[scaleIndex]>>16);
 byte[][] forms=Enumerable.Range(0,6).Select(_=>new byte[50]).ToArray();
 // 다음 링크와 선택된 타입·Gump ID를 각각 기록한다.
 for(int id=2;id<=5;id++){BinaryPrimitives.WriteUInt16LittleEndian(forms[id].AsSpan(4),(ushort)(id==5?0:id+1));forms[id][10]=new byte[]{2,52,75,9}[id-2];BinaryPrimitives.WriteUInt32LittleEndian(forms[id].AsSpan(18),(uint)(id==2?11:id==5?33:id));}
 var challenge=new ClientChallengeGlobals();uint excluded=(i/15)%2!=0?2u:7u;
 var globals=new NativeMetaSpriteRefreshGlobals{Challenge=challenge,ExcludedType=()=>excluded,ProcessTypeEnd=()=>70,Checking=()=>checking,Metamap=()=>metamap,Boss=()=>boss};
 var events=new List<string>();var hooks=new NativeMetaSpriteRefreshHooks{
 Bounds=_=>{events.Add("B");return rects[rectIndex];},Dirty=r=>events.Add($"D{r.Left},{r.Top},{r.Right},{r.Bottom}"),
 Raw=id=>{events.Add("R"+id);return forms[id];},RedrawGump=id=>events.Add("G"+id),Assertion=(_,_,line)=>events.Add("!"+line),
 };
 if(mode!=0)NativeMetaSpriteRefresh.Sprite(obj,globals,hooks);else NativeMetaSpriteRefresh.Meta(obj,globals,hooks);
 Assert.Equal("R"+i,rows[i][0]);Assert.Equal(rows[i][1],Convert.ToHexStringLower(obj));Assert.Equal(rows[i][2],string.Join(';',events));
 }
 }

 /// <summary>원본 10.78 x86의 일반 Sprite 표시 78행과 콜백 중 현재 값 변경을 비교한다.</summary>
 [Fact]
 public void MatchesOriginalSpriteDisplayObservations()
 {
  string[][] rows=X86Fixture.ReadFile("sprite-refresh-x86.tsv");int count=0;
  // 각 원본 표시 입력은 같은 크기의 독립 객체·Form에서 시작한다.
  foreach(string[] row in rows.Where(value=>value[0]=="D"))
  {
   var rect=new ScreenRect(int.Parse(row[1]),int.Parse(row[2]),int.Parse(row[3]),int.Parse(row[4]));
   uint excluded=X86Fixture.UInt(row[9]),end=X86Fixture.UInt(row[10]);int mutate=int.Parse(row[8]);bool first=true;
   byte[] obj=new byte[50];BinaryPrimitives.WriteUInt32LittleEndian(obj,0x50cc08);obj[10]=161;obj[11]=3;
   BinaryPrimitives.WriteUInt32LittleEndian(obj.AsSpan(26),X86Fixture.UInt(row[5]));BinaryPrimitives.WriteUInt16LittleEndian(obj.AsSpan(8),(ushort)X86Fixture.UInt(row[6]));
   obj[35]=0x77;BinaryPrimitives.WriteUInt32LittleEndian(obj.AsSpan(36),X86Fixture.UInt(row[11]));BinaryPrimitives.WriteUInt16LittleEndian(obj.AsSpan(6),(ushort)(X86Fixture.UInt(row[7])!=0?60:0));
   byte[][] forms=Enumerable.Range(0,8).Select(_=>new byte[50]).ToArray();byte[] kinds=[2,3,6,9,10,46,69,70],states=[0,1,2,8,3,255,4,0];
   // 원본 입력 순서의 Form 링크·TYPE·Gump ID와 상태를 보존한다.
   for(int j=0;j<forms.Length;j++){forms[j][10]=kinds[j];forms[j][11]=states[j];BinaryPrimitives.WriteUInt16LittleEndian(forms[j].AsSpan(4),(ushort)(j<7?61+j:0));BinaryPrimitives.WriteUInt32LittleEndian(forms[j].AsSpan(18),(uint)(1060+j));}
   var events=new List<string>();var globals=new NativeMetaSpriteRefreshGlobals { Challenge=new(),ExcludedType=()=>excluded,ProcessTypeEnd=()=>end,Checking=()=>true,Metamap=()=>false,Boss=()=>false };
   var hooks=new NativeMetaSpriteRefreshHooks {
    Bounds=_=>{events.Add("B");if(mutate==1)BinaryPrimitives.WriteUInt32LittleEndian(obj.AsSpan(26),2);return rect;},
    Dirty=r=>{events.Add($"D:{r.Left}:{r.Top}:{r.Right}:{r.Bottom}");if(mutate==2){obj[35]=0x89;BinaryPrimitives.WriteUInt16LittleEndian(obj.AsSpan(6),61);}},
    Raw=sid=>forms[checked((int)sid-60)],
    RedrawGump=id=>{events.Add("Q:"+id);if(id%2!=0)return;events.Add("G:"+id+":0");if(first&&mutate==3){BinaryPrimitives.WriteUInt16LittleEndian(forms[0].AsSpan(4),0);forms[1][10]=69;}if(first&&mutate==4){excluded=3;end=70;}first=false;},
    Assertion=(_,_,line)=>events.Add("A:"+line),
   };
   NativeMetaSpriteRefresh.Sprite(obj,globals,hooks);
   Assert.Equal("0",row[14]);Assert.Equal(X86Fixture.UInt(row[15]),obj[35]);Assert.Equal(X86Fixture.UInt(row[16]),BinaryPrimitives.ReadUInt32LittleEndian(obj.AsSpan(36)));
   Assert.Equal(row[18],events.Count==0?"-":string.Join(';',events));count++;
  }
  Assert.Equal(78,count);
 }
}
