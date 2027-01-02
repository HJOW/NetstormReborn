using System.Text;

// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 EditorCatalogLedger 형식이 있다.
namespace Netstorm.Client.Host;

/// <summary>cpppj의 편집 이관 장부를 같은 형제 상태 디렉터리에서 잠그고 영속적으로 관리한다.</summary>
public sealed class EditorCatalogLedger : IDisposable
{
    /// <summary>cpppj 버전 1의 8바이트 서명이다.</summary>
    private static readonly byte[] Magic = [0x4e, 0x53, 0x45, 0x46, 0x4f, 0x52, 0x54, 1];
    /// <summary>원본과 작업본의 검증된 경로 선택기다.</summary>
    private readonly EditorWorkspacePaths _paths;
    /// <summary>원본·작업본과 구분된 장부 디렉터리다. 명시한 폴더가 없으면 작업본의 형제 <c>-state</c>다.</summary>
    private readonly string _metadata;
    /// <summary>명시한 폴더에 장부가 없을 때 한 번 이어받을 옛 형제 장부 파일이다. 형제 폴더를 그대로 쓰면 null이다. (2026-12-25 DN 2.464)</summary>
    private readonly string? _previousLedger;
    /// <summary>장부 갱신을 flush·write-through 교체·일시 거부 재시도로 맡는 형제 metadata 파일 장치다.</summary>
    private readonly EditorFiles _files;
    /// <summary>전체 경로별 현재 이관 상태이며 ASCII 소문자 키를 사용한다.</summary>
    private SortedDictionary<string, uint> _entries = new(StringComparer.Ordinal);
    /// <summary>호스트 수명 동안 유지하는 배타적 장부 잠금이다.</summary>
    private FileStream? _lock;
    /// <summary>검증된 장부를 이미 읽었는지 나타낸다.</summary>
    private bool _loaded;
    /// <summary>쓰기 실패 후 같은 소유자의 재사용을 막는다.</summary>
    private bool _poisoned;
    /// <summary>대상 경로만 선택하며 장부나 디렉터리는 아직 만들지 않는다.</summary>
    /// <param name="paths">원본·작업본 경로 선택기.</param>
    /// <param name="files">
    /// 작업 파일 장치의 형제 metadata 장치(<see cref="EditorFiles.SiblingNamespace"/>). 생략하면 원본과 작업본만 보호하는 같은 위치의 장치를 만든다.
    /// (0.127에서 추가: 장부 갱신이 cpppj <c>WriteAtomic</c>의 write-through 교체와 최대 약 1초 재시도를 쓰게 한다.)
    /// </param>
    /// <param name="metadataRoot">
    /// 장부를 둘 명시 폴더(사용자 폴더의 <c>Editor</c>). 생략하면 작업본의 형제 <c>-state</c>다. <paramref name="files"/>는 같은 폴더의 장치여야 한다.
    /// (2026-12-25 DN 2.464에서 추가: cpppj와 같은 장부를 써서 한 판본에서 지운 맵이 다른 판본에서 되살아나지 않게 한다.)
    /// </param>
    public EditorCatalogLedger(EditorWorkspacePaths paths, EditorFiles? files = null, string? metadataRoot = null)
    {
        _paths = paths ?? throw new ArgumentNullException(nameof(paths));
        string sibling = paths.WorkRoot + "-state";
        _metadata = metadataRoot == null ? sibling : EditorWorkspacePaths.Canonical(metadataRoot);
        if (metadataRoot != null) _previousLedger = Path.Combine(sibling, "catalog-v1.dat");
        CheckMetadata(); _files = files ?? new EditorFiles(_metadata, [paths.SourceRoot, paths.WorkRoot]);
        if (!string.Equals(_files.RootPath, EditorWorkspacePaths.Canonical(_metadata), StringComparison.OrdinalIgnoreCase)) throw new ArgumentException("편집 장부 파일 장치가 장부 폴더가 아님", nameof(files));
    }
    /// <summary>형제 상태 경로가 링크로 다른 위치에 매핑되지 않았는지 검사한다.</summary>
    private void CheckMetadata()
    {
        if (!string.Equals(EditorWorkspacePaths.Canonical(_metadata), Path.GetFullPath(_metadata), StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("편집 장부의 외부 링크 경계");
        if (EditorWorkspacePaths.Inside(_paths.SourceRoot, _metadata) || EditorWorkspacePaths.Inside(_paths.WorkRoot, _metadata))
            throw new InvalidOperationException("편집 장부와 원본 또는 작업본 경로 중첩");
    }
    /// <summary>기존 장부 파일과 잠금 파일의 링크 우회를 거부한다.</summary>
    private string MetadataFile(string name)
    {
        CheckMetadata(); string expected = Path.Combine(_metadata, name);
        if (!string.Equals(EditorWorkspacePaths.Canonical(expected), expected, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("편집 장부 파일의 외부 링크 경계");
        return expected;
    }
    /// <summary>원본처럼 ASCII 대문자만 접고 나머지 문자는 보존한다.</summary>
    private static string Fold(string value) => string.Concat(value.Select(c => c is >= 'A' and <= 'Z' ? (char)(c + 32) : c));
    /// <summary>경로를 cpppj 장부의 소문자 UTF-8 표기와 슬래시로 변환한다.</summary>
    private static string Identity(string path) => Fold(path.Replace('\\', '/'));
    /// <summary>검증된 설정 경로를 완전한 작업본 상대 키로 변환한다.</summary>
    private string Key(string path) => Fold(Path.GetRelativePath(_paths.WorkRoot, _paths.Resolve(path)).Replace('\\', '/'));
    /// <summary>길이 접두 문자열을 끝 범위까지 엄격히 읽는다.</summary>
    private static string ReadText(BinaryReader reader)
    {
        uint count = reader.ReadUInt32(); if (count > reader.BaseStream.Length - reader.BaseStream.Position) throw new InvalidDataException("편집 장부 문자열 범위 오류");
        return new UTF8Encoding(false, true).GetString(reader.ReadBytes(checked((int)count)));
    }
    /// <summary>UTF-8 바이트 길이와 문자열을 원본 순서대로 쓴다.</summary>
    private static void WriteText(BinaryWriter writer, string value)
    { byte[] bytes = Encoding.UTF8.GetBytes(value); writer.Write(checked((uint)bytes.Length)); writer.Write(bytes); }
    /// <summary>배타 잠금과 전체 장부 검증을 최초 조회 때 수행하고, 경로가 바뀌었으면 현재 identity만 원자적으로 갱신한다.</summary>
    /// <remarks>
    /// 2026-12-17 DN-CP1472-1a에서 cpppj CP1472의 Edit 장부 절대 경로 고정 해제를 반영했다.
    /// 이전 source/work identity는 진단용으로만 읽고, 전체 서명·항목·상대 키·상태·끝 범위 검증 뒤에만 현재 identity로 다시 쓴다.
    /// </remarks>
    private void Load()
    {
        if (_poisoned) throw new InvalidOperationException("편집 장부 갱신 실패 후 재사용 금지"); if (_loaded) return;
        CheckMetadata(); Directory.CreateDirectory(_metadata); CheckMetadata();
        _lock ??= new FileStream(MetadataFile("catalog.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        string path = MetadataFile("catalog-v1.dat");
        // 2.463까지 형제 폴더에 쓰던 장부가 있으면 지운 맵 기록을 잃지 않게 한 번만 옮겨 적는다. 옛 파일은 남겨 둔다. (2026-12-25 DN 2.464)
        if (!File.Exists(path) && _previousLedger != null && File.Exists(_previousLedger)) _files.WriteAtomic("catalog-v1.dat", File.ReadAllBytes(_previousLedger));
        if (!File.Exists(path)) { _loaded = true; return; }
        var entries = new SortedDictionary<string, uint>(StringComparer.Ordinal); bool relocated;
        // 읽기 handle을 닫은 뒤에만 교체할 수 있으므로 전체 검증을 안쪽 범위에서 끝낸다.
        using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
        using (var reader = new BinaryReader(stream, Encoding.UTF8))
        {
            if (!reader.ReadBytes(Magic.Length).SequenceEqual(Magic)) throw new InvalidDataException("편집 장부 서명 오류");
            // 이전 설치·사용자 저장소 경로는 진단용으로만 읽으며 파일 접근이나 삭제 경로로 쓰지 않는다.
            string previousSource = ReadText(reader), previousWork = ReadText(reader);
            // 설치 이동·다른 배포본·사용자 폴더 이동을 구별하는 갱신 조건이다.
            relocated = previousSource != Identity(_paths.SourceRoot) || previousWork != Identity(_paths.WorkRoot);
            uint count = reader.ReadUInt32();
            // 유효한 전체 키와 상태를 모두 확인한 뒤 현재 장부로 채택한다.
            for (uint i = 0; i < count; i++)
            {
                string key = ReadText(reader); uint state = reader.ReadUInt32();
                if (state is not (1 or 2) || Key(key) != key || !entries.TryAdd(key, state)) throw new InvalidDataException("편집 장부 항목 오류");
            }
            if (stream.Position != stream.Length) throw new InvalidDataException("편집 장부 끝 범위 오류");
        }
        // 경로가 바뀐 경우에도 전체 항목 검증 뒤 현재 identity만 원자적으로 갱신하고 기존 편집본·삭제·Pending 기록은 보존한다.
        if (relocated) Persist(entries); else { _entries = entries; _loaded = true; }
    }
    /// <summary>정규화된 현재 항목의 상태를 반환한다. 0은 아직 이관하지 않았음을 뜻한다.</summary>
    public uint State(string path) { Load(); return _entries.GetValueOrDefault(Key(path)); }
    /// <summary>대기 또는 완료 상태를 임시 파일 flush와 같은 폴더 교체로 영속화한다.</summary>
    public void SetState(string path, uint state)
    {
        if (state is not (1 or 2)) throw new ArgumentOutOfRangeException(nameof(state)); Load();
        Persist(new SortedDictionary<string, uint>(_entries, StringComparer.Ordinal) { [Key(path)] = state });
    }
    /// <summary>현재 identity와 전체 항목을 장부 형식 v1로 원자적으로 다시 쓴다.</summary>
    /// <param name="next">저장할 전체 항목. 경로 이동 뒤에는 방금 검증한 기존 항목을 그대로 넘긴다.</param>
    /// <remarks>
    /// 2026-12-17 DN-CP1472-1a에서 <see cref="SetState"/> 안에 있던 직렬화와 실패 수명을 분리했다.
    /// 쓰기 전에 loaded를 내리고 poison을 세우며, 성공했을 때만 새 항목을 채택한다(cpppj <c>Persist</c>와 같은 규칙).
    /// </remarks>
    private void Persist(SortedDictionary<string, uint> next)
    {
        MetadataFile("catalog-v1.dat"); MetadataFile("catalog-v1.dat.pending");
        _loaded = false; _poisoned = true;
        // 전체 장부를 메모리에 만든 뒤 한 번에 임시 파일 flush와 write-through 교체로 영속화한다.
        using var buffer = new MemoryStream();
        using (var writer = new BinaryWriter(buffer, Encoding.UTF8, true))
        {
            writer.Write(Magic);
            WriteText(writer, Identity(_paths.SourceRoot)); WriteText(writer, Identity(_paths.WorkRoot)); writer.Write(checked((uint)next.Count));
            // 원본 장부처럼 전체 경로 순서대로 모든 상태를 기록한다.
            foreach (var item in next) { WriteText(writer, item.Key); writer.Write(item.Value); }
        }
        _files.WriteAtomic("catalog-v1.dat", buffer.ToArray()); _entries = next; _loaded = true; _poisoned = false;
    }
    /// <summary>열려 있는 실제 장부 잠금을 반납한다.</summary>
    public void Dispose() { _lock?.Dispose(); _lock = null; }
}
