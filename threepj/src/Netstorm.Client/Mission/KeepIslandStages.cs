using System.Text;
using System.Text.Json;
using Netstorm.Core.Original;

// 21차 캠페인 "Twisted Tide"의 스테이지 자료를 읽고 시작에 쓸 대본·월드 fort를 만든다.
namespace Netstorm.Client.Mission;

/// <summary>칸 좌표 하나다.</summary>
/// <param name="X">가로 칸이다.</param>
/// <param name="Y">세로 칸이다.</param>
public readonly record struct KeepIslandCell(int X, int Y);

/// <summary>유닛 업그레이드의 공통 규칙이다. 2026-12-29 DN 2.505(DN-KYIS-08)에서 추가했다.</summary>
/// <param name="MaxLevel">가장 높은 레벨이다. 건설 직후는 1이다.</param>
/// <param name="Percent">HP와 공격력이 레벨마다 복리로 느는 비율(%)이다.</param>
/// <param name="CostPercent">가격이 레벨마다 복리로 느는 비율(%)이다. 2026-12-30 DN 2.511(DN-KYIS-12)에서 추가했다.</param>
/// <param name="RangePercent">사정거리와 공급 범위에 레벨마다 더하는, 원래 값의 비율(%)이다. 2026-12-30 DN 2.511(DN-KYIS-12)에서 추가했다.</param>
/// <param name="RangeMaxLevel">사정거리와 공급 범위가 이 레벨까지만 는다. 2026-12-30 DN 2.511(DN-KYIS-12)에서 추가했다.</param>
/// <param name="Seconds">한 번에 걸리는 게임 초다.</param>
/// <param name="LinearDamage">공격력이 복리로 늘지 않고 원래 값의 정해진 비율(%)만 더해지는 유닛이다. 2026-12-30 DN 2.514(DN-KYIS-15)에서 제외 목록 대신 넣었다.</param>
public sealed record KeepIslandUpgradeRules(int MaxLevel, int Percent, int CostPercent, int RangePercent, int RangeMaxLevel, double Seconds, IReadOnlyDictionary<string, int> LinearDamage);

/// <summary>웨이브의 적이 나오는 속도다. 2026-12-30 DN 2.509(DN-KYIS-11)에서 추가했다.</summary>
/// <param name="Pace">자료의 출현 시각에 곱하는 배율이다.</param>
/// <param name="MinGap">같은 갈래의 앞뒤 적을 띄우는 최소 초다.</param>
/// <param name="RestEvery">이만큼 나올 때마다 쉰다.</param>
/// <param name="RestSeconds">한 번에 더 쉬는 초다.</param>
/// <param name="AirSpread">공중 적이 갈래의 시작점에서 좌우로 퍼지는 최대 칸 수다. 2026-12-30 DN 2.513(DN-KYIS-14)에서 추가했다.</param>
public sealed record KeepIslandSpawnRules(double Pace, double MinGap, int RestEvery, double RestSeconds, int AirSpread);

/// <summary>모든 스테이지가 함께 쓰는 규칙이다.</summary>
/// <param name="DifficultyMoney">아주 쉬움부터 아주 어려움까지의 시작 스톰파워다. 2026-12-30 DN 2.514(DN-KYIS-15)에서 난이도마다 나눴다.</param>
/// <param name="KillRewardPercent">적의 가치 가운데 처치 수입으로 주는 비율(%)이다.</param>
/// <param name="FirstCountdown">첫 웨이브까지의 초다.</param>
/// <param name="NextCountdown">다음 웨이브까지의 초다.</param>
/// <param name="DifficultyHp">아주 쉬움부터 아주 어려움까지의 적 HP 배율이다.</param>
/// <param name="Prices">이 캠페인에서만 다른 가격을 쓰는 유닛이다.</param>
/// <param name="Forbidden">만들 수 없는 유닛의 이름이다.</param>
/// <param name="Upgrade">유닛 업그레이드의 규칙이다.</param>
/// <param name="HpPerWave">웨이브가 하나 지날 때마다 적의 HP에 더하는 비율(%)이다. 첫 웨이브의 값이 기준이다.</param>
/// <param name="LateAfter">이 번째 웨이브를 지나면 늘어나는 비율이 바뀐다. 2026-12-30 DN 2.514(DN-KYIS-15)에서 추가했다.</param>
/// <param name="LatePercent">그 뒤로 웨이브마다 더하는 비율(%)이다.</param>
/// <param name="BridgeLook">적이 지나는 최상위 다리의 색이다. 크기와 흔들림은 쓰지 않는다.</param>
/// <param name="WorkshopLevels">처음부터 올려 두는 워크샾의 이름과 화면에 나오는 레벨이다. 없는 워크샾은 1이다.</param>
/// <param name="Spawn">적이 나오는 속도다.</param>
public sealed record KeepIslandRules(IReadOnlyList<int> DifficultyMoney, int KillRewardPercent, double FirstCountdown, double NextCountdown,
    IReadOnlyList<double> DifficultyHp, IReadOnlyDictionary<string, int> Prices, IReadOnlyList<string> Forbidden, KeepIslandUpgradeRules Upgrade,
    double HpPerWave, int LateAfter, double LatePercent, KeepIslandLook BridgeLook, IReadOnlyDictionary<string, int> WorkshopLevels, KeepIslandSpawnRules Spawn)
{
    /// <summary>이 웨이브에 나오는 적의 HP에 곱할 배율이다. 뒤로 갈수록 자금이 쌓여 쉬워지던 것을 막는다. 2026-12-29 DN 2.507(DN-KYIS-09)에서 추가했다.</summary>
    /// <param name="wave">0부터 센 웨이브 번호다.</param>
    public double WaveHp(int wave) => (100 + wave * HpPerWave + Math.Max(0, wave + 1 - LateAfter) * (LatePercent - HpPerWave)) / 100;
}

/// <summary>적 유닛 한 종류의 기본값이다.</summary>
/// <param name="Air">하늘을 나는 적이면 참이다.</param>
/// <param name="Hp">체력이다.</param>
/// <param name="Speed">초당 이동 칸 수다.</param>
/// <param name="Damage">신전에 닿았을 때의 피해다.</param>
/// <param name="Value">처치 수입을 계산하는 가치다.</param>
public sealed record KeepIslandUnit(bool Air, double Hp, double Speed, double Damage, double Value);

/// <summary>강화 단계마다의 겉모습이다. 그림을 새로 만들지 않고 실행 중에 일그러뜨린다.</summary>
/// <param name="Red">섞는 색의 빨강이다.</param>
/// <param name="Green">섞는 색의 초록이다.</param>
/// <param name="Blue">섞는 색의 파랑이다.</param>
/// <param name="Mix">색을 섞는 비율이다.</param>
/// <param name="Scale">크기 배율이다.</param>
/// <param name="Stretch">세로 늘임 배율이다.</param>
/// <param name="Wobble">좌우로 흔들리는 최대 화소다.</param>
public sealed record KeepIslandLook(int Red, int Green, int Blue, double Mix, double Scale, double Stretch, double Wobble)
{
    /// <summary>크기와 흔들림 없이 색만 바꾸는지다. 최상위 다리가 그렇다. 2026-12-29 DN 2.507(DN-KYIS-09)에서 추가했다.</summary>
    public bool Flat => Scale == 1 && Stretch == 1 && Wobble == 0;
}

/// <summary>적의 강화 단계다. 앞의 네 값은 유닛 기본값에 곱한다.</summary>
/// <param name="Hp">체력 배율이다.</param>
/// <param name="Speed">속도 배율이다.</param>
/// <param name="Damage">피해 배율이다.</param>
/// <param name="Value">가치 배율이다.</param>
/// <param name="Look">겉모습이다.</param>
public sealed record KeepIslandTier(double Hp, double Speed, double Damage, double Value, KeepIslandLook Look);

/// <summary>웨이브 안의 한 묶음이다.</summary>
/// <param name="Unit">유닛 이름이다.</param>
/// <param name="Tier">강화 단계 번호다.</param>
/// <param name="Count">마릿수다.</param>
/// <param name="Gap">한 마리씩 나오는 간격(초)이다.</param>
/// <param name="Delay">웨이브가 시작되고 첫 마리가 나올 때까지의 초다.</param>
/// <param name="Path">따라갈 갈래 번호다.</param>
public sealed record KeepIslandGroup(string Unit, int Tier, int Count, double Gap, double Delay, int Path);

/// <summary>간헐천 하나다.</summary>
/// <param name="Cell">오른쪽 아래 칸이다.</param>
/// <param name="Power">매장량이다.</param>
public sealed record KeepIslandGeyser(KeepIslandCell Cell, int Power);

/// <summary>스테이지에 놓이는 섬이다.</summary>
/// <param name="Pattern">영역 패턴 번호다.</param>
/// <param name="Rotation">회전이다.</param>
/// <param name="Column">16칸 단위의 가로 위치다. 1부터 센다.</param>
/// <param name="Row">16칸 단위의 세로 위치다. 1부터 센다.</param>
/// <param name="Seed">지형 씨앗이다.</param>
public sealed record KeepIslandTerrain(int Pattern, int Rotation, int Column, int Row, int Seed);

/// <summary>끝이 없는 스테이지의 규칙이다. 2027-01-01 DN 2.524(DN-KYIS-19)에서 추가했다.</summary>
/// <param name="RepeatFrom">자료의 웨이브가 끝난 뒤 되풀이할 첫 웨이브 번호다. 1부터 센다.</param>
/// <param name="HpPercent">자료를 넘어선 뒤 웨이브마다 복리로 느는 적 HP의 비율(%)이다.</param>
/// <param name="HpLimit">적 하나의 HP 상한이다. HP를 32비트에 저장하므로 둔다.</param>
public sealed record KeepIslandEndless(int RepeatFrom, double HpPercent, int HpLimit);

/// <summary>스테이지 하나의 자료다.</summary>
/// <param name="Id">미션 이름이다(KeepIsland1~7). 7이 무한 모드다.</param>
/// <param name="HiddenRows">이 줄보다 위가 가려진 구역이다.</param>
/// <param name="Island">섬이다.</param>
/// <param name="Temple">신전의 오른쪽 아래 칸이다.</param>
/// <param name="Workshops">워크샾 이름과 오른쪽 아래 칸이다.</param>
/// <param name="Geysers">간헐천이다.</param>
/// <param name="Paths">갈래마다의 꼭짓점이다. 첫 점에서 적이 나오고 끝 점이 신전 앞이다.</param>
/// <param name="Stubs">길 옆에 남는 다리 조각의 팔이다. 모양일 뿐 적은 지나지 않는다.</param>
/// <param name="Waves">웨이브마다의 묶음이다.</param>
/// <param name="Endless">무한 모드의 규칙이다. 끝이 있는 스테이지는 null이다. 2027-01-01 DN 2.524(DN-KYIS-19)에서 추가했다.</param>
public sealed record KeepIslandStage(string Id, int HiddenRows, KeepIslandTerrain Island, KeepIslandCell Temple,
    IReadOnlyList<KeyValuePair<string, KeepIslandCell>> Workshops, IReadOnlyList<KeepIslandGeyser> Geysers,
    IReadOnlyList<IReadOnlyList<KeepIslandCell>> Paths, IReadOnlyList<KeepIslandCell> Stubs, IReadOnlyList<IReadOnlyList<KeepIslandGroup>> Waves, KeepIslandEndless? Endless = null)
{
    /// <summary>이 웨이브에 나오는 묶음이다. 무한 모드는 자료가 끝나면 정해진 웨이브부터 마지막까지를 되풀이한다. 2027-01-01 DN 2.524(DN-KYIS-19)에서 추가했다.</summary>
    /// <param name="wave">0부터 센 웨이브 번호다.</param>
    public IReadOnlyList<KeepIslandGroup> Groups(int wave)
    {
        if (wave < Waves.Count || Endless is null) return Waves[wave];
        int from = Endless.RepeatFrom - 1; return Waves[from + (wave - Waves.Count) % (Waves.Count - from)];
    }

    /// <summary>이 웨이브에 나오는 적의 HP에 곱할 배율이다. 무한 모드는 자료의 마지막 웨이브까지 공통 식을 쓰고 그 뒤로는 복리로 늘린다.</summary>
    /// <param name="wave">0부터 센 웨이브 번호다.</param>
    /// <param name="rules">공통 규칙이다.</param>
    /// <remarks>네 판본의 값이 같도록 거듭제곱 함수 대신 차례로 곱한다. 2027-01-01 DN 2.524(DN-KYIS-19)에서 추가했다.</remarks>
    public double WaveHp(int wave, KeepIslandRules rules)
    {
        ArgumentNullException.ThrowIfNull(rules); int last = Waves.Count - 1;
        if (Endless is null || wave <= last) return rules.WaveHp(wave);
        double scale = rules.WaveHp(last);
        // 자료를 넘어선 웨이브 수만큼 곱한다. 상한은 부르는 쪽이 정한다.
        for (int step = last; step < wave && double.IsFinite(scale); step++) scale *= (100 + Endless.HpPercent) / 100;
        return scale;
    }
}

/// <summary>여섯 스테이지의 공통 자료와 시작 자료를 만드는 규칙이다.</summary>
/// <remarks>사용법은 <see cref="Parse"/>로 읽고 <see cref="Find"/>로 스테이지를 골라 <see cref="FileSource"/>를 Guide의 Begin에 넘기는 것이다.
/// 자료 형식은 assets/keep-your-island/README.md, 본보기는 webpj의 core/keep-island-setup.js다. 2026-12-29 DN 2.495(DN-KYIS-01)에서 추가했다.</remarks>
public sealed class KeepIslandStages
{
    /// <summary>게임 자료 안의 스테이지 자료 경로다.</summary>
    public const string DataPath = "d/keepIslandStages.json";
    /// <summary>게임 자료 안의 무한 모드 자료 경로다. 2027-01-01 DN 2.524(DN-KYIS-19)에서 추가했다.</summary>
    public const string EndlessPath = "d/keepIslandEndless.json";
    /// <summary>무한 모드 스테이지의 이름이다. 2027-01-01 DN 2.524(DN-KYIS-19)에서 추가했다.</summary>
    public const string EndlessName = "KeepIsland7";
    /// <summary>캠페인 목록 대본의 이름이다. 확장자는 언어다.</summary>
    public const string ListName = "KeepIsland";
    /// <summary>빈 월드를 만들 때 바탕으로 쓰는 요새다. 스커미시의 시작 섬과 같은 원본 파일이다.</summary>
    public const string BaseFort = "FWOS9";
    /// <summary>받아들이는 자료 형식 번호다.</summary>
    private const int Format = 1;
    /// <summary>fort 섹션 가운데 Territory의 위치다.</summary>
    private const int TerritorySection = 6;

    /// <summary>공통 규칙이다.</summary>
    public required KeepIslandRules Rules { get; init; }
    /// <summary>이름으로 찾는 적 유닛이다.</summary>
    public required IReadOnlyDictionary<string, KeepIslandUnit> Units { get; init; }
    /// <summary>강화 단계다.</summary>
    public required IReadOnlyList<KeepIslandTier> Tiers { get; init; }
    /// <summary>여섯 스테이지와, 자료가 있으면 그 뒤의 무한 모드다.</summary>
    public required IReadOnlyList<KeepIslandStage> Stages { get; init; }

    /// <summary>이 이름이 이 캠페인의 스테이지인지 본다. 대소문자는 가리지 않는다.</summary>
    /// <param name="name">미션 이름이다. null이면 거짓이다.</param>
    public static bool IsMission(string? name) => name is { Length: 11 } && name.StartsWith(ListName, StringComparison.OrdinalIgnoreCase) && name[10] is >= '1' and <= '7';

    /// <summary>이름으로 스테이지를 찾는다.</summary>
    /// <returns>없으면 null이다.</returns>
    public KeepIslandStage? Find(string name) => Stages.FirstOrDefault(stage => stage.Id.Equals(name, StringComparison.OrdinalIgnoreCase));

    /// <summary>UTF-8 JSON 자료를 읽는다.</summary>
    /// <param name="json">stages.json의 바이트다.</param>
    /// <param name="endless">endless.json의 바이트다. 없으면 무한 모드 없이 읽는다.</param>
    /// <exception cref="InvalidDataException">형식 번호가 다르거나 스테이지가 없거나 무한 모드의 규칙이 잘못됐다.</exception>
    public static KeepIslandStages Parse(ReadOnlyMemory<byte> json, ReadOnlyMemory<byte> endless = default)
    {
        using var document = JsonDocument.Parse(json);
        JsonElement root = document.RootElement;
        if (root.GetProperty("format").GetInt32() != Format || root.GetProperty("stages").GetArrayLength() == 0) throw new InvalidDataException("Twisted Tide 스테이지 자료 형식 오류");
        JsonElement rules = root.GetProperty("rules"), upgrade = rules.GetProperty("upgrade"), late = rules.GetProperty("hpPerWaveLate"), spawn = rules.GetProperty("spawn");
        return new()
        {
            Rules = new([.. rules.GetProperty("difficultyMoney").EnumerateArray().Select(item => item.GetInt32())], rules.GetProperty("killRewardPercent").GetInt32(),
                rules.GetProperty("firstCountdown").GetDouble(), rules.GetProperty("nextCountdown").GetDouble(),
                [.. rules.GetProperty("difficultyHp").EnumerateArray().Select(item => item.GetDouble())],
                rules.GetProperty("prices").EnumerateObject().ToDictionary(item => item.Name, item => item.Value.GetInt32(), StringComparer.OrdinalIgnoreCase),
                [.. rules.GetProperty("forbidden").EnumerateArray().Select(item => item.GetString()!)],
                new(upgrade.GetProperty("maxLevel").GetInt32(), upgrade.GetProperty("percent").GetInt32(), upgrade.GetProperty("costPercent").GetInt32(), upgrade.GetProperty("rangePercent").GetInt32(), upgrade.GetProperty("rangeMaxLevel").GetInt32(), upgrade.GetProperty("seconds").GetDouble(),
                    upgrade.GetProperty("linearDamage").EnumerateObject().ToDictionary(item => item.Name, item => item.Value.GetInt32(), StringComparer.OrdinalIgnoreCase)),
                rules.GetProperty("hpPerWave").GetDouble(), late.GetProperty("after").GetInt32(), late.GetProperty("percent").GetDouble(), Look(rules.GetProperty("bridgeLook")), rules.GetProperty("workshopLevels").EnumerateObject().ToDictionary(item => item.Name, item => item.Value.GetInt32(), StringComparer.OrdinalIgnoreCase),
                new(spawn.GetProperty("pace").GetDouble(), spawn.GetProperty("minGap").GetDouble(), spawn.GetProperty("restEvery").GetInt32(), spawn.GetProperty("restSeconds").GetDouble(), spawn.GetProperty("airSpread").GetInt32())),
            Units = root.GetProperty("units").EnumerateObject().ToDictionary(item => item.Name, item => Unit(item.Value), StringComparer.OrdinalIgnoreCase),
            Tiers = [.. root.GetProperty("tiers").EnumerateArray().Select(Tier)],
            Stages = [.. root.GetProperty("stages").EnumerateArray().Select(Stage), .. EndlessStage(endless)],
        };
    }

    /// <summary>무한 모드 자료에서 스테이지 하나를 읽는다. 자료가 없으면 빈 목록이다. 2027-01-01 DN 2.524(DN-KYIS-19)에서 추가했다.</summary>
    private static KeepIslandStage[] EndlessStage(ReadOnlyMemory<byte> json)
    {
        if (json.IsEmpty) return [];
        using var document = JsonDocument.Parse(json); JsonElement root = document.RootElement, item = root.GetProperty("stage"), rule = item.GetProperty("endless");
        var endless = new KeepIslandEndless(rule.GetProperty("repeatFrom").GetInt32(), rule.GetProperty("hpPercent").GetDouble(), rule.GetProperty("hpLimit").GetInt32());
        KeepIslandStage stage = Stage(item) with { Endless = endless };
        if (root.GetProperty("format").GetInt32() != Format || endless.RepeatFrom < 1 || endless.RepeatFrom > stage.Waves.Count || endless.HpPercent <= 0 || endless.HpLimit <= 0) throw new InvalidDataException("Twisted Tide 무한 모드 자료 형식 오류");
        return [stage];
    }

    /// <summary>적 유닛 한 종류를 읽는다.</summary>
    private static KeepIslandUnit Unit(JsonElement item) => new(item.GetProperty("kind").GetString() == "air", item.GetProperty("hp").GetDouble(),
        item.GetProperty("speed").GetDouble(), item.GetProperty("damage").GetDouble(), item.GetProperty("value").GetDouble());

    /// <summary>강화 단계 하나를 읽는다.</summary>
    private static KeepIslandTier Tier(JsonElement item)
    {
        return new(item.GetProperty("hp").GetDouble(), item.GetProperty("speed").GetDouble(), item.GetProperty("damage").GetDouble(), item.GetProperty("value").GetDouble(), Look(item.GetProperty("look")));
    }

    /// <summary>겉모습 하나를 읽는다.</summary>
    private static KeepIslandLook Look(JsonElement look)
    {
        JsonElement tint = look.GetProperty("tint");
        return new(tint[0].GetInt32(), tint[1].GetInt32(), tint[2].GetInt32(), look.GetProperty("mix").GetDouble(), look.GetProperty("scale").GetDouble(),
            look.GetProperty("stretch").GetDouble(), look.GetProperty("wobble").GetDouble());
    }

    /// <summary>[가로, 세로] 배열을 칸으로 읽는다.</summary>
    private static KeepIslandCell Cell(JsonElement item) => new(item[0].GetInt32(), item[1].GetInt32());

    /// <summary>스테이지 하나를 읽는다.</summary>
    private static KeepIslandStage Stage(JsonElement item)
    {
        JsonElement island = item.GetProperty("island");
        return new(item.GetProperty("id").GetString()!, item.GetProperty("hiddenRows").GetInt32(),
            new(island.GetProperty("pattern").GetInt32(), island.GetProperty("rotation").GetInt32(), island.GetProperty("column").GetInt32(), island.GetProperty("row").GetInt32(), island.GetProperty("seed").GetInt32()),
            Cell(item.GetProperty("temple")),
            [.. item.GetProperty("workshops").EnumerateObject().Select(shop => KeyValuePair.Create(shop.Name, Cell(shop.Value)))],
            [.. item.GetProperty("geysers").EnumerateArray().Select(geyser => new KeepIslandGeyser(Cell(geyser), geyser[2].GetInt32()))],
            [.. item.GetProperty("paths").EnumerateArray().Select(path => (IReadOnlyList<KeepIslandCell>)[.. path.EnumerateArray().Select(Cell)])], [.. item.GetProperty("stubs").EnumerateArray().Select(Cell)],
            [.. item.GetProperty("waves").EnumerateArray().Select(wave => (IReadOnlyList<KeepIslandGroup>)[.. wave.EnumerateArray().Select(group =>
                new KeepIslandGroup(group.GetProperty("unit").GetString()!, group.GetProperty("tier").GetInt32(), group.GetProperty("count").GetInt32(),
                    group.GetProperty("gap").GetDouble(), group.GetProperty("delay").GetDouble(), group.GetProperty("path").GetInt32()))])]);
    }

    /// <summary>난이도를 자료의 자리(0 아주 쉬움 ~ 4 아주 어려움)로 바꾼다. 이 캠페인에서 난이도는 적의 체력과 시작 자금에만 쓴다.</summary>
    /// <param name="level">현재 난이도다.</param>
    private static int Place(AiDifficultyLevel level) => level switch
    {
        AiDifficultyLevel.VeryEasy => 0, AiDifficultyLevel.Easy => 1, AiDifficultyLevel.Hard => 3, AiDifficultyLevel.VeryHard => 4, _ => 2,
    };
    /// <summary>이 난이도에서 적의 HP에 곱하는 배율이다.</summary>
    /// <param name="level">현재 난이도다.</param>
    public double DifficultyHp(AiDifficultyLevel level) => Rules.DifficultyHp[Place(level)];

    /// <summary>시작 기술 목록을 만든다. 원본의 all과 같은 종류에서 금지 유닛만 뺀다.</summary>
    /// <param name="types">현재 타입 표다.</param>
    /// <returns>세미콜론으로 이은 이름이다.</returns>
    /// <remarks>all을 그대로 쓰면 금지 유닛이 워크샾의 지식 목록에 남아 생산 칸만 차지한다.</remarks>
    public string Technology(RiftTypeTable types)
    {
        ArgumentNullException.ThrowIfNull(types);
        return string.Join(';', types.Types.Where(type => type.FromAsset && type.Group != RiftTypeTable.NoGroup && !Rules.Forbidden.Contains(type.Name, StringComparer.OrdinalIgnoreCase)).Select(type => type.Name));
    }

    /// <summary>언어 대본 앞에 붙일 [Header]를 만든다.</summary>
    /// <param name="technology"><see cref="Technology"/>의 결과다.</param>
    /// <param name="level">시작 자금을 정하는 난이도다.</param>
    public string Header(string technology, AiDifficultyLevel level) => "[Header]\nmissionType=\"Tutorial\"\nmissionNumber=1\nmyStartMoney=" + Rules.DifficultyMoney[Place(level)] + "\nmyTech=\"" + technology + "\"\n"
        + (Rules.Forbidden.Count == 0 ? "" : "techAllowed=\"deny;" + string.Join(';', Rules.Forbidden) + "\"\n");

    /// <summary>바탕 요새에서 섬 하나만 있는 월드 fort를 만든다.</summary>
    /// <param name="baseFort">원본 요새의 바이트다.</param>
    /// <param name="stage">놓을 섬의 스테이지다.</param>
    /// <exception cref="InvalidDataException">바탕 요새를 읽을 수 없다.</exception>
    public static byte[] WorldFort(ReadOnlySpan<byte> baseFort, KeepIslandStage stage)
    {
        ArgumentNullException.ThrowIfNull(stage);
        byte[] fort = SkirmishSetup.MakeEmptyWorldFort(baseFort);
        if (fort.Length == 0) throw new InvalidDataException("Twisted Tide 바탕 요새를 읽을 수 없습니다");
        KeepIslandTerrain island = stage.Island;
        int position = 2;
        // Territory 앞의 섹션을 적힌 길이만큼 건너뛴다.
        for (int section = 0; section < TerritorySection; section++) position += fort[position] | (fort[position + 1] << 8);
        byte[] record = [unchecked((byte)(island.Pattern | (island.Rotation << 6))), 1, unchecked((byte)(((island.Row - 1) << 4) | (island.Column - 1))), unchecked((byte)island.Seed), 0, 0];
        record.CopyTo(fort, position + 2);
        return fort;
    }

    /// <summary>언어 대본의 UTF-8 표식 뒤에 머리말을 끼운다.</summary>
    public static byte[] JoinScript(string header, ReadOnlySpan<byte> body)
    {
        ReadOnlySpan<byte> mark = body.StartsWith<byte>([0xef, 0xbb, 0xbf]) ? body[..3] : default;
        return [.. mark, .. Encoding.UTF8.GetBytes(header), .. body[mark.Length..]];
    }

    /// <summary>이 스테이지의 대본과 월드 fort를 먼저 내주고 나머지는 게임 자료에서 읽는 함수를 만든다.</summary>
    /// <param name="stage">시작할 스테이지다.</param>
    /// <param name="types">현재 타입 표다.</param>
    /// <param name="world"><see cref="WorldFort"/>의 결과다.</param>
    /// <param name="fortPath">설정이 만드는 이 스테이지의 fort 경로다.</param>
    /// <param name="read">게임 자료의 파일 읽기다.</param>
    /// <param name="level">대본을 읽을 때의 난이도다. 다시 시작하면 같은 함수로 다시 묻는다. 2026-12-30 DN 2.514(DN-KYIS-15)에서 추가했다.</param>
    /// <returns>없는 파일이면 null을 돌려주는 읽기 함수다.</returns>
    /// <remarks>미션 중에 언어를 바꾸면 새 언어의 대본 경로로 다시 물으므로 이름만 보고 매번 게임 자료에서 읽는다.</remarks>
    public Func<string, byte[]?> FileSource(KeepIslandStage stage, RiftTypeTable types, byte[] world, string fortPath, Func<string, byte[]?> read, Func<AiDifficultyLevel> level)
    {
        ArgumentNullException.ThrowIfNull(level); ArgumentNullException.ThrowIfNull(stage); ArgumentNullException.ThrowIfNull(world); ArgumentNullException.ThrowIfNull(fortPath); ArgumentNullException.ThrowIfNull(read);
        string technology = Technology(types), fort = Key(fortPath), stem = "/" + stage.Id.ToLowerInvariant() + ".";
        return path =>
        {
            string wanted = Key(path);
            if (wanted == fort) return world;
            byte[]? body = read(path);
            return body is { Length: > 0 } && wanted.Contains(stem, StringComparison.Ordinal) ? JoinScript(Header(technology, level()), body) : body;
        };
    }

    /// <summary>경로를 구분자와 대소문자에 관계없이 비교할 꼴로 바꾼다.</summary>
    private static string Key(string path) => "/" + path.Replace('\\', '/').TrimStart('/').ToLowerInvariant();
}
