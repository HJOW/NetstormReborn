using System.Buffers.Binary;

// 원본 Editor의 현재 Player 이름·기술 초기화 순서를 담는다.
namespace Netstorm.Core.Original;

/// <summary>004904b0이 도달한 현재 저장소·번역·직접 생성·후처리 장치다.</summary>
public sealed class EditorPlayersHooks
{
    /// <summary>Human Player/Player/Computer #%d의 NUL 포함 번역 바이트다.</summary>
    public Func<string, ReadOnlyMemory<byte>>? Translate { get; set; }
    /// <summary>매 조회 때 현재9×180BYTE Player 물리를 빌린다.</summary>
    public Func<Memory<byte>>? Players { get; set; }
    /// <summary>Player 번역 뒤 현재 Client handle의 쓰기 물리를 빌린다.</summary>
    public Func<Memory<byte>>? Handle { get; set; }
    /// <summary>owner의 실제 새 Player 기술 부모를 생성한다. 기존 기술 검색으로 대체하지 않는다.</summary>
    public Func<uint, Sid>? Technology { get; set; }
    /// <summary>원문 고리 예약30·NUL 포함 번역·owner-1을 받아 NUL 포함 서식 결과를 돌려준다. 예약은 절단 한도가 아니다.</summary>
    public Func<uint, ReadOnlyMemory<byte>, int, ReadOnlyMemory<byte>>? Format { get; set; }
    /// <summary>각 owner 시작과 반복 끝에서 다시 읽는 signed TYPE 개수다.</summary>
    public Func<int>? TypeCount { get; set; }
    /// <summary>현재 TYPE 참조다. 복귀 뒤 같은 Group/Theme를 읽는다.</summary>
    public Func<int, OriginalTypeRecord>? TypeAt { get; set; }
    /// <summary>parent/type/0/4/0x10/0의 직접 ContainedCreate다. 반환 SID는 부모가 사용하지 않는다.</summary>
    public Func<Sid, uint, uint, uint, uint, uint, Sid>? CreateContained { get; set; }
    /// <summary>마지막0046e980 맵 후처리다. 누락을 빈 성공으로 대체하지 않는다.</summary>
    public Action? Finish { get; set; }
}

/// <summary>cpppj/o/RawEditorPlayers의 번역·현재 레코드 캡처·직접 기술 지급과 tail을 이식한다.</summary>
public static class RawEditorPlayers
{
    /// <summary>실제로 선택된 외부 경계에서만 설치를 요구한다.</summary>
    private static T Need<T>(T? effect) where T : class => effect ?? throw new InvalidOperationException("Editor Player의 실제 경계 미연결");

    /// <summary>원본 문자열처럼 BYTE를 먼저 쓰고 NUL을 확인한다. 물리 끝 실패에서 앞선 쓰기를 보존한다.</summary>
    private static void Copy(Memory<byte> target, ReadOnlyMemory<byte> source)
    {
        // NUL까지 실제 남은 물리 범위만 순회하며 뒤 바이트를 지우지 않는다.
        for (int index = 0; ; index++)
        {
            if (index >= source.Length || index >= target.Length) throw new ArgumentOutOfRangeException(nameof(source), "Editor Player 이름 NUL/쓰기 물리 범위");
            byte value = source.Span[index]; target.Span[index] = value; if (value == 0) return;
        }
    }

    /// <summary>같은 현재 물리의 비정렬 DWORD만 little endian으로 읽는다.</summary>
    private static uint Read(Memory<byte> bytes, int offset) => BinaryPrimitives.ReadUInt32LittleEndian(bytes.Span.Slice(offset, 4));
    /// <summary>다른 필드를 건드리지 않고 지정 DWORD 네 BYTE만 쓴다.</summary>
    private static void Put(Memory<byte> bytes, int offset, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(bytes.Span.Slice(offset, 4), value);

    /// <summary>Human/handle 뒤 owner2~8을 초기화하고 group10/theme5 외 모든 TYPE을 직접 생성한 다음 맵을 정리한다.</summary>
    public static void Initialize(EditorPlayersHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(hooks);
        ReadOnlyMemory<byte> human = Need(hooks.Translate)("Human Player"); Copy(Need(hooks.Players)()[0xc0..], human);
        ReadOnlyMemory<byte> player = Need(hooks.Translate)("Player"); Copy(Need(hooks.Handle)(), player);
        // owner1은 이름만 바꾼다. 각 새 기술 부모와 그 뒤 조회한 레코드는 해당 owner 반복 동안 유지한다.
        for (uint owner = 2; owner <= 8; owner++)
        {
            Sid parent = Need(hooks.Technology)(owner);
            Memory<byte> record = Need(hooks.Players)()[checked((int)owner * 180)..]; Put(record, 0x2c, owner);
            ReadOnlyMemory<byte> computer = Need(hooks.Translate)("Computer #%d");
            ReadOnlyMemory<byte> name = Need(hooks.Format)(30, computer, (int)owner - 1); Copy(record[0xc..], name);
            Put(record, 0x50, (Read(record, 0x50) & 0xfffffeffu) | 3u);
            // TYPE0도 포함하며 각 조건에서 현재 signed 개수와 getter가 돌려준 현재 필드를 다시 읽는다.
            for (int type = 0; type < Need(hooks.TypeCount)(); type++)
            {
                OriginalTypeRecord kind = Need(hooks.TypeAt)(type); if (kind.Group == 10 || kind.Theme == 5) continue;
                _ = Need(hooks.CreateContained)(parent, (uint)type, 0, 4, 0x10, 0);
            }
        }
        Need(hooks.Finish)();
    }
}
