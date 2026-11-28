using Netstorm.Core.Original;

// 같은 실제 장부/State/파일 장치와 기존 모든 저장 child를 전체 원문 부모에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>전체 Fort/Battle/현재 선택 wrapper와 Notify의 실제 결선이다.</summary>
public sealed partial class NativeFortSnapshot
{
    /// <summary>실제 선택된 저장 위치에서만 전체 장기 장치 부재를 알린다.</summary>
    private NativeFortSnapshotDevices Devices => _devices ?? throw new InvalidOperationException("Native 전체 snapshot의 실제 장기 장치 미설치");

    /// <summary>같은28개 실제 장부의 현재 count를 기존 Badges 전체 저장 본체에 제공한다.</summary>
    public void Badges(uint slot, FortBadgesGlobalsOwner badges)
    {
        RawFortBadgesSave.SaveFortBadges(unchecked((int)slot), new()
        {
            Manager = Manager, Create = (manager, name) => Create(slot, manager, name), Access = Access,
            Count = type => RawFortBadgesSave.ReadFortBadgeCount(badges.RecordsReadOnly(), type),
            Assertion = reason => Surface.Storage.AssertDisplay(reason == FortBadgesSaveAssertion.MissingTemplate ? "tm" : "pos+length <= alloc",
                reason == FortBadgesSaveAssertion.MissingTemplate ? @"\Ns\O\Template.cpp" : @"c:\ns\o\memstream.h", (uint)reason),
        });
    }
    /// <summary>현재 실제 이미지·읽기 전용 설정·Player/숨김 표를 같은 저장 위치에서 읽고 실제 writer를 호출한다.</summary>
    private void NotifySave(uint slot)
    {
        NativeFortSnapshotDevices devices = Devices;
        Templates.SaveFile(slot, new()
        {
            ReadOnlyForts = () => devices.State.ReadOnlyForts.Value,
            LocalOwner = () => Surface.Gameplay.Player.BattleOwner,
            HiddenPlayers = () => Surface.Gameplay.BattleOptions.AsMemory(0x3e, 9),
        }, new()
        {
            TypeCount = () => checked((uint)Surface.Storage.Types.Count),
            Assertion = reason => Surface.Storage.AssertDisplay(reason == FortImageAssertion.TypeCount ? "numTypes < 256"
                : reason == FortImageAssertion.SectionCapacity ? "destStream.pos + s->end < destStream.alloc" : "pos+length <= alloc",
                reason == FortImageAssertion.TypeCount ? @"\Ns\O\Template.cpp" : reason == FortImageAssertion.SectionCapacity
                    ? @"\Ns\O\Datamanager.cpp" : @"c:\ns\o\memstream.h",
                reason == FortImageAssertion.TypeCount ? 0xdau : reason == FortImageAssertion.SectionCapacity ? 0xbeu : 0x24u),
        }, devices.Files.Writer());
    }
    /// <summary>이름/State caller가 요구하는 원래 Changed/Notify만 실행하고 전체 snapshot을 앞당기지 않는다.</summary>
    public void Notify(uint slot) => _state.Changed(slot);

    /// <summary>현재 장기 owner와 같은 child를 두 원문 부모가 각각 원래 순서로 선택하게 한다.</summary>
    private FortSnapshotParentHooks ParentHooks(uint slot) => new()
    {
        Manager = Manager, Create = (manager, name) => Create(slot, manager, name),
        TypeNames = selected => TypeNames(unchecked((uint)selected)), TechnologyParent = CurrentTechnology,
        Technology = (parent, token) => NativeFortContentSave.Save(Surface, Templates, parent, Resolve(token)),
        Objects = selected => Objects(unchecked((uint)selected)), Territory = selected => Territory(unchecked((uint)selected), Devices.Sp.Random),
        Deck = selected => Deck(unchecked((uint)selected)),
        Money = token => RawFortMoneySave.SaveFortMoney(token, Devices.Sp.Random, Write),
        Mission = token =>
        {
            FortMissionSaveHooks mission = Devices.Mission;
            RawFortMissionSave.SaveFortMission(token, new()
            {
                Current = mission.Current, Name = mission.Name, Field = mission.Field, Write = (target, bytes) => Write(target, bytes),
                Assertion = _ => Surface.Storage.AssertDisplay("s", @"\Ns\O\Template.cpp", 0x9b),
            });
        },
        Badges = selected => Badges(unchecked((uint)selected), Devices.State.FortBadges),
        CoreData = selected => CoreData(unchecked((uint)selected), Devices.Sp, Devices.State.FortCoreSeed),
        Notify = selected => Notify(unchecked((uint)selected)),
        Assertion = reason => Surface.Storage.AssertDisplay(reason switch
        {
            FortSnapshotParentAssertion.NotFortMode => "inFortMode", FortSnapshotParentAssertion.NotBattleMode => "inBattleMode",
            FortSnapshotParentAssertion.FortNotMine or FortSnapshotParentAssertion.BattleNotMine => "isMine()", _ => "tm",
        }, @"\Ns\O\Template.cpp", (uint)reason),
    };
    /// <summary>같은 현재 owner/두 모드의 값은 각 원문 소비 위치에서 다시 읽는다.</summary>
    private FortSnapshotParentGlobals ParentGlobals() => new()
    {
        TemplateOwner = () => Surface.Gameplay.Player.TemplateOwner,
        Fort = () => Surface.Storage.OwnerMode.Fort ? 1u : 0u, Battle = () => Surface.Storage.OwnerMode.Battle ? 1u : 0u,
    };
    /// <summary>전체 Fort 부모를 같은 실제 Template와 장기 child에 실행한다.</summary>
    public void Fort(uint slot) => RawFortSnapshotParent.SnapshotFortTemplate(unchecked((int)slot), ParentGlobals(), ParentHooks(slot));
    /// <summary>전체 Battle 부모를 같은 실제 Template와 장기 child에 실행한다.</summary>
    public void Battle(uint slot) => RawFortSnapshotParent.SnapshotBattleTemplate(unchecked((int)slot), ParentGlobals(), ParentHooks(slot));
    /// <summary>각 전체 저장을 별도 동기 호출로 실행해 반환 뒤 현재 모드/owner를 재조회한다. manager 선행 관문은 선택한 wrapper에서만 수행한다.</summary>
    public void Current(bool onlyIfPresent)
    {
        if (onlyIfPresent)
        {
            uint owner = Surface.Gameplay.Player.TemplateOwner;
            if (Manager(unchecked((int)owner)) == 0) return;
            if (Surface.Storage.OwnerMode.Battle) { Battle(owner); owner = Surface.Gameplay.Player.TemplateOwner; }
            if (Surface.Storage.OwnerMode.Fort) Fort(owner);
        }
        else
        {
            if (Surface.Storage.OwnerMode.Battle) Battle(Surface.Gameplay.Player.TemplateOwner);
            if (Surface.Storage.OwnerMode.Fort) Fort(Surface.Gameplay.Player.TemplateOwner);
        }
    }
}
