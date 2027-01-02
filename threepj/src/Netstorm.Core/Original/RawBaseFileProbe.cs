using Netstorm.Assets;

// 읽기와 구별하는 존재 조회의 출처 순서와 검색 수명을 보존한다.
namespace Netstorm.Core.Original;

/// <summary>원문 파일 정책의 실제 다섯 조회 위치다.</summary>
public enum BaseFileReadSite : uint
{
    /// <summary>상대 fallback 없이 입력 장치를 직접 연다.</summary>
    DirectDisk = 0,
    /// <summary>기본 루트의 디스크다.</summary>
    PrimaryDisk = 1,
    /// <summary>기본 등록 TAFF 이름 목록이다.</summary>
    PrimaryArchive = 2,
    /// <summary>보조 루트의 디스크다.</summary>
    SecondaryDisk = 3,
    /// <summary>보조 등록 TAFF 이름 목록이다.</summary>
    SecondaryArchive = 4,
}

/// <summary>RawBaseFileReadPolicy.cpp의 ProbeBaseFileByPolicy 전체이며 값형 Read 부모는 포함하지 않는다.</summary>
public static class RawBaseFileProbe
{
    /// <summary>원문41ab10의 첫 성공 출처 순서다.</summary>
    private static readonly BaseFileReadSite[] Sites = [BaseFileReadSite.PrimaryArchive, BaseFileReadSite.PrimaryDisk, BaseFileReadSite.SecondaryDisk, BaseFileReadSite.SecondaryArchive];
    /// <summary>첫 NUL 앞의 현재 같은 입력을 빌린다.</summary>
    private static ReadOnlyMemory<byte> Text(ReadOnlyMemory<byte> value) { int end = value.Span.IndexOf((byte)0); return end < 0 ? value : value[..end]; }
    /// <summary>독립 값형 호출의 colon/원래 backslash·변환된 UNC 판정이다.</summary>
    private static bool LiteralDevice(ReadOnlySpan<byte> name) => name.IndexOf((byte)':') >= 0
        || (name.IndexOf((byte)'\\') >= 0 && name.Length >= 2 && (name[0] == (byte)'\\' || name[0] == (byte)'/') && (name[1] == (byte)'\\' || name[1] == (byte)'/'));
    /// <summary>직접 장치는5/0, 상대는2→1→3→4이며 실제 FileSpec은 최종 조회/예외까지 살아 있다.</summary>
    public static uint ProbeBaseFileByPolicy(ReadOnlyMemory<byte> name, Func<BaseFileReadSite, ReadOnlyMemory<byte>, bool> lookup,
        RawFileName? formatter = null, FileSpecQueryHooks? search = null)
    {
        ArgumentNullException.ThrowIfNull(lookup); name = Text(name);
        using FileSpecQuery? spec = formatter is null ? null : new(name, search);
        bool device = formatter is null ? LiteralDevice(name.Span) : !formatter.Device(spec!.Text).IsEmpty;
        device |= PortablePath.IsNativeAbsolute(name.Span);
        if (device) return lookup(BaseFileReadSite.DirectDisk, name) ? 5u : 0u;
        // 첫 성공 뒤의 디스크/TAFF는 조회하거나 고리를 작성하지 않는다.
        foreach (BaseFileReadSite site in Sites) if (lookup(site, name)) return (uint)site;
        return 0;
    }
}
