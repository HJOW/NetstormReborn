using System.Text;
using Netstorm.Assets;
using Netstorm.Core.Original;

// 실제 같은 VFS/FILE/키로 전체 읽기를 수행하고 소유 할당과 논리 길이를 구별한다.
namespace Netstorm.Client.Host;

/// <summary>없음은 null이며 존재하는 빈 파일도 최소4BYTE Storage와 Length0을 가진다.</summary>
public sealed record DataManagerFileAllocation
{
    /// <summary>DataManager의 정상/예외 반납까지 같은 parser가 빌리는 실제 전체 물리다.</summary>
    public byte[] Storage { get; init; } = [];
    /// <summary>원문41baa0이 별도로 출력한 signed 논리 길이다.</summary>
    public int Length { get; init; }
}

/// <summary>cpppj/src/client/DataManagerFileRead.cpp/.h의 raw 요청·실제 파일·명시 Native hook 부모다.</summary>
public static class DataManagerFileRead
{
    /// <summary>실제 호스트 이름을 손실 없이 UTF-8 NUL BYTE로 전달한다.</summary>
    private static readonly Encoding Utf8 = new UTF8Encoding(false, true);
    /// <summary>0044d980의 초기 길이0/check1/extra0을 같은41baa0에 전달한다.</summary>
    public static nuint ReadBytes(RawBaseFileState state, ReadOnlyMemory<byte> name, IntBox length,
        RawBaseFileIOHooks io, BaseFileWholeReadHooks whole, Memory<byte> scratch = default)
    {
        length.Value = 0; return RawBaseFileWholeRead.ReadWholeBaseFile(state, name, 1, length, 0, io, whole, scratch);
    }
    /// <summary>매 호출의 새 FILE/키를 반납한 뒤 할당만 넘기며 부분 I/O·선택된 열기 실패를 미발견으로 바꾸지 않는다.</summary>
    public static DataManagerFileAllocation? ReadImage(GameFileSystem files, string name, Func<IRawBaseFileReadDevice> devices)
    {
        using IRawBaseFileReadDevice reader = devices() ?? throw new InvalidOperationException("DataManager 실제 파일 소유자 미연결");
        byte[] storage = []; var length = new IntBox();
        var whole = new BaseFileWholeReadHooks
        {
            Probe = physical => RawBaseFileProbeEnvironment.Probe(files, physical, reader.IO),
            Open = (state, physical, mode, create) => RawBaseFileEnvironment.OpenByPolicy(files, state, physical, mode, create, reader.IO),
            // 호스트의 새 배열 padding0은 원문의 미정 BYTE 관찰값으로 주장하지 않는다.
            Allocate = size => { storage = new byte[checked((int)size)]; return new(1, storage); },
        };
        int nul = name.IndexOf('\0'); if (nul >= 0) name = name[..nul];
        nuint token = ReadBytes(reader.State, Utf8.GetBytes(name + '\0'), length, reader.IO, whole, new byte[4096]);
        if (!reader.ReadComplete) throw new IOException("DataManager 전체읽기의 실제 부분 I/O");
        return token == 0 ? null : new() { Storage = storage, Length = length.Value };
    }
    /// <summary>나머지 권한/서명/현재 슬롯을 보존하고 명시 Native caller의 소유 블록 읽기만 우선 설치한다.</summary>
    public static TemplateFileLoadHooks Bind(TemplateFileLoadHooks hooks, GameFileSystem files, Func<IRawBaseFileReadDevice> devices)
        => hooks with { ReadWhole = name => ReadImage(files, name, devices) };
}
