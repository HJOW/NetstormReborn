using System.Buffers.Binary;

// 기존 Editor 최종 공개 직전의 현재 State 공통 확정을 값으로만 판정한다.
namespace Netstorm.Client;

// 원문 CommitExistingEditorInstall의 State 확정 계약을 실제 Game 부모가 공유한다. 2026-12-02 H-1f1c2에서 추가됐다.
public static class ExistingEditorCommitState
{
    /// <summary>원문 편집1/2 또는 명시 일반 Fort6 상태인지 판정한다.</summary>
    /// <param name="current">현재 첫DWORD다.</param>
    /// <param name="ordinary">일반 Fort6 허용 모드다.</param>
    public static bool IsExistingFortEntry(uint current, bool ordinary) => current is 1 or 2 || (ordinary && current == 6);

    /// <summary>준비 때 보관한 전체144BYTE 요청과 현재 다섯 블록이 같은지 확인한다.</summary>
    /// <param name="request">준비 직전 전체144BYTE 요청이다.</param>
    /// <param name="previousPhase">같은 시점의 이전 phase144BYTE다.</param>
    /// <param name="current">현재144BYTE다.</param>
    /// <param name="immediate">즉시144BYTE다.</param>
    /// <param name="next">다음144BYTE다.</param>
    /// <param name="phase">현재 phase144BYTE다.</param>
    /// <param name="old">현재 old144BYTE다.</param>
    /// <remarks>원문 004b743b의 State 확정 계약과 같은 순서로 판정한다. 편집 분기(요청6)는 일반 복귀 다음0을, 나머지는 편집 다음4를 요구한다. 2026-12-02 H-1f1c2에서 추가됐다.</remarks>
    public static void Confirm(ReadOnlyMemory<byte> request, ReadOnlyMemory<byte> previousPhase, ReadOnlyMemory<byte> current, ReadOnlyMemory<byte> immediate, ReadOnlyMemory<byte> next, ReadOnlyMemory<byte> phase, ReadOnlyMemory<byte> old)
    {
        if (request.Length != 144 || previousPhase.Length != 144 || current.Length != 144 || immediate.Length != 144 || next.Length != 144 || phase.Length != 144 || old.Length != 144)
            throw new ArgumentException("기존 Editor State 확정144BYTE 물리 부족", nameof(request));
        uint entry = BinaryPrimitives.ReadUInt32LittleEndian(request.Span);
        if (BinaryPrimitives.ReadUInt32LittleEndian(current.Span) != 0) throw new InvalidOperationException("기존 Editor 확정 뒤 현재0 미달성");
        if (BinaryPrimitives.ReadUInt32LittleEndian(immediate.Span) != 0) throw new InvalidOperationException("기존 Editor 확정 뒤 즉시0 미달성");
        if (BinaryPrimitives.ReadUInt32LittleEndian(next.Span) != (entry == 6 ? 0u : 4u)) throw new InvalidOperationException("기존 Editor 확정 뒤 다음4·일반 복귀 다음0 미달성");
        if (!phase.Span.SequenceEqual(request.Span)) throw new InvalidOperationException("기존 Editor 확정 뒤 phase 불일치");
        if (!old.Span.SequenceEqual(previousPhase.Span)) throw new InvalidOperationException("기존 Editor 확정 뒤 old 불일치");
        if (!current.Span[4..].SequenceEqual(request.Span[4..])) throw new InvalidOperationException("기존 Editor 확정 뒤 현재 나머지 불일치");
    }
}
