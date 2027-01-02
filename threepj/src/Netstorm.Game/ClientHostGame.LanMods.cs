using Netstorm.Client.Host.Modding;
using Netstorm.Net;

// LAN 대기실에서 고정한 모드를 전투의 입장 합의와 모드 실행기에 잇는다.
// 근거: cpppj src/client/UberLan.inc·UberGump.cpp의 modLanBattle_ 처리다. 2026-12-25 DN 2.457(MOD-5b2·5b3)에서 추가했다.
namespace Netstorm.Client.Host;

/// <summary>게임 창을 담당하는 부분 클래스다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>대기실을 열 때 고정한 모드다. 모드를 쓸 수 없는 실행이면 null이다.</summary>
    private ModLanSnapshot? _lanFrozen;

    /// <summary>현재 LAN 전투의 모드 합의다. 켜진 모드가 없는 전투면 null이다.</summary>
    private ModLanBattle? _modLanBattle;

    /// <summary>다음 LAN 전투 설치에 넘길 참가자 포트·전투 식별자·모드다. 다시 들어올 때는 합의했던 난수 초깃값과 오류 목록도 담는다.</summary>
    private (LanBattleRoutes Routes, uint BattleId, ModLanSnapshot Mods, uint? Seed, IReadOnlyCollection<string> Faulted)? _lanModStart;

    /// <summary>입장이 거부된 원인이다. 메인 메뉴가 열리면 한 번 알린다.</summary>
    private string? _lanFailure;

    /// <summary>지금 켜진 모드를 대기실용으로 고정한다. 모드 목록이 없으면 신뢰 원문을 읽지 않고 빈 구성을 쓴다.</summary>
    /// <returns>고정한 모드다. 고정 시각·입력 스크립트 검사 실행이면 null이다.</returns>
    private ModLanSnapshot? FreezeLanMods()
    {
        if (!ModsAllowed) return null;
        return _modManager is not null || File.Exists(ModStore.StatePath(UserDataRoot.Resolve())) ? Manager().FreezeForLan() : ModLanSnapshot.Empty;
    }

    /// <summary>새 LAN 전투의 모드 합의를 만들고, 전송이 소켓을 열기 전에 입장 정책을 지정한다.</summary>
    /// <param name="host">주최자인지다.</param>
    /// <param name="transport">방금 만든 전투 전송이다.</param>
    private void PrepareLanModBattle(bool host, CompositeMissionTransport transport)
    {
        _lanContext = null;
        if (_lanModStart is not { } start) return;
        _lanModStart = null;
        _lanContext = new(start.Routes, start.BattleId, start.Mods); // 저장·재접속이 이 전투의 것인지 대조한다. 2026-12-25 DN 2.458(MOD-5b4)
        if (start.Mods.Packages.Count == 0) return;
        var battle = new ModLanBattle(start.Mods, start.BattleId, host, start.Seed, recovery: start.Seed is not null);
        // 앞선 전투에서 오류로 꺼진 모드는 다시 들어와도 켜지 않는다.
        foreach (ModPackageResult package in start.Mods.Packages) if (start.Faulted.Contains(package.Id)) battle.MarkFault(package.Id, package.Normalized);
        _modLanBattle = battle;
        transport.SetModAdmission(battle.Policy()!);
        _ = Mods();
    }

    /// <summary>주최자의 섬 밀도까지 정한 뒤, 접속을 받기 전에 게임 난수 상태를 모드의 초깃값으로 복사한다.</summary>
    /// <param name="session">방금 준비한 전투다.</param>
    /// <param name="host">주최자인지다.</param>
    private void FreezeLanModSeed(HostSession session, bool host)
    {
        if (host && _modLanBattle is { Seed: null } battle) battle.FreezeHostSeed(session.Game.State());
    }

    /// <summary>다시 들어올 전투에 저장에서 확인한 참가자 포트와 모드 합의를 넘긴다. 월드를 반납하기 전에 부른다.</summary>
    /// <returns>참가자별 포트다. LAN 전투의 저장이 아니면 null이다.</returns>
    private LanBattleRoutes? CarryLanModBattle()
    {
        LanRecoveryCapsule? restored = _lanRestored;
        _lanRestored = null;
        _lanModStart = restored is null ? null : (restored.Routes, restored.BattleId, restored.Mods, restored.Seed, restored.Faulted);
        return restored?.Routes ?? _lanContext?.Routes;
    }

    /// <summary>전투를 반납할 때 모드 합의를 끝낸다. 모드의 종료 사건을 보낸 뒤에 부른다.</summary>
    private void RetireLanModBattle()
    {
        // 재접속을 예약한 뒤 종료 사건에서 난 오류도 다음 전투로 넘긴다. 2026-12-25 DN 2.458(MOD-5b4)
        if (_modLanBattle is { } ending && _lanModStart is { Seed: not null } next && next.BattleId == ending.BattleId)
            _lanModStart = next with { Faulted = [.. next.Faulted.Union(ending.Faulted)] };
        RetireLanRecovery();
        _lanContext = null;
        _modLanBattle?.Dispose();
        _modLanBattle = null;
    }

    /// <summary>주최자가 입장을 거부했으면 전투를 그만두고 메인 메뉴로 돌아간다.</summary>
    private void PollLanModFailure()
    {
        if (_modLanBattle?.TakeFailure() is not { } cause) return;
        _lanFailure = cause;
        RequestNativeMainMenu();
    }

    /// <summary>메인 메뉴가 열린 뒤 입장 거부 원인을 한 번 알린다.</summary>
    private void ShowLanModFailure()
    {
        if (_lanFailure is not { } cause) return;
        _lanFailure = null;
        var menu = _menuInput ?? throw new InvalidOperationException("LAN 입장 거부 안내의 실제 메뉴 입력 없음");
        menu.ShowNotice($"<h2>MOD LAN</h2><p>{LanHtmlText(ModLanErrorText.Describe(cause, TranslateOuter))}\n$Button={TranslateOuter("Back")},Tell,Blank\n");
    }
}
