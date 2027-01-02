using System.Buffers.Binary;
using Netstorm.Assets;
using Netstorm.Core.Original;

// 원문 MissionStart의 로컬 기술 초기화를 실제 Player 내용물·ContainedForm 사슬에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>현재 Player의 시작 기술 내용물(ContentForm 타입6)을 실제 세션 장치로 채운다.</summary>
public sealed partial class HostSession
{
    /// <summary>현재 세션의 공유 PlayerTechnology 본체다. 같은 시작 기술 초기화 뒤 재사용한다.</summary>
    private RawPlayerTechnology? _worldPlayerTechnology;

    /// <summary>현재 로컬 소유자의 기술을 비운 뒤 미션 시작 기술 목록을 순서대로 추가한다.</summary>
    /// <param name="players">현재 미션 플레이어 목록이다.</param>
    /// <param name="typeTable">현재 실제 TYPE 이름 조회 표다.</param>
    /// <remarks>2026-12-18 2.273에서 R4-2c ContentForm(6) CPP 누락을 원문 시작 순서로 해결하려고 추가했다.
    /// 근거: cpppj RawMissionStart.cpp 43~44행의 clearTechnology/addTechnology와 RawCampaignSession.cpp 3146~3149행의 기술 본체 조립이다.</remarks>
    public void StartLocalPlayerTechnology(MissionPlayers players, RiftTypeTable typeTable)
    {
        ArgumentNullException.ThrowIfNull(players); ArgumentNullException.ThrowIfNull(typeTable);
        int owner = checked((int)MissionPlayer.BattleOwner);
        if (owner < 1 || owner > MissionPlayers.PlayerCount) throw new ArgumentOutOfRangeException(nameof(players), "시작 기술 현재 로컬 소유자 범위 오류");
        IReadOnlyList<OriginalTypeRecord> types = _terrainPopTypes ?? throw new InvalidOperationException("시작 기술 실제 TYPE 표 미연결");
        RawContainedCreate create = _fortContained ?? throw new InvalidOperationException("시작 기술 실제 내용물 생성 미연결");
        // 같은 Player·Carrier finder·내용물 생성 몸체를 원문과 같이 빌린다.
        RawPlayerTechnology technology = _worldPlayerTechnology ??= new RawPlayerTechnology(PlayerWorld, PriestWorld.Carrier, create, types,
            RawPlayerTechnology.BindPlayerTechnologyTypes(typeTable, new PlayerTechnologyHooks
            {
                Assertion = where => throw new InvalidOperationException($"시작 기술 실제 TYPE 진단 미연결: {where}"),
                Destroy = DestroyWorldObject,
                UnknownTechnology = name => Console.Error.WriteLine("알 수 없는 기술 항목을 건너뜀: " + name),
            }));
        technology.Clear(owner);
        technology.AddList(owner, players.Players[owner].StartingTech);
    }
}
