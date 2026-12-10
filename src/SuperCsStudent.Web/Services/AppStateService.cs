using System.Text.Json;
using SuperCsStudent.Core.Workspace;

namespace SuperCsStudent.Web.Services;

public sealed record QuickCommandItem(
    string Id,
    string Title,
    string Subtitle,
    string Category,
    string Route,
    string? PresetKey = null);

public sealed record SavedAutomataConstraint(
    string Id,
    string Name,
    string TargetKind,
    string Spec,
    string SourceKind,
    string? Alphabet,
    string DefaultInput,
    List<string> Samples);

public sealed record WorkspaceSnapshot(
    string Theme,
    string EmptyStringSymbol,
    string BlankTapeSymbol,
    bool SnapMotion,
    List<WorkspaceDocument> RecentWorkspaces,
    List<SavedAutomataConstraint>? SavedConstraints = null);

public sealed class AppStateService
{
    public const string StorageKey = "scs_workspace_v1";

    public string Theme { get; private set; } = "light";
    public bool IsDark => Theme == "dark";
    public string EmptyStringSymbol { get; set; } = "e";
    public string BlankTapeSymbol { get; set; } = "#";
    public bool SnapMotion { get; set; } = false;
    public bool SidebarCollapsed { get; set; } = false;
    public bool CommandPaletteOpen { get; set; } = false;
    public bool SettingsOpen { get; set; } = false;
    public string? PendingPresetKey { get; set; }
    public string? PendingAutomataSpec { get; set; }
    public string? PendingAutomataAlphabet { get; set; }
    public bool HasHydratedStorage { get; private set; }

    public List<WorkspaceDocument> RecentWorkspaces { get; } = new();
    public List<SavedAutomataConstraint> SavedConstraints { get; } = new();

    public event Action? OnChange;
    public event Action? OnUndoRequested;

    public void RequestUndo() => OnUndoRequested?.Invoke();

    public void SaveCustomConstraint(SavedAutomataConstraint item)
    {
        SavedConstraints.RemoveAll(c =>
            string.Equals(c.Id, item.Id, StringComparison.Ordinal) ||
            (string.Equals(c.TargetKind, item.TargetKind, StringComparison.Ordinal) &&
             string.Equals(c.Name, item.Name, StringComparison.OrdinalIgnoreCase)));
        SavedConstraints.Insert(0, item);
        if (SavedConstraints.Count > 30)
        {
            SavedConstraints.RemoveRange(30, SavedConstraints.Count - 30);
        }
        Notify();
    }

    public void DeleteCustomConstraint(string id)
    {
        if (SavedConstraints.RemoveAll(c => string.Equals(c.Id, id, StringComparison.Ordinal)) > 0)
        {
            Notify();
        }
    }

    public void SetTheme(string theme)
    {
        Theme = theme == "dark" ? "dark" : "light";
        Notify();
    }

    public void ToggleSidebar()
    {
        SidebarCollapsed = !SidebarCollapsed;
        Notify();
    }

    public void SetCommandPalette(bool open)
    {
        CommandPaletteOpen = open;
        Notify();
    }

    public void SetSettingsOpen(bool open)
    {
        SettingsOpen = open;
        Notify();
    }

    public void RecordRecent(WorkspaceDocument doc)
    {
        RecentWorkspaces.RemoveAll(w => w.Id == doc.Id);
        RecentWorkspaces.Insert(0, doc);
        if (RecentWorkspaces.Count > 10)
            RecentWorkspaces.RemoveAt(RecentWorkspaces.Count - 1);
        Notify();
    }

    public string ExportSnapshotJson()
    {
        var snap = new WorkspaceSnapshot(
            Theme,
            EmptyStringSymbol,
            BlankTapeSymbol,
            SnapMotion,
            RecentWorkspaces.ToList(),
            SavedConstraints.ToList());
        return JsonSerializer.Serialize(snap, WorkspaceJson.Options);
    }

    public bool TryImportSnapshotJson(string? json, out int importedCount, out string? error, bool mergeExistingRecents = false)
    {
        importedCount = 0;
        error = null;
        if (string.IsNullOrWhiteSpace(json))
        {
            error = "Workspace JSON file is empty.";
            return false;
        }

        try
        {
            var snap = JsonSerializer.Deserialize<WorkspaceSnapshot>(json, WorkspaceJson.Options);
            if (snap is null)
            {
                error = "Invalid workspace snapshot format.";
                return false;
            }

            Theme = snap.Theme == "dark" ? "dark" : "light";
            EmptyStringSymbol = snap.EmptyStringSymbol is "e" or "ε" or "λ" ? snap.EmptyStringSymbol : "e";
            BlankTapeSymbol = snap.BlankTapeSymbol is "#" or "␣" or "_" ? snap.BlankTapeSymbol : "#";
            SnapMotion = snap.SnapMotion;

            var existing = mergeExistingRecents ? RecentWorkspaces.ToList() : new List<WorkspaceDocument>();
            RecentWorkspaces.Clear();
            foreach (var doc in existing)
            {
                RecentWorkspaces.Add(doc);
            }
            if (snap.RecentWorkspaces is not null)
            {
                foreach (var doc in snap.RecentWorkspaces)
                {
                    if (!RecentWorkspaces.Any(w => w.Id == doc.Id))
                    {
                        RecentWorkspaces.Add(doc);
                    }
                }
            }
            if (RecentWorkspaces.Count > 10)
            {
                RecentWorkspaces.RemoveRange(10, RecentWorkspaces.Count - 10);
            }

            if (snap.SavedConstraints is not null)
            {
                var existingSaved = mergeExistingRecents ? SavedConstraints.ToList() : new List<SavedAutomataConstraint>();
                SavedConstraints.Clear();
                foreach (var sc in existingSaved)
                {
                    SavedConstraints.Add(sc);
                }
                foreach (var sc in snap.SavedConstraints)
                {
                    if (!SavedConstraints.Any(x => string.Equals(x.Id, sc.Id, StringComparison.Ordinal)))
                    {
                        SavedConstraints.Add(sc);
                    }
                }
                if (SavedConstraints.Count > 30)
                {
                    SavedConstraints.RemoveRange(30, SavedConstraints.Count - 30);
                }
            }
            else if (!mergeExistingRecents)
            {
                SavedConstraints.Clear();
            }

            importedCount = RecentWorkspaces.Count;
            HasHydratedStorage = true;
            Notify();
            return true;
        }
        catch (Exception ex)
        {
            error = $"Could not parse workspace JSON: {ex.Message}";
            return false;
        }
    }

    public void MarkHydrated()
    {
        HasHydratedStorage = true;
    }

    public void ResetWorkspace()
    {
        Theme = "light";
        EmptyStringSymbol = "e";
        BlankTapeSymbol = "#";
        SnapMotion = false;
        RecentWorkspaces.Clear();
        SavedConstraints.Clear();
        Notify();
    }

    public void Notify() => OnChange?.Invoke();

    public IReadOnlyList<QuickCommandItem> GetQuickCommands() =>
    [
        new("nav-home", "Studio Hub", "Overview and quick presets", "Navigate", "/"),
        new("nav-automata", "Automata & Formal Languages", "DFA, NFA, CFG, PDA, Turing Machine studio", "Navigate", "/automata"),
        new("nav-daa", "Algorithm Runtime Analyzer", "Block builder, cost toggles, exact T(n) & Big-O", "Navigate", "/daa"),
        new("nav-structures", "Tree & Graph Tracer", "Binary, BST, AVL, Splay, (2,4), Red-Black & Graphs", "Navigate", "/structures"),
        new("nav-notes", "Study Notebook", "Cloud-synced CS notes & saved problems (Supabase)", "Navigate", "/notes"),

        new("auto-palindrome", "TM Schema: Palindromes (w = w^R)", "Machine-schema diagram + macro & micro trace", "Automata", "/automata", "tm-palindrome"),
        new("auto-anbn-pda", "PDA: a^n b^n", "Empty-stack + final-state 5-column trace", "Automata", "/automata", "pda-anbn"),
        new("auto-contains-aba", "DFA: Contains 'aba'", "Minimal DFA trace, regular grammar & decisions", "Automata", "/automata", "dfa-contains-aba"),
        new("auto-nfa-starts", "NFA: Starts with 'aba'", "Compact 2-state string-edge NFA & subset map", "Automata", "/automata", "nfa-starts-aba"),
        new("auto-expr-cfg", "CFG: Arithmetic E/T/F", "Leftmost derivation and on-demand parse tree", "Automata", "/automata", "cfg-arith"),

        new("daa-nested3", "3-Level Nested Dependent Loop", "T(n) = (2/3)n^3 + 4n^2 + (22/3)n + 3", "Runtime", "/daa", "nested-3"),
        new("daa-log", "Logarithmic Step Loop (i *= 2)", "T(n) = 4 log_2 n + 3", "Runtime", "/daa", "log-base2"),
        new("daa-findsmall", "Find Minimum with Branch", "Best vs Worst Case exact T(n) = 6n - 2", "Runtime", "/daa", "find-small"),
        new("daa-recur", "Divide & Conquer Recurrence", "T(n) = 2T(n/2) + n -> Master Theorem & Unrolling", "Runtime", "/daa", "recur-nlogn"),

        new("struct-splay", "Splay Tree Deletion Variants", "Compare BST-delete vs Splay Max-Left / Min-Right", "Structures", "/structures", "splay-delete"),
        new("struct-24", "(2,4) Tree Overflow & Fusion", "Toggle 3rd-key (k3) vs 2nd-key (k2) split rules", "Structures", "/structures", "tree24-split"),
        new("struct-rb", "Red-Black Tree + (2,4) Isomorphism", "Trinode restructuring and double-black fixes", "Structures", "/structures", "rb-demo"),
        new("struct-dijkstra", "Weighted Graph: Dijkstra & MST", "Cloud relaxation, Prim-Jarnik, Kruskal + 4 reps", "Structures", "/structures", "graph-airport")
    ];
}
