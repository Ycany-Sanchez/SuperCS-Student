using SuperCsStudent.Algorithms.Analysis;
using SuperCsStudent.Algorithms.Ast;

namespace SuperCsStudent.Algorithms.Presets;

/// <summary>
/// Ready-to-load algorithm example containing both an immutable AST and synchronized Blockly workspace JSON.
/// </summary>
public sealed record AlgorithmPreset(
    string Key,
    string Title,
    string Category,
    string Description,
    bool IsRecursive,
    AlgorithmFunction Ast,
    string BlocklyStateJson,
    RecurrenceSpec? RecurrenceSpec = null);

/// <summary>
/// Curated catalog of iterative and recursive algorithm presets covering loops, steps,
/// logarithms, modified bounds, multi-level nested summations, early exits, and recurrences.
/// </summary>
public static class AlgorithmPresets
{
    private static readonly IReadOnlyList<AlgorithmPreset> _all = BuildAll();
    private static readonly IReadOnlyDictionary<string, AlgorithmPreset> _byKey =
        _all.ToDictionary(p => p.Key, StringComparer.OrdinalIgnoreCase);

    public static IReadOnlyList<AlgorithmPreset> All => _all;

    public static AlgorithmPreset Blank { get; } = BuildIterative(
        key: "blank-custom",
        title: "Blank Function (Custom)",
        category: "Custom",
        description: "Empty function ready to drag loop, branch, and statement blocks.",
        ast: new AlgorithmFunction("algorithm", new[] { "n" }, Array.Empty<AlgorithmStatement>()));

    public static IReadOnlyList<string> OrderedCategories { get; } = new[]
    {
        "Linear Loops",
        "Step Loops",
        "Logarithmic Loops",
        "Conditional Loops",
        "Modified Bounds",
        "Nested Loops",
        "Sorting Algorithms",
        "Recurrences"
    };

    public static AlgorithmPreset Get(string key)
    {
        if (TryGet(key, out var preset) && preset is not null) return preset;
        throw new KeyNotFoundException($"Unknown algorithm preset key '{key}'.");
    }

    public static bool TryGet(string key, out AlgorithmPreset? preset)
    {
        if (!string.IsNullOrEmpty(key))
        {
            if (_byKey.TryGetValue(key, out preset)) return true;
            if (string.Equals(key, Blank.Key, StringComparison.OrdinalIgnoreCase))
            {
                preset = Blank;
                return true;
            }
        }
        preset = null;
        return false;
    }

    private static IReadOnlyList<AlgorithmPreset> BuildAll()
    {
        return new List<AlgorithmPreset>
        {
            BuildIterative(
                key: "nested-3",
                title: "3-Level Triangular Nested Loops",
                category: "Nested Loops",
                description: "Three dependent nested loops (i=1..n, j=1..i, k=1..j) producing exact cubic fraction (2/3)n^3 + 4n^2 + (22/3)n + 3.",
                ast: new AlgorithmFunction(
                    "tripleNestedSum",
                    new[] { "n" },
                    new AlgorithmStatement[]
                    {
                        new DeclareStatement(new[] { "i", "j", "k", "sum" }, "n3_decl"),
                        new AssignStatement("sum", "=", new LiteralExpr("0"), "n3_init"),
                        new ForStatement("i", "1", "<=", "n", "++", "1", new AlgorithmStatement[]
                        {
                            new ForStatement("j", "1", "<=", "i", "++", "1", new AlgorithmStatement[]
                            {
                                new ForStatement("k", "1", "<=", "j", "++", "1", new AlgorithmStatement[]
                                {
                                    new AssignStatement("sum", "=",
                                        new BinaryExpr("+", new VariableExpr("sum"), new VariableExpr("k")),
                                        "n3_body")
                                }, "n3_for_k")
                            }, "n3_for_j")
                        }, "n3_for_i"),
                        new ReturnStatement(new VariableExpr("sum"), "n3_ret")
                    })),

            BuildIterative(
                key: "log-base2",
                title: "Doubling Loop (Base-2 Log)",
                category: "Logarithmic Loops",
                description: "Multiplicative loop multiplying iterator by 2 each iteration: T(n) = 4 log_2 n + 3.",
                ast: BuildSumArrayLoop("logBase2Sum", "1", "<=", "n", "*=", "2", "lb2")),

            BuildIterative(
                key: "find-small",
                title: "Minimum Element Scan",
                category: "Conditional Loops",
                description: "Single-branch conditional inside a scan loop: Worst 6n - 2, Best 4n.",
                ast: new AlgorithmFunction(
                    "findSmall",
                    new[] { "array[]", "n" },
                    new AlgorithmStatement[]
                    {
                        new DeclareStatement(new[] { "i", "min" }, "fs_decl"),
                        new AssignStatement("min", "=", new ArrayAccessExpr("array", "0"), "fs_init"),
                        new ForStatement("i", "1", "<", "n", "++", "1", new AlgorithmStatement[]
                        {
                            new IfStatement(
                                new BinaryExpr("<", new ArrayAccessExpr("array", "i"), new VariableExpr("min")),
                                new AlgorithmStatement[]
                                {
                                    new AssignStatement("min", "=", new ArrayAccessExpr("array", "i"), "fs_update")
                                },
                                Array.Empty<AlgorithmStatement>(),
                                "fs_if")
                        }, "fs_for"),
                        new ReturnStatement(new VariableExpr("min"), "fs_ret")
                    })),

            BuildRecursive(
                key: "recur-nlogn",
                title: "Divide-and-Conquer Linear Merge",
                category: "Recurrences",
                description: "Splits input in half across two recursive calls with linear combine work: T(n) = 2T(n/2) + n.",
                ast: new AlgorithmFunction(
                    "divideConquerMerge",
                    new[] { "array[]", "n" },
                    new AlgorithmStatement[]
                    {
                        new IfStatement(
                            new BinaryExpr("<=", new VariableExpr("n"), new LiteralExpr("1")),
                            new AlgorithmStatement[] { new ReturnStatement(new LiteralExpr("1"), "rnl_base") },
                            new AlgorithmStatement[]
                            {
                                new ForStatement("i", "1", "<=", "n", "++", "1", new AlgorithmStatement[]
                                {
                                    new AssignStatement("sum", "+=", new ArrayAccessExpr("array", "i"), "rnl_work")
                                }, "rnl_for"),
                                new RecursiveCallStatement(2, "n/2", "rnl_rec")
                            },
                            "rnl_if")
                    }),
                spec: new RecurrenceSpec(1, 1, 2, DivideByB: 2, SubtractC: null, NonRecursiveWorkLatex: "n", WorkPolyDegreeK: 1)),

            BuildIterative(
                key: "find-sum",
                title: "Linear Array Summation",
                category: "Linear Loops",
                description: "Accumulates array elements from 0 to n - 1: T(n) = 5n + 3.",
                ast: new AlgorithmFunction(
                    "findSum",
                    new[] { "array[]", "n" },
                    new AlgorithmStatement[]
                    {
                        new DeclareStatement(new[] { "i", "sum" }, "sum_decl"),
                        new AssignStatement("sum", "=", new LiteralExpr("0"), "sum_init"),
                        new ForStatement("i", "0", "<", "n", "++", "1", new AlgorithmStatement[]
                        {
                            new AssignStatement("sum", "=",
                                new BinaryExpr("+", new VariableExpr("sum"), new ArrayAccessExpr("array", "i")),
                                "sum_body")
                        }, "sum_for"),
                        new ReturnStatement(new VariableExpr("sum"), "sum_ret")
                    })),

            BuildIterative(
                key: "find-x-break",
                title: "Linear Search with Early Exit",
                category: "Conditional Loops",
                description: "Breaks immediately on first match: Worst 4n + 3 = O(n), Best 7 = Ω(1) (Not tight).",
                ast: new AlgorithmFunction(
                    "findTarget",
                    new[] { "array[]", "n", "x" },
                    new AlgorithmStatement[]
                    {
                        new DeclareStatement(new[] { "i", "found", "pos" }, "fx_decl"),
                        new AssignStatement("found", "=", new LiteralExpr("0"), "fx_init"),
                        new ForStatement("i", "0", "<", "n", "++", "1", new AlgorithmStatement[]
                        {
                            new IfStatement(
                                new BinaryExpr("==", new ArrayAccessExpr("array", "i"), new VariableExpr("x")),
                                new AlgorithmStatement[]
                                {
                                    new AssignStatement("found", "=", new LiteralExpr("1"), "fx_found"),
                                    new AssignStatement("pos", "=", new VariableExpr("i"), "fx_pos"),
                                    new BreakStatement("fx_break")
                                },
                                Array.Empty<AlgorithmStatement>(),
                                "fx_if")
                        }, "fx_for"),
                        new ReturnStatement(new VariableExpr("found"), "fx_ret")
                    })),

            BuildIterative(
                key: "two-loops",
                title: "Sequential Sum and Product Loops",
                category: "Linear Loops",
                description: "Two independent sequential loops with compound assignments and binary return: T(n) = 8n + 7.",
                ast: new AlgorithmFunction(
                    "sumAndProduct",
                    new[] { "array[]", "n" },
                    new AlgorithmStatement[]
                    {
                        new DeclareStatement(new[] { "i", "sum", "prod" }, "tl_decl"),
                        new AssignStatement("sum", "=", new LiteralExpr("0"), "tl_init1"),
                        new AssignStatement("prod", "=", new LiteralExpr("1"), "tl_init2"),
                        new ForStatement("i", "0", "<", "n", "++", "1", new AlgorithmStatement[]
                        {
                            new AssignStatement("sum", "+=", new ArrayAccessExpr("array", "i"), "tl_body1")
                        }, "tl_for1"),
                        new ForStatement("i", "0", "<", "n", "++", "1", new AlgorithmStatement[]
                        {
                            new AssignStatement("prod", "*=", new ArrayAccessExpr("array", "i"), "tl_body2")
                        }, "tl_for2"),
                        new ReturnStatement(
                            new BinaryExpr("+", new VariableExpr("sum"), new VariableExpr("prod")),
                            "tl_ret")
                    })),

            BuildIterative(
                key: "step-2",
                title: "Stride-2 Step Loop",
                category: "Step Loops",
                description: "Additive loop advancing by 2 each iteration: T(n) = 2n + 3.",
                ast: BuildSumArrayLoop("stepTwoSum", "1", "<=", "n", "+=", "2", "st2")),

            BuildIterative(
                key: "step-3",
                title: "Stride-3 Step Loop",
                category: "Step Loops",
                description: "Additive loop advancing by 3 each iteration: T(n) = (4/3)n + 3.",
                ast: BuildSumArrayLoop("stepThreeSum", "1", "<=", "n", "+=", "3", "st3")),

            BuildIterative(
                key: "log-base10",
                title: "Base-10 Multiplicative Loop",
                category: "Logarithmic Loops",
                description: "Multiplicative loop multiplying iterator by 10 each step: T(n) = 4 log_10 n + 3.",
                ast: BuildSumArrayLoop("logBase10Sum", "1", "<=", "n", "*=", "10", "lb10")),

            BuildIterative(
                key: "bound-plus10",
                title: "Shifted Upper Bound (n + 10)",
                category: "Modified Bounds",
                description: "Linear loop running up to n + 10: T(n) = 4n + 43.",
                ast: BuildSumArrayLoop("boundPlusTen", "1", "<=", "n+10", "++", "1", "bp10")),

            BuildIterative(
                key: "bound-times5",
                title: "Scaled Upper Bound (n * 5)",
                category: "Modified Bounds",
                description: "Linear loop running up to 5n: T(n) = 20n + 3.",
                ast: BuildSumArrayLoop("boundTimesFive", "1", "<=", "n*5", "++", "1", "bt5")),

            BuildIterative(
                key: "bound-nsq",
                title: "Quadratic Upper Bound (n * n)",
                category: "Modified Bounds",
                description: "Single loop iterating up to n^2: T(n) = 4n^2 + 3.",
                ast: BuildSumArrayLoop("boundNSquared", "1", "<=", "n*n", "++", "1", "bnsq")),

            BuildIterative(
                key: "nested-square",
                title: "Square Nested Loops (n x n)",
                category: "Nested Loops",
                description: "Independent nested loops (i=1..n, j=1..n): T(n) = 4n^2 + 4n + 3.",
                ast: BuildDoubleNestedSum("nestedSquare", "1", "n", "++", "1", "1", "n", "++", "1", "nsq")),

            BuildIterative(
                key: "nested-dependent",
                title: "Triangular Nested Loops (j = 1..i)",
                category: "Nested Loops",
                description: "Dependent inner bound j <= i evaluated via exact summation: T(n) = 2n^2 + 6n + 3.",
                ast: BuildDoubleNestedSum("nestedTriangular", "1", "n", "++", "1", "1", "i", "++", "1", "ndep")),

            BuildIterative(
                key: "nested-step4",
                title: "Outer Stride-4 Nested Loops",
                category: "Nested Loops",
                description: "Outer loop steps by 4 with full inner n-loop: T(n) = n^2 + n + 3.",
                ast: BuildDoubleNestedSum("nestedStepFour", "1", "n", "+=", "4", "1", "n", "++", "1", "nst4")),

            BuildIterative(
                key: "nested-log",
                title: "Linear-Logarithmic Nested Loops",
                category: "Nested Loops",
                description: "Outer linear loop with inner doubling loop: T(n) = 4n log_2 n + 4n + 3.",
                ast: BuildDoubleNestedSum("nestedLogarithmic", "1", "n", "++", "1", "1", "n", "*=", "2", "nlog")),

            BuildIterative(
                key: "nested-start3",
                title: "Offset Start (i = 3..n) Nested Loops",
                category: "Nested Loops",
                description: "Outer loop begins at i = 3 with inner loop j = 1..n: T(n) = 4n^2 - 4n - 5.",
                ast: BuildDoubleNestedSum("nestedStartThree", "3", "n", "++", "1", "1", "n", "++", "1", "ns3")),

            BuildIterative(
                key: "nested-start4",
                title: "Offset Start (i = 4..n) Triangular Loops",
                category: "Nested Loops",
                description: "Dependent triangular sum starting at i = 4 via lower-bound splitting: T(n) = 2n^2 + 6n - 33.",
                ast: BuildDoubleNestedSum("nestedStartFour", "4", "n", "++", "1", "1", "i", "++", "1", "ns4")),

            BuildRecursive(
                key: "recur-factorial",
                title: "Linear Decrease Recurrence",
                category: "Recurrences",
                description: "Decreases problem size by 1 with constant per-call work: T(n) = T(n - 1) + 1 = Θ(n).",
                ast: new AlgorithmFunction(
                    "factorialLinear",
                    new[] { "n" },
                    new AlgorithmStatement[]
                    {
                        new IfStatement(
                            new BinaryExpr("<=", new VariableExpr("n"), new LiteralExpr("1")),
                            new AlgorithmStatement[] { new ReturnStatement(new LiteralExpr("1"), "rf_base") },
                            new AlgorithmStatement[]
                            {
                                new RecursiveCallStatement(1, "n-1", "rf_rec"),
                                new ReturnStatement(new VariableExpr("n"), "rf_ret")
                            },
                            "rf_if")
                    }),
                spec: new RecurrenceSpec(0, 1, 1, DivideByB: null, SubtractC: 1, NonRecursiveWorkLatex: "1", WorkPolyDegreeK: 0)),

            BuildRecursive(
                key: "recur-n2",
                title: "Quadratic Subtraction Recurrence",
                category: "Recurrences",
                description: "Decreases by 1 with linear work per frame: T(n) = T(n - 1) + n = Θ(n^2).",
                ast: new AlgorithmFunction(
                    "quadraticDecrease",
                    new[] { "n" },
                    new AlgorithmStatement[]
                    {
                        new IfStatement(
                            new BinaryExpr("<=", new VariableExpr("n"), new LiteralExpr("1")),
                            new AlgorithmStatement[] { new ReturnStatement(new LiteralExpr("1"), "rn2_base") },
                            new AlgorithmStatement[]
                            {
                                new ForStatement("i", "1", "<=", "n", "++", "1", new AlgorithmStatement[]
                                {
                                    new AssignStatement("sum", "+=", new VariableExpr("i"), "rn2_work")
                                }, "rn2_for"),
                                new RecursiveCallStatement(1, "n-1", "rn2_rec")
                            },
                            "rn2_if")
                    }),
                spec: new RecurrenceSpec(1, 1, 1, DivideByB: null, SubtractC: 1, NonRecursiveWorkLatex: "n", WorkPolyDegreeK: 1)),

            BuildRecursive(
                key: "recur-n3",
                title: "Cubic Subtraction Recurrence",
                category: "Recurrences",
                description: "Decreases by 1 with quadratic work per frame: T(n) = T(n - 1) + n^2 = Θ(n^3).",
                ast: new AlgorithmFunction(
                    "cubicDecrease",
                    new[] { "n" },
                    new AlgorithmStatement[]
                    {
                        new IfStatement(
                            new BinaryExpr("<=", new VariableExpr("n"), new LiteralExpr("1")),
                            new AlgorithmStatement[] { new ReturnStatement(new LiteralExpr("1"), "rn3_base") },
                            new AlgorithmStatement[]
                            {
                                new ForStatement("i", "1", "<=", "n", "++", "1", new AlgorithmStatement[]
                                {
                                    new ForStatement("j", "1", "<=", "n", "++", "1", new AlgorithmStatement[]
                                    {
                                        new AssignStatement("sum", "+=", new VariableExpr("j"), "rn3_work")
                                    }, "rn3_for_j")
                                }, "rn3_for_i"),
                                new RecursiveCallStatement(1, "n-1", "rn3_rec")
                            },
                            "rn3_if")
                    }),
                spec: new RecurrenceSpec(1, 1, 1, DivideByB: null, SubtractC: 1, NonRecursiveWorkLatex: "n^2", WorkPolyDegreeK: 2)),

            BuildRecursive(
                key: "recur-log",
                title: "Binary Halving Recurrence",
                category: "Recurrences",
                description: "Halves problem size with constant work per step: T(n) = T(n / 2) + 1 = Θ(log n).",
                ast: new AlgorithmFunction(
                    "binaryHalving",
                    new[] { "array[]", "n" },
                    new AlgorithmStatement[]
                    {
                        new IfStatement(
                            new BinaryExpr("<=", new VariableExpr("n"), new LiteralExpr("1")),
                            new AlgorithmStatement[] { new ReturnStatement(new LiteralExpr("1"), "rlog_base") },
                            new AlgorithmStatement[]
                            {
                                new RecursiveCallStatement(1, "n/2", "rlog_rec")
                            },
                            "rlog_if")
                    }),
                spec: new RecurrenceSpec(1, 1, 1, DivideByB: 2, SubtractC: null, NonRecursiveWorkLatex: "1", WorkPolyDegreeK: 0)),

            BuildRecursive(
                key: "recur-linear-div2",
                title: "Halving with Linear Work",
                category: "Recurrences",
                description: "Single recursive call on half input plus linear scan: T(n) = T(n / 2) + n = Θ(n).",
                ast: new AlgorithmFunction(
                    "halvingLinearWork",
                    new[] { "array[]", "n" },
                    new AlgorithmStatement[]
                    {
                        new IfStatement(
                            new BinaryExpr("<=", new VariableExpr("n"), new LiteralExpr("1")),
                            new AlgorithmStatement[] { new ReturnStatement(new LiteralExpr("1"), "rld_base") },
                            new AlgorithmStatement[]
                            {
                                new ForStatement("i", "1", "<=", "n", "++", "1", new AlgorithmStatement[]
                                {
                                    new AssignStatement("sum", "+=", new ArrayAccessExpr("array", "i"), "rld_work")
                                }, "rld_for"),
                                new RecursiveCallStatement(1, "n/2", "rld_rec")
                            },
                            "rld_if")
                    }),
                spec: new RecurrenceSpec(1, 1, 1, DivideByB: 2, SubtractC: null, NonRecursiveWorkLatex: "n", WorkPolyDegreeK: 1)),

            // --- Sorting Algorithms & Tower of Hanoi (Gianne818/DAA/tree/main/src) ---
            BuildIterative(
                key: "sort-bubble",
                title: "Bubble Sort",
                category: "Sorting Algorithms",
                description: "Gianne818/DAA BasicSortingAlgorithms: nested adjacent-swap passes (i = 0..n-2, j = 0..n-2-i) -> Θ(n^2).",
                ast: new AlgorithmFunction(
                    "bubbleSort",
                    new[] { "arr[]", "n" },
                    new AlgorithmStatement[]
                    {
                        new DeclareStatement(new[] { "i", "j", "temp" }, "bs_decl"),
                        new ForStatement("i", "1", "<=", "n", "++", "1", new AlgorithmStatement[]
                        {
                            new ForStatement("j", "1", "<=", "n - i", "++", "1", new AlgorithmStatement[]
                            {
                                new IfStatement(
                                    new BinaryExpr(">", new ArrayAccessExpr("arr", "j"), new ArrayAccessExpr("arr", "j + 1")),
                                    new AlgorithmStatement[]
                                    {
                                        new AssignStatement("temp", "=", new ArrayAccessExpr("arr", "j"), "bs_swap1"),
                                        new AssignStatement("arr[j]", "=", new ArrayAccessExpr("arr", "j + 1"), "bs_swap2"),
                                        new AssignStatement("arr[j + 1]", "=", new VariableExpr("temp"), "bs_swap3")
                                    },
                                    Array.Empty<AlgorithmStatement>(),
                                    "bs_if")
                            }, "bs_for_j")
                        }, "bs_for_i"),
                        new ReturnStatement(new VariableExpr("arr"), "bs_ret")
                    })),

            BuildIterative(
                key: "sort-selection",
                title: "Selection Sort",
                category: "Sorting Algorithms",
                description: "Gianne818/DAA BasicSortingAlgorithms: scans unsorted suffix (j = i+1..n) for minimum and swaps into place -> Θ(n^2).",
                ast: new AlgorithmFunction(
                    "selectionSort",
                    new[] { "arr[]", "n" },
                    new AlgorithmStatement[]
                    {
                        new DeclareStatement(new[] { "i", "j", "minIdx", "temp" }, "ss_decl"),
                        new ForStatement("i", "1", "<=", "n - 1", "++", "1", new AlgorithmStatement[]
                        {
                            new AssignStatement("minIdx", "=", new VariableExpr("i"), "ss_min"),
                            new ForStatement("j", "i + 1", "<=", "n", "++", "1", new AlgorithmStatement[]
                            {
                                new IfStatement(
                                    new BinaryExpr("<", new ArrayAccessExpr("arr", "j"), new ArrayAccessExpr("arr", "minIdx")),
                                    new AlgorithmStatement[]
                                    {
                                        new AssignStatement("minIdx", "=", new VariableExpr("j"), "ss_upd")
                                    },
                                    Array.Empty<AlgorithmStatement>(),
                                    "ss_if")
                            }, "ss_for_j"),
                            new AssignStatement("temp", "=", new ArrayAccessExpr("arr", "i"), "ss_sw1"),
                            new AssignStatement("arr[i]", "=", new ArrayAccessExpr("arr", "minIdx"), "ss_sw2"),
                            new AssignStatement("arr[minIdx]", "=", new VariableExpr("temp"), "ss_sw3")
                        }, "ss_for_i"),
                        new ReturnStatement(new VariableExpr("arr"), "ss_ret")
                    })),

            BuildIterative(
                key: "sort-insertion",
                title: "Insertion Sort",
                category: "Sorting Algorithms",
                description: "Gianne818/DAA BasicSortingAlgorithms: inserts arr[i] into sorted prefix with early exit -> Best Θ(n), Worst Θ(n^2).",
                ast: new AlgorithmFunction(
                    "insertionSort",
                    new[] { "arr[]", "n" },
                    new AlgorithmStatement[]
                    {
                        new DeclareStatement(new[] { "i", "j", "current" }, "is_decl"),
                        new ForStatement("i", "2", "<=", "n", "++", "1", new AlgorithmStatement[]
                        {
                            new AssignStatement("current", "=", new ArrayAccessExpr("arr", "i"), "is_cur"),
                            new ForStatement("j", "1", "<=", "i - 1", "++", "1", new AlgorithmStatement[]
                            {
                                new IfStatement(
                                    new BinaryExpr("<", new VariableExpr("current"), new ArrayAccessExpr("arr", "j")),
                                    new AlgorithmStatement[]
                                    {
                                        new AssignStatement("arr[j + 1]", "=", new ArrayAccessExpr("arr", "j"), "is_shift")
                                    },
                                    new AlgorithmStatement[]
                                    {
                                        new BreakStatement("is_break")
                                    },
                                    "is_if")
                            }, "is_for_j"),
                            new AssignStatement("arr[j + 1]", "=", new VariableExpr("current"), "is_place")
                        }, "is_for_i"),
                        new ReturnStatement(new VariableExpr("arr"), "is_ret")
                    })),

            BuildIterative(
                key: "sort-counting",
                title: "Counting Sort",
                category: "Sorting Algorithms",
                description: "Gianne818/DAA Midterms_March19/CountingSort: findMax/findMin, frequency tally, cumulative prefix sums, and stable placement -> Θ(n + k) (linear passes when k = O(n)).",
                ast: new AlgorithmFunction(
                    "countingSort",
                    new[] { "arr[]", "n" },
                    new AlgorithmStatement[]
                    {
                        new DeclareStatement(new[] { "i", "maxVal", "minVal" }, "cs_decl"),
                        new AssignStatement("maxVal", "=", new ArrayAccessExpr("arr", "0"), "cs_max0"),
                        new AssignStatement("minVal", "=", new ArrayAccessExpr("arr", "0"), "cs_min0"),
                        new ForStatement("i", "1", "<=", "n", "++", "1", new AlgorithmStatement[]
                        {
                            new IfStatement(
                                new BinaryExpr(">", new ArrayAccessExpr("arr", "i"), new VariableExpr("maxVal")),
                                new AlgorithmStatement[] { new AssignStatement("maxVal", "=", new ArrayAccessExpr("arr", "i"), "cs_updmax") },
                                Array.Empty<AlgorithmStatement>(),
                                "cs_ifmax")
                        }, "cs_for_minmax"),
                        new ForStatement("i", "1", "<=", "n", "++", "1", new AlgorithmStatement[]
                        {
                            new AssignStatement("count[i]", "+=", new LiteralExpr("1"), "cs_freq")
                        }, "cs_for_freq"),
                        new ForStatement("i", "2", "<=", "n", "++", "1", new AlgorithmStatement[]
                        {
                            new AssignStatement("count[i]", "+=", new ArrayAccessExpr("count", "i - 1"), "cs_prefix")
                        }, "cs_for_prefix"),
                        new ForStatement("i", "1", "<=", "n", "++", "1", new AlgorithmStatement[]
                        {
                            new AssignStatement("result[i]", "=", new ArrayAccessExpr("arr", "i"), "cs_place")
                        }, "cs_for_place"),
                        new ReturnStatement(new VariableExpr("result"), "cs_ret")
                    })),

            BuildRecursive(
                key: "sort-merge",
                title: "Merge Sort",
                category: "Sorting Algorithms",
                description: "Gianne818/DAA MergeSort: splits array in half, recursively sorts both halves, and merges in linear time: T(n) = 2T(n/2) + n = Θ(n log n).",
                ast: new AlgorithmFunction(
                    "mergeSort",
                    new[] { "arr[]", "n" },
                    new AlgorithmStatement[]
                    {
                        new IfStatement(
                            new BinaryExpr("<=", new VariableExpr("n"), new LiteralExpr("1")),
                            new AlgorithmStatement[] { new ReturnStatement(new VariableExpr("arr"), "ms_base") },
                            new AlgorithmStatement[]
                            {
                                new RecursiveCallStatement(2, "n/2", "ms_rec"),
                                new ForStatement("i", "1", "<=", "n", "++", "1", new AlgorithmStatement[]
                                {
                                    new AssignStatement("temp[i]", "=", new ArrayAccessExpr("arr", "i"), "ms_merge")
                                }, "ms_for")
                            },
                            "ms_if")
                    }),
                spec: new RecurrenceSpec(1, 1, 2, DivideByB: 2, SubtractC: null, NonRecursiveWorkLatex: "n", WorkPolyDegreeK: 1)),

            BuildRecursive(
                key: "sort-quick",
                title: "Quick Sort (Balanced Partition)",
                category: "Sorting Algorithms",
                description: "Gianne818/DAA QuickSort: partitions around pivot in Θ(n) and recurses on two subarrays: T(n) = 2T(n/2) + n = Θ(n log n) average (Θ(n^2) worst).",
                ast: new AlgorithmFunction(
                    "quickSort",
                    new[] { "arr[]", "n" },
                    new AlgorithmStatement[]
                    {
                        new IfStatement(
                            new BinaryExpr("<=", new VariableExpr("n"), new LiteralExpr("1")),
                            new AlgorithmStatement[] { new ReturnStatement(new VariableExpr("arr"), "qs_base") },
                            new AlgorithmStatement[]
                            {
                                new ForStatement("i", "1", "<=", "n", "++", "1", new AlgorithmStatement[]
                                {
                                    new AssignStatement("pivotIdx", "+=", new LiteralExpr("1"), "qs_part")
                                }, "qs_for"),
                                new RecursiveCallStatement(2, "n/2", "qs_rec")
                            },
                            "qs_if")
                    }),
                spec: new RecurrenceSpec(1, 1, 2, DivideByB: 2, SubtractC: null, NonRecursiveWorkLatex: "n", WorkPolyDegreeK: 1)),

            BuildIterative(
                key: "sort-heap",
                title: "Heap Sort",
                category: "Sorting Algorithms",
                description: "Builds a max-heap and extracts the maximum n times with O(log_2 n) heapify sift-down -> Θ(n log n).",
                ast: new AlgorithmFunction(
                    "heapSort",
                    new[] { "arr[]", "n" },
                    new AlgorithmStatement[]
                    {
                        new DeclareStatement(new[] { "i", "k", "temp" }, "hs_decl"),
                        new ForStatement("i", "1", "<=", "n", "++", "1", new AlgorithmStatement[]
                        {
                            new AssignStatement("temp", "=", new ArrayAccessExpr("arr", "0"), "hs_swap1"),
                            new AssignStatement("arr[0]", "=", new ArrayAccessExpr("arr", "i"), "hs_swap2"),
                            new AssignStatement("arr[i]", "=", new VariableExpr("temp"), "hs_swap3"),
                            new ForStatement("k", "1", "<=", "n", "*=", "2", new AlgorithmStatement[]
                            {
                                new AssignStatement("temp", "=", new ArrayAccessExpr("arr", "k"), "hs_sift")
                            }, "hs_heapify")
                        }, "hs_for_i"),
                        new ReturnStatement(new VariableExpr("arr"), "hs_ret")
                    })),

            BuildIterative(
                key: "sort-shell",
                title: "Shell Sort",
                category: "Sorting Algorithms",
                description: "Halving gap sequence (log_2 n passes) performing gapped insertion shifts across the array -> Θ(n log n) passes (O(n^2) worst with n/2 gaps).",
                ast: new AlgorithmFunction(
                    "shellSort",
                    new[] { "arr[]", "n" },
                    new AlgorithmStatement[]
                    {
                        new DeclareStatement(new[] { "gap", "i", "temp" }, "sh_decl"),
                        new ForStatement("gap", "1", "<=", "n", "*=", "2", new AlgorithmStatement[]
                        {
                            new ForStatement("i", "1", "<=", "n", "++", "1", new AlgorithmStatement[]
                            {
                                new IfStatement(
                                    new BinaryExpr("<", new ArrayAccessExpr("arr", "i"), new ArrayAccessExpr("arr", "i - 1")),
                                    new AlgorithmStatement[]
                                    {
                                        new AssignStatement("temp", "=", new ArrayAccessExpr("arr", "i"), "sh_sw1"),
                                        new AssignStatement("arr[i]", "=", new ArrayAccessExpr("arr", "i - 1"), "sh_sw2"),
                                        new AssignStatement("arr[i - 1]", "=", new VariableExpr("temp"), "sh_sw3")
                                    },
                                    Array.Empty<AlgorithmStatement>(),
                                    "sh_if")
                            }, "sh_for_i")
                        }, "sh_for_gap"),
                        new ReturnStatement(new VariableExpr("arr"), "sh_ret")
                    })),

            BuildIterative(
                key: "sort-radix",
                title: "Radix Sort",
                category: "Sorting Algorithms",
                description: "Runs stable counting-sort passes for each base-10 digit (exp *= 10) -> Θ(d · (n + 10)) = Θ(n log_10 n).",
                ast: new AlgorithmFunction(
                    "radixSort",
                    new[] { "arr[]", "n" },
                    new AlgorithmStatement[]
                    {
                        new DeclareStatement(new[] { "exp", "i" }, "rx_decl"),
                        new ForStatement("exp", "1", "<=", "n", "*=", "10", new AlgorithmStatement[]
                        {
                            new ForStatement("i", "1", "<=", "n", "++", "1", new AlgorithmStatement[]
                            {
                                new AssignStatement("count[i]", "+=", new LiteralExpr("1"), "rx_count")
                            }, "rx_for_count"),
                            new ForStatement("i", "1", "<=", "n", "++", "1", new AlgorithmStatement[]
                            {
                                new AssignStatement("output[i]", "=", new ArrayAccessExpr("arr", "i"), "rx_place")
                            }, "rx_for_place")
                        }, "rx_for_exp"),
                        new ReturnStatement(new VariableExpr("output"), "rx_ret")
                    })),

            BuildIterative(
                key: "sort-bucket",
                title: "Bucket Sort",
                category: "Sorting Algorithms",
                description: "Scatters n elements into buckets and insertion-sorts each bucket -> Best Θ(n) uniform distribution, Worst Θ(n^2) single bucket.",
                ast: new AlgorithmFunction(
                    "bucketSort",
                    new[] { "arr[]", "n" },
                    new AlgorithmStatement[]
                    {
                        new DeclareStatement(new[] { "i", "j", "key" }, "bk_decl"),
                        new ForStatement("i", "1", "<=", "n", "++", "1", new AlgorithmStatement[]
                        {
                            new AssignStatement("bucket[i]", "=", new ArrayAccessExpr("arr", "i"), "bk_scatter")
                        }, "bk_for_scatter"),
                        new ForStatement("i", "1", "<=", "n", "++", "1", new AlgorithmStatement[]
                        {
                            new AssignStatement("key", "=", new ArrayAccessExpr("bucket", "i"), "bk_key"),
                            new ForStatement("j", "1", "<=", "i", "++", "1", new AlgorithmStatement[]
                            {
                                new IfStatement(
                                    new BinaryExpr("<", new VariableExpr("key"), new ArrayAccessExpr("bucket", "j")),
                                    new AlgorithmStatement[]
                                    {
                                        new AssignStatement("bucket[j + 1]", "=", new ArrayAccessExpr("bucket", "j"), "bk_shift")
                                    },
                                    new AlgorithmStatement[]
                                    {
                                        new BreakStatement("bk_break")
                                    },
                                    "bk_if")
                            }, "bk_for_j")
                        }, "bk_for_sort"),
                        new ReturnStatement(new VariableExpr("bucket"), "bk_ret")
                    })),

            BuildRecursive(
                key: "recur-hanoi",
                title: "Tower of Hanoi",
                category: "Recurrences",
                description: "Gianne818/DAA Midterms_March19/TowerOfHanoi: moves n-1 disks twice plus 1 disk move: T(n) = 2T(n - 1) + 1 = Θ(2^n).",
                ast: new AlgorithmFunction(
                    "hanoi",
                    new[] { "n" },
                    new AlgorithmStatement[]
                    {
                        new IfStatement(
                            new BinaryExpr("==", new VariableExpr("n"), new LiteralExpr("1")),
                            new AlgorithmStatement[] { new ReturnStatement(new LiteralExpr("1"), "hanoi_base") },
                            new AlgorithmStatement[]
                            {
                                new AssignStatement("moves", "+=", new LiteralExpr("1"), "hanoi_move"),
                                new RecursiveCallStatement(2, "n-1", "hanoi_rec")
                            },
                            "hanoi_if")
                    }),
                spec: new RecurrenceSpec(1, 1, 2, DivideByB: null, SubtractC: 1, NonRecursiveWorkLatex: "1", WorkPolyDegreeK: 0))
        };
    }

    private static AlgorithmPreset BuildIterative(
        string key,
        string title,
        string category,
        string description,
        AlgorithmFunction ast)
    {
        return new AlgorithmPreset(
            Key: key,
            Title: title,
            Category: category,
            Description: description,
            IsRecursive: false,
            Ast: ast,
            BlocklyStateJson: AlgorithmAstSerializer.ToBlocklyWorkspaceJson(ast),
            RecurrenceSpec: null);
    }

    private static AlgorithmPreset BuildRecursive(
        string key,
        string title,
        string category,
        string description,
        AlgorithmFunction ast,
        RecurrenceSpec spec)
    {
        return new AlgorithmPreset(
            Key: key,
            Title: title,
            Category: category,
            Description: description,
            IsRecursive: true,
            Ast: ast,
            BlocklyStateJson: AlgorithmAstSerializer.ToBlocklyWorkspaceJson(ast),
            RecurrenceSpec: spec);
    }

    private static AlgorithmFunction BuildSumArrayLoop(
        string name,
        string start,
        string cmp,
        string bound,
        string stepOp,
        string stepVal,
        string idPrefix)
    {
        return new AlgorithmFunction(
            name,
            new[] { "array[]", "n" },
            new AlgorithmStatement[]
            {
                new DeclareStatement(new[] { "i", "sum" }, $"{idPrefix}_decl"),
                new AssignStatement("sum", "=", new LiteralExpr("0"), $"{idPrefix}_init"),
                new ForStatement("i", start, cmp, bound, stepOp, stepVal, new AlgorithmStatement[]
                {
                    new AssignStatement("sum", "+=", new ArrayAccessExpr("array", "i"), $"{idPrefix}_body")
                }, $"{idPrefix}_for"),
                new ReturnStatement(new VariableExpr("sum"), $"{idPrefix}_ret")
            });
    }

    private static AlgorithmFunction BuildDoubleNestedSum(
        string name,
        string outerStart,
        string outerBound,
        string outerStepOp,
        string outerStepVal,
        string innerStart,
        string innerBound,
        string innerStepOp,
        string innerStepVal,
        string idPrefix)
    {
        return new AlgorithmFunction(
            name,
            new[] { "n" },
            new AlgorithmStatement[]
            {
                new DeclareStatement(new[] { "i", "j", "sum" }, $"{idPrefix}_decl"),
                new AssignStatement("sum", "=", new LiteralExpr("0"), $"{idPrefix}_init"),
                new ForStatement("i", outerStart, "<=", outerBound, outerStepOp, outerStepVal, new AlgorithmStatement[]
                {
                    new ForStatement("j", innerStart, "<=", innerBound, innerStepOp, innerStepVal, new AlgorithmStatement[]
                    {
                        new AssignStatement("sum", "=",
                            new BinaryExpr("+", new VariableExpr("sum"), new VariableExpr("j")),
                            $"{idPrefix}_body")
                    }, $"{idPrefix}_for_j")
                }, $"{idPrefix}_for_i"),
                new ReturnStatement(new VariableExpr("sum"), $"{idPrefix}_ret")
            });
    }
}
