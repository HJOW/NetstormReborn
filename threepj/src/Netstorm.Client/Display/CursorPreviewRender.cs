using System.Buffers.Binary;
using Netstorm.Client.Input;
using Netstorm.Core.Original;

// 커서에 든 조각·유닛의 미리보기를 월드 표시 목록에 모으고 실제 8비트 표면에 그린다.
namespace Netstorm.Client.Display;

/// <summary>한 번의 수집·그리기가 읽는 현재 커서 상태다. 값을 복사하지 않고 같은 세션 저장소를 빌린다.</summary>
/// <remarks>근거: cpppj <c>client/CursorPreviewSource.h</c>. 2026-12-19 2.298에서 추가했다.</remarks>
public sealed class CursorPreviewSource
{
    /// <summary>미리보기 SID가 속한 객체 풀이다.</summary>
    public required RawSidPool Pool { get; init; }
    /// <summary>현재 TYPE 표다.</summary>
    public required IReadOnlyList<OriginalTypeRecord> Types { get; init; }
    /// <summary>잠금·선택 TYPE·좌표를 가진 커서 내려놓기 상태다.</summary>
    public required CursorDropState Drop { get; init; }
    /// <summary>미리보기 SID 목록과 비용·경고 치수다.</summary>
    public required CursorLifecycleState Lifecycle { get; init; }
    /// <summary>표시 허용·설명·화면 원점이다.</summary>
    public required CursorPlacementState Placement { get; init; }
    /// <summary>현재 다리·섬·커넥터 TYPE과 소유자 색 번호다.</summary>
    public required BridgeConnectState Surfaces { get; init; }
    /// <summary>칸별 점유 비트를 읽는 256×256 지도다.</summary>
    public required ReadOnlyMemory<byte> Spots { get; init; }
}

/// <summary>미리보기 픽셀을 만들 때 쓰는 현재 색표·그림·글자 장치다.</summary>
public sealed class CursorPreviewAssets
{
    /// <summary>타입 적재 순서의 SHP 저장소다.</summary>
    public required ShapeDatabase Database { get; init; }
    /// <summary>TYPE과 색 번호의 소유자 색표다. 해당 TYPE에 표가 없으면 null이다.</summary>
    public required Func<uint, int, byte[]?> OwnerColors { get; init; }
    /// <summary>파괴 표시 색표다.</summary>
    public required byte[] Destroy { get; init; }
    /// <summary>놓을 수 없는 위치의 색표다.</summary>
    public required byte[] Illegal { get; init; }
    /// <summary>설명 글자 그림자 색표다.</summary>
    public required byte[] LabelShadow { get; init; }
    /// <summary>놓을 수 있는 위치의 윤곽 색 번호다.</summary>
    public required byte GoodColor { get; init; }
    /// <summary>놓을 수 없는 위치의 윤곽 색 번호다.</summary>
    public required byte BadColor { get; init; }
    /// <summary>경고(번호 0~4) 또는 비용(번호 5) 문구를 화면에 쓴다.</summary>
    public required Action<int, ScreenPoint, byte[], int, int, ScreenRect> Text { get; init; }
    /// <summary>현재 화면 모드 비트다. 0번 비트(전체화면)가 켜져 있으면 막힌 칸을 체크무늬로 표시한다.</summary>
    /// <remarks>2026-12-27 2.485 DN-EXP-H-03에서 추가했다.</remarks>
    public uint GridOption { get; init; }
    /// <summary>마지막 배치 검사가 기록한 12×12 막힌 칸 표다. (열+1)*12+(행+1)로 읽는다.</summary>
    /// <remarks>2026-12-27 2.485 DN-EXP-H-03에서 추가했다.</remarks>
    public ReadOnlyMemory<byte> Grid { get; init; }
}

/// <summary>원본 00446060(수집)·00446270(그리기)의 커서 미리보기다.</summary>
/// <remarks>근거: cpppj <c>client/PreviewCollection.cpp</c>·<c>PreviewDraw.cpp</c>. SP 강조 시각은 기본 꺼짐이라 옮기지 않았다.
/// 2026-12-19 2.298에서 추가했고, 전체화면의 막힌 칸 격자는 2026-12-27 2.485에서 더했다.</remarks>
public static class CursorPreviewRender
{
    /// <summary>원본 +0.9999 단정도 비트다. 배치 칸 번호를 올림 없이 고른다.</summary>
    private static readonly float SpotBias = BitConverter.UInt32BitsToSingle(0x3f7ff972u);
    /// <summary>TYPE Flags2의 표면·섬 비트다. 깊이 우선순위를 정한다.</summary>
    private const uint SurfaceBit = 4, IslandBit = 0x400000;
    /// <summary>윤곽을 그리지 않는 TYPE 비트 모음이다.</summary>
    private const uint NoOutlineBits = 0x100004;
    /// <summary>설명 글자·겹침 그림 TYPE과 겹침 조건 TYPE이다.</summary>
    private const int LabelType = 103, OverlayTrigger = 99, OverlayType = 123;
    /// <summary>설명 글자의 물리 프레임 순서다.</summary>
    private const string LabelLetters = "wrtsWRTS.?>";

    /// <summary>현재 커서의 미리보기 조각마다 본체와 윤곽 두 항목을 모은다.</summary>
    /// <param name="source">현재 커서 상태다.</param>
    /// <param name="limit">남은 작업 칸 수다.</param>
    /// <returns>월드 목록에 합칠 kind 4 항목이다.</returns>
    /// <remarks>사용법은 월드 수집의 Preview 갈고리에서 부른다. 커서가 잠겼거나 든 것이 없으면 빈 목록이다.</remarks>
    public static IReadOnlyList<RenderCollectionEntry> Collect(CursorPreviewSource source, int limit)
    {
        ArgumentNullException.ThrowIfNull(source);
        var result = new List<RenderCollectionEntry>();
        CursorDropState drop = source.Drop; CursorLifecycleState life = source.Lifecycle;
        if (drop.LockDepth != 0) return result;
        // 조각 수와 SID는 각 반복에서 현재 값을 읽는다.
        for (int index = 0; index < life.PreviewCount && index < life.Previews.Length && limit >= 1; index++)
        {
            int sid = unchecked((ushort)life.Previews[index]);
            if (sid <= 0 || sid >= source.Pool.Capacity) continue;
            ReadOnlySpan<byte> raw = source.Pool.Slot(sid);
            float x = BitConverter.UInt32BitsToSingle(BinaryPrimitives.ReadUInt32LittleEndian(raw[14..]));
            float y = BitConverter.UInt32BitsToSingle(BinaryPrimitives.ReadUInt32LittleEndian(raw[18..]));
            if (life.AbstractType >= source.Types.Count) continue;
            OriginalTypeRecord type = source.Types[(int)life.AbstractType];
            uint depth = unchecked((uint)type.ZOrder);
            if ((type.Flags2 & SurfaceBit) != 0) depth = 0xffffffffu;
            if ((type.Flags2 & IslandBit) != 0) depth = unchecked((uint)-20);
            short bodyDepth = unchecked((short)depth);
            if (raw[10] == source.Surfaces.IslandType || raw[10] == source.Surfaces.StalagType)
            {
                // 섬 받침 조각은 놓을 수 있고 칸이 비었을 때만 보인다.
                if (source.Placement.PlacementAllowed == 0) continue;
                long cell = unchecked((uint)(long)(drop.X + SpotBias)) + ((long)unchecked((uint)(long)(drop.Y + SpotBias)) << 8);
                if (cell < 0 || cell >= source.Spots.Length || (source.Spots.Span[(int)cell] & 2) != 0) continue;
                bodyDepth = 20;
            }

            result.Add(new(x, y, (uint)sid, bodyDepth, 4, 0));
            result.Add(new(x, y, (uint)sid, unchecked((short)(depth - 1u)), 4, 2));
            limit -= 2;
        }

        return result;
    }

    /// <summary>포인터가 UI 위에 있어 든 조각을 그 UI보다 앞에 그려야 하는지 조회한다.</summary>
    /// <param name="source">현재 커서 상태다.</param>
    /// <returns>잠기지 않은 커서가 UI 위에 있고, 표면·섬 종류가 아니면 참이다.</returns>
    /// <remarks>
    /// 사용법: DN은 월드와 UI를 따로 그리므로 UI를 그린 뒤 참일 때만 같은 항목을 다시 그린다.
    /// 근거: cpppj PreviewCollection.cpp가 포인터 아래 UI의 깊이보다 9만큼 앞에 둔다. 표면·섬 종류는 깊이를 고정하므로 UI 뒤에 남는다.
    /// 2026-12-27 DN 2.486에서 생산 덱 위에서 든 조각이 사라지던 결함(DN-EXP-I-16)으로 추가했다.
    /// </remarks>
    public static bool AboveUi(CursorPreviewSource source)
    {
        ArgumentNullException.ThrowIfNull(source);
        CursorLifecycleState life = source.Lifecycle;
        return source.Drop.LockDepth == 0 && life.CurrentGump != 0 && life.AbstractType < source.Types.Count
            && (source.Types[(int)life.AbstractType].Flags2 & (SurfaceBit | IslandBit)) == 0;
    }

    /// <summary>수집한 한 항목을 현재 표면에 그린다. tail 0은 본체, tail 2는 설명·비용이다.</summary>
    /// <param name="source">현재 커서 상태다.</param>
    /// <param name="assets">색표·그림·글자 장치다.</param>
    /// <param name="entry">수집한 kind 4 항목이다.</param>
    /// <param name="pixels">8비트 화면 버퍼다.</param>
    /// <param name="pitch">한 행의 바이트 수다.</param>
    /// <param name="height">화면 높이다.</param>
    /// <param name="clip">이번 그리기의 클립이다.</param>
    /// <remarks>사용법은 월드 제출의 Preview 분배에서 부른다. 수집 뒤 목록에서 빠진 SID는 그리지 않는다.</remarks>
    public static void Draw(CursorPreviewSource source, CursorPreviewAssets assets, RenderCollectionEntry entry,
        byte[] pixels, int pitch, int height, ScreenRect clip)
    {
        ArgumentNullException.ThrowIfNull(source); ArgumentNullException.ThrowIfNull(assets); ArgumentNullException.ThrowIfNull(pixels);
        CursorDropState drop = source.Drop; CursorLifecycleState life = source.Lifecycle; CursorPlacementState placement = source.Placement;
        if (drop.LockDepth != 0) return;
        int sid = unchecked((ushort)entry.Token);
        if (Array.IndexOf(life.Previews, (uint)sid) < 0) return;
        ReadOnlySpan<byte> raw = source.Pool.Slot(sid);
        uint type = raw[10];
        OriginalTypeRecord record = source.Types[(int)type];
        int x = BinaryPrimitives.ReadInt16LittleEndian(raw[22..]) - placement.CurrentOriginX();
        int y = BinaryPrimitives.ReadInt16LittleEndian(raw[24..]) - placement.CurrentOriginY();
        int left = x - record.FootX * 16, top = y - record.FootY * 11;
        bool legal = placement.PlacementAllowed != 0;
        bool outlined = life.CurrentGump == 0 && (record.Flags2 & NoOutlineBits) == 0 && type != source.Surfaces.ConnectorType;
        if ((entry.Tail & 2) == 0)
        {
            if (outlined) Outline(pixels, pitch, height, clip, new(left, top, x, y), legal ? assets.GoodColor : assets.BadColor);
            int frame = unchecked((int)BinaryPrimitives.ReadUInt32LittleEndian(raw[36..]));
            int shapeX = x - record.HotspotX, shapeY = y - record.HotspotY;
            if (legal)
            {
                int owner = unchecked((int)drop.LocalPlayer);
                byte[]? colors = owner > 0 && owner < source.Surfaces.OwnerColors.Length
                    ? assets.OwnerColors(type, source.Surfaces.OwnerColors[owner]) : null;
                Shape(assets.Database, type, frame, shapeX, shapeY, colors, pixels, pitch, height, clip);
                if (type == OverlayTrigger) Shape(assets.Database, OverlayType, 0, shapeX, shapeY, null, pixels, pitch, height, clip);
            }
            else
            {
                byte[] colors = drop.Type == source.Surfaces.BridgeType ? assets.Destroy : assets.Illegal;
                Shape(assets.Database, type, frame, shapeX, shapeY, colors, pixels, pitch, height, clip);
            }

            return;
        }

        if (!legal && outlined && (assets.GridOption & 1u) != 0 && assets.Grid.Length >= GridSide * GridSide)
            BlockedGrid(raw, record, placement, assets, new(left, top, x, y), pixels, pitch, height, clip);
        if (life.CurrentGump != 0) return;
        int labelX = x + (placement.LabelSpacing - placement.Bounds[0]);
        int labelY = y - 2;
        // 숨긴 글자도 한 칸씩 아래쪽 기준을 옮긴다. 소문자 설명 글자는 옵션이 꺼져 있으면 그리지 않는다.
        foreach (char letter in placement.Description)
        {
            if (letter == '\0') break;
            if (letter < 'a')
            {
                int index = LabelLetters.IndexOf(letter);
                int frame = index < 0 ? 0 : index;
                Shape(assets.Database, LabelType, frame, labelX + 1, labelY + 1, assets.LabelShadow, pixels, pitch, height, clip);
                Shape(assets.Database, LabelType, frame, labelX, labelY, null, pixels, pitch, height, clip);
            }

            labelY -= placement.LabelSpacing;
        }

        (int message, _) = Labels(source);

        if (message != 0)
        {
            int messageX = x + (placement.Bounds[2] / 2 - life.WarningWidths[message] / 2) - placement.Bounds[0];
            int messageY = y + (placement.Bounds[3] / 2 - life.WarningHeights[message] / 2) - placement.Bounds[1];
            assets.Text(message, new(messageX, messageY), pixels, pitch, height, clip);
        }

        if ((drop.CostFlags & 0x40u) != 0)
        {
            int half = (x - left) / 2;
            assets.Text(5, new(x - drop.CursorWidth / 2 - half, y), pixels, pitch, height, clip);
            // 비용 그림은 커서를 잡을 때 얻은 현재 블록 토큰이다.
            if (life.CostImage != 0 && life.CostImage <= assets.Database.Blocks().Count)
            {
                int iconX = x + (life.CostTextWidth - drop.CursorWidth / 2 - half) + life.CostHotspotX;
                Block(assets.Database, unchecked((int)life.CostImage - 1), 3, iconX, y + 3 + life.CostHotspotY, null, pixels, pitch, height, clip);
            }
        }
    }

    /// <summary>막힌 칸 표의 한 변이다.</summary>
    private const int GridSide = 12;

    /// <summary>지금 보일 경고 번호(없으면 0)와 비용을 보일지를 정한다.</summary>
    /// <param name="source">커서 미리보기 상태다.</param>
    /// <remarks>3D 화면이 같은 판단을 쓰도록 2027-01-02 threepj TP-2에서 나눴다.</remarks>
    public static (int Message, bool Cost) Labels(CursorPreviewSource source)
    {
        CursorPlacementState placement = source.Placement;
        bool legal = placement.PlacementAllowed != 0;
        int message = 0;
        if ((source.Drop.CostFlags & 0x20u) == 0 || placement.SourceAllowed != 0)
        {
            if (!legal && placement.PlacementFlags != 0) message = 2;
            else if (placement.DescriptionAllowed == 0) message = 3;
            else if (!legal && placement.SpaceAllowed == 0) message = 4;
        }
        return (message, (source.Drop.CostFlags & 0x40u) != 0);
    }

    /// <summary>놓을 수 없는 위치에서 막힌 칸마다 발자국 안쪽을 거부 색 체크무늬로 채운다.</summary>
    /// <param name="raw">미리보기 객체의 원문 슬롯이다.</param>
    /// <param name="record">그 객체의 TYPE 기록이다.</param>
    /// <param name="placement">화면 원점을 가진 배치 상태다.</param>
    /// <param name="assets">막힌 칸 표와 거부 색이다.</param>
    /// <param name="foot">발자국의 화면 사각형이다. 칸을 이 안으로 자른다.</param>
    /// <param name="pixels">8비트 화면 버퍼다.</param>
    /// <param name="pitch">한 행의 바이트 수다.</param>
    /// <param name="height">화면 높이다.</param>
    /// <param name="clip">이번 그리기의 클립이다.</param>
    /// <remarks>사용법은 Draw가 전체화면이고 거부 상태일 때만 부른다. 근거: cpppj PreviewDraw.cpp의 격자 단계와 PreviewPixelTarget::Rectangle이다.
    /// 2026-12-27 2.485 DN-EXP-H-03에서 추가했다.</remarks>
    private static void BlockedGrid(ReadOnlySpan<byte> raw, OriginalTypeRecord record, CursorPlacementState placement, CursorPreviewAssets assets,
        ScreenRect foot, byte[] pixels, int pitch, int height, ScreenRect clip)
    {
        if (record.FootX > 10 || record.FootY > 10) throw new InvalidOperationException("미리보기 격자의 발자국 범위 오류");
        float worldX = BinaryPrimitives.ReadSingleLittleEndian(raw[14..]), worldY = BinaryPrimitives.ReadSingleLittleEndian(raw[18..]);
        int anchorX = (int)(Math.Floor(worldX + 0.5) * 16 + 0.5) - placement.CurrentOriginX(), anchorY = (int)(Math.Floor(worldY + 0.5) * 11 + 0.5) - placement.CurrentOriginY();
        int firstX = (double)worldX - (int)worldX < 0.5 ? -1 : 0, firstY = (double)worldY - (int)worldY < 0.5 ? -1 : 0;
        int clipLeft = Math.Max(0, clip.Left), clipTop = Math.Max(0, clip.Top), clipRight = Math.Min(pitch, clip.Right), clipBottom = Math.Min(height, clip.Bottom);
        ReadOnlySpan<byte> grid = assets.Grid.Span;
        // 원문처럼 행을 먼저 돈다. 한 행 아래로 갈수록 화면 y는 11씩 줄어든다.
        for (int row = firstY; row <= record.FootY; row++)
        {
            // 한 열마다 화면 x는 16씩 줄어든다.
            for (int column = firstX; column <= record.FootX; column++)
            {
                if (grid[(column + 1) * GridSide + row + 1] == 0) continue;
                int right = anchorX - column * 16, bottom = anchorY - row * 11;
                int fillLeft = Math.Max(clipLeft, Math.Clamp(right - 16, foot.Left, foot.Right)), fillRight = Math.Min(clipRight, Math.Clamp(right, foot.Left, foot.Right));
                int fillTop = Math.Max(clipTop, Math.Clamp(bottom - 11, foot.Top, foot.Bottom)), fillBottom = Math.Min(clipBottom, Math.Clamp(bottom, foot.Top, foot.Bottom));
                // 화면 절대 좌표의 가로·세로 홀짝이 다른 픽셀만 칠한다.
                for (int y = fillTop; y < fillBottom; y++)
                    // 한 행 안에서도 한 칸씩 걸러 칠한다.
                    for (int x = fillLeft; x < fillRight; x++)
                        if (((x ^ y) & 1) != 0) pixels[y * pitch + x] = assets.BadColor;
            }
        }
    }

    /// <summary>TYPE의 SHP 프레임을 그린다. 자산 TYPE 앞의 번호는 그림이 없다.</summary>
    private static void Shape(ShapeDatabase database, uint type, int frame, int x, int y, byte[]? colors, byte[] pixels, int pitch, int height, ScreenRect clip)
    {
        if (type < RiftTypeTable.FirstAssetTypeNumber) return;
        Block(database, unchecked((int)type) - RiftTypeTable.FirstAssetTypeNumber, frame, x, y, colors, pixels, pitch, height, clip);
    }

    /// <summary>SHP 블록의 한 프레임을 기준점에 그린다. 특수 레코드는 그림이 아니다.</summary>
    private static void Block(ShapeDatabase database, int block, int frame, int x, int y, byte[]? colors, byte[] pixels, int pitch, int height, ScreenRect clip)
    {
        IReadOnlyList<ShapeBlock> blocks = database.Blocks();
        if (block < 0 || block >= blocks.Count || frame < 0 || frame >= blocks[block].Frames.Count) return;
        ShapeFrame shape = blocks[block].Frames[frame];
        if (shape.IsSpecial()) return;
        RendererDraw.DrawIndexedImage(pixels, pitch, height, database.Decode(block, frame), x + shape.Rect.Left, y + shape.Rect.Top, clip, colors);
    }

    /// <summary>발자국 사각형의 네 변을 그린다. 폭·높이가 0이어도 선분을 유지한다.</summary>
    private static void Outline(byte[] pixels, int pitch, int height, ScreenRect clip, ScreenRect rect, byte color)
    {
        int left = Math.Max(0, clip.Left), top = Math.Max(0, clip.Top), right = Math.Min(pitch, clip.Right), bottom = Math.Min(height, clip.Bottom);
        int last = rect.Right - 1, low = rect.Bottom - 1;
        // 잘라내기 범위 안의 점에만 윤곽선 색을 찍는다.
        void Plot(int x, int y)
        {
            if (x >= left && x < right && y >= top && y < bottom) pixels[y * pitch + x] = color;
        }

        // 가로 두 변의 양 끝 픽셀을 포함한다.
        for (int x = Math.Min(rect.Left, last); x <= Math.Max(rect.Left, last); x++) { Plot(x, rect.Top); Plot(x, low); }
        // 세로 두 변의 양 끝 픽셀을 포함한다.
        for (int y = Math.Min(rect.Top, low); y <= Math.Max(rect.Top, low); y++) { Plot(rect.Left, y); Plot(last, y); }
    }
}
