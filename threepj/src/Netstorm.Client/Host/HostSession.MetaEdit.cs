// 메타 편집 owner 따라가기와 다리 순환을 실제 세션 장치에 연결한다.
using Netstorm.Client.Input;
using Netstorm.Core.Original;

// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 HostSession 형식이 있다.
namespace Netstorm.Client.Host;

// 실제 메타 Session의 편집 owner·소유자·다리 본체다. 2026-12-08 H-1f3a3c1d2에서 추가했고 d3(다리 순환)을 이었다.
public sealed partial class HostSession
{
    /// <summary>같은 실제 Pool의 owner를 읽어 현재 Player Core를 고르고 월드 다시 그리기를 올린다.</summary>
    /// <param name="sid">따라갈 객체 SID다.</param>
    /// <remarks>사용법은 메타 우클릭 편집 선택과 편집 후처리 끝에서 호출한다. 원문 `RawCampaignSession::FollowObjectOwner`(004d5290 뒤 `FollowEditorObjectOwner`와 같은 Player Core 선택·0059a8b0 증가)와 같고 미니맵 갱신(005949d4)과 구별한다. 근거: cpppj `client/RawCampaignSession.cpp:5672~5678`·`client/ObjectOwnerCommands.cpp:25~29`다.</remarks>
    public void FollowObjectOwner(uint sid)
    {
        RequireWorldEffectLifetime();
        uint revision = _islandChanged.Value;
        ObjectOwnerCommands.FollowEditorObjectOwner(Pool, sid, ref revision, (owner, template) => Gameplay.CoreData.Select(MissionPlayer, OwnerMode.Challenge ? 1u : 0u, owner, template));
        _islandChanged.Value = revision;
    }

    /// <summary>같은 풀·현재 TYPE·프레임·난수·표시 장치로 편집 다리 품질을 순환한다.</summary>
    /// <param name="sid">순환할 다리 SID다. 원문처럼 0도 마지막 Hard 하위에 전달한다.</param>
    /// <remarks>사용법은 같은 소유자 다리를 Ctrl로 고른 편집 후처리에서 호출한다. 20→Normal·40→Cracked(없으면 Normal)·나머지→Hard 순환이며 Editor·소유자는 입력 부모가 판정한다. 근거: cpppj `client/RawCampaignSession.cpp:4838~4844`·`o/RawBridgeEditor.cpp:68~80`·`o/Bridge.cpp:154~167`다. 2026-12-08 H-1f3a3c1d3에서 추가했다.</remarks>
    public void CycleBridgeQuality(uint sid)
    {
        RequireWorldEffectLifetime();
        if (Pool.Edition != OriginalEdition.Patch1078) throw new ArgumentException("편집 다리 순환은 10.78 원문 경로만 지원한다", nameof(sid));
        if (sid >= (uint)Pool.Capacity || sid > ushort.MaxValue) throw new ArgumentOutOfRangeException(nameof(sid), "편집 다리 순환의 원문 물리 SID 범위");
        IReadOnlyList<OriginalTypeRecord> types = _surfaceStorage?.Types ?? _terrainPopTypes ?? throw new InvalidOperationException("편집 다리 순환의 실제 TYPE 미연결");
        // 현재 객체가 다리 TYPE이고 현재 프레임의 플래그에 mask 비트가 있는지 확인한다.
        bool Marked(uint mask)
        {
            if (sid == 0) return false;
            int target = unchecked((int)sid);
            if (Pool.Slot(target)[10] >= types.Count) throw new ArgumentOutOfRangeException(nameof(sid), "편집 다리 순환의 현재 TYPE 범위");
            if ((types[Pool.Slot(target)[10]].Flags2 & 4u) == 0) return false;
            System.ReadOnlySpan<byte> raw = Pool.Slot(target);
            int frame = System.BitConverter.ToInt32(raw.Slice(36, 4));
            RiftTypeFrames frames = WorldFrames[Pool.Slot(target)[10]];
            if (frame < 0 || frame >= frames.Codes.Count) throw new ArgumentOutOfRangeException(nameof(sid), "편집 다리 순환의 현재 프레임 범위");
            return (frames.Codes[frame].Flags & mask) != 0;
        }
        if (Marked(0x20u)) { ChangeBridgeQuality(unchecked((int)sid), 1); return; }
        if (Marked(0x40u)) { if (!ChangeBridgeQuality(unchecked((int)sid), 0)) ChangeBridgeQuality(unchecked((int)sid), 1); return; }
        ChangeBridgeQuality(unchecked((int)sid), 2);
    }

    /// <summary>다리 한 칸의 남은 금 수명과 프레임을 0=금 감, 1=보통, 2=단단함으로 바꾼다.</summary>
    /// <param name="target">바꿀 다리 SID다.</param>
    /// <param name="quality">0~2의 품질이다. 다른 값은 아무것도 하지 않는다.</param>
    /// <returns>맞는 프레임을 찾아 표시까지 바꿨으면 참이다. 못 찾아도 수명 쓰기는 남는다.</returns>
    /// <remarks>사용법은 편집 다리 순환·전체 변경·개별 메뉴가 함께 부른다. 근거: cpppj RawBridgeEditor::Change다.
    /// 2026-12-25 DN 2.462에서 순환 안의 지역 함수를 전체·개별 변경과 함께 쓰도록 꺼냈다.</remarks>
    private bool ChangeBridgeQuality(int target, uint quality)
    {
        // 금이 간 다리에 남겨 두는 수명 값이다.
        const int crackLife = 5;
        // 바뀐 다리의 표면 상태를 알린다.
        void NotifySurface(int target) => (_fortBuilding ?? throw new InvalidOperationException("편집 다리 순환의 실제 표면 통지 미연결")).NotifySurface(target);
        // 바뀐 다리의 화면 표시를 갱신한다.
        void Refresh(int target) => (_terrainDisplay ?? throw new InvalidOperationException("편집 다리 순환의 실제 표시 갱신 미연결")).Update(Pool.Slot(target));
        // frame과 방향이 같은 P 변형 프레임을 찾는다. 번호가 20 이상이면 1로, 10 이상이면 10을 빼서 찾는다.
        int NormalFrame(RiftTypeFrames frames, int frame)
        {
            if (frame < 0 || frame >= frames.Codes.Count) throw new ArgumentOutOfRangeException(nameof(frame), "편집 다리 순환의 현재 프레임 범위");
            int number = (sbyte)frames.Codes[frame].Number;
            if (number >= 20) number = 1;
            else if (number >= 10) number -= 10;
            return frames.FindNumber(frames.Codes[frame].Side, (byte)'P', unchecked((byte)number));
        }
        if (quality > 2) return false;
        System.Span<byte> raw = Pool.RawSlot(target);
        uint life = quality == 0 ? unchecked((uint)(crackLife * 8 - 8) & 0x78u) : 0u;
        raw[12] = unchecked((byte)((raw[12] & 0x87u) | life));
        NotifySurface(target);
        System.ReadOnlySpan<byte> current = Pool.Slot(target);
        if (current[10] >= WorldFrames.Length) throw new ArgumentOutOfRangeException(nameof(target), "편집 다리 순환의 실제 TYPE 범위");
        RiftTypeFrames frames = WorldFrames[current[10]];
        int frame = System.BitConverter.ToInt32(current.Slice(36, 4));
        int selected = -1;
        if (quality == 0) selected = RawBridgeFrames.CrackedFrame(frames, frame, true);
        else if (quality == 1) selected = NormalFrame(frames, frame);
        else
        {
            if (frame < 0 || frame >= frames.Codes.Count) throw new ArgumentOutOfRangeException(nameof(target), "편집 다리 순환의 현재 프레임 범위");
            var candidates = new System.Collections.Generic.List<int>();
            // 같은 방향의 단단한(0x40) 프레임을 표 순서로 256개까지 모은다.
            for (int index = 0; index < frames.Codes.Count && candidates.Count < 256; index++)
            {
                RiftFrameCode code = frames.Codes[index];
                if (code.Side == frames.Codes[frame].Side && code.Variant == (byte)'P' && (code.Flags & 0x40u) != 0)
                    candidates.Add(index);
            }
            if (candidates.Count > 0) selected = candidates[checked((int)Game.Next((uint)candidates.Count))];
        }
        if (selected == -1) return false;
        System.Span<byte> writable = Pool.RawSlot(target);
        // 직접 DWORD 쓰기이므로 SquidFrame.Set/Unpop/Pop을 부르지 않는다(원문 직접 쓰기).
        writable[36] = unchecked((byte)selected);
        writable[37] = unchecked((byte)(selected >> 8));
        writable[38] = unchecked((byte)(selected >> 16));
        writable[39] = unchecked((byte)(selected >> 24));
        Refresh(target);
        return true;
    }

    /// <summary>현재 월드의 모든 다리 품질을 바꾼다. 편집이나 미션이 아니면 아무것도 하지 않는다.</summary>
    /// <param name="quality">0=금 감, 1=보통, 2=단단함이다.</param>
    /// <remarks>사용법은 대본·콘솔의 SetAllBridge 명령에서 부른다. 근거: cpppj RawBridgeEditor::SetAll이다. 2026-12-25 DN 2.462에서 추가했다.</remarks>
    public void SetAllBridgeQuality(uint quality)
    {
        RequireWorldEffectLifetime();
        if (WorldGlobals.Editor == 0 && !WorldGlobals.MissionPost) return;
        // 원문 순회는 2번 슬롯부터 비어 있지 않은 칸만 본다.
        for (int sid = 2; sid < Pool.Capacity; sid++)
        {
            System.ReadOnlySpan<byte> raw = Pool.Slot(sid);
            if ((raw[11] & 1) == 0 && raw[10] == BridgeState.BridgeType) ChangeBridgeQuality(sid, quality);
        }
    }

    /// <summary>편집 중 고른 다리 하나의 품질을 바꾼다. 편집이 아니거나 다리가 아니면 아무것도 하지 않는다.</summary>
    /// <param name="sid">바꿀 객체 SID다.</param>
    /// <param name="quality">0=금 감, 1=보통, 2=단단함이다.</param>
    /// <remarks>사용법은 편집 객체 메뉴의 다리 품질 세 항목에서 부른다. 근거: cpppj RawBridgeEditor::SetOne이다. 2026-12-25 DN 2.462에서 추가했다.</remarks>
    public void SetBridgeQuality(uint sid, uint quality)
    {
        RequireWorldEffectLifetime();
        if (WorldGlobals.Editor == 0) return;
        if (sid >= (uint)Pool.Capacity) throw new ArgumentOutOfRangeException(nameof(sid), "개별 편집 다리의 원문 물리 SID 범위");
        if (Pool.Slot(unchecked((int)sid))[10] == BridgeState.BridgeType) ChangeBridgeQuality(unchecked((int)sid), quality);
    }
}
