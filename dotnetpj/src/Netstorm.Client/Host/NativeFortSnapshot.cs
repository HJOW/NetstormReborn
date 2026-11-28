using System.Buffers.Binary;
using Netstorm.Core.Original;

// 같은 장기 Template/Player/Pool의 원문 저장 자식을 동기 호출별 stream 수명에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>cpppj/src/client/NativeFortSnapshot.cpp의 실제 장치와 전체 Fort/Battle 저장 부모 조립이다.</summary>
public sealed partial class NativeFortSnapshot
{
    /// <summary>모든 현재 저장 조회에 사용하는 같은 장기 Surface다.</summary>
    public ClientSurfaceGlobals Surface { get; }
    /// <summary>9개 헤더와 실제 manager/stream/State의 장기 소유자다.</summary>
    public CampaignTemplateStorage Templates { get; }
    /// <summary>World 모듈을 만들거나 반납하지 않는 같은 실제 Deck 뷰다.</summary>
    public NativeFortProductionDeck Production { get; }
    /// <summary>같은 실제 State getter의 최소 확장과 초기화만 연결한다.</summary>
    private readonly RawPlayerTemplateState _state;
    /// <summary>이번 저장 객체가 받은 실제 stream의 manager/노드/생성 수명이다.</summary>
    private readonly List<TemplateWriteStream> _streams = [];
    /// <summary>전체 부모에 연결한 실제 장기 owner다. 독립 child 검사에서는 선택 전까지 필요하지 않다.</summary>
    private readonly NativeFortSnapshotDevices? _devices;

    /// <summary>현재 owner만 빌리며 생성 시 저장·Player 초기화·Deck 할당·RNG·시각을 실행하지 않는다.</summary>
    public NativeFortSnapshot(ClientSurfaceGlobals surface, CampaignTemplateStorage templates, Func<string, int> configuration,
        Action<Span<byte>>? allocation = null, NativeFortSnapshotDevices? devices = null)
    {
        ArgumentNullException.ThrowIfNull(templates);
        if (devices is not null && !ReferenceEquals(devices.State.Templates, templates))
            throw new ArgumentException("Native snapshot의 같은 실제 Template owner 필요", nameof(devices));
        _devices = devices;
        Production = new(surface, configuration, allocation); Surface = surface; Templates = templates;
        _state = new(OriginalEdition.Patch1078, templates.Headers, templates.SelectState, templates.Name,
            () => templates.SerializationGlobals.LoadingDepth, value => templates.SerializationGlobals.LoadingDepth = value,
            () => surface.Storage.Links.Mission, StateAssertion, value => templates.SerializationGlobals.LoadingDepth = value);
        _state.BindInitialization(new() { Bytes = (_, bytes) => (allocation ?? ClientAllocationBytes.ReadCurrent)(bytes), Replace = templates.InitializeState });
        _state.BindMinimumSize(templates.EnsureStateSize);
        _state.BindFileSave(NotifySave);
    }

    /// <summary>원본 Template.cpp의 State 진단을 중앙 장치에 원래 식/행으로 전달한다.</summary>
    private void StateAssertion(PlayerTemplateStateAssertion reason)
    {
        (string expression, uint line) = reason switch
        {
            PlayerTemplateStateAssertion.DotFileName => ("tm->fileName[0] != '.'", 0x1c1u),
            PlayerTemplateStateAssertion.MineTransientFlag => ("0", 0x1c3u),
            PlayerTemplateStateAssertion.InMissionSave => ("!inMission", 0x1c6u),
            PlayerTemplateStateAssertion.MissingNotifyTemplate => ("tm", 0x1c7u),
            _ => ("tm", 0x1fcu),
        };
        Surface.Storage.AssertDisplay(expression, @"\Ns\O\Template.cpp", line);
    }
    /// <summary>고정 this 슬롯의 현재 manager만 읽으며 모드/loaded를 선행 검사하지 않는다.</summary>
    private uint Manager(int slot)
    {
        if (slot < 0 || slot >= 9) throw new ArgumentOutOfRangeException(nameof(slot), "Native 저장 Template9 물리 범위 부족");
        return BinaryPrimitives.ReadUInt32LittleEndian(Templates.Headers.Span.Slice(slot * 20, 4));
    }
    /// <summary>새 Create의 실제 반환 수명을 현재 manager.current와 분리해 보관한다.</summary>
    private uint Create(uint slot, uint manager, string name)
    {
        CheckManager(slot, manager);
        return Remember(Templates.CreateSection(slot, name));
    }
    /// <summary>고정 슬롯의 현재 manager와 선택한 실제 저장소 별칭을 확인한다.</summary>
    private void CheckManager(uint slot, uint manager)
    {
        if (manager != Manager(unchecked((int)slot))) throw new InvalidOperationException("Native 저장 고정 슬롯 현재 manager 불일치");
    }
    /// <summary>Create/Select의 반환 당시 stream 수명을 같은 목록에 보관한다.</summary>
    private uint Remember(TemplateWriteStream stream)
    {
        if (stream.Manager == 0 || stream.Section == 0) return 0;
        _streams.Add(stream); return checked((uint)_streams.Count);
    }
    /// <summary>반환 당시 같은 stream만 찾으며 다른 현재 선택이나 새 생성 수명으로 교체하지 않는다.</summary>
    private TemplateWriteStream Resolve(uint token) => token == 0 || token > _streams.Count
        ? throw new ArgumentOutOfRangeException(nameof(token), "Native 저장의 실제 stream 참조 부족") : _streams[(int)token - 1];
    /// <summary>같은 실제 stream의 일반 writer를 사용한다.</summary>
    private void Write(uint token, ReadOnlySpan<byte> bytes) => Templates.WriteSection(Resolve(token), bytes);
    /// <summary>같은 실제 stream의 현재16BYTE/버퍼만 동기 빌린다.</summary>
    private void Access(uint token, Action<Span<byte>, MemStreamHooks> operation) => Templates.AccessSection(Resolve(token), (fields, memory) => operation(fields, memory));

    /// <summary>원본 TypeNames/Deck 진단을 같은 중앙 장치에 전달하며 정상 복귀 뒤 본체를 계속한다.</summary>
    private void BasicsAssertion(FortSnapshotAssertion reason)
    {
        (string expression, string file, uint line) = reason switch
        {
            FortSnapshotAssertion.MissingNamesTemplate => ("tm", @"\Ns\O\Template.cpp", 0x24au),
            FortSnapshotAssertion.NamesNotMine => ("isMine()", @"\Ns\O\Template.cpp", 0x24bu),
            FortSnapshotAssertion.MissingDeckTemplate => ("tm", @"\Ns\O\Template.cpp", 0x4c4u),
            _ => ("pos+length <= alloc", @"c:\ns\o\memstream.h", 0x24u),
        };
        Surface.Storage.AssertDisplay(expression, file, line);
    }
    /// <summary>기존 순수 본체가 현재 State/TYPE/Player Deck과 같은 stream에만 접근하도록 조립한다.</summary>
    private FortSnapshotBasicsHooks Basics(uint slot) => new()
    {
        Manager = Manager, Assertion = BasicsAssertion, CurrentTemplateOwner = () => Surface.Gameplay.Player.TemplateOwner,
        Create = (manager, name) => Create(slot, manager, name),
        Write = Write, Access = Access, State = selected => _state.Get(selected),
        TypeName = type => type < 0 || type >= Surface.Storage.Types.Count
            ? throw new ArgumentOutOfRangeException(nameof(type), "Native 저장 TypeNames의 현재 TYPE 범위 부족") : Surface.Storage.Types[type].Name,
        RefreshDeck = Production.Refresh, GetDeck = Production.Get, Deck = token => Production.Bytes(token).Span,
    };
    /// <summary>현재 State+17 관문과 현재 TYPE 이름을 기존 전체 TypeNames 부모로 저장한다.</summary>
    public void TypeNames(uint slot)
    {
        int count = Surface.Storage.Types.Count;
        uint owner = Surface.Gameplay.Player.TemplateOwner;
        RawFortSnapshotBasics.SnapshotFortTypeNames(unchecked((int)slot), in owner, in count, Basics(slot));
    }
    /// <summary>현재 owner의 Deck 재계산/같은 반환 stream 쓰기를 기존 전체 Deck 저장 부모로 실행한다.</summary>
    public void Deck(uint slot) => RawFortSnapshotBasics.SnapshotFortDeck(unchecked((int)slot), Basics(slot));
}
