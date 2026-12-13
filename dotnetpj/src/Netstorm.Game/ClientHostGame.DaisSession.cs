using Netstorm.Core.Original;

// R6-G2 Dais·룬 진입점의 제품 결선이다.
namespace Netstorm.Client.Host;

/// <summary>Dais 진입점 17종·룬 진입점 2종을 실제 Game 장치에 잇고 의식 수명 2종을 연결한다.
/// 근거: cpppj RawCampaignSession.cpp 3772행·3824~3825행·3939행 ConnectRitual 위치와 RawCampaignRitual.inc 92~159행 조립.
/// 2026-12-13 R6-G2에서 추가했다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>Dais·룬 진입점을 실제 Game 장치에 결선하고 공유 의식 슬롯을 연결한다.
    /// 본체가 아직 없는 갈래(로컬 기술·의식 뒤 갱신·비로컬 SP/타입·지연 소리 사슬)는 호출 시 명시 실패를 유지한다.</summary>
    /// <param name="session">결선할 미션 세션이다.</param>
    /// <param name="audio">실제 장기 음향이다.</param>
    /// <param name="menuInput">실제 메뉴 입력(Tell)이다.</param>
    /// <param name="definitions">같은 순서의 실제 자산 정의다. 경로 메타 조회에 쓴다.</param>
    private void BindNativeDaisSessionEntryPoints(HostSession session, HostMissionAudio audio, HostMenuInput menuInput, IReadOnlyList<RiftTypeDefinition> definitions)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(audio);
        ArgumentNullException.ThrowIfNull(menuInput);
        ArgumentNullException.ThrowIfNull(definitions);
        // Dais 위치 음향은 같은 장기 음향의 위치 재생에 잇는다. 근거: cpppj 3772행 hooks playAt 조립.
        session.BindDaisSoundAt((x, y, name, loop) => audio.PlayEffectAt(x, y, name, loop));
        // Dais 희생 종료 음성은 같은 실제 입력 명령 큐에 cue를 넣는다. 근거: cpppj Ritual.inc 126행 dais stopVoice와 452fe0 입력 명령 큐다.
        session.BindDaisStopVoice((cue, first, second) => _driver.Input.PushCommand(cue, unchecked((int)first), unchecked((int)second)));
        // Dais 희생 안내는 같은 실제 Tell 소비자에 Stormpower/AltarUpgrade 키로 잇는다. 근거: cpppj Ritual.inc 130~132행 dais chat과 원본 4cf960 Tell wrapper.
        session.BindDaisChatNotice(notice =>
        {
            if (notice.Kind != DaisChatKind.Stormpower && notice.Kind != DaisChatKind.Upgrade) throw new InvalidOperationException("멀티플레이 희생 사망 안내 미연결");
            menuInput.ShowTell(notice.Kind == DaisChatKind.Stormpower ? "SacrificeForStormpower" : "AltarUpgrade");
        });
        // Dais 경로 종류·메타 조회는 같은 실제 사제 월드·자산 정의에 잇는다. 근거: cpppj Ritual.inc 114~115행 dais processType·pathMetadata 조립.
        session.BindDaisProcessType(type => session.PriestWorld.MovementProcessType(type));
        session.BindDaisPathMetadata(sid =>
        {
            uint type = session.Pool.Slot(sid)[RawSidPool.TypeOffset];
            RiftTypeDefinition definition = definitions[(int)type - 70];
            return new RawPathStartType((float)definition.Number("speed")!.Value, (float)definition.Number("turningSpeed")!.Value, definition.SpecialFrames.DefaultFrame);
        });
        // Dais 경로 막힘 정리는 같은 실제 건설 밀어내기에 잇는다. 근거: cpppj 3824~3825행 startBlocked·arrivalBlocked 겹침 정리(Displace) 조립.
        session.BindDaisClearBlocked((point, type, owner) => { _ = session.DisplaceConstructionUnits(point.X, point.Y, type, owner); });
        // Dais·룬 의식 예약·부착의 실제 몸체가 없어 명시 실패를 유지한다. 근거: 학습·갱신·보충 본체는 후속 단위에서 잇는다.
        session.BindDaisLocalType(_ => throw new InvalidOperationException("Dais 로컬 기술 획득 본체 미연결(R6 후속)"));
        session.BindDaisRefreshLocal(() => throw new InvalidOperationException("Dais 의식 뒤 갱신 본체 미연결(R6 후속)"));
        session.BindDaisNormalizeForeignSp(_ => throw new InvalidOperationException("Dais 비로컬 SP 변환 본체 미연결(R6 후속)"));
        session.BindDaisGrantForeignType((_, _) => throw new InvalidOperationException("Dais 비로컬 타입 획득 본체 미연결(R6 후속)"));
        // Dais 지연 소리 사슬의 실제 SoundProcess 본체가 없어 명시 실패를 유지한다. 근거: cpppj Ritual.inc 101행 dais 조립, 실제 종단은 R6 소리 본문에서 잇는다.
        session.BindDaisReserveSound(() => throw new InvalidOperationException("Dais 지연 소리 예약 본체 미연결(R6 후속)"));
        session.BindDaisLoadSound((_, _, _) => throw new InvalidOperationException("Dais 지연 소리 조회 본체 미연결(R6 후속)"));
        session.BindDaisAttachSound((_, _, _, _) => throw new InvalidOperationException("Dais 지연 소리 부착 본체 미연결(R6 후속)"));
        session.BindDaisSetSoundStart((_, _) => throw new InvalidOperationException("Dais 지연 시각 본체 미연결(R6 후속)"));
        session.BindDaisWallSeconds(() => throw new InvalidOperationException("Dais 벽시계 본체 미연결(R6 후속)"));
        // 의식 수명 호출자를 연결한다. 설치 사슬 안이 아니라 게임 플로우 위치에서 부른다. 근거: cpppj 3939행 ConnectRitual() 위치(2.035 기각 판정).
        session.ConnectDaisRitualBodies();
        session.ConnectRuneRegularBodies();
    }
}
