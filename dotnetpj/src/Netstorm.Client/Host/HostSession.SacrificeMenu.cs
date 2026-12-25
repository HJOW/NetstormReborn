using System.Buffers.Binary;
using Netstorm.Client.Gump;
using Netstorm.Client.Input;
using Netstorm.Core.Original;

// 대전에서 사제를 제단에 바친 뒤 여는 보상 창의 게임 조회와 선택 요청이다.
namespace Netstorm.Client.Host;

/// <summary>희생 보상 창의 세션 부분이다.</summary>
public sealed partial class HostSession
{
    /// <summary>대전 초반이라 아직 희생할 수 없는지 본다.</summary>
    /// <param name="wallSeconds">기한과 같은 벽시계다.</param><returns>아직 이르면 참이다. 미션에서는 늘 거짓이다.</returns>
    /// <remarks>
    /// 원문 00447a50이다. 전투 로그인이 정한 기한(로그인 제한시간 + 120초) 전이면 이르다.
    /// 원문의 셋째 조건은 0만 쓰이는 전역 0054dbbc를 보므로 늘 참이다.
    /// 2026-12-25 DN 2.460에서 추가했다. 그 전에는 대전의 희생이 "부모 미연결" 예외로 게임을 끝냈다.
    /// </remarks>
    public bool SacrificeTooEarly(Func<double> wallSeconds) =>
        CarrierInputGuards.ResolveEarlySacrifice(WorldGlobals.MissionPost, wallSeconds, () => LocalState.CaptureEnd.Value);

    /// <summary>보상 창을 여는 안내 이름을 만든다. 인자는 제단·현재 단계·업그레이드할 수 있는지다.</summary>
    /// <param name="dais">사제를 바친 제단 SID다.</param><param name="level">제단의 현재 단계다.</param><returns>Tell에 넘길 이름이다.</returns>
    public static string SacrificeMenuSection(uint dais, uint level) =>
        string.Create(System.Globalization.CultureInfo.InvariantCulture, $"SacrificeMenu({unchecked((int)dais)},{unchecked((int)level)},{(unchecked((int)level) < 3 ? 1 : 0)})");

    /// <summary>보상 창의 기술 목록을 현재 세션의 실제 조회에 잇는다.</summary>
    /// <param name="types">현재 TYPE 표다.</param><param name="ui">메뉴 작성·번역·랭크 장치다.</param><param name="level">제단의 현재 단계 조회다.</param>
    /// <returns>목록 작성기다.</returns>
    /// <remarks>cpppj RawCampaignSession::AppendTechnologyMenu와 같은 조회다. 2026-12-25 DN 2.460에서 추가했다.</remarks>
    public TechnologyListMenu CreateSacrificeTechnologyMenu(IReadOnlyList<OriginalTypeRecord> types, SacrificeMenuDevices ui, Func<uint, uint> level)
    {
        ArgumentNullException.ThrowIfNull(types); ArgumentNullException.ThrowIfNull(ui); ArgumentNullException.ThrowIfNull(level);
        RequireWorldEffectLifetime();
        RawSquidHash hash = _terrainHash ?? throw new InvalidOperationException("희생 보상 창의 실제 지면 없음");
        return new TechnologyListMenu(new TechnologyListMenuHooks
        {
            TypeCount = () => types.Count, Type = number => types[checked((int)number)],
            PriestType = () => GameAux.PriestTypeBox.Value, TempleProduct = () => GameAux.TempleProductTypeBox.Value,
            NuggetType = () => GameAux.NuggetTypeBox.Value, NoIslandType = () => BridgeState.NoIslandType,
            CurrentTechnology = PlayerWorld.CurrentTechnology, Level = level, PoolCapacity = () => (uint)Pool.Capacity,
            Owns = (parent, kind) =>
            {
                if (parent > ushort.MaxValue || parent >= (uint)Pool.Capacity) throw new ArgumentOutOfRangeException(nameof(parent), "기술 목록의 현재 기술 부모 SID 범위");
                int found = PriestWorld.Carrier.FindContained((int)parent, 4, kind, 0);
                return found == 0 ? 0u : BinaryPrimitives.ReadUInt16LittleEndian(Pool.Slot(found)[18..]);
            },
            Surface = target =>
            {
                ReadOnlySpan<byte> raw = Pool.Slot(checked((int)target));
                return (uint)RawPathSurface.SurfaceAt(hash, new RawPathPoint(BinaryPrimitives.ReadSingleLittleEndian(raw[14..]), BinaryPrimitives.ReadSingleLittleEndian(raw[18..])));
            },
            // 플레이어 기록의 주소를 먼저 고르고 본섬 값은 섬을 읽은 뒤에 읽는다.
            HomeIsland = () =>
            {
                int offset = checked((int)MissionPlayer.BattleOwner * 0xb4 + 0x78);
                return () => BinaryPrimitives.ReadUInt32LittleEndian(Gameplay.PlayerRecords.Records.Span[offset..]);
            },
            Island = surface =>
            {
                ReadOnlySpan<byte> raw = Pool.Slot(checked((int)surface)); uint genus = types[raw[10]].Flags2;
                return (genus & 0x1000006u) == 0 || (genus & 4u) != 0 ? 127u : BinaryPrimitives.ReadUInt16LittleEndian(raw[8..]);
            },
            Assertion = ui.Assertion, Translate = ui.Translate, Description = number => ui.Translate(types[checked((int)number)].Description),
            ThemeName = theme => ui.Translate(RawObjectMenuInfo.ThemeName(theme)),
            Format = (pattern, name, number) => Bounded(ReplaceFirst(ReplaceFirst(pattern, "%s", name), "%d", number)),
            FormatString = (pattern, text) => Bounded(ReplaceFirst(pattern, "%s", text)),
            FormatNumber = (pattern, number) => Bounded(ReplaceFirst(pattern, "%d", number)),
            Item = ui.Item, Separator = ui.Separator, Reference = ui.Reference, Rank = ui.Rank, MaximumRank = ui.MaximumRank,
        });
    }

    /// <summary>보상 선택 입력을 방금 바친 제단과 실제 송신에 잇는다.</summary>
    /// <param name="input">일반 입력 사건이다.</param><param name="assertion">제단이 없을 때의 진단이다.</param><returns>소비했으면 참이다.</returns>
    /// <remarks>cpppj RawCampaignSession::RitualChoiceInputs와 같다. 2026-12-25 DN 2.460에서 추가했다.</remarks>
    public bool DispatchRitualChoice(InputEvent input, Action<uint> assertion) => RitualChoiceInput.Dispatch(input, new RitualChoiceInputHooks
    {
        Dais = () => _worldCarrierInputState?.Dais ?? 0, NuggetType = () => GameAux.NuggetTypeBox.Value,
        DaisType = () => GameAux.DaisTypeBox.Value, Assertion = assertion, Send = (target, packet) => _ = SendMissionRequest(target, packet),
    });

    /// <summary>서식의 첫 자리만 바꾼다. 번역문이 자리 순서를 바꾸지 않는다는 원문 printf 전제와 같다.</summary>
    private static string ReplaceFirst(string pattern, string mark, object value)
    {
        int at = pattern.IndexOf(mark, StringComparison.Ordinal);
        return at < 0 ? pattern : string.Concat(pattern.AsSpan(0, at), Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture), pattern.AsSpan(at + mark.Length));
    }

    /// <summary>원문의 256바이트 칸을 넘는 행을 거부한다.</summary>
    private static string Bounded(string text) => text.Length < 256 ? text : throw new InvalidDataException("기술 목록의 원문 256BYTE 서식 범위");
}

/// <summary>희생 보상 창이 빌리는 메뉴 작성·번역·랭크 장치다.</summary>
/// <remarks>2026-12-25 DN 2.460에서 추가했다.</remarks>
public sealed class SacrificeMenuDevices
{
    /// <summary>현재 언어로 번역해 글꼴 바이트 글로 돌려준다.</summary>
    public required Func<string, string> Translate { get; init; }
    /// <summary>메뉴 행 추가다. 글, 명령, 인자, 고를 수 있는지 순서다.</summary>
    public required Action<string, uint, uint, bool> Item { get; init; }
    /// <summary>구분선 추가다.</summary>
    public required Action Separator { get; init; }
    /// <summary>현재 메뉴를 제단에 붙인다.</summary>
    public required Action<uint> Reference { get; init; }
    /// <summary>현재 랭크다.</summary>
    public required Func<uint> Rank { get; init; }
    /// <summary>랭크 상한이다.</summary>
    public required Func<int> MaximumRank { get; init; }
    /// <summary>원문 진단 줄 번호다.</summary>
    public required Action<uint> Assertion { get; init; }
}
