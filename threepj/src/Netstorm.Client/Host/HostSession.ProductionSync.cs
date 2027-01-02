using System.Buffers.Binary;
using Netstorm.Core.Original;

namespace Netstorm.Client.Host; // Source의 실제 Session 설치 관문과 같은 생산 동기화 본체다.

/// <summary>생산 UI가 현재 Session의 준비된 Deck/기술/내용물만 사용하게 한다.</summary>
public sealed partial class HostSession
{
    /// <summary>전체 Source 적재/이동/커서 설치가 끝난 실제 공개 값이다. 현재 부분 적재는 이 값을 쓰지 않는다.</summary>
    private bool _nativeLoaded = false;
    /// <summary>직접 미션의 실제 World 적재 완료 값이다. 원문 Session::loaded와 같은 생산 유지·갱신 관문에 쓴다. (2026-12-18 2.273)</summary>
    private bool _missionWorldLoaded;
    /// <summary>직접 미션의 실제 월드 적재가 성공한 뒤 한 번 공개한다.</summary>
    public void CompleteMissionWorldLoad() => _missionWorldLoaded = true;
    /// <summary>기존 Editor 후반 UI 설치의 한정 동기 범위다. 실제 설치 부모 연결 전에는 BSS0이다.</summary>
    private bool _editorUiInstalling = false;
    /// <summary>파일 전 State1/2/6 HUD 설치의 한정 동기 범위다. 실제 prefix 부모 연결 전에는 BSS0이다.</summary>
    private bool _editorPrefixUiInstalling = false;
    /// <summary>같은 실제 Deck/물리/검색 전역을 사용하는 Source43df80이다.</summary>
    private RawProductionSync? _worldProductionSync;
    /// <summary>실제 Session 커서 부모의 Cancel 장치다. 누락을 빈 성공으로 바꾸지 않는다.</summary>
    private Action? _productionCancelCursor;

    /// <summary>Source Cursor getter와 같은 설치 관문 뒤 실제 커서 부모만 호출한다.</summary>
    public void CancelProductionCursor()
    {
        if (!_nativeLoaded && !_missionWorldLoaded && !_editorUiInstalling) throw new InvalidOperationException("설치 전 실제 커서 요청"); // 적재를 마친 미션 월드도 커서가 설치돼 있다(2.296).
        // 커서를 설치한 적 없는 미션 월드(메뉴 데모처럼 사용자가 아직 아무것도 열지 않은 경우)는 잡은 항목이 없어 취소할 것이 없다(2.296).
        if (!_editorUiInstalling && !HasCursorRuntimeForState) return;
        (_productionCancelCursor ?? throw new InvalidOperationException("생산 동기화 실제 커서 미설치"))();
    }

    /// <summary>생산 항목을 같은 세션의 설치된 실제 커서로 취득한다.</summary>
    /// <param name="sid">취득할 현재 내용물 SID다.</param>
    /// <param name="flags">원본 생산 입력이 전달한 취득 플래그다.</param>
    public void TakeProductionCursor(int sid, uint flags)
    {
        if (!_nativeLoaded && !_missionWorldLoaded && !_editorUiInstalling) throw new InvalidOperationException("설치 전 실제 커서 요청"); // 적재를 마친 미션 월드도 커서가 설치돼 있다(2.296).
        TakeCursor(sid, flags);
    }

    /// <summary>전체 loaded 또는 실제 두 Editor UI 동기 범위에서만 같은 현재 생산 본체를 호출한다.</summary>
    public void SynchronizeProductionContents()
    {
        if (!_nativeLoaded && !_missionWorldLoaded && !_editorUiInstalling && !_editorPrefixUiInstalling) throw new InvalidOperationException("설치 전 생산 패널 갱신");
        (_worldProductionSync ?? throw new InvalidOperationException("Session 실제 생산 동기화 본체 미설치")).Synchronize();
    }

    /// <summary>실제 적재 관문과 현재 변경 알림을 거쳐 같은 Deck과 내용물을 갱신한다.</summary>
    /// <returns>현재 변경 알림을 소비하고 동기화했으면 참이다.</returns>
    /// <remarks>cpppj RawCampaignSession::UpdateProductionContents의 순서를 따르며 부분 적재를 완료로 취급하지 않는다.</remarks>
    public bool UpdateProductionContents() => HostProductionUpdate.Update(_nativeLoaded || _missionWorldLoaded, OwnerMode, TerrainBookkeeping.ProductionDirtyBox,
        () => PlayerWorld.CurrentTechnology(), () => WorldProduction.Refresh(MissionPlayer.TemplateOwner), SynchronizeProductionContents);

    /// <summary>기존 Source 생산 모듈 준비 위치에서 같은 실제 장치로 본체만 만들며 loaded를 공개하지 않는다.</summary>
    private RawProductionSync CreateProductionSync(RawPlayerWorld player, RawProductionDeck deck, RawCarrierPreDestroy carrier, RawContainedCreate create, IReadOnlyList<OriginalTypeRecord> types, ContainedFinderState finder)
    {
        return new(Pool, types, finder, new() { LocalOwner = () => MissionPlayer.BattleOwner, FullDeck = () => Gameplay.FullDeckBox.Value }, new()
        {
            Deck = () => deck.Bytes(deck.Get(MissionPlayer.TemplateOwner)), Technology = player.CurrentTechnology,
            Temple = owner =>
            {
                if (owner >= 9) throw new ArgumentOutOfRangeException(nameof(owner), "생산 동기화 현재 Player 범위");
                return BinaryPrimitives.ReadUInt32LittleEndian(PlayerRecords.AsSpan((int)owner * 180 + 0x7c)) != 0;
            },
            CancelCursor = CancelProductionCursor, Destroy = (sid, flags) => DestroyWorldObject(unchecked((int)sid), flags),
            FindKind = (parent, mask, kind, index) =>
            {
                int form = carrier.FindContained(unchecked((int)parent), mask, kind, index);
                return form == 0 ? 0u : BinaryPrimitives.ReadUInt16LittleEndian(Pool.Slot(form)[18..]);
            },
            Create = (parent, kind, quantity, flags, attach, quality) => unchecked((uint)create.Create(unchecked((int)parent), kind, quantity, flags, attach, quality)),
            Assertion = text => Console.Error.WriteLine("생산 동기화 원본 진단: " + text),
        });
    }
}
