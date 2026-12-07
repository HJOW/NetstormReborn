// 메타 편집 owner 따라가기와 다리 순환을 실제 세션 장치에 연결한다.
using Netstorm.Client.Input;
using Netstorm.Core.Original;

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
        const int crackLife = 5;
        void NotifySurface(int target) => (_fortBuilding ?? throw new InvalidOperationException("편집 다리 순환의 실제 표면 통지 미연결")).NotifySurface(target);
        void Refresh(int target) => (_terrainDisplay ?? throw new InvalidOperationException("편집 다리 순환의 실제 표시 갱신 미연결")).Update(Pool.Slot(target));
        int NormalFrame(RiftTypeFrames frames, int frame)
        {
            if (frame < 0 || frame >= frames.Codes.Count) throw new ArgumentOutOfRangeException(nameof(frame), "편집 다리 순환의 현재 프레임 범위");
            int number = (sbyte)frames.Codes[frame].Number;
            if (number >= 20) number = 1;
            else if (number >= 10) number -= 10;
            return frames.FindNumber(frames.Codes[frame].Side, (byte)'P', unchecked((byte)number));
        }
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
        bool Change(uint quality)
        {
            if (quality > 2) return false;
            int target = unchecked((int)sid);
            System.Span<byte> raw = Pool.RawSlot(target);
            uint life = quality == 0 ? unchecked((uint)(crackLife * 8 - 8) & 0x78u) : 0u;
            raw[12] = unchecked((byte)((raw[12] & 0x87u) | life));
            NotifySurface(target);
            System.ReadOnlySpan<byte> current = Pool.Slot(target);
            if (current[10] >= WorldFrames.Length) throw new ArgumentOutOfRangeException(nameof(sid), "편집 다리 순환의 실제 TYPE 범위");
            RiftTypeFrames frames = WorldFrames[current[10]];
            int frame = System.BitConverter.ToInt32(current.Slice(36, 4));
            int selected = -1;
            if (quality == 0) selected = RawBridgeFrames.CrackedFrame(frames, frame, true);
            else if (quality == 1) selected = NormalFrame(frames, frame);
            else
            {
                if (frame < 0 || frame >= frames.Codes.Count) throw new ArgumentOutOfRangeException(nameof(sid), "편집 다리 순환의 현재 프레임 범위");
                var candidates = new System.Collections.Generic.List<int>();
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
        if (Marked(0x20u)) { Change(1); return; }
        if (Marked(0x40u)) { if (!Change(0)) Change(1); return; }
        Change(2);
    }
}
