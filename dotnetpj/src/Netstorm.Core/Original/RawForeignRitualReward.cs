// 비로컬 의식 보상의 SP 계산과 Core 기술 비트 기록을 원문 형식으로 실행한다.
namespace Netstorm.Core.Original; // 비로컬 의식 보상 공통 규칙.

/// <summary>비로컬 의식 보상 원문 계산과 Core 기록을 옮긴 공통 규칙이다.</summary>
/// <remarks>근거: cpppj/src/o/RawForeignRitualReward.cpp/.h. 2026-12-17 2.220에서 R4-4 남음 2b Dais 비로컬 SP/타입 종단용으로 포트했다.</remarks>
public static class RawForeignRitualReward
{
    /// <summary>원문이 더하는 비로컬 희생 SP다.</summary>
    private const double SpReward = 5000.0;

    /// <summary>원문 float/double의 signed64 변환 경계다.</summary>
    private const double Signed64Limit = 9223372036854775808.0;

    /// <summary>원문 경계가 없으면 먼저 부분 효과를 남기지 않고 명시 실패한다.</summary>
    /// <typeparam name="T">필수 콜백 종류다.</typeparam>
    /// <param name="callback">호출자가 공급한 실제 장치다.</param>
    /// <param name="name">실패 문구에 남길 장치 이름이다.</param>
    /// <returns>검증된 실제 장치다.</returns>
    private static T Need<T>(T? callback, string name) where T : Delegate =>
        callback ?? throw new InvalidOperationException("비로컬 의식 보상의 실제 장치 미연결: " + name);

    /// <summary>원문 _ftol처럼 signed64로 자른 뒤 아래 32비트를 취하고 범위 밖은 0으로 둔다.</summary>
    /// <param name="value">변환할 double 값이다.</param>
    /// <returns>원문 EAX 결과다.</returns>
    private static int Integer(double value)
    {
        // 비유한 값이나 signed64 범위 밖은 원문처럼 0을 남긴다.
        if (!double.IsFinite(value) || value >= Signed64Limit || value < -Signed64Limit) return 0;
        return unchecked((int)(long)value);
    }

    /// <summary>현재 getter의 SP에 5000을 더한 뒤 배정 가능한 signed32 값으로 실제 setter에 넘긴다.</summary>
    /// <param name="owner">보상받을 실제 owner 번호다.</param>
    /// <param name="balance">copied하지 않는 현재 SP getter다.</param>
    /// <param name="set">signed owner/amount를 받는 현재 SP setter다.</param>
    /// <remarks>근거: cpppj/src/o/RawForeignRitualReward.cpp GrantForeignRitualSp. 2026-12-17 2.220에서 포트했다.</remarks>
    public static void GrantForeignRitualSp(uint owner, Func<uint, float> balance, Action<int, int> set)
    {
        double value = (double)Need(balance, nameof(balance))(owner) + SpReward;
        Need(set, nameof(set))(unchecked((int)owner), Integer(value));
    }

    /// <summary>TYPE의 현재 기술 비트를 다른 owner Core 기록에 켜고 -1이면 바꾸지 않는다.</summary>
    /// <param name="records">현재 9×16바이트 Core 기록 물리 뷰다.</param>
    /// <param name="owner">기술 비트를 켤 다른 owner 번호다.</param>
    /// <param name="type">획득한 현재 TYPE 번호다.</param>
    /// <param name="technologyBit">현재 TYPE의 기술 비트 위치를 읽는 장치다.</param>
    /// <param name="assertion">비트 위치 범위를 어긴 실제 진단 장치다.</param>
    /// <remarks>근거: cpppj/src/o/RawForeignRitualReward.cpp GrantForeignRitualType. 2026-12-17 2.220에서 포트했다.</remarks>
    public static void GrantForeignRitualType(PlayerCoreRecordsView records, uint owner, uint type,
        Func<uint, int> technologyBit, Action<uint> assertion)
    {
        ArgumentNullException.ThrowIfNull(records);
        int bit = Need(technologyBit, nameof(technologyBit))(type);
        // -1은 기술 비트가 없는 TYPE이며 아무 기록도 바꾸지 않는다.
        if (bit == -1) return;
        // 범위를 벗어난 비트는 원문 진단 뒤 계속 진행하지 않고 현재 세션의 명시 예외로 끝난다.
        if (bit < 0 || bit >= 32) Need(assertion, nameof(assertion))(0x15a);
        uint offset = records.Origin + owner * PlayerCoreRecordValues.RecordStride + 10U;
        // 실제 기록 배열 물리 범위를 먼저 확인한다.
        if (offset > (uint)records.Bytes.Length || 4U > (uint)records.Bytes.Length - offset)
            throw new ArgumentOutOfRangeException(nameof(records), "비로컬 기술 Core DWORD의 실제 물리 범위");
        uint value = 0;
        // 현재 DWORD를 바이트 순서 그대로 읽는다.
        for (uint byteIndex = 0; byteIndex < 4; ++byteIndex)
            value |= (uint)records.Bytes[unchecked((int)(offset + byteIndex))] << (int)(byteIndex * 8);
        value |= 1U << (bit & 31);
        // 기존 비트를 보존하며 DWORD를 같은 위치에 다시 쓴다.
        for (uint byteIndex = 0; byteIndex < 4; ++byteIndex)
            records.Bytes[unchecked((int)(offset + byteIndex))] = unchecked((byte)(value >> (int)(byteIndex * 8)));
    }
}
