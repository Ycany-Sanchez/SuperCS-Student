using SuperCsStudent.Core.Tracing;

namespace SuperCsStudent.Structures.Trees;

public enum TreeReferenceKind
{
    BinaryTree,
    Bst,
    Avl,
    Splay,
    TwoFour,
    RedBlack
}

public enum TreeReferenceOp
{
    Insert,
    Delete,
    Search,
    Batch
}

/// <summary>
/// C++ reference implementations for AVL, (2,4) Tree, and Red-Black Tree
/// with synchronized line mapping from TraceStep operation codes / pseudocode lines.
/// </summary>
public static class TreeReferenceCode
{
    // --- Binary Tree ---
    public static readonly IReadOnlyList<string> BinaryTreeOpsCpp =
    [
        "node* addRoot(string elem) {",                                   // 0
        "    if (root != nullptr) throw logic_error(\"Root exists\");",   // 1
        "    root = create_node(elem, nullptr);",                         // 2
        "    return root;",                                               // 3
        "}",                                                              // 4
        "node* addLeft(node* p, string elem) {",                          // 5
        "    if (p->left != nullptr) throw logic_error(\"Has left\");",   // 6
        "    p->left = create_node(elem, p);",                            // 7
        "    return p->left;",                                            // 8
        "}",                                                              // 9
        "node* addRight(node* p, string elem) {",                         // 10
        "    if (p->right != nullptr) throw logic_error(\"Has right\");", // 11
        "    p->right = create_node(elem, p);",                           // 12
        "    return p->right;",                                           // 13
        "}",                                                              // 14
        "void remove(node* n) {",                                         // 15
        "    if (n->left && n->right) throw logic_error(\"2 children\");",// 16
        "    node* child = n->left ? n->left : n->right;",                // 17
        "    if (child) child->parent = n->parent;",                      // 18
        "    /* reattach child to n->parent (or root) and delete n */",   // 19
        "}"                                                               // 20
    ];

    public static readonly IReadOnlyList<string> BinaryTreeTraversalCpp =
    [
        "void preorder(node* n) {",                                       // 0
        "    if (!n) return;",                                            // 1
        "    visit(n); preorder(n->left); preorder(n->right);",           // 2
        "}",                                                              // 3
        "void inorder(node* n) {",                                        // 4
        "    if (!n) return;",                                            // 5
        "    inorder(n->left); visit(n); inorder(n->right);",             // 6
        "}",                                                              // 7
        "void postorder(node* n) {",                                      // 8
        "    if (!n) return;",                                            // 9
        "    postorder(n->left); postorder(n->right); visit(n);",         // 10
        "}",                                                              // 11
        "void levelorder(node* root) {",                                  // 12
        "    queue<node*> q; if (root) q.push(root);",                    // 13
        "    while (!q.empty()) { node* u = q.front(); q.pop(); visit(u); }", // 14
        "}"                                                               // 15
    ];

    // --- Binary Search Tree (BST) ---
    public static readonly IReadOnlyList<string> BstInsertCpp =
    [
        "node* insert(int num) {",                                        // 0
        "    if (!root) return root = create_node(num, nullptr);",        // 1
        "    node* curr = root;",                                         // 2
        "    while (true) {",                                             // 3
        "        if (num == curr->elem) return curr; // duplicate",       // 4
        "        if (num < curr->elem) {",                                // 5
        "            if (!curr->left) return curr->left = create_node(num, curr);", // 6
        "            curr = curr->left;",                                 // 7
        "        } else {",                                               // 8
        "            if (!curr->right) return curr->right = create_node(num, curr);", // 9
        "            curr = curr->right;",                                // 10
        "        }",                                                      // 11
        "    }",                                                          // 12
        "}"                                                               // 13
    ];

    public static readonly IReadOnlyList<string> BstDeleteCpp =
    [
        "bool remove(int num) {",                                         // 0
        "    node* n = search_node(root, num);",                          // 1
        "    if (!n) return false;",                                      // 2
        "    if (n->left && n->right) {",                                 // 3
        "        node* r = n->right; while (r->left) r = r->left;",       // 4
        "        n->elem = r->elem; n = r; // replace with successor",    // 5
        "    }",                                                          // 6
        "    node* child = n->left ? n->left : n->right;",                // 7
        "    if (child) child->parent = n->parent;",                      // 8
        "    /* reattach child to n->parent (or root) and delete n */",   // 9
        "    return true;",                                               // 10
        "}"                                                               // 11
    ];

    public static readonly IReadOnlyList<string> BstSearchCpp =
    [
        "node* search_node(node* n, int num) {",                          // 0
        "    if (!n || n->elem == num) return n;",                        // 1
        "    if (num < n->elem) return search_node(n->left, num);",       // 2
        "    return search_node(n->right, num);",                         // 3
        "}"                                                               // 4
    ];

    // --- Splay Tree ---
    public static readonly IReadOnlyList<string> SplayInsertCpp =
    [
        "node* insert(int num) {",                                        // 0
        "    node* n = bst_insert(num);",                                 // 1
        "    splay(n); // bring newly inserted node to root",             // 2
        "    return n;",                                                  // 3
        "}",                                                              // 4
        "void splay(node* x) {",                                          // 5
        "    while (x->parent != nullptr) {",                             // 6
        "        node* p = x->parent; node* g = p->parent;",              // 7
        "        if (g == nullptr) { // ZIG step",                        // 8
        "            if (x == p->left) zigright(x); else zigleft(x);",    // 9
        "        } else if ((x == p->left) == (p == g->left)) { // ZIG-ZIG", // 10
        "            if (x == p->left) { zigright(p); zigright(x); }",    // 11
        "            else              { zigleft(p);  zigleft(x);  }",    // 12
        "        } else { // ZIG-ZAG",                                    // 13
        "            if (x == p->right) { zigleft(x); zigright(x); }",    // 14
        "            else               { zigright(x); zigleft(x); }",    // 15
        "        }",                                                      // 16
        "    }",                                                          // 17
        "    root = x;",                                                  // 18
        "}"                                                               // 19
    ];

    public static readonly IReadOnlyList<string> SplayDeleteCpp =
    [
        "bool remove(int num) {",                                         // 0
        "    node* target = bst_search(num);",                            // 1
        "    if (!target) { splay(last_visited); return false; }",        // 2
        "    node* par = target->parent;",                                // 3
        "    bst_remove(target); // replace with predecessor/successor",  // 4
        "    if (par) splay(par); // splay parent to root",               // 5
        "    return true;",                                               // 6
        "}"                                                               // 7
    ];

    // --- AVL Tree ---
    public static readonly IReadOnlyList<string> AvlInsertCpp =
    [
        "node* insert(int num) {",                                        // 0
        "    node* n = tree->getRoot();",                                 // 1
        "    if (n == nullptr) return tree->addRoot(num);",               // 2
        "    node* inserted = insert_node(n, num);",                      // 3
        "    rebalance(inserted);",                                       // 4
        "    return inserted;",                                           // 5
        "}",                                                              // 6
        "void rebalance(node* curr) {",                                   // 7
        "    while (curr != nullptr) {",                                  // 8
        "        int lh = curr->left  ? curr->left->height()  : 0;",      // 9
        "        int rh = curr->right ? curr->right->height() : 0;",      // 10
        "        if (abs(lh - rh) > 1) {",                                // 11
        "            restructure(curr); // ZIGLEFT / ZIGRIGHT / ZIGZAG",  // 12
        "        }",                                                      // 13
        "        curr = curr->parent;",                                   // 14
        "    }",                                                          // 15
        "}"                                                               // 16
    ];

    public static readonly IReadOnlyList<string> AvlDeleteCpp =
    [
        "bool remove_node(node* n, int num) {",                           // 0
        "    if (n == nullptr) return false;",                            // 1
        "    if (n->elem == num) {",                                      // 2
        "        node* par = n->parent;",                                 // 3
        "        if (n->left && n->right) {",                             // 4
        "            node* r = n->right; while (r->left) r = r->left;",   // 5
        "            node* rPar = r->parent;",                            // 6
        "            n->elem = tree->remove(r);",                         // 7
        "            rebalance(rPar);",                                   // 8
        "        } else {",                                               // 9
        "            tree->remove(n);",                                   // 10
        "            rebalance(par);",                                    // 11
        "        }",                                                      // 12
        "        return true;",                                           // 13
        "    }",                                                          // 14
        "    return (num > n->elem) ? remove_node(n->right, num)",        // 15
        "                           : remove_node(n->left, num);",        // 16
        "}"                                                               // 17
    ];

    public static readonly IReadOnlyList<string> AvlSearchCpp =
    [
        "bool search_node(node* n, int num) {",                           // 0
        "    if (n == nullptr) return false;",                            // 1
        "    if (n->elem == num) return true;",                           // 2
        "    if (num > n->elem) return search_node(n->right, num);",      // 3
        "    return search_node(n->left, num);",                          // 4
        "}"                                                               // 5
    ];

    // --- (2,4) Tree ---
    public static readonly IReadOnlyList<string> TwoFourInsertCpp =
    [
        "bool insert(int num) {",                                         // 0
        "    if (!root) { root = createEmptyNode(); root->insertKeyAt(num, 0); return true; }", // 1
        "    node* w = search_sir(num, root);",                           // 2
        "    int i = 0; while (i < w->size && w->keys[i] < num) i++;",    // 3
        "    w->insertKeyAt(num, i);",                                    // 4
        "    if (w->size == 4) split(w); // overflow (5-node)",           // 5
        "    return true;",                                               // 6
        "}",                                                              // 7
        "void split(node* w) {",                                          // 8
        "    node* u = w->parent;",                                       // 9
        "    if (!u) { u = createEmptyNode(); root = u; }",               // 10
        "    u->insertKeyAt(w->keys[2], uch); // promote middle key",     // 11
        "    node* wpr  = createEmptyNode(); // keys[0], keys[1]",        // 12
        "    node* w2pr = createEmptyNode(); // keys[3]",                 // 13
        "    u->children[uch] = wpr; u->children[uch + 1] = w2pr;",       // 14
        "    delete w;",                                                  // 15
        "    if (u->size == 4) split(u); // propagate upward",            // 16
        "}"                                                               // 17
    ];

    public static readonly IReadOnlyList<string> TwoFourDeleteCpp =
    [
        "bool remove(int num) {",                                         // 0
        "    node* w = search_sir(num, root);",                           // 1
        "    if (!isLeaf(w)) { /* swap with successor in leaf */ }",      // 2
        "    w->removeKeyAt(idx);",                                       // 3
        "    while (w != root && w->size == 0) { // underflow",           // 4
        "        node* p = w->parent;",                                   // 5
        "        node* left_sib  = (c_idx > 0) ? p->children[c_idx-1] : nullptr;", // 6
        "        node* right_sib = (c_idx < p->size) ? p->children[c_idx+1] : nullptr;", // 7
        "        if (left_sib && left_sib->size >= 2) { /* transfer from left */ }", // 8
        "        else if (right_sib && right_sib->size >= 2) { /* transfer from right */ }", // 9
        "        else { /* fusion with sibling & pull separator down */ w = p; }", // 10
        "    }",                                                          // 11
        "    if (root->size == 0) root = root->children[0];",             // 12
        "    return true;",                                               // 13
        "}"                                                               // 14
    ];

    // --- Red-Black Tree ---
    public static readonly IReadOnlyList<string> RedBlackInsertCpp =
    [
        "bool insert(int num) {",                                         // 0
        "    if (!root) { root = create_node(nullptr, num); root->is_red = false; return true; }", // 1
        "    node* par = search_node(root, num);",                        // 2
        "    node* n = create_node(par, num); // newly inserted RED node",// 3
        "    while (n->parent && n->parent->is_red) { // Double-Red",     // 4
        "        node* gp = n->parent->parent;",                          // 5
        "        node* uncle = (n->parent == gp->left) ? gp->right : gp->left;", // 6
        "        if (!uncle || !uncle->is_red) { // Case 1: BLACK uncle", // 7
        "            node* b = restructure(n); // trinode rotation",      // 8
        "            b->is_red = false; b->left->is_red = b->right->is_red = true;", // 9
        "            break;",                                             // 10
        "        } else { // Case 2: RED uncle -> recolor",               // 11
        "            n->parent->is_red = uncle->is_red = false;",         // 12
        "            if (gp != root) gp->is_red = true;",                 // 13
        "            n = gp;",                                            // 14
        "        }",                                                      // 15
        "    }",                                                          // 16
        "    root->is_red = false;",                                      // 17
        "    return true;",                                               // 18
        "}"                                                               // 19
    ];

    public static readonly IReadOnlyList<string> RedBlackDeleteCpp =
    [
        "bool remove(int num) {",                                         // 0
        "    node* rem_node = search_node(root, num);",                   // 1
        "    if (rem_node->left && rem_node->right) { /* replace with successor */ }", // 2
        "    if (!rem_node->is_red) deleteFix(rem_node); // Double-Black",// 3
        "    /* unlink rem_node and attach child */",                     // 4
        "}",                                                              // 5
        "void deleteFix(node* curr) {",                                   // 6
        "    while (curr != root && !curr->is_red) {",                    // 7
        "        node* sibling = (curr == curr->parent->left) ? curr->parent->right : curr->parent->left;", // 8
        "        if (sibling && sibling->is_red) { // Case 3: RED sibling", // 9
        "            zigleft(sibling); /* or zigright */ recolor(sibling);", // 10
        "        } else if (hasRedChild(sibling)) { // Case 1: restructure", // 11
        "            node* b = restructure(redChild(sibling));",          // 12
        "            curr = root; // done",                               // 13
        "        } else { // Case 2: BLACK sibling, BLACK children",      // 14
        "            sibling->is_red = true;",                            // 15
        "            curr = curr->parent; // propagate double-black",     // 16
        "        }",                                                      // 17
        "    }",                                                          // 18
        "    curr->is_red = false;",                                      // 19
        "}"                                                               // 20
    ];

    public static TraceTimeline<TreeStepState> Attach(
        TraceTimeline<TreeStepState> timeline,
        TreeReferenceKind kind,
        TreeReferenceOp op)
    {
        var code = GetCode(kind, op);
        var mappedSteps = new List<TraceStep<TreeStepState>>(timeline.Steps.Count);
        foreach (var step in timeline.Steps)
        {
            var line = MapLine(kind, op, step.OperationCode, step.ActivePseudocodeLine, code.Count);
            mappedSteps.Add(step with { ActiveSourceCodeLine = line });
        }

        return new TraceTimeline<TreeStepState>(
            mappedSteps,
            timeline.PseudocodeLines,
            timeline.OperationLog,
            timeline.Summary,
            timeline.IsSuccess,
            sourceCodeLines: code,
            sourceLanguage: "C++");
    }

    private static IReadOnlyList<string> GetCode(TreeReferenceKind kind, TreeReferenceOp op) => (kind, op) switch
    {
        (TreeReferenceKind.BinaryTree, TreeReferenceOp.Search) => BinaryTreeTraversalCpp,
        (TreeReferenceKind.BinaryTree, _) => BinaryTreeOpsCpp,

        (TreeReferenceKind.Bst, TreeReferenceOp.Delete) => BstDeleteCpp,
        (TreeReferenceKind.Bst, TreeReferenceOp.Search) => BstSearchCpp,
        (TreeReferenceKind.Bst, _) => BstInsertCpp,

        (TreeReferenceKind.Splay, TreeReferenceOp.Delete) => SplayDeleteCpp,
        (TreeReferenceKind.Splay, _) => SplayInsertCpp,

        (TreeReferenceKind.Avl, TreeReferenceOp.Delete) => AvlDeleteCpp,
        (TreeReferenceKind.Avl, TreeReferenceOp.Search) => AvlSearchCpp,
        (TreeReferenceKind.Avl, _) => AvlInsertCpp,

        (TreeReferenceKind.TwoFour, TreeReferenceOp.Delete) => TwoFourDeleteCpp,
        (TreeReferenceKind.TwoFour, _) => TwoFourInsertCpp,

        (TreeReferenceKind.RedBlack, TreeReferenceOp.Delete) => RedBlackDeleteCpp,
        _ => RedBlackInsertCpp
    };

    private static int? MapLine(
        TreeReferenceKind kind,
        TreeReferenceOp op,
        string? opCode,
        int? pseudoLine,
        int maxLines)
    {
        if (pseudoLine is null && string.IsNullOrEmpty(opCode))
        {
            return null;
        }

        var codeUpper = (opCode ?? string.Empty).ToUpperInvariant();
        int mapped = (kind, op) switch
        {
            (TreeReferenceKind.BinaryTree, TreeReferenceOp.Search) => codeUpper switch
            {
                var c when c.Contains("PRE") => 2,
                var c when c.Contains("POST") => 10,
                var c when c.Contains("LEVEL") || c.Contains("BFS") => 14,
                _ => 6
            },
            (TreeReferenceKind.BinaryTree, _) => codeUpper switch
            {
                var c when c.Contains("ROOT") => 2,
                var c when c.Contains("LEFT") => 7,
                var c when c.Contains("RIGHT") => 12,
                var c when c.Contains("REMOVE") || c.Contains("DELETE") => 17,
                _ => 15
            },

            (TreeReferenceKind.Bst, TreeReferenceOp.Search) => pseudoLine switch
            {
                0 => 0,
                1 => 1,
                2 => 1,
                _ => 2
            },
            (TreeReferenceKind.Bst, TreeReferenceOp.Delete) => codeUpper switch
            {
                var c when c.Contains("SUCC") || c.Contains("PRED") => 5,
                var c when c.Contains("REMOVE") || c.Contains("DELETE") => 9,
                _ => pseudoLine switch
                {
                    0 => 0,
                    1 => 1,
                    2 => 5,
                    _ => 9
                }
            },
            (TreeReferenceKind.Bst, _) => codeUpper switch
            {
                var c when c.Contains("ROOT") => 1,
                var c when c.Contains("INSERT") => 6,
                _ => pseudoLine switch
                {
                    0 => 0,
                    1 => 3,
                    2 => 6,
                    _ => 9
                }
            },

            (TreeReferenceKind.Splay, TreeReferenceOp.Delete) => codeUpper switch
            {
                var c when c.Contains("ZIG") || c.Contains("SPLAY") => 5,
                var c when c.Contains("DELETE") || c.Contains("REMOVE") => 4,
                _ => pseudoLine switch
                {
                    0 => 0,
                    1 => 1,
                    2 => 4,
                    _ => 5
                }
            },
            (TreeReferenceKind.Splay, _) => codeUpper switch
            {
                var c when c.Contains("ZIG-ZAG") || c.Contains("ZIGZAG") => 14,
                var c when c.Contains("ZIG-ZIG") || c.Contains("ZIGZIG") => 11,
                var c when c.Contains("ZIG") => 9,
                var c when c.Contains("SPLAY") => 5,
                var c when c.Contains("INSERT") => 1,
                _ => pseudoLine switch
                {
                    0 => 0,
                    1 => 1,
                    2 => 6,
                    3 => 9,
                    4 => 11,
                    _ => 14
                }
            },

            (TreeReferenceKind.Avl, TreeReferenceOp.Search) => pseudoLine switch
            {
                0 => 0,
                1 => 1,
                2 => 2,
                3 => 3,
                _ => 4
            },
            (TreeReferenceKind.Avl, TreeReferenceOp.Delete) => codeUpper switch
            {
                var c when c.Contains("ZIG") || c.Contains("RESTRUCT") => 8,
                var c when c.Contains("UNBAL") || c.Contains("HEIGHT") => 11,
                var c when c.Contains("SUCC") || c.Contains("PRED") => 5,
                _ => pseudoLine switch
                {
                    0 => 0,
                    1 => 10,
                    2 => 3,
                    3 => 8,
                    4 => 11,
                    _ => 11
                }
            },
            (TreeReferenceKind.Avl, _) => codeUpper switch
            {
                var c when c.Contains("ZIG") || c.Contains("RESTRUCT") => 12,
                var c when c.Contains("UNBAL") || c.Contains("VIOLATION") => 11,
                var c when c.Contains("INSERT") => 3,
                _ => pseudoLine switch
                {
                    0 => 0,
                    1 => 3,
                    2 => 9,
                    3 => 11,
                    4 => 11,
                    _ => 12
                }
            },

            (TreeReferenceKind.TwoFour, TreeReferenceOp.Delete) => codeUpper switch
            {
                var c when c.Contains("TRANSFER") => 8,
                var c when c.Contains("FUSION") || c.Contains("MERGE") => 10,
                var c when c.Contains("UNDERFLOW") => 4,
                var c when c.Contains("ROOT") => 12,
                _ => pseudoLine switch
                {
                    0 => 0,
                    1 => 2,
                    2 => 3,
                    3 => 4,
                    4 => 8,
                    _ => 10
                }
            },
            (TreeReferenceKind.TwoFour, _) => codeUpper switch
            {
                var c when c.Contains("SPLIT") => 11,
                var c when c.Contains("OVERFLOW") => 5,
                var c when c.Contains("ROOT") => 10,
                _ => pseudoLine switch
                {
                    0 => 0,
                    1 => 2,
                    2 => 4,
                    3 => 5,
                    4 => 11,
                    _ => 16
                }
            },

            (TreeReferenceKind.RedBlack, TreeReferenceOp.Delete) => codeUpper switch
            {
                var c when c.Contains("CASE 3") || c.Contains("ADJUST") => 10,
                var c when c.Contains("CASE 1") || c.Contains("RESTRUCT") || c.Contains("ZIG") => 12,
                var c when c.Contains("CASE 2") || c.Contains("RECOLOR") => 15,
                var c when c.Contains("DOUBLE") => 7,
                _ => pseudoLine switch
                {
                    0 => 0,
                    1 => 2,
                    2 => 3,
                    3 => 12,
                    4 => 15,
                    _ => 10
                }
            },
            _ => codeUpper switch
            {
                var c when c.Contains("CASE 1") || c.Contains("RESTRUCT") || c.Contains("ZIG") => 8,
                var c when c.Contains("CASE 2") || c.Contains("RECOLOR") => 12,
                var c when c.Contains("DOUBLE") || c.Contains("VIOLATION") => 4,
                var c when c.Contains("ROOT") => 17,
                _ => pseudoLine switch
                {
                    0 => 0,
                    1 => 3,
                    2 => 4,
                    3 => 8,
                    4 => 12,
                    _ => 17
                }
            }
        };

        return System.Math.Clamp(mapped, 0, maxLines - 1);
    }
}
