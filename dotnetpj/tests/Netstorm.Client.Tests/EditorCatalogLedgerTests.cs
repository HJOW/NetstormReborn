using Netstorm.Client.Host;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 EditorCatalogLedgerTests 형식이 있다.
namespace Netstorm.Client.Tests;

/// <summary>편집 장부의 원본 호환 직렬화, 잠금과 실패 처리를 검사한다.</summary>
public sealed class EditorCatalogLedgerTests
{
    /// <summary>격리 디렉터리에서 장부 상태를 다시 열고 원본 파일을 보존한다.</summary>
    [Fact]
    public void StoresCppLedgerAndRetainsCompletedDeletion()
    {
        string parent = Path.Combine(Path.GetTempPath(), "NetstormLedgerTests"); string root = Path.Combine(parent, Guid.NewGuid().ToString("N"));
        string source = Path.Combine(root, "assets"); Directory.CreateDirectory(Path.Combine(source, "d"));
        string original = Path.Combine(source, "d", "Map.fort"); File.WriteAllText(original, "original");
        try
        {
            var paths = new EditorWorkspacePaths(source); string ledgerPath = Path.Combine(paths.WorkRoot + "-state", "catalog-v1.dat");
            using (var ledger = new EditorCatalogLedger(paths))
            {
                Assert.Equal(0u, ledger.State("d/Map.fort")); ledger.SetState("d/Map.fort", 1); Assert.Equal(1u, ledger.State("D/map.fort"));
                ledger.SetState("d/Map.fort", 2); Assert.Equal(2u, ledger.State("d/map.fort"));
                using var rival = new EditorCatalogLedger(paths); Assert.Throws<IOException>(() => rival.State("d/Map.fort"));
            }
            Assert.Equal(new byte[] { 0x4e, 0x53, 0x45, 0x46, 0x4f, 0x52, 0x54, 1 }, File.ReadAllBytes(ledgerPath)[..8]);
            using (var restored = new EditorCatalogLedger(paths)) Assert.Equal(2u, restored.State("d/Map.fort"));
            Assert.Equal("original", File.ReadAllText(original));
            File.WriteAllBytes(ledgerPath, [1, 2, 3]);
            using var broken = new EditorCatalogLedger(paths); Assert.Throws<InvalidDataException>(() => broken.State("d/Map.fort"));
            Assert.Equal(new byte[] { 1, 2, 3 }, File.ReadAllBytes(ledgerPath));
        }
        finally
        {
            string target = Path.GetFullPath(root); string boundary = Path.GetFullPath(parent) + Path.DirectorySeparatorChar;
            if (!target.StartsWith(boundary, StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("검사 디렉터리 경계 오류");
            Directory.Delete(target, true);
        }
    }

    /// <summary>
    /// 명시한 Editor 폴더에 장부가 없으면 옛 형제 폴더의 삭제 기록을 이어받고, 이미 있으면 그대로 쓴다. 작업본과 겹치는 폴더는 거부한다.
    /// 2026-12-25 DN 2.464에서 cpppj와 장부 폴더를 합치며 추가했다.
    /// </summary>
    [Fact]
    public void ExplicitMetadataRootTakesOverSiblingLedgerOnce()
    {
        string root = Path.Combine(Path.GetTempPath(), "NetstormLedgerTests", Guid.NewGuid().ToString("N"));
        string source = Path.Combine(root, "assets"), editor = Path.Combine(root, "Editor"); Directory.CreateDirectory(Path.Combine(source, "d"));
        try
        {
            var paths = new EditorWorkspacePaths(source, Path.Combine(root, "CustomMaps"));
            var files = new EditorFiles(paths.WorkRoot, [paths.SourceRoot]);
            using (var old = new EditorCatalogLedger(paths)) old.SetState("d/Deleted.fort", 2);
            using (var shared = new EditorCatalogLedger(paths, files.ExplicitNamespace(editor), editor))
            {
                Assert.Equal(2u, shared.State("d/Deleted.fort")); shared.SetState("d/New.fort", 2);
            }
            Assert.True(File.Exists(Path.Combine(editor, "catalog-v1.dat")));
            using (var old = new EditorCatalogLedger(paths)) { Assert.Equal(0u, old.State("d/New.fort")); old.SetState("d/Later.fort", 2); }
            using (var shared = new EditorCatalogLedger(paths, files.ExplicitNamespace(editor), editor))
            {
                Assert.Equal(2u, shared.State("d/New.fort")); Assert.Equal(0u, shared.State("d/Later.fort"));
            }
            Assert.Throws<ArgumentException>(() => files.ExplicitNamespace(Path.Combine(paths.WorkRoot, "inner")));
        }
        finally { Directory.Delete(root, true); }
    }
}
