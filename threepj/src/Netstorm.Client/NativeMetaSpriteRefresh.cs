using System.Buffers.Binary;
using Netstorm.Client.Display;

// 메타 섬과 일반 Sprite의 실제 dirty 및 Form 갱신 순서를 공유한다.
namespace Netstorm.Client;

/// <summary>현재 Client의 TYPE·진단·권한 조회다.</summary>
public sealed class NativeMetaSpriteRefreshGlobals
{
    /// <summary>실제 장기 참가자·전투 TYPE 소유자다.</summary>
    public required ClientChallengeGlobals Challenge { get; init; }
    /// <summary>현재 제외 TYPE이다.</summary>
    public required Func<uint> ExcludedType { get; init; }
    /// <summary>현재 Process TYPE 끝이다.</summary>
    public required Func<uint> ProcessTypeEnd { get; init; }
    /// <summary>현재 검사 상태다.</summary>
    public required Func<bool> Checking { get; init; }
    /// <summary>현재 메타 모드다.</summary>
    public required Func<bool> Metamap { get; init; }
    /// <summary>현재 파괴 권한이다.</summary>
    public required Func<bool> Boss { get; init; }
}

/// <summary>도달한 실제 화면 및 객체 효과다.</summary>
public sealed class NativeMetaSpriteRefreshHooks
{
    /// <summary>현재 객체의 실제 기본 표시 영역이다.</summary>
    public Func<ReadOnlySpan<byte>, ScreenRect>? Bounds { get; init; }
    /// <summary>계산된 실제 화면 갱신 영역이다.</summary>
    public Action<ScreenRect>? Dirty { get; init; }
    /// <summary>현재 실제 Form 바이트다.</summary>
    public Func<uint, ReadOnlyMemory<byte>>? Raw { get; init; }
    /// <summary>등록 ID의 현재 Gump 다시 그리기다.</summary>
    public Action<uint>? RedrawGump { get; init; }
    /// <summary>원본 복귀형 진단이다.</summary>
    public Action<string, string, uint>? Assertion { get; init; }
}

/// <summary>004787c0/004791b0의 메타·일반 Sprite 갱신이다.</summary>
public static class NativeMetaSpriteRefresh
{
    /// <summary>선택된 하위 장치만 실제 호출 위치에서 요구한다.</summary>
    private static T Need<T>(T? value) where T : Delegate => value ?? throw new InvalidOperationException("메타 섬 표시 갱신의 선택된 실제 장치 미연결");
    /// <summary>원문 비정렬 BYTE·WORD·DWORD를 읽는다.</summary>
    private static uint Read(ReadOnlySpan<byte> value,int offset,int width=4) => width switch
    {
        1 => value[offset], 2 => BinaryPrimitives.ReadUInt16LittleEndian(value.Slice(offset,2)),
        4 => BinaryPrimitives.ReadUInt32LittleEndian(value.Slice(offset,4)), _ => throw new ArgumentOutOfRangeException(nameof(width)),
    };
    /// <summary>원문 곱의 하위 DWORD를 부호 있는 값으로 사용한다.</summary>
    private static int Product(int value,uint scale) => unchecked((int)((uint)value * scale));
    /// <summary>현재 객체의 배율이며 0만 원본 1배로 대체한다.</summary>
    private static uint Scale(ReadOnlySpan<byte> value)
    {
        uint result = unchecked(((Read(value,0x1a)&0x3fff)<<16)+Read(value,8,2)); return result==0?0x10000u:result;
    }
    /// <summary>현재 Gump Form에서 다음을 선저장한 뒤 선택된 등록 ID를 갱신한다.</summary>
    private static void Forms(ReadOnlySpan<byte> obj,NativeMetaSpriteRefreshGlobals g,NativeMetaSpriteRefreshHooks h,bool allowDestroy)
    {
        if(g.Checking() && !g.Metamap() && (Read(obj,0x0b,1)&2)!=0 && !g.Boss() && !allowDestroy)
            Need(h.Assertion)("inMetamapMode || !cont.isDead() || boss || yesIKnowThatIShouldntLookInsideMyselfDuringADestroy","\\Ns\\O\\Squidfinder.cpp",0x158);
        uint current=Read(obj,6,2);var visited=new HashSet<uint>();
        // 효과 전의 다음 Form을 보존하며 손상된 순환만 거부한다.
        while(current!=0)
        {
            if(!visited.Add(current))throw new InvalidOperationException("메타 섬 표시 갱신의 Form finder 순환");
            ReadOnlyMemory<byte> raw=Need(h.Raw)(current);uint next=Read(raw.Span,4,2),type=Read(raw.Span,10,1);
            if(type<70 && type!=g.ExcludedType() && !(type>9 && (int)type<unchecked((int)g.ProcessTypeEnd())))
                Need(h.RedrawGump)(Read(raw.Span,0x12));
            current=next;
        }
    }
    /// <summary>메타 전투와 참가자 섬의 큰 배율 보정 뒤 영역과 Gump를 갱신한다.</summary>
    public static void Meta(ReadOnlySpan<byte> obj,NativeMetaSpriteRefreshGlobals g,NativeMetaSpriteRefreshHooks h)
    {
        ScreenRect r=Need(h.Bounds)(obj);uint scale=Scale(obj),type=Read(obj,10,1);
        if(type==g.Challenge.BattleType)
        {
            int width=unchecked(r.Right-r.Left),height=unchecked(r.Bottom-r.Top),x=unchecked(r.Right+r.Left)/2,y=unchecked(r.Top+r.Bottom)/2;
            if(unchecked((int)scale)>0x10000) { int halfW=Product(width,scale)/0x20000,halfH=Product(height,scale)/0x20000;r=new(unchecked(x-halfW),unchecked(y-halfH),unchecked(x+halfW),unchecked(y+halfH)); }
        }
        else if(type==g.Challenge.ParticipantType && unchecked((int)scale)>0x10000)
            r=new(unchecked(r.Right-Product(unchecked(r.Right-r.Left),scale)/0x10000),unchecked(r.Bottom-Product(unchecked(r.Bottom-r.Top),scale)/0x10000),r.Right,r.Bottom);
        Need(h.Dirty)(r);Forms(obj,g,h,false);
    }
    /// <summary>일반 Sprite의 큰 배율 영역과 현재 BYTE35를 갱신한다.</summary>
    public static void Sprite(Span<byte> obj,NativeMetaSpriteRefreshGlobals g,NativeMetaSpriteRefreshHooks h)
    {
        if(obj.Length!=50)throw new ArgumentException("Sprite 표시 갱신의 현재50BYTE 계약 오류",nameof(obj));
        ScreenRect r=Need(h.Bounds)(obj);uint scale=Scale(obj);int x=unchecked(r.Right+r.Left)/2,y=unchecked(r.Top+r.Bottom)/2;
        if(unchecked((int)scale)>0x10000) { int halfW=Product(unchecked(r.Right-r.Left),scale)/0x20000,halfH=Product(unchecked(r.Bottom-r.Top),scale)/0x20000;r=new(unchecked(x-halfW),unchecked(y-halfH),unchecked(x+halfW),unchecked(y+halfH)); }
        Need(h.Dirty)(r);obj[0x23]=0x14;Forms(obj,g,h,true);
    }
}
