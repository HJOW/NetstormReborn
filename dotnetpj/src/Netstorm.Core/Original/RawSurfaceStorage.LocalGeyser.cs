// 전체 SID 장부와 구별한 최근 생성 목록을 실제 Client 저장소 수명에 둔다.
namespace Netstorm.Core.Original;

/// <summary>원본00595094의 개수와00595098의 고정5DWORD 저장소다.</summary>
public sealed partial class RawSurfaceStorage
{
    /// <summary>최초 BSS0을 한 번 소유하며 prepared 대여/반납은 초기화하지 않는다.</summary>
    public RawPostPopList RecentGeysers { get; } = new() { Entries = new uint[5] };
}
