// 11차 난이도 조절: 적 인공지능 설정(600바이트)에 다섯 단계 배율을 적용하는 순수 계산이다.
// 원본 10.78에는 난이도 개념이 없으므로 보통(기본)은 설정을 한 바이트도 바꾸지 않고, 다른 단계만 클론이 추가한 배율을 적용한다.
// 2026-11-11 0.347에서 cpppj o/AiDifficulty.h/.cpp를 이식했고, 2026-12-22 CPP1493의 5단계·간헐천·해금 계약을 반영했다.
using System.Buffers.Binary;

// 원본 게임의 규칙과 상태를 옮긴 코드의 네임스페이스다. 이 파일에는 AiDifficultyLevel, DifficultyMissionResult, DifficultyUnlocks 등 형식이 있다.
namespace Netstorm.Core.Original;

/// <summary>
/// 난이도 단계다. 값은 설정 파일(options.cfg)의 difficulty 값과 같고, 값이 없거나 범위 밖이면 보통이다(11차).
/// </summary>
/// <remarks>2026-11-11 0.347에서 cpppj <c>o/AiDifficulty.h</c>의 열거를 이식했다. 게임 규칙 계산만 두며 UI·설정 파일·세션에 의존하지 않는다.
/// 2026-12-22 CPP1493의 다섯 단계 체계에서 양끝 VeryEasy=4·VeryHard=5를 기존 1/2/3 뒤에 추가했다.</remarks>
public enum AiDifficultyLevel : uint
{
    /// <summary>쉬움: 인공지능의 다리 건설·유닛 생성 주기가 2배로 늘고 채취 유닛 수가 2/3(최소 1)로 준다.</summary>
    Easy = 1,
    /// <summary>보통(기본값): 원본과 동일하다.</summary>
    Normal = 2,
    /// <summary>어려움: 인공지능 주기와 채취 유닛 수는 보통과 같고 적 시작 자금·채취 수 가산은 별도 계산한다.</summary>
    Hard = 3,
    /// <summary>아주 쉬움: 인공지능의 다리 건설·유닛 생성 주기가 4배로 늘고 채취 유닛 수가 절반(최소 1)으로 준다.</summary>
    VeryEasy = 4,
    /// <summary>아주 어려움: 인공지능의 다리 건설·유닛 생성 주기가 절반으로 줄고 채취 유닛 수가 둘 늘어난다.</summary>
    VeryHard = 5,
}

/// <summary>결과가 확정된 공식 캠페인의 승패 분류다. 중단과 미확정은 Other다.</summary>
/// <remarks>2026-12-22 CPP1493의 난이도 해금 판정을 옮기며 추가했다.</remarks>
public enum DifficultyMissionResult
{
    /// <summary>승패가 확정되지 않았거나 해당 결과 창이 아니다.</summary>
    Other,
    /// <summary>확정 승리다.</summary>
    Victory,
    /// <summary>확정 패배다.</summary>
    Defeat,
}

/// <summary>양끝 난이도의 영구 해금 상태다. 참인 항목은 결과 판정으로 다시 잠기지 않는다.</summary>
/// <param name="VeryEasy">아주 쉬움 해금 여부다.</param>
/// <param name="VeryHard">아주 어려움 해금 여부다.</param>
/// <remarks>2026-12-22 CPP1493의 해금 저장 계약을 옮기며 추가했다.</remarks>
public readonly record struct DifficultyUnlocks(bool VeryEasy, bool VeryHard)
{
    /// <summary>잠금 상태의 기본값이다.</summary>
    public static DifficultyUnlocks Locked => new(false, false);
}

/// <summary>
/// 600바이트 인공지능 설정의 복사본에 난이도·강제 적 정리를 적용하는 순수 계산이다
/// (cpppj <c>o/AiDifficulty.h/.cpp</c>).
/// </summary>
/// <remarks>2026-11-11 0.347에서 이식했다. 입력은 바꾸지 않고 항상 복사본(또는 빈 배열)으로 돌려준다.
/// 2026-12-22 2.356에서 CPP1493의 5단계 배율·간헐천·시작 자금·채취 수·해금 계산을 추가했다.</remarks>
public static class AiDifficulty
{
    /// <summary>설정 파일에 저장하는 난이도 키 이름이다(옵션 메뉴와 스커미시 화면이 공유한다).</summary>
    public const string DifficultyConfigKey = "difficulty";
    /// <summary>아주 쉬움 영구 해금 여부를 저장하는 설정 키다.</summary>
    public const string VeryEasyUnlockedKey = "difficultyVeryEasyUnlocked";
    /// <summary>아주 어려움 영구 해금 여부를 저장하는 설정 키다.</summary>
    public const string VeryHardUnlockedKey = "difficultyVeryHardUnlocked";
    /// <summary>쉬움에서 주기에 곱하는 배율(2배 느려짐)이다.</summary>
    public const float EasyCycleFactor = 2.0f;
    /// <summary>아주 쉬움에서 주기에 곱하는 배율(4배 느려짐)이다.</summary>
    public const float VeryEasyCycleFactor = 4.0f;
    /// <summary>아주 어려움에서 주기에 곱하는 배율(절반)이다.</summary>
    public const float VeryHardCycleFactor = 0.5f;
    /// <summary>인공지능 설정의 float 주기 필드 오프셋이다. ai%sBridgeDrawRate/StuffRefreshRate/TimeBetweenMoves에 해당한다.</summary>
    private static readonly int[] CycleOffsets = [0x220, 0x224, 0x228];
    /// <summary>인공지능 설정의 시작 자금(ai%sStartMoney, signed DWORD) 오프셋이다.</summary>
    private const int StartMoneyOffset = 0x22c;
    /// <summary>인공지능 설정의 채취 유닛 수(ai%sCollectors, signed long) 오프셋이다.</summary>
    private const int CollectorsOffset = 0x234;
    /// <summary>인공지능 설정의 강제 적 소유자(ai%sEnemy, signed long) 오프셋이다.</summary>
    private const int ForcedEnemyOffset = 0x240;
    /// <summary>난이도 적용 대상이 되는 기본 간헐천 자원량이다.</summary>
    private const int DefaultGeyserCapacity = 3000;

    /// <summary>저장된 정수(0/누락 포함)를 난이도로 바꾼다. 1/3/4/5는 각 단계이고 그 밖의 모든 값은 보통이다.</summary>
    /// <param name="value">설정 파일의 difficulty 값이다.</param>
    /// <returns>대응하는 난이도다.</returns>
    /// <remarks>2026-12-22 CPP1493에서 4·5단계 매핑을 추가했다.</remarks>
    public static AiDifficultyLevel FromValue(uint value)
    {
        if (value == (uint)AiDifficultyLevel.Easy) return AiDifficultyLevel.Easy;
        if (value == (uint)AiDifficultyLevel.Hard) return AiDifficultyLevel.Hard;
        if (value == (uint)AiDifficultyLevel.VeryEasy) return AiDifficultyLevel.VeryEasy;
        if (value == (uint)AiDifficultyLevel.VeryHard) return AiDifficultyLevel.VeryHard;
        return AiDifficultyLevel.Normal;
    }

    /// <summary>난이도를 설정 파일에 저장하는 정수로 바꾼다(FromValue의 역함수).</summary>
    /// <param name="level">난이도다.</param>
    /// <returns>저장용 정수다.</returns>
    public static uint ToValue(AiDifficultyLevel level) => (uint)level;

    /// <summary>기본 간헐천 자원량 3000만 미션 난이도에 맞춘다. 미션이 아니거나 별도 전투 옵션이면 입력을 유지한다.</summary>
    /// <param name="original">전투 옵션에서 읽은 원래 자원량이다.</param>
    /// <param name="level">현재 난이도다.</param>
    /// <param name="mission">일반 미션·스커미시의 난이도 범위인지 여부다.</param>
    /// <returns>조정된 간헐천 자원량이다.</returns>
    /// <remarks>2026-12-22 CPP1493의 DifficultyGeyserCapacity 이식이다.</remarks>
    public static int DifficultyGeyserCapacity(int original, AiDifficultyLevel level, bool mission)
    {
        if (!mission || original != DefaultGeyserCapacity) return original;
        if (level == AiDifficultyLevel.VeryEasy) return 4000;
        if (level == AiDifficultyLevel.Hard || level == AiDifficultyLevel.VeryHard) return 2000;
        return original;
    }

    /// <summary>난이도가 해당 해금 상태에서 선택 가능한지 판정한다.</summary>
    /// <param name="level">판정할 난이도다.</param>
    /// <param name="unlocks">현재 해금 상태다.</param>
    /// <returns>선택 가능하면 참이다.</returns>
    /// <remarks>2026-12-22 CPP1493에서 추가했다.</remarks>
    public static bool IsDifficultyAvailable(AiDifficultyLevel level, DifficultyUnlocks unlocks) => level switch
    {
        AiDifficultyLevel.VeryEasy => unlocks.VeryEasy,
        AiDifficultyLevel.VeryHard => unlocks.VeryHard,
        AiDifficultyLevel.Easy or AiDifficultyLevel.Normal or AiDifficultyLevel.Hard => true,
        _ => false,
    };

    /// <summary>잠긴 난이도는 보통으로 해석한다.</summary>
    /// <param name="level">저장된 난이도다.</param>
    /// <param name="unlocks">현재 해금 상태다.</param>
    /// <returns>선택 가능한 난이도 또는 보통이다.</returns>
    /// <remarks>2026-12-22 CPP1493에서 추가했다.</remarks>
    public static AiDifficultyLevel AvailableDifficulty(AiDifficultyLevel level, DifficultyUnlocks unlocks) =>
        IsDifficultyAvailable(level, unlocks) ? level : AiDifficultyLevel.Normal;

    /// <summary>기존 0/범위 밖 값은 유지하고 잠긴 양끝 값만 보통 저장값 2로 바꾼다.</summary>
    /// <param name="value">저장된 정수다.</param>
    /// <param name="unlocks">현재 해금 상태다.</param>
    /// <returns>유효한 저장 정수다.</returns>
    /// <remarks>2026-12-22 CPP1493에서 추가했다.</remarks>
    public static uint AvailableDifficultyValue(uint value, DifficultyUnlocks unlocks) =>
        IsDifficultyAvailable(FromValue(value), unlocks) ? value : ToValue(AiDifficultyLevel.Normal);

    /// <summary>공식 캠페인의 확정 결과와 플레이 당시 난이도로 양끝 해금을 갱신한다.</summary>
    /// <param name="current">현재 해금 상태다.</param>
    /// <param name="mission">미션 식별자다.</param>
    /// <param name="level">미션 시작 시점의 난이도다.</param>
    /// <param name="result">확정된 승패 분류다.</param>
    /// <param name="campaign">공식 캠페인 여부다.</param>
    /// <returns>갱신된 해금 상태다.</returns>
    /// <remarks>2026-12-22 CPP1493의 UpdateDifficultyUnlocks 이식이다.</remarks>
    public static DifficultyUnlocks UpdateDifficultyUnlocks(DifficultyUnlocks current, string mission, AiDifficultyLevel level,
        DifficultyMissionResult result, bool campaign)
    {
        if (!campaign) return current;
        if (result == DifficultyMissionResult.Victory && string.Equals(mission, "finalconfrontation", StringComparison.OrdinalIgnoreCase)
            && level is AiDifficultyLevel.Normal or AiDifficultyLevel.Hard) current = current with { VeryHard = true };
        if (result == DifficultyMissionResult.Defeat && (string.Equals(mission, "thewarbegins", StringComparison.OrdinalIgnoreCase)
            || string.Equals(mission, "masterofwhirligigs", StringComparison.OrdinalIgnoreCase)
            || string.Equals(mission, "savetheisland", StringComparison.OrdinalIgnoreCase))
            && level is AiDifficultyLevel.Easy or AiDifficultyLevel.Normal) current = current with { VeryEasy = true };
        return current;
    }

    /// <summary>설정이 600바이트인지 확인한다.</summary>
    /// <param name="settings">검사할 설정이다.</param>
    /// <exception cref="ArgumentException">설정이 600바이트가 아니다.</exception>
    private static void CheckSize(ReadOnlySpan<byte> settings)
    {
        if (settings.Length != RawMissionAiSettings.Size) throw new ArgumentException("인공지능 설정은 600바이트여야 한다", nameof(settings));
    }

    /// <summary>
    /// 10차 NB10(싱글 미션의 잘못된 player side로 종료): 미션이 정한 강제 적(ai%sEnemy, 설정 +0x240)이
    /// 소유자 범위 밖(1..8이 아님)이거나 자기 자신이면 0(적 자동 선택)으로 바꾼 복사본을 돌려준다.
    /// 바꿀 것이 없으면 빈 배열을 돌려주며 입력은 바꾸지 않는다.
    /// </summary>
    /// <param name="settings">600바이트 인공지능 설정이다.</param>
    /// <param name="owner">인공지능 소유자 번호다.</param>
    /// <returns>정리한 복사본, 바꿀 것이 없으면 빈 배열이다.</returns>
    /// <exception cref="ArgumentException">설정이 600바이트가 아니다.</exception>
    public static byte[] SanitizeAiForcedEnemy(ReadOnlySpan<byte> settings, uint owner)
    {
        CheckSize(settings);
        uint forced = BinaryPrimitives.ReadUInt32LittleEndian(settings.Slice(ForcedEnemyOffset, 4));
        // 정상이거나 자동 선택이면 바꾸지 않는다
        if (forced == 0 || (forced <= 8 && forced != owner)) return [];
        byte[] result = settings.ToArray();
        BinaryPrimitives.WriteUInt32LittleEndian(result.AsSpan(ForcedEnemyOffset, 4), 0);
        return result;
    }

    /// <summary>적 AI의 미션 시작 설정에만 시작 자금을 더한다. 어려움은 1000, 아주 어려움은 2000이며 signed DWORD 상한을 넘지 않는다.</summary>
    /// <param name="settings">600바이트 AI 설정 버퍼다.</param>
    /// <param name="level">적용할 난이도다.</param>
    /// <exception cref="ArgumentException">설정이 600바이트가 아니다.</exception>
    /// <remarks>2026-12-22 CPP1493의 AddEnemyDifficultyStartMoney 이식이다.</remarks>
    public static void AddEnemyDifficultyStartMoney(Span<byte> settings, AiDifficultyLevel level)
    {
        CheckSize(settings);
        int bonus = level == AiDifficultyLevel.Hard ? 1000 : level == AiDifficultyLevel.VeryHard ? 2000 : 0;
        if (bonus == 0) return;
        int current = BinaryPrimitives.ReadInt32LittleEndian(settings.Slice(StartMoneyOffset, 4));
        long total = Math.Min((long)current + bonus, int.MaxValue);
        BinaryPrimitives.WriteInt32LittleEndian(settings.Slice(StartMoneyOffset, 4), (int)total);
    }

    /// <summary>플레이어와 동맹이 더 갖고 시작하는 스톰파워다. 아주 쉬움 2000, 쉬움 1000이고 나머지는 0이다.</summary>
    /// <param name="level">적용할 난이도다.</param>
    /// <returns>더할 금액이다.</returns>
    /// <remarks>2026-12-27 AGENTS.md 11차 변경으로 2.487에서 추가했다.</remarks>
    public static int FriendlyStartBonus(AiDifficultyLevel level) =>
        level == AiDifficultyLevel.VeryEasy ? 2000 : level == AiDifficultyLevel.Easy ? 1000 : 0;

    /// <summary>동맹 AI의 미션 시작 설정에 <see cref="FriendlyStartBonus"/>를 더한다. signed DWORD 상한을 넘지 않는다.</summary>
    /// <param name="settings">600바이트 AI 설정 버퍼다.</param>
    /// <param name="level">적용할 난이도다.</param>
    /// <exception cref="ArgumentException">설정이 600바이트가 아니다.</exception>
    /// <remarks>2026-12-27 AGENTS.md 11차 변경으로 2.487에서 추가했다. 적 AI에는 부르지 않는다.</remarks>
    public static void AddAllyDifficultyStartMoney(Span<byte> settings, AiDifficultyLevel level)
    {
        CheckSize(settings);
        int bonus = FriendlyStartBonus(level);
        if (bonus == 0) return;
        long total = Math.Min((long)BinaryPrimitives.ReadInt32LittleEndian(settings.Slice(StartMoneyOffset, 4)) + bonus, int.MaxValue);
        BinaryPrimitives.WriteInt32LittleEndian(settings.Slice(StartMoneyOffset, 4), (int)total);
    }

    /// <summary>적 AI의 채취 유닛 목표를 어려움에서 하나, 아주 어려움에서 둘 늘린다. 음수 오류값은 보존하고 signed DWORD 상한을 넘지 않는다.</summary>
    /// <param name="settings">600바이트 AI 설정 버퍼다.</param>
    /// <param name="level">적용할 난이도다.</param>
    /// <exception cref="ArgumentException">설정이 600바이트가 아니다.</exception>
    /// <remarks>2026-12-22 CPP1493의 AddEnemyDifficultyCollector 이식이다. 2026-12-27 2.487에서 아주 어려움을 하나에서 둘로 바꿨다(AGENTS.md 11차 변경).</remarks>
    public static void AddEnemyDifficultyCollector(Span<byte> settings, AiDifficultyLevel level)
    {
        CheckSize(settings);
        if (level is not (AiDifficultyLevel.Hard or AiDifficultyLevel.VeryHard)) return;
        int count = BinaryPrimitives.ReadInt32LittleEndian(settings.Slice(CollectorsOffset, 4));
        int extra = level == AiDifficultyLevel.VeryHard ? 2 : 1;
        if (count >= 0) BinaryPrimitives.WriteInt32LittleEndian(settings.Slice(CollectorsOffset, 4), (int)Math.Min((long)count + extra, int.MaxValue));
    }

    /// <summary>난이도의 행동 주기 배율이다. 설정 세 값과 인공지능별 행동 속도(<see cref="AiPace"/>)가 같은 값을 쓴다. 보통과 어려움은 1이다.</summary>
    /// <param name="level">난이도다.</param>
    /// <returns>느려짐은 1보다 크고 빨라짐은 1보다 작다.</returns>
    /// <remarks>2027-01-02 2.529에서 추가했다.</remarks>
    public static float CycleFactor(AiDifficultyLevel level) => level switch
    {
        AiDifficultyLevel.VeryEasy => VeryEasyCycleFactor,
        AiDifficultyLevel.Easy => EasyCycleFactor,
        AiDifficultyLevel.VeryHard => VeryHardCycleFactor,
        _ => 1.0f,
    };

    /// <summary>
    /// 600바이트 인공지능 설정의 복사본에 난이도를 적용해 돌려준다. 입력은 바꾸지 않는다.
    /// 보통과 어려움은 같은 바이트의 복사본이다. 아주 쉬움·쉬움·아주 어려움은 +0x220 다리 그리기 주기·+0x224 물건 갱신 주기·+0x228 이동 간격(float)에 배율을 곱하고,
    /// 쉬움·아주 쉬움은 +0x234 채취 유닛 수가 음수가 아닐 때만 각각 2/3·1/2(내림, 최소 1)로 줄인다. 비유한/0 이하 주기는 그대로 둔다.
    /// </summary>
    /// <param name="settings">600바이트 인공지능 설정이다.</param>
    /// <param name="level">적용할 난이도다.</param>
    /// <returns>난이도를 적용한 복사본이다.</returns>
    /// <exception cref="ArgumentException">설정이 600바이트가 아니다.</exception>
    /// <remarks>2026-12-22 CPP1493에서 쉬움 2배·2/3, 아주 쉬움 4배·절반, 아주 어려움 절반으로 갱신했다.</remarks>
    public static byte[] ApplyAiDifficulty(ReadOnlySpan<byte> settings, AiDifficultyLevel level)
    {
        CheckSize(settings);
        byte[] result = settings.ToArray();
        // 보통과 어려움은 원본 값 그대로다
        if (level is AiDifficultyLevel.Normal or AiDifficultyLevel.Hard) return result;
        float factor = CycleFactor(level);
        // 세 주기 필드를 차례로 곱한다. 0 이하/비유한 값(예: 다리 주기 0)은 배율로 바꿀 수 없어 그대로 둔다.
        foreach (int offset in CycleOffsets)
        {
            float value = BitConverter.UInt32BitsToSingle(BinaryPrimitives.ReadUInt32LittleEndian(result.AsSpan(offset, 4)));
            if (float.IsFinite(value) && value > 0.0f)
                BinaryPrimitives.WriteUInt32LittleEndian(result.AsSpan(offset, 4), BitConverter.SingleToUInt32Bits(value * factor));
        }
        // 쉬움·아주 쉬움은 채취 유닛 수를 줄이며 0도 최소 1로 보장한다.
        if (level is AiDifficultyLevel.Easy or AiDifficultyLevel.VeryEasy)
        {
            int collectors = BinaryPrimitives.ReadInt32LittleEndian(result.AsSpan(CollectorsOffset, 4));
            if (collectors >= 0)
            {
                long reduced = level == AiDifficultyLevel.Easy ? (long)collectors * 2 / 3 : collectors / 2;
                BinaryPrimitives.WriteInt32LittleEndian(result.AsSpan(CollectorsOffset, 4), (int)Math.Max(1L, reduced));
            }
        }
        return result;
    }
}
