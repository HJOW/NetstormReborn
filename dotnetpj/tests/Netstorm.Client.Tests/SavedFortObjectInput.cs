using System.Buffers.Binary;
using Netstorm.Core.Original;

namespace Netstorm.Client.Tests; // 검사 입력의 요새 원시 객체를 다른 종류로 바꾸는 도구다.

/// <summary>
/// 요새 파일의 Terr 섹션에서 일반 저장 객체 하나만 다른 TYPE의 초기 상태로 바꾼 파일 바이트를 만든다.
/// </summary>
/// <remarks>
/// cpppj <c>tests/ReadyConstructionInput.h</c>의 <c>ReplaceFirstSavedObjectInput</c>에 대응한다(CPP1534의 다이스 저장 레코드 검사).
/// 파싱 보조 객체가 아니라 원시 저장 바이트를 바꾸므로 실제 적재기가 읽는 입력이 된다. 2026-12-23 DN-CP1546-2-03에서 추가했다.
/// </remarks>
internal static class SavedFortObjectInput
{
    /// <summary>타입 번호를 저장 번호로 옮기지 않고 다리 소유자를 겸하는 저장 번호의 시작이다.</summary>
    private const byte BridgeShorthandMin = 0xf6;

    /// <summary>어느 객체와도 같지 않아 청크 위치만 셀 때 쓰는 타입 번호다.</summary>
    private const int NoType = -1;

    /// <summary>원시 객체 하나의 범위와 배치 정보다.</summary>
    private readonly record struct SavedObject(int Section, int Begin, int End, int Type, int Owner, byte Version, byte Position);

    /// <summary>
    /// Terr 섹션의 첫 <paramref name="from"/> 객체(소유자 <paramref name="owner"/>)를 <paramref name="to"/>로 바꾼 파일을 돌려준다.
    /// </summary>
    /// <param name="file">원본 .fort 파일 바이트다. 바꾸지 않는다.</param>
    /// <param name="table">같은 파일을 읽을 타입 표다.</param>
    /// <param name="from">바꿀 객체의 현재 타입 번호다.</param>
    /// <param name="to">새 타입 번호다. 다리와 섬 종류는 받지 않는다.</param>
    /// <param name="owner">바꿀 객체의 소유자 번호(1~8)다.</param>
    /// <param name="removeOthers">참이면 Terr의 다른 객체를 모두 빼고 바꾼 객체 하나만 남긴다. 청크 수는 유지한다.</param>
    public static byte[] ReplaceFirst(byte[] file, RiftTypeTable table, int from, int to, int owner, bool removeOthers = false)
    {
        FortTemplate fort = FortTemplate.Parse(file, table);
        SavedObject? selected = null;
        // Terr00~19(섹션 15~34)를 저장 순서대로 훑어 첫 대상만 고른다.
        for (int section = 15; section < fort.Sections.Count && section < 35 && selected is null; section++)
        {
            selected = Find(fort, table, fort.Sections[section].Span, section, from, owner);
        }

        SavedObject target = selected ?? throw new InvalidOperationException("바꿀 저장 객체가 없습니다.");
        byte stored = 0xff;
        // 현재 타입 번호를 저장 번호로 가정하지 않고 변환표를 거꾸로 찾는다.
        for (int index = 0; index < BridgeShorthandMin; index++)
        {
            if (fort.ConvertType((byte)index) == to) { stored = (byte)index; break; }
        }

        if (stored == 0xff) throw new InvalidOperationException("새 타입의 저장 번호가 없습니다.");
        OriginalTypeRecord type = table.Types[to];
        List<byte> payload = [target.Position, stored];
        if ((type.Flags1 & TypeFlag1.SaveFrame) != 0) payload.Add(0);
        if ((type.Flags1 & TypeFlag1.SaveQA) != 0) payload.Add(0);
        if ((type.Flags1 & TypeFlag1.SaveQB) != 0) { payload.Add(0); payload.Add(0); }
        if (target.Version == 0) payload.Add(0);
        if (target.Version > 1 && (type.Flags2 & TypeFlag2.Factory) != 0) payload.Add(0);
        if (target.Version > 0 && (type.Flags2 & TypeFlag2.OwnerSavedMask) != 0) payload.Add((byte)owner);
        if ((type.Flags1 & TypeFlag1.Container) != 0) payload.Add(0);

        // 서명 2바이트 뒤의 길이 접두 섹션을 다시 이어 붙인다. 대상 섹션만 내용과 길이가 달라진다.
        using MemoryStream output = new();
        output.Write(file, 0, 2);
        int position = 2;
        // 요새 파일의 구획을 차례로 읽어 다시 써 낸다.
        for (int section = 0; section < fort.Sections.Count; section++)
        {
            int length = BinaryPrimitives.ReadUInt16LittleEndian(file.AsSpan(position));
            byte[] body = file.AsSpan(position + 2, length - 2).ToArray();
            if (removeOthers && section >= 15 && section < 35)
            {
                List<int> starts = [];
                if (body.Length > 0) _ = Find(fort, table, body, section, NoType, 0, starts);
                // 대상 객체보다 앞에서 시작한 마지막 청크가 대상 청크다.
                body = OnlyObject(body, starts.Count, section == target.Section ? payload : null,
                    section == target.Section ? starts.Count(start => start < target.Begin) - 1 : -1);
            }
            else if (section == target.Section)
                body = [.. body.AsSpan(0, target.Begin), .. payload, .. body.AsSpan(target.End)];
            Span<byte> header = stackalloc byte[2];
            BinaryPrimitives.WriteUInt16LittleEndian(header, checked((ushort)(body.Length + 2)));
            output.Write(header);
            output.Write(body);
            position += length;
        }

        output.Write(file, position, file.Length - position);
        return output.ToArray();
    }

    /// <summary>청크 개수는 그대로 두고 객체를 비운 섹션을 만든다. 지정 청크에만 객체 하나를 넣는다.</summary>
    private static byte[] OnlyObject(byte[] body, int chunks, List<byte>? payload, int chunk)
    {
        if (body.Length == 0) return body;
        List<byte> result = [body[0]];
        // 원래 청크 수만큼 빈 청크를 다시 쓴다.
        for (int index = 0; index < chunks; index++)
        {
            bool here = payload is not null && index == chunk;
            result.AddRange([99, (byte)(here ? 1 : 0), 0]);
            if (here) result.AddRange(payload!);
        }

        return [.. result];
    }

    /// <summary>섹션 하나의 청크를 저장 순서로 읽어 첫 대상 객체를 찾는다.</summary>
    private static SavedObject? Find(FortTemplate fort, RiftTypeTable table, ReadOnlySpan<byte> bytes, int section, int from, int owner,
        List<int>? chunkStarts = null)
    {
        if (bytes.Length == 0) return null;
        int position = 0;
        byte version = bytes[position++];
        // 청크 표지 99와 WORD 객체 수가 섹션 끝까지 반복된다.
        while (position < bytes.Length)
        {
            chunkStarts?.Add(position);
            if (bytes[position++] != 99) throw new InvalidDataException("청크 표지가 아닙니다.");
            int count = bytes[position] | (bytes[position + 1] << 8);
            position += 2;
            // 청크의 객체를 저장 폭대로 건너뛰며 대상인지 본다.
            for (int index = 0; index < count; index++)
            {
                int begin = position;
                byte place = bytes[position++];
                byte stored = bytes[position++];
                int type = stored >= BridgeShorthandMin ? table.BridgeType() : fort.ConvertType(stored);
                if (type == 0) { position++; continue; }
                if (type == table.IslandType()) { position++; continue; }
                OriginalTypeRecord record = table.Types[type];
                if ((record.Flags1 & TypeFlag1.SaveFrame) != 0) position++;
                if ((record.Flags1 & TypeFlag1.SaveQA) != 0) position++;
                if ((record.Flags1 & TypeFlag1.SaveQB) != 0) position += 2;
                if ((record.Flags2 & TypeFlag2.Bridge) != 0) position++;
                if (version == 0) position++;
                if (version > 1 && (record.Flags2 & TypeFlag2.Factory) != 0) position++;
                int current = version > 0 && (record.Flags2 & TypeFlag2.OwnerSavedMask) != 0 ? bytes[position++] : 1;
                if ((record.Flags1 & TypeFlag1.Container) != 0) SkipContents(fort, table, bytes, ref position, record.ContainerListFlags);
                if (type == from && current == owner) return new SavedObject(section, begin, position, type, current, version, place);
            }
        }

        return null;
    }

    /// <summary>개수 바이트로 시작하는 내용물 목록(중첩 포함)을 건너뛴다.</summary>
    private static void SkipContents(FortTemplate fort, RiftTypeTable table, ReadOnlySpan<byte> bytes, ref int position, uint containerListFlags)
    {
        // 항목마다 저장 번호, 수량, 목록 플래그, 하위 목록 순으로 읽는다.
        for (int count = bytes[position++]; count != 0; count--)
        {
            OriginalTypeRecord record = table.Types[fort.ConvertType(bytes[position++])];
            if ((record.Flags1 & TypeFlag1.SaveQA) != 0) position++;
            if ((record.Flags1 & TypeFlag1.SaveQB) != 0) position += 2;
            if (record.ContentListFlags == 0 && containerListFlags == 0) position++;
            if ((record.Flags1 & TypeFlag1.Container) != 0) SkipContents(fort, table, bytes, ref position, record.ContainerListFlags);
        }
    }
}
