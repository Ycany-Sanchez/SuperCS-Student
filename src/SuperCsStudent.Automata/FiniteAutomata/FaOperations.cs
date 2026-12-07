namespace SuperCsStudent.Automata.FiniteAutomata;

public sealed record FaDecisionResult(
    bool Result,
    string? Counterexample,
    string Explanation);

/// <summary>
/// Regular language closure operations and decision algorithms with shortest counterexample witnesses.
/// </summary>
public static class FaOperations
{
    public static Dfa Complement(Dfa dfa, IEnumerable<char>? overAlphabet = null)
    {
        var completed = dfa.Complete(overAlphabet);
        var flippedAccept = completed.States.Where(s => !completed.AcceptStates.Contains(s));
        return new Dfa(completed.States, completed.OrderedAlphabet, completed.Transitions, completed.StartState, flippedAccept)
            .Minimize();
    }

    public static Dfa Union(Dfa first, Dfa second)
    {
        return Product(first, second, (aAcc, bAcc) => aAcc || bAcc).Minimize();
    }

    public static Dfa Intersection(Dfa first, Dfa second)
    {
        return Product(first, second, (aAcc, bAcc) => aAcc && bAcc).Minimize();
    }

    public static Dfa Difference(Dfa first, Dfa second)
    {
        return Product(first, second, (aAcc, bAcc) => aAcc && !bAcc).Minimize();
    }

    public static Dfa SymmetricDifference(Dfa first, Dfa second)
    {
        return Product(first, second, (aAcc, bAcc) => aAcc != bAcc).Minimize();
    }

    public static Dfa Concatenation(Dfa first, Dfa second)
    {
        var alpha = new SortedSet<char>(first.OrderedAlphabet);
        foreach (var c in second.OrderedAlphabet) alpha.Add(c);

        var states = new List<string>();
        var transitions = new List<NfaTransition>();

        foreach (var s in first.OrderedStates) states.Add($"a_{s}");
        foreach (var s in second.OrderedStates) states.Add($"b_{s}");

        foreach (var kv in first.Transitions)
        {
            transitions.Add(new NfaTransition($"a_{kv.Key.State}", kv.Key.Symbol.ToString(), $"a_{kv.Value}"));
        }

        foreach (var kv in second.Transitions)
        {
            transitions.Add(new NfaTransition($"b_{kv.Key.State}", kv.Key.Symbol.ToString(), $"b_{kv.Value}"));
        }

        foreach (var acc in first.AcceptStates)
        {
            transitions.Add(new NfaTransition($"a_{acc}", AutomataSymbols.Empty, $"b_{second.StartState}"));
        }

        var accept = second.AcceptStates.Select(s => $"b_{s}");
        var nfa = new Nfa(states, alpha, transitions, $"a_{first.StartState}", accept);
        return nfa.ToMinimalDfa();
    }

    public static Dfa KleeneStar(Dfa dfa)
    {
        const string newStart = "star_start";
        var states = new List<string> { newStart };
        var transitions = new List<NfaTransition>
        {
            new(newStart, AutomataSymbols.Empty, $"k_{dfa.StartState}")
        };

        foreach (var s in dfa.OrderedStates) states.Add($"k_{s}");
        foreach (var kv in dfa.Transitions)
        {
            transitions.Add(new NfaTransition($"k_{kv.Key.State}", kv.Key.Symbol.ToString(), $"k_{kv.Value}"));
        }

        var accept = new List<string> { newStart };
        foreach (var acc in dfa.AcceptStates)
        {
            var prefixed = $"k_{acc}";
            accept.Add(prefixed);
            transitions.Add(new NfaTransition(prefixed, AutomataSymbols.Empty, $"k_{dfa.StartState}"));
        }

        var nfa = new Nfa(states, dfa.OrderedAlphabet, transitions, newStart, accept);
        return nfa.ToMinimalDfa();
    }

    private static Dfa Product(Dfa first, Dfa second, Func<bool, bool, bool> acceptPredicate)
    {
        var commonAlpha = new SortedSet<char>(first.OrderedAlphabet);
        foreach (var c in second.OrderedAlphabet) commonAlpha.Add(c);

        var a = first.Complete(commonAlpha);
        var b = second.Complete(commonAlpha);

        var startPair = (a.StartState, b.StartState);
        var pairToName = new Dictionary<(string, string), string> { [startPair] = "p0" };
        var queue = new Queue<(string, string)>();
        queue.Enqueue(startPair);

        var transitions = new Dictionary<(string State, char Symbol), string>();
        var accept = new HashSet<string>(StringComparer.Ordinal);

        while (queue.Count > 0)
        {
            var cur = queue.Dequeue();
            var fromName = pairToName[cur];
            if (acceptPredicate(a.AcceptStates.Contains(cur.Item1), b.AcceptStates.Contains(cur.Item2)))
            {
                accept.Add(fromName);
            }

            foreach (var sym in commonAlpha)
            {
                var nextPair = (a.Transitions[(cur.Item1, sym)], b.Transitions[(cur.Item2, sym)]);
                if (!pairToName.TryGetValue(nextPair, out var toName))
                {
                    toName = $"p{pairToName.Count}";
                    pairToName[nextPair] = toName;
                    queue.Enqueue(nextPair);
                }
                transitions[(fromName, sym)] = toName;
            }
        }

        return new Dfa(pairToName.Values, commonAlpha, transitions, "p0", accept);
    }

    // --- Five Decision Algorithms ---

    public static FaDecisionResult Accepts(Dfa dfa, string? input)
    {
        var raw = AutomataSymbols.NormalizeWord(input, dfa.Alphabet);
        var display = FormatWitness(raw, dfa.Alphabet);
        var accepted = dfa.Accepts(input);
        return accepted
            ? new FaDecisionResult(true, null, $"The DFA accepts '{display}'.")
            : new FaDecisionResult(false, display, $"The DFA rejects '{display}'.");
    }

    public static FaDecisionResult IsEmpty(Dfa dfa)
    {
        var witness = FindShortestAcceptedWord(dfa);
        if (witness is null)
        {
            return new FaDecisionResult(true, null, "L(M) = ∅ (no accepting state is reachable).");
        }

        var display = FormatWitness(witness, dfa.Alphabet);
        return new FaDecisionResult(false, display, $"L(M) ≠ ∅; shortest accepted string is '{display}'.");
    }

    public static FaDecisionResult IsUniversal(Dfa dfa, IEnumerable<char>? overAlphabet = null)
    {
        var comp = Complement(dfa, overAlphabet);
        var witness = FindShortestAcceptedWord(comp);
        if (witness is null)
        {
            return new FaDecisionResult(true, null, "L(M) = Σ* (every string over Σ is accepted).");
        }

        var display = FormatWitness(witness, comp.Alphabet);
        return new FaDecisionResult(false, display, $"L(M) ≠ Σ*; shortest rejected string is '{display}'.");
    }

    public static FaDecisionResult IsSubsetOf(Dfa first, Dfa second)
    {
        var diff = Difference(first, second);
        var witness = FindShortestAcceptedWord(diff);
        if (witness is null)
        {
            return new FaDecisionResult(true, null, "L(M1) ⊆ L(M2) (L(M1) \\ L(M2) = ∅).");
        }

        var display = FormatWitness(witness, diff.Alphabet);
        return new FaDecisionResult(false, display, $"L(M1) ⊄ L(M2); counterexample '{display}' is in L(M1) but not L(M2).");
    }

    public static FaDecisionResult AreEquivalent(Dfa first, Dfa second)
    {
        var symDiff = SymmetricDifference(first, second);
        var witness = FindShortestAcceptedWord(symDiff);
        if (witness is null)
        {
            return new FaDecisionResult(true, null, "L(M1) = L(M2) (symmetric difference is empty).");
        }

        var display = FormatWitness(witness, symDiff.Alphabet);
        var inFirst = first.Accepts(witness);
        var detail = inFirst
            ? $"'{display}' is accepted by M1 but rejected by M2."
            : $"'{display}' is accepted by M2 but rejected by M1.";
        return new FaDecisionResult(false, display, $"L(M1) ≠ L(M2); {detail}");
    }

    /// <summary>
    /// Breadth-first search for the lexicographically shortest string accepted by the DFA.
    /// Returns null if the language is empty; returns "" for the empty string.
    /// </summary>
    public static string? FindShortestAcceptedWord(Dfa dfa)
    {
        var visited = new HashSet<string>(StringComparer.Ordinal) { dfa.StartState };
        var queue = new Queue<(string State, string Word)>();
        queue.Enqueue((dfa.StartState, string.Empty));

        while (queue.Count > 0)
        {
            var (state, word) = queue.Dequeue();
            if (dfa.AcceptStates.Contains(state))
            {
                return word;
            }

            foreach (var sym in dfa.OrderedAlphabet)
            {
                if (dfa.Transitions.TryGetValue((state, sym), out var next) && visited.Add(next))
                {
                    queue.Enqueue((next, word + sym));
                }
            }
        }

        return null;
    }

    private static string FormatWitness(string raw, IReadOnlySet<char> alphabet)
    {
        if (raw.Length == 0)
        {
            return alphabet.Contains('e') ? string.Empty : AutomataSymbols.Empty;
        }
        return raw;
    }

    /// <summary>
    /// Converts a DFA into an equivalent simplified regular expression (using '+' for union)
    /// via GNFA state elimination.
    /// </summary>
    public static string ToRegex(Dfa dfa)
    {
        var transitions = new List<(string From, string Label, string To)>(dfa.Transitions.Count);
        foreach (var kv in dfa.Transitions)
        {
            transitions.Add((kv.Key.State, kv.Key.Symbol.ToString(), kv.Value));
        }
        return EliminateToRegex(dfa.OrderedStates, dfa.StartState, dfa.AcceptStates, transitions);
    }

    /// <summary>
    /// Converts an NFA (including epsilon and multi-character transitions) into an equivalent
    /// simplified regular expression (using '+' for union) via GNFA state elimination.
    /// </summary>
    public static string ToRegex(Nfa nfa)
    {
        var transitions = new List<(string From, string Label, string To)>(nfa.Transitions.Count);
        foreach (var t in nfa.Transitions)
        {
            var label = string.IsNullOrEmpty(t.Symbol) || t.Symbol == AutomataSymbols.Empty || t.Symbol == "ε"
                ? string.Empty
                : t.Symbol;
            transitions.Add((t.FromState, label, t.ToState));
        }
        return EliminateToRegex(nfa.OrderedStates, nfa.StartState, nfa.AcceptStates, transitions);
    }

    private sealed record RxExpr(int Prec, string Text)
    {
        // Precedence: 0 = Union (+), 1 = Concat, 2 = Star (*), 3 = Atom/Epsilon
        public static readonly RxExpr Empty = new(3, "ε");
    }

    private static RxExpr RxUnion(RxExpr? a, RxExpr? b)
    {
        if (a is null) return b!;
        if (b is null) return a;
        if (a.Text == b.Text) return a;

        var parts = new List<string>();
        void AddParts(RxExpr e)
        {
            if (e.Prec == 0)
            {
                parts.AddRange(SplitTopLevelUnion(e.Text));
            }
            else
            {
                parts.Add(e.Text);
            }
        }
        AddParts(a);
        AddParts(b);

        var distinct = parts
            .Distinct(StringComparer.Ordinal)
            .OrderBy(p => p == "ε" ? 0 : 1)
            .ThenBy(p => p.Length)
            .ThenBy(p => p, StringComparer.Ordinal)
            .ToList();
        if (distinct.Count == 1)
        {
            return new RxExpr(a.Text == distinct[0] ? a.Prec : b.Prec, distinct[0]);
        }
        return new RxExpr(0, string.Join("+", distinct));
    }

    private static IEnumerable<string> SplitTopLevelUnion(string expr)
    {
        var depth = 0;
        var start = 0;
        for (var i = 0; i < expr.Length; i++)
        {
            if (expr[i] == '(') depth++;
            else if (expr[i] == ')') depth--;
            else if (expr[i] == '+' && depth == 0)
            {
                yield return expr[start..i];
                start = i + 1;
            }
        }
        yield return expr[start..];
    }

    private static RxExpr? RxConcat(RxExpr? a, RxExpr? b)
    {
        if (a is null || b is null) return null;
        if (a.Text == "ε") return b;
        if (b.Text == "ε") return a;
        var left = a.Prec == 0 ? $"({a.Text})" : a.Text;
        var right = b.Prec == 0 ? $"({b.Text})" : b.Text;
        return new RxExpr(1, left + right);
    }

    private static RxExpr RxStar(RxExpr? a)
    {
        if (a is null || a.Text == "ε") return RxExpr.Empty;
        if (a.Prec == 2) return a;
        if (a.Prec == 3 && a.Text.Length == 1)
        {
            return new RxExpr(2, a.Text + "*");
        }
        return new RxExpr(2, $"({a.Text})*");
    }

    private static string EliminateToRegex(
        IReadOnlyList<string> allStates,
        string startState,
        IReadOnlySet<string> acceptStates,
        List<(string From, string Label, string To)> rawTransitions)
    {
        if (acceptStates.Count == 0 || !allStates.Contains(startState))
        {
            return "∅";
        }

        var fwd = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        var rev = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        foreach (var s in allStates)
        {
            fwd[s] = new HashSet<string>(StringComparer.Ordinal);
            rev[s] = new HashSet<string>(StringComparer.Ordinal);
        }
        foreach (var (from, _, to) in rawTransitions)
        {
            if (fwd.TryGetValue(from, out var fSet)) fSet.Add(to);
            if (rev.TryGetValue(to, out var rSet)) rSet.Add(from);
        }

        var reachable = new HashSet<string>(StringComparer.Ordinal) { startState };
        var q = new Queue<string>();
        q.Enqueue(startState);
        while (q.Count > 0)
        {
            var cur = q.Dequeue();
            if (!fwd.TryGetValue(cur, out var nexts)) continue;
            foreach (var n in nexts)
            {
                if (reachable.Add(n)) q.Enqueue(n);
            }
        }

        var coReachable = new HashSet<string>(StringComparer.Ordinal);
        foreach (var acc in acceptStates)
        {
            if (reachable.Contains(acc) && coReachable.Add(acc)) q.Enqueue(acc);
        }
        while (q.Count > 0)
        {
            var cur = q.Dequeue();
            if (!rev.TryGetValue(cur, out var prevs)) continue;
            foreach (var p in prevs)
            {
                if (reachable.Contains(p) && coReachable.Add(p)) q.Enqueue(p);
            }
        }

        if (!coReachable.Contains(startState))
        {
            return "∅";
        }

        const string gnfaStart = "__gnfa_start__";
        const string gnfaAccept = "__gnfa_accept__";

        var edges = new Dictionary<(string From, string To), RxExpr>();
        void AddEdge(string from, string to, RxExpr expr)
        {
            edges[(from, to)] = edges.TryGetValue((from, to), out var existing)
                ? RxUnion(existing, expr)
                : expr;
        }

        AddEdge(gnfaStart, startState, RxExpr.Empty);
        foreach (var acc in acceptStates)
        {
            if (coReachable.Contains(acc))
            {
                AddEdge(acc, gnfaAccept, RxExpr.Empty);
            }
        }
        foreach (var (from, label, to) in rawTransitions)
        {
            if (!coReachable.Contains(from) || !coReachable.Contains(to)) continue;
            var rx = label.Length == 0
                ? RxExpr.Empty
                : new RxExpr(label.Length == 1 ? 3 : 1, label);
            AddEdge(from, to, rx);
        }

        var remaining = allStates.Where(coReachable.Contains).ToList();
        while (remaining.Count > 0)
        {
            string best = remaining[0];
            int bestScore = int.MaxValue;
            foreach (var k in remaining)
            {
                var inDeg = edges.Keys.Count(e => e.To == k && e.From != k);
                var outDeg = edges.Keys.Count(e => e.From == k && e.To != k);
                var hasLoop = edges.ContainsKey((k, k)) ? 1 : 0;
                var score = inDeg * outDeg * 2 + hasLoop;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = k;
                }
            }

            remaining.Remove(best);
            edges.TryGetValue((best, best), out var loop);
            var loopStar = loop is not null ? RxStar(loop) : null;

            var incoming = edges.Where(kv => kv.Key.To == best && kv.Key.From != best).ToList();
            var outgoing = edges.Where(kv => kv.Key.From == best && kv.Key.To != best).ToList();

            foreach (var inc in incoming)
            {
                foreach (var outg in outgoing)
                {
                    var mid = loopStar is not null ? RxConcat(inc.Value, loopStar) : inc.Value;
                    var combined = RxConcat(mid, outg.Value);
                    if (combined is not null)
                    {
                        AddEdge(inc.Key.From, outg.Key.To, combined);
                    }
                }
            }

            foreach (var key in edges.Keys.Where(e => e.From == best || e.To == best).ToList())
            {
                edges.Remove(key);
            }
        }

        return edges.TryGetValue((gnfaStart, gnfaAccept), out var result) ? result.Text : "∅";
    }
}
