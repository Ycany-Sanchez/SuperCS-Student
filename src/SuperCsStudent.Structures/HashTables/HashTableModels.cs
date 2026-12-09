namespace SuperCsStudent.Structures.HashTables;

public enum HashProbingMode
{
    LinearProbing,
    DoubleHashing,
    SeparateChaining
}

public enum HashFunctionMode
{
    SimpleMod,
    MadCompression
}

public enum HashSlotStatus
{
    Empty,
    Occupied,
    Defunct
}

public enum HashSlotHighlight
{
    None,
    Probing,
    Collision,
    Inserted,
    Found,
    Deleted
}

public sealed record HashBucketSnapshot(
    int Index,
    HashSlotStatus Status,
    int? Key,
    IReadOnlyList<int> Chain,
    HashSlotHighlight Highlight,
    int? ActiveChainIndex = null);

public sealed record HashTableStepState(
    HashProbingMode ProbingMode,
    HashFunctionMode HashFunction,
    int Capacity,
    int Count,
    int TotalCollisions,
    string HashFormulaText,
    IReadOnlyList<int> ProbeSequence,
    IReadOnlyList<HashBucketSnapshot> Buckets,
    string StatusSummary)
{
    public double LoadFactor => Capacity <= 0 ? 0.0 : (double)Count / Capacity;
}
