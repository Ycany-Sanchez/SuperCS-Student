using SuperCsStudent.Structures.HashTables;
using SuperCsStudent.Structures.Presets;

namespace SuperCsStudent.Structures.Tests;

public sealed class HashTableTests
{
    [Fact]
    public void LinearProbing_HandlesCollisions_DefunctTombstones_AndSearchPastDefunct()
    {
        var ht = new HashTableTracer(capacity: 11, HashProbingMode.LinearProbing, HashFunctionMode.SimpleMod);
        // 10 % 11 = 10, 21 % 11 = 10 (collides -> 0), 32 % 11 = 10 (collides -> 1)
        var tl = ht.RunScript("insert 10, 21, 32; delete 21; search 32");
        Assert.True(tl.IsSuccess);
        Assert.Equal(2, ht.Count);
        Assert.True(ht.TotalCollisions > 0);
        Assert.Equal("C++", tl.SourceLanguage);
        Assert.NotEmpty(tl.SourceCodeLines);

        var final = tl.Steps[^1].State;
        Assert.Equal(HashSlotStatus.Occupied, final.Buckets[10].Status);
        Assert.Equal(10, final.Buckets[10].Key);
        Assert.Equal(HashSlotStatus.Defunct, final.Buckets[0].Status);
        Assert.Equal(HashSlotStatus.Occupied, final.Buckets[1].Status);
        Assert.Equal(32, final.Buckets[1].Key);
        Assert.Equal(HashSlotHighlight.Found, final.Buckets[1].Highlight);

        // Inserting 43 (43 % 11 = 10) must reuse DEFUNCT slot 0
        var reuse = ht.Insert(43);
        Assert.True(reuse.IsSuccess);
        Assert.Equal(43, reuse.Steps[^1].State.Buckets[0].Key);
    }

    [Fact]
    public void DoubleHashing_ProbesUsingSecondaryHashStep_AndSupportsMadCompression()
    {
        var ht = new HashTableTracer(capacity: 11, HashProbingMode.DoubleHashing, HashFunctionMode.MadCompression);
        var tl = ht.RunScript("insert 10, 22, 31, 4, 15, 28, 17; search 28; delete 15");
        Assert.True(tl.IsSuccess);
        Assert.Equal(6, ht.Count);
        Assert.NotEmpty(tl.SourceCodeLines);
        Assert.All(tl.Steps.Where(s => s.ActiveSourceCodeLine.HasValue),
            s => Assert.InRange(s.ActiveSourceCodeLine!.Value, 0, tl.SourceCodeLines.Count - 1));
    }

    [Fact]
    public void SeparateChaining_AppendsToBuckets_SearchesAndDeletesCleanly()
    {
        var ht = new HashTableTracer(capacity: 11, HashProbingMode.SeparateChaining, HashFunctionMode.SimpleMod);
        var tl = ht.RunScript("insert 10, 21, 32; search 21; delete 21");
        Assert.True(tl.IsSuccess);
        Assert.Equal(2, ht.Count);
        Assert.Equal(new[] { 10, 32 }, tl.Steps[^1].State.Buckets[10].Chain);
        Assert.NotEmpty(tl.SourceCodeLines);
    }

    [Fact]
    public void HashTablePresets_ExistAndRunCleanly()
    {
        var presets = StructurePresets.GetByCategory(StructureCategory.HashTable);
        Assert.Equal(3, presets.Count);
        foreach (var p in presets)
        {
            var ht = new HashTableTracer(p.HashCapacity, p.HashProbing, p.HashFunction);
            var tl = ht.RunScript(p.TreeScript ?? "");
            Assert.True(tl.IsSuccess, $"Preset {p.Key} failed.");
        }
    }
}
