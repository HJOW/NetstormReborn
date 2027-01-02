using System.Buffers.Binary;
using Netstorm.Client.Gump;

// 원격 구역 하나의 통계·설명·번호 이름표를 원본 순서로 작성한다.
namespace Netstorm.Client;

/// <summary>메타 구역의 현재 번역과 실제 이름표 장치다.</summary>
public sealed class NativeMetaSceneLabelsHooks
{
    /// <summary>이름표의 실제 생성·분리·부착 장치다.</summary>
    public required NativeMetaSceneLabelHooks Label { get; init; }
    /// <summary>현재 표시 언어의 서식을 읽는다.</summary>
    public Func<string, string>? Translate { get; init; }
    /// <summary>명시된 문자 문맥으로 내용을 추가한다.</summary>
    public Action<uint, string, uint[], int>? AppendText { get; init; }
}

/// <summary>0047dd60의 보이는 구역에 세 이름표를 작성한다.</summary>
public static class NativeMetaSceneLabels
{
    /// <summary>선택된 실제 하위 장치만 요구한다.</summary>
    private static T Need<T>(T? callback) where T : Delegate => callback ?? throw new InvalidOperationException("메타 구역 이름표의 실제 문자 장치 미연결");
    /// <summary>현재 구역의 비정렬 DWORD를 읽는다.</summary>
    private static uint Read(Memory<byte> record, int offset) => BinaryPrimitives.ReadUInt32LittleEndian(record.Span.Slice(offset, 4));
    /// <summary>현재 구역 설명에 물리적으로 NUL 종단이 있는지 확인한다.</summary>
    private static ReadOnlyMemory<byte> Description(Memory<byte> record)
    {
        Memory<byte> text = record[0x5c..];
        if (text.Span.IndexOf((byte)0) < 0) throw new ArgumentOutOfRangeException(nameof(record), "메타 구역 설명의 실제 NUL 없음");
        return text;
    }

    /// <summary>통계·설명·번호의 현재 기록과 팔레트 문맥을 순서대로 붙인다.</summary>
    public static void Apply(Memory<byte> record, uint sid, uint white, uint green, uint black, Func<uint> parent, NativeMetaSceneLabelsHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(hooks);
        uint[] textContext = [2, 6, white, 0, 0, black, 1, 1], numberContext = [2, 0, green, 0, 0, black, 1, 1];
        uint statistics = NativeMetaSceneLabel.Select(Read(record, 0x50), "tg[0] != NULL", 0x6bf, hooks.Label);
        int players = unchecked((int)Read(record, 4));
        if (players > 0)
        {
            string pattern = Need(hooks.Translate)("Players:%d  Avg Level:%d");
            string value = MessageTextFormat.TwoIntegers(pattern, unchecked((int)Read(record, 4)), unchecked((int)Read(record, 8)));
            Need(hooks.AppendText)(statistics, value, textContext, -1);
        }
        NativeMetaSceneLabel.Attach(statistics, sid, false, parent, hooks.Label);
        uint description = NativeMetaSceneLabel.Select(Read(record, 0x58), "tg[2] != NULL", 0x6dd, hooks.Label);
        string descriptionPattern = Need(hooks.Translate)("%s");
        string descriptionValue = MessageTextFormat.Warning(descriptionPattern, Description(record));
        Need(hooks.AppendText)(description, descriptionValue, textContext, -1);
        NativeMetaSceneLabel.Attach(description, sid, false, parent, hooks.Label);
        uint number = NativeMetaSceneLabel.Select(Read(record, 0x54), "tg[1] != NULL", 0x713, hooks.Label);
        string numberValue = MessageTextFormat.Integer("%d", unchecked((int)Read(record, 0)));
        Need(hooks.AppendText)(number, numberValue, numberContext, -1);
        NativeMetaSceneLabel.Attach(number, sid, true, parent, hooks.Label);
    }
}
