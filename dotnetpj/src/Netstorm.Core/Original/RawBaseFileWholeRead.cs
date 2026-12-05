// 실제 File/키/할당과 선택 출력의 수명을 전체 읽기 부모에서 유지한다.
namespace Netstorm.Core.Original;

/// <summary>호출자가 반납할 할당 토큰과 최소4BYTE를 포함한 같은 실제 물리다.</summary>
public readonly record struct BaseFileWholeAllocation
{
    /// <summary>정상 소멸 뒤 반환할 원문 할당 토큰이며0도 별도 실패로 바꾸지 않는다.</summary>
    public nuint Token { get; init; }
    /// <summary>논리 파일 길이와 구별하는 현재 전체 할당이다.</summary>
    public Memory<byte> Bytes { get; init; }
    /// <summary>미작성 꼬리를 초기화하지 않고 같은 소유자와 물리를 빌린다.</summary>
    public BaseFileWholeAllocation(nuint token, Memory<byte> bytes) { Token = token; Bytes = bytes; }
}

/// <summary>원문41baa0의 선택적 출처 검사·같은 지역 File 열기·출력 할당 장치다.</summary>
public sealed class BaseFileWholeReadHooks
{
    /// <summary>checkExists가 비영일 때만 현재 이름의 정확한0/비0 출처를 조회한다.</summary>
    public Func<ReadOnlyMemory<byte>, uint>? Probe { get; set; }
    /// <summary>같은 File에(name,0,1)을 전달하며 예외이면 생성 완료 소멸자를 등록하지 않는다.</summary>
    public Action<RawBaseFileState, ReadOnlyMemory<byte>, uint, uint>? Open { get; set; }
    /// <summary>signed32(length+extra)의 최소4 요청을 받으며 반납/초기화는 caller가 소유한다.</summary>
    public Func<uint, BaseFileWholeAllocation>? Allocate { get; set; }
}

/// <summary>cpppj/src/o/RawBaseFileWholeRead.cpp/.h의 현재값/모듈러 폭과 성공 ctor의 정상·예외 수명이다.</summary>
public static class RawBaseFileWholeRead
{
    /// <summary>도달한 하위만 요구하고 미선택 존재 검사·출력을 먼저 검사하지 않는다.</summary>
    private static T Need<T>(T? callback) where T : Delegate => callback ?? throw new InvalidOperationException("BaseFile 전체읽기의 선택된 장치 미연결");

    /// <summary>처음 key 두 필드만0으로 만들고 성공 open 뒤 길이→할당→읽기→선택 출력→소멸 순서로 실행한다.</summary>
    public static nuint ReadWholeBaseFile(RawBaseFileState state, ReadOnlyMemory<byte> name, uint checkExists,
        IntBox? lengthOut, int extra, RawBaseFileIOHooks io, BaseFileWholeReadHooks hooks, Memory<byte> scratch = default)
    {
        if (checkExists != 0 && Need(hooks.Probe)(name) == 0) return 0;
        state.Key = 0; state.KeyLength = 0; Need(hooks.Open)(state, name, 0, 1);
        if (state.File == 0) { RawBaseFileIO.DestructBaseFile(state, io); return 0; }
        nuint result;
        try
        {
            int length = RawBaseFileIO.BaseFileLength(state, io);
            uint sum = unchecked((uint)length + (uint)extra), requested = unchecked((int)sum) < 4 ? 4u : sum;
            BaseFileWholeAllocation allocation = Need(hooks.Allocate)(requested); uint readSize = unchecked((uint)length);
            if ((uint)allocation.Bytes.Length < requested || readSize > (uint)allocation.Bytes.Length)
                throw new ArgumentOutOfRangeException(nameof(hooks), "BaseFile 전체읽기의 원문 요청/할당 물리 범위");
            RawBaseFileIO.ReadBaseFile(state, allocation.Bytes[..checked((int)readSize)], -1, io, scratch);
            if (lengthOut is not null) lengthOut.Value = length;
            result = allocation.Token;
        }
        catch { RawBaseFileIO.DestructBaseFile(state, io); throw; }
        // 정상 소멸의 예외에는 두 번째 소멸을 실행하지 않는다.
        RawBaseFileIO.DestructBaseFile(state, io); return result;
    }
}
