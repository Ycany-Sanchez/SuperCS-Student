using SuperCsStudent.Core.Tracing;
using SuperCsStudent.Structures.Trees;

namespace SuperCsStudent.Structures.HashTables;

/// <summary>
/// Step-by-step Hash Table / HashMap tracer implementing the three collision-resolution strategies
/// from Gianne818/DAA/tree/main/src:
/// - Linear Probing with DEFUNCT tombstones (LinearProbe_HashTable_Marh9/hashtable.hpp)
/// - Double Hashing h(k) + i * h'(k) (DoubleHashing_HashTable_March9_doubleHashing/hashtable.hpp)
/// - Separate Chaining linked-list buckets (HashTablePrac_March11/SeparateChaining/int_hashtable_sepchain.hpp)
/// </summary>
public sealed class HashTableTracer
{
    public HashProbingMode ProbingMode { get; }
    public HashFunctionMode HashFunction { get; }
    public int Capacity { get; }

    private readonly HashSlotStatus[] _status;
    private readonly int?[] _keys;
    private readonly List<int>[] _chains;
    private int _count;
    private int _totalCollisions;

    // MAD parameters from Gianne818/DAA: a = 59, b = 17, p = 509
    private const int MadA = 59;
    private const int MadB = 17;
    private const int MadP = 509;

    public HashTableTracer(
        int capacity = 11,
        HashProbingMode probingMode = HashProbingMode.LinearProbing,
        HashFunctionMode hashFunction = HashFunctionMode.SimpleMod)
    {
        Capacity = System.Math.Clamp(capacity, 3, 29);
        ProbingMode = probingMode;
        HashFunction = hashFunction;
        _status = new HashSlotStatus[Capacity];
        _keys = new int?[Capacity];
        _chains = Enumerable.Range(0, Capacity).Select(_ => new List<int>()).ToArray();
    }

    public int Count => _count;
    public int TotalCollisions => _totalCollisions;

    public int PrimaryHash(int key)
    {
        var absKey = key == int.MinValue ? 0 : System.Math.Abs(key);
        return HashFunction switch
        {
            HashFunctionMode.MadCompression => ((MadA * absKey + MadB) % MadP) % Capacity,
            _ => absKey % Capacity
        };
    }

    public int SecondaryHash(int key)
    {
        var absKey = key == int.MinValue ? 0 : System.Math.Abs(key);
        var q = Capacity > 7 ? 7 : (Capacity > 5 ? 5 : (Capacity > 3 ? 3 : 2));
        if (q >= Capacity) q = System.Math.Max(1, Capacity - 1);
        return q - (absKey % q);
    }

    public string FormatFormula(int? key = null)
    {
        var baseFormula = HashFunction == HashFunctionMode.MadCompression
            ? $"h(k) = ((59k + 17) mod 509) mod {Capacity}"
            : $"h(k) = k mod {Capacity}";

        if (key is null)
        {
            return ProbingMode switch
            {
                HashProbingMode.DoubleHashing => $"{baseFormula},  h'(k) = q - (k mod q)",
                HashProbingMode.SeparateChaining => $"{baseFormula}  (bucket chain)",
                _ => $"{baseFormula},  probe = (h(k) + i) mod {Capacity}"
            };
        }

        var h = PrimaryHash(key.Value);
        return ProbingMode switch
        {
            HashProbingMode.DoubleHashing => $"h({key}) = {h},  h'({key}) = {SecondaryHash(key.Value)}  [step = {SecondaryHash(key.Value)}]",
            HashProbingMode.SeparateChaining => $"h({key}) = {h}  →  bucket[{h}]",
            _ => $"h({key}) = {h}  [linear probe +1 mod {Capacity}]"
        };
    }

    public void Clear()
    {
        Array.Fill(_status, HashSlotStatus.Empty);
        Array.Fill(_keys, null);
        foreach (var ch in _chains) ch.Clear();
        _count = 0;
        _totalCollisions = 0;
    }

    public HashTableStepState BuildSnapshot(
        string summary,
        string? formula = null,
        IReadOnlyList<int>? probes = null,
        Dictionary<int, HashSlotHighlight>? highlights = null,
        Dictionary<int, int>? activeChainIdx = null)
    {
        var buckets = new List<HashBucketSnapshot>(Capacity);
        for (var i = 0; i < Capacity; i++)
        {
            var hl = highlights is not null && highlights.TryGetValue(i, out var h) ? h : HashSlotHighlight.None;
            int? chainIdx = activeChainIdx is not null && activeChainIdx.TryGetValue(i, out var ci) ? ci : null;
            buckets.Add(new HashBucketSnapshot(
                Index: i,
                Status: ProbingMode == HashProbingMode.SeparateChaining
                    ? (_chains[i].Count > 0 ? HashSlotStatus.Occupied : HashSlotStatus.Empty)
                    : _status[i],
                Key: _keys[i],
                Chain: _chains[i].ToArray(),
                Highlight: hl,
                ActiveChainIndex: chainIdx));
        }

        return new HashTableStepState(
            ProbingMode: ProbingMode,
            HashFunction: HashFunction,
            Capacity: Capacity,
            Count: _count,
            TotalCollisions: _totalCollisions,
            HashFormulaText: formula ?? FormatFormula(),
            ProbeSequence: probes?.ToArray() ?? Array.Empty<int>(),
            Buckets: buckets,
            StatusSummary: summary);
    }

    public TraceTimeline<HashTableStepState> Insert(int key)
    {
        var steps = new List<TraceStep<HashTableStepState>>();
        var ops = new List<string>();
        ExecuteInsert(key, steps, ops, out var ok);
        return WrapTimeline(steps, ops, ok ? $"Inserted {key}." : $"Could not insert {key}.", ok);
    }

    public TraceTimeline<HashTableStepState> Search(int key)
    {
        var steps = new List<TraceStep<HashTableStepState>>();
        var ops = new List<string>();
        ExecuteSearch(key, steps, ops, out var found);
        return WrapTimeline(steps, ops, found ? $"Found {key}." : $"Key {key} not found.", found);
    }

    public TraceTimeline<HashTableStepState> Delete(int key)
    {
        var steps = new List<TraceStep<HashTableStepState>>();
        var ops = new List<string>();
        ExecuteDelete(key, steps, ops, out var removed);
        return WrapTimeline(steps, ops, removed ? $"Removed {key}." : $"Key {key} not found.", removed);
    }

    public TraceTimeline<HashTableStepState> RunScript(string script)
    {
        var commands = TreeScriptParser.Parse(script);
        var steps = new List<TraceStep<HashTableStepState>>();
        var ops = new List<string>();
        var allOk = true;

        foreach (var cmd in commands)
        {
            switch (cmd.Kind)
            {
                case TreeCommandKind.Clear:
                    Clear();
                    ops.Add("CLEAR");
                    steps.Add(MakeStep(steps.Count, "Clear Hash Table", "Reset all buckets to EMPTY.", 0, 0, "CLEAR", BuildSnapshot("Table cleared.")));
                    break;
                case TreeCommandKind.Insert when cmd.Key.HasValue:
                    ExecuteInsert(cmd.Key.Value, steps, ops, out var insOk);
                    allOk &= insOk;
                    break;
                case TreeCommandKind.Delete when cmd.Key.HasValue:
                    ExecuteDelete(cmd.Key.Value, steps, ops, out var delOk);
                    allOk &= delOk;
                    break;
                case TreeCommandKind.Search when cmd.Key.HasValue:
                    ExecuteSearch(cmd.Key.Value, steps, ops, out var sOk);
                    allOk &= sOk;
                    break;
            }
        }

        if (steps.Count == 0)
        {
            steps.Add(MakeStep(0, "Ready", "Enter keys or run a script to trace hash table operations.", null, null, null, BuildSnapshot("Empty table.")));
        }

        return WrapTimeline(steps, ops, $"Executed {commands.Count} operation(s). Entries: {_count}/{Capacity}, Collisions: {_totalCollisions}.", allOk);
    }

    private void ExecuteInsert(int key, List<TraceStep<HashTableStepState>> steps, List<string> ops, out bool ok)
    {
        var formula = FormatFormula(key);
        var h = PrimaryHash(key);

        if (ProbingMode == HashProbingMode.SeparateChaining)
        {
            var chain = _chains[h];
            var probes = new List<int> { h };
            var existingIdx = chain.IndexOf(key);
            if (existingIdx >= 0)
            {
                ok = false;
                ops.Add($"INSERT {key} -> duplicate in bucket[{h}]");
                steps.Add(MakeStep(steps.Count, $"Duplicate {key}", $"Key {key} already exists in bucket[{h}].", 1, 2, "DUPLICATE",
                    BuildSnapshot($"Duplicate {key} ignored.", formula, probes, new() { [h] = HashSlotHighlight.Found }, new() { [h] = existingIdx })));
                return;
            }

            if (chain.Count > 0)
            {
                _totalCollisions += chain.Count;
                steps.Add(MakeStep(steps.Count, $"Collision at bucket[{h}]", $"h({key}) = {h} already has {chain.Count} key(s); appending to chain.", 2, 4, "COLLISION",
                    BuildSnapshot($"Chaining collision at bucket[{h}].", formula, probes, new() { [h] = HashSlotHighlight.Collision })));
            }

            chain.Add(key);
            _count++;
            ok = true;
            ops.Add($"INSERT {key} -> bucket[{h}] (chain len {chain.Count})");
            steps.Add(MakeStep(steps.Count, $"Insert {key} into bucket[{h}]", $"Appended {key} to bucket[{h}] linked list.", 3, 5, "INSERT",
                BuildSnapshot($"Inserted {key} at bucket[{h}].", formula, probes, new() { [h] = HashSlotHighlight.Inserted }, new() { [h] = chain.Count - 1 })));
            return;
        }

        // Open Addressing: Linear Probing or Double Hashing
        if (_count >= Capacity)
        {
            ok = false;
            ops.Add($"INSERT {key} -> OVERFLOW");
            steps.Add(MakeStep(steps.Count, "Hash Table Full", $"Cannot insert {key}: table is at capacity ({Capacity}/{Capacity}).", 0, 1, "OVERFLOW",
                BuildSnapshot("Hash Table Overflow.", formula)));
            return;
        }

        var step = ProbingMode == HashProbingMode.DoubleHashing ? SecondaryHash(key) : 1;
        var probeSeq = new List<int>();
        int? firstDefunct = null;

        for (var i = 0; i < Capacity; i++)
        {
            var idx = (h + i * step) % Capacity;
            probeSeq.Add(idx);

            if (_status[idx] == HashSlotStatus.Occupied && _keys[idx] == key)
            {
                ok = false;
                ops.Add($"INSERT {key} -> duplicate at [{idx}]");
                steps.Add(MakeStep(steps.Count, $"Duplicate {key}", $"Key {key} already stored at slot [{idx}].", 2, 5, "DUPLICATE",
                    BuildSnapshot($"Duplicate {key} at [{idx}].", formula, probeSeq, new() { [idx] = HashSlotHighlight.Found })));
                return;
            }

            if (_status[idx] == HashSlotStatus.Empty)
            {
                var target = firstDefunct ?? idx;
                _status[target] = HashSlotStatus.Occupied;
                _keys[target] = key;
                _count++;
                ok = true;
                ops.Add($"INSERT {key} -> slot[{target}] (probes: {probeSeq.Count})");
                steps.Add(MakeStep(steps.Count, $"Insert {key} at [{target}]",
                    firstDefunct.HasValue
                        ? $"Placed {key} into first available DEFUNCT slot [{target}] after {probeSeq.Count} probe(s)."
                        : $"Placed {key} into empty slot [{target}] after {probeSeq.Count} probe(s).",
                    4, 8, "INSERT",
                    BuildSnapshot($"Inserted {key} at [{target}].", formula, probeSeq, new() { [target] = HashSlotHighlight.Inserted })));
                return;
            }

            if (_status[idx] == HashSlotStatus.Defunct && firstDefunct is null)
            {
                firstDefunct = idx;
            }

            _totalCollisions++;
            steps.Add(MakeStep(steps.Count, $"Probe i={i} → slot[{idx}]",
                _status[idx] == HashSlotStatus.Defunct
                    ? $"Slot [{idx}] is DEFUNCT; remembering for reuse and continuing probe."
                    : $"Collision at slot [{idx}] (occupied by {_keys[idx]}). Advancing by +{step}.",
                3, 6, "COLLISION",
                BuildSnapshot($"Collision at [{idx}] for key {key}.", formula, probeSeq, new() { [idx] = HashSlotHighlight.Collision })));
        }

        if (firstDefunct.HasValue)
        {
            var target = firstDefunct.Value;
            _status[target] = HashSlotStatus.Occupied;
            _keys[target] = key;
            _count++;
            ok = true;
            ops.Add($"INSERT {key} -> DEFUNCT slot[{target}]");
            steps.Add(MakeStep(steps.Count, $"Insert {key} at [{target}]", $"Placed {key} into DEFUNCT slot [{target}].", 4, 8, "INSERT",
                BuildSnapshot($"Inserted {key} at [{target}].", formula, probeSeq, new() { [target] = HashSlotHighlight.Inserted })));
            return;
        }

        ok = false;
        ops.Add($"INSERT {key} -> probe cycle exhausted");
        steps.Add(MakeStep(steps.Count, "Probe Exhausted", $"Could not find an open slot for {key}.", 4, 9, "OVERFLOW",
            BuildSnapshot($"No open slot for {key}.", formula, probeSeq)));
    }

    private void ExecuteSearch(int key, List<TraceStep<HashTableStepState>> steps, List<string> ops, out bool found)
    {
        var formula = FormatFormula(key);
        var h = PrimaryHash(key);

        if (ProbingMode == HashProbingMode.SeparateChaining)
        {
            var chain = _chains[h];
            var idx = chain.IndexOf(key);
            found = idx >= 0;
            ops.Add(found ? $"SEARCH {key} -> FOUND in bucket[{h}][{idx}]" : $"SEARCH {key} -> NOT FOUND");
            steps.Add(MakeStep(steps.Count, found ? $"Found {key} in bucket[{h}]" : $"Key {key} Not Found",
                found ? $"Located {key} at position {idx} in bucket[{h}]." : $"Scanned bucket[{h}] ({chain.Count} node(s)); {key} is absent.",
                found ? 2 : 3, found ? 8 : 9, found ? "FOUND" : "MISS",
                BuildSnapshot(found ? $"Found {key} in bucket[{h}]." : $"{key} not found.", formula, new[] { h },
                    new() { [h] = found ? HashSlotHighlight.Found : HashSlotHighlight.Probing },
                    found ? new() { [h] = idx } : null)));
            return;
        }

        var step = ProbingMode == HashProbingMode.DoubleHashing ? SecondaryHash(key) : 1;
        var probeSeq = new List<int>();
        for (var i = 0; i < Capacity; i++)
        {
            var idx = (h + i * step) % Capacity;
            probeSeq.Add(idx);

            if (_status[idx] == HashSlotStatus.Empty)
            {
                found = false;
                ops.Add($"SEARCH {key} -> MISS at empty [{idx}]");
                steps.Add(MakeStep(steps.Count, $"Key {key} Not Found", $"Hit EMPTY slot [{idx}] after {probeSeq.Count} probe(s); stopping search.", 3, 12, "MISS",
                    BuildSnapshot($"{key} not found.", formula, probeSeq, new() { [idx] = HashSlotHighlight.Probing })));
                return;
            }

            if (_status[idx] == HashSlotStatus.Occupied && _keys[idx] == key)
            {
                found = true;
                ops.Add($"SEARCH {key} -> FOUND at [{idx}]");
                steps.Add(MakeStep(steps.Count, $"Found {key} at [{idx}]", $"Matched key {key} at slot [{idx}] in {probeSeq.Count} probe(s).", 2, 11, "FOUND",
                    BuildSnapshot($"Found {key} at [{idx}].", formula, probeSeq, new() { [idx] = HashSlotHighlight.Found })));
                return;
            }

            steps.Add(MakeStep(steps.Count, $"Search probe i={i} → [{idx}]",
                _status[idx] == HashSlotStatus.Defunct
                    ? $"Slot [{idx}] is DEFUNCT; continuing search."
                    : $"Slot [{idx}] holds {_keys[idx]} ≠ {key}; probing next slot.",
                1, 10, "PROBE",
                BuildSnapshot($"Probing [{idx}] for {key}.", formula, probeSeq, new() { [idx] = HashSlotHighlight.Probing })));
        }

        found = false;
        ops.Add($"SEARCH {key} -> MISS");
        steps.Add(MakeStep(steps.Count, $"Key {key} Not Found", $"Completed full probe cycle; {key} is not in the table.", 3, 12, "MISS",
            BuildSnapshot($"{key} not found.", formula, probeSeq)));
    }

    private void ExecuteDelete(int key, List<TraceStep<HashTableStepState>> steps, List<string> ops, out bool removed)
    {
        var formula = FormatFormula(key);
        var h = PrimaryHash(key);

        if (ProbingMode == HashProbingMode.SeparateChaining)
        {
            var chain = _chains[h];
            var idx = chain.IndexOf(key);
            if (idx < 0)
            {
                removed = false;
                ops.Add($"DELETE {key} -> NOT FOUND");
                steps.Add(MakeStep(steps.Count, $"Delete {key}: Not Found", $"Key {key} is not in bucket[{h}].", 4, 12, "MISS",
                    BuildSnapshot($"{key} not found.", formula, new[] { h }, new() { [h] = HashSlotHighlight.Probing })));
                return;
            }

            chain.RemoveAt(idx);
            _count--;
            removed = true;
            ops.Add($"DELETE {key} -> removed from bucket[{h}]");
            steps.Add(MakeStep(steps.Count, $"Removed {key} from bucket[{h}]", $"Unlinked {key} from bucket[{h}] chain.", 4, 11, "DELETE",
                BuildSnapshot($"Removed {key} from bucket[{h}].", formula, new[] { h }, new() { [h] = HashSlotHighlight.Deleted })));
            return;
        }

        var step = ProbingMode == HashProbingMode.DoubleHashing ? SecondaryHash(key) : 1;
        var probeSeq = new List<int>();
        for (var i = 0; i < Capacity; i++)
        {
            var idx = (h + i * step) % Capacity;
            probeSeq.Add(idx);

            if (_status[idx] == HashSlotStatus.Empty)
            {
                removed = false;
                ops.Add($"DELETE {key} -> NOT FOUND");
                steps.Add(MakeStep(steps.Count, $"Delete {key}: Not Found", $"Hit EMPTY slot [{idx}]; {key} is absent.", 5, 16, "MISS",
                    BuildSnapshot($"{key} not found.", formula, probeSeq, new() { [idx] = HashSlotHighlight.Probing })));
                return;
            }

            if (_status[idx] == HashSlotStatus.Occupied && _keys[idx] == key)
            {
                _status[idx] = HashSlotStatus.Defunct;
                _keys[idx] = null;
                _count--;
                removed = true;
                ops.Add($"DELETE {key} -> DEFUNCT at [{idx}]");
                steps.Add(MakeStep(steps.Count, $"Delete {key} → DEFUNCT at [{idx}]", $"Marked slot [{idx}] as DEFUNCT tombstone so later probes remain intact.", 5, 15, "DELETE",
                    BuildSnapshot($"Deleted {key} (slot [{idx}] = DEFUNCT).", formula, probeSeq, new() { [idx] = HashSlotHighlight.Deleted })));
                return;
            }
        }

        removed = false;
        ops.Add($"DELETE {key} -> NOT FOUND");
        steps.Add(MakeStep(steps.Count, $"Delete {key}: Not Found", $"Key {key} is absent from the table.", 5, 16, "MISS",
            BuildSnapshot($"{key} not found.", formula, probeSeq)));
    }

    private TraceStep<HashTableStepState> MakeStep(
        int idx,
        string title,
        string explanation,
        int? pseudoLine,
        int? cppLine,
        string? opCode,
        HashTableStepState state) =>
        new(
            StepIndex: idx,
            Title: title,
            Explanation: explanation,
            ActivePseudocodeLine: pseudoLine,
            State: state,
            HighlightedNodeIds: Array.Empty<string>(),
            HighlightedEdgeIds: Array.Empty<string>(),
            OperationCode: opCode,
            BadgeLabel: null,
            ActiveSourceCodeLine: cppLine);

    private TraceTimeline<HashTableStepState> WrapTimeline(
        List<TraceStep<HashTableStepState>> steps,
        List<string> ops,
        string summary,
        bool isSuccess)
    {
        var (pseudo, cpp) = ProbingMode switch
        {
            HashProbingMode.SeparateChaining => (SepChainPseudocode, SepChainCpp),
            HashProbingMode.DoubleHashing => (DoubleHashPseudocode, DoubleHashCpp),
            _ => (LinearProbePseudocode, LinearProbeCpp)
        };

        return new TraceTimeline<HashTableStepState>(
            steps,
            pseudo,
            ops,
            summary,
            isSuccess,
            sourceCodeLines: cpp,
            sourceLanguage: "C++");
    }

    private static readonly IReadOnlyList<string> LinearProbePseudocode =
    [
        "LinearProbe(key):",
        "  idx = h(key) mod N",
        "  for i = 0..N-1: slot = (idx + i) mod N",
        "    if slot occupied by another key: collision, probe next",
        "    if EMPTY (or first DEFUNCT): insert key",
        "  on delete: mark slot DEFUNCT tombstone"
    ];

    private static readonly IReadOnlyList<string> LinearProbeCpp =
    [
        "// Gianne818/DAA: LinearProbe_HashTable_Marh9/hashtable.hpp",
        "int insert(int key) {",
        "    if (count >= N) throw runtime_error(\"Overflow\");",
        "    int h = hashFunction(key);",
        "    for (int i = 0; i < N; i++) {",
        "        int idx = (h + i) % N;",
        "        if (table[idx] == key) return -1; // duplicate",
        "        if (table[idx] == EMPTY || table[idx] == DEFUNCT) {",
        "            table[idx] = key; count++; return i;",
        "        }",
        "    }",
        "    return -1;",
        "}",
        "bool remove(int key) {",
        "    int idx = search(key);",
        "    if (idx >= 0) { table[idx] = DEFUNCT; count--; return true; }",
        "    return false;",
        "}"
    ];

    private static readonly IReadOnlyList<string> DoubleHashPseudocode =
    [
        "DoubleHash(key):",
        "  h1 = primaryHash(key),  step = q - (key mod q)",
        "  for i = 0..N-1: slot = (h1 + i * step) mod N",
        "    if slot occupied: collision, jump by +step",
        "    if EMPTY (or first DEFUNCT): insert key",
        "  on delete: mark slot DEFUNCT tombstone"
    ];

    private static readonly IReadOnlyList<string> DoubleHashCpp =
    [
        "// Gianne818/DAA: DoubleHashing_HashTable_March9/hashtable.hpp",
        "void insert(int key) {",
        "    if (n >= capacity) throw runtime_error(\"Overflow\");",
        "    int h = primaryHash(key), step = secondaryHash(key);",
        "    for (int i = 0; i < capacity; i++) {",
        "        int idx = (h + i * step) % capacity;",
        "        if (table[idx] == key) return; // duplicate",
        "        if (table[idx] == EMPTY || table[idx] == DEFUNCT) {",
        "            table[idx] = key; n++; return;",
        "        }",
        "    }",
        "}",
        "int search(int key) { /* probe (h + i*step) % N until EMPTY */ }",
        "bool remove(int key) {",
        "    int idx = search(key);",
        "    if (idx >= 0) { table[idx] = DEFUNCT; n--; return true; }",
        "    return false;",
        "}"
    ];

    private static readonly IReadOnlyList<string> SepChainPseudocode =
    [
        "SeparateChaining(key):",
        "  idx = hashFunction(key) mod N",
        "  check bucket[idx] linked list for key",
        "  insert: append key to bucket[idx] tail",
        "  delete: unlink key from bucket[idx] list"
    ];

    private static readonly IReadOnlyList<string> SepChainCpp =
    [
        "// Gianne818/DAA: SeparateChaining/int_hashtable_sepchain.hpp",
        "int insert(int key) {",
        "    int idx = hashFunction(key);",
        "    if (table[idx].get(key) != -1) return -1;",
        "    int collisions = table[idx].size;",
        "    table[idx].addTail(key); count++;",
        "    return collisions;",
        "}",
        "int search(int key) { return table[hashFunction(key)].get(key); }",
        "int remove(int key) {",
        "    int idx = hashFunction(key);",
        "    int pos = table[idx].remove(key); if (pos != -1) count--;",
        "    return pos;",
        "}"
    ];
}
