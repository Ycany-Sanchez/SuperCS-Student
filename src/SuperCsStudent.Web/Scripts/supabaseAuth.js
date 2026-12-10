import { createClient } from "@supabase/supabase-js";

let client = null;
let initializedKey = null;

function toUserDto(user) {
  if (!user) return null;
  const meta = user.user_metadata || {};
  const displayName =
    (typeof meta.full_name === "string" && meta.full_name.trim()) ||
    (typeof meta.name === "string" && meta.name.trim()) ||
    null;
  return {
    id: user.id || "",
    email: user.email || "",
    displayName
  };
}

function toNoteDto(row) {
  if (!row) return null;
  return {
    id: row.id,
    title: row.title || "",
    studio: row.studio || "automata",
    topic: row.topic || "",
    content: row.content || "",
    isPinned: Boolean(row.is_pinned),
    createdAt: row.created_at || "",
    updatedAt: row.updated_at || ""
  };
}

function toProfileDto(row) {
  if (!row) return null;
  return {
    id: row.id,
    displayName: row.display_name || null,
    theme: row.theme || "light",
    emptyStringSymbol: row.empty_string_symbol || "e",
    blankTapeSymbol: row.blank_tape_symbol || "#",
    snapMotion: Boolean(row.snap_motion)
  };
}

function getClient(url, publishableKey) {
  if (!url || !publishableKey) return null;
  const cacheKey = `${url}::${publishableKey}`;
  if (!client || initializedKey !== cacheKey) {
    client = createClient(url, publishableKey, {
      auth: {
        persistSession: true,
        autoRefreshToken: true,
        detectSessionInUrl: true
      }
    });
    initializedKey = cacheKey;
  }
  return client;
}

async function getCurrentAuthUser() {
  if (!client) return null;
  const { data } = await client.auth.getUser();
  return data?.user ?? null;
}

async function ensureProfileRow(user, prefs) {
  if (!client || !user) return null;
  const meta = user.user_metadata || {};
  const displayName =
    (typeof meta.full_name === "string" && meta.full_name.trim()) ||
    (typeof meta.name === "string" && meta.name.trim()) ||
    null;

  const { data: existing } = await client
    .from("profiles")
    .select("id, display_name, theme, empty_string_symbol, blank_tape_symbol, snap_motion")
    .eq("id", user.id)
    .maybeSingle();

  if (existing) {
    return existing;
  }

  const insertPayload = {
    id: user.id,
    display_name: displayName,
    theme: prefs?.theme === "dark" ? "dark" : "light",
    empty_string_symbol: prefs?.emptyStringSymbol || "e",
    blank_tape_symbol: prefs?.blankTapeSymbol || "#",
    snap_motion: Boolean(prefs?.snapMotion),
    updated_at: new Date().toISOString()
  };

  const { data: created } = await client
    .from("profiles")
    .upsert(insertPayload, { onConflict: "id" })
    .select("id, display_name, theme, empty_string_symbol, blank_tape_symbol, snap_motion")
    .single();

  return created ?? null;
}

export async function init(url, publishableKey, dotNetRef) {
  const sb = getClient(url, publishableKey);
  if (!sb) {
    return { dispose() {} };
  }

  const notify = (session) => {
    if (dotNetRef) {
      dotNetRef.invokeMethodAsync("OnAuthStateChanged", toUserDto(session?.user ?? null)).catch(() => {});
    }
  };

  const { data: listener } = sb.auth.onAuthStateChange((_event, session) => {
    notify(session);
  });

  const { data } = await sb.auth.getSession();
  notify(data?.session ?? null);

  return {
    dispose() {
      listener?.subscription?.unsubscribe();
    }
  };
}

export async function signIn(email, password) {
  if (!client) {
    return { ok: false, error: "Supabase is not configured." };
  }
  try {
    const { data, error } = await client.auth.signInWithPassword({
      email: (email || "").trim(),
      password: password || ""
    });
    if (error) {
      return { ok: false, error: error.message };
    }
    return {
      ok: true,
      user: toUserDto(data?.user ?? null)
    };
  } catch (err) {
    return { ok: false, error: err?.message || "Unable to log in right now." };
  }
}

export async function signUp(email, password, displayName) {
  if (!client) {
    return { ok: false, error: "Supabase is not configured." };
  }
  try {
    const trimmedName = (displayName || "").trim();
    const { data, error } = await client.auth.signUp({
      email: (email || "").trim(),
      password: password || "",
      options: trimmedName ? { data: { full_name: trimmedName } } : undefined
    });
    if (error) {
      return { ok: false, error: error.message };
    }
    return {
      ok: true,
      user: toUserDto(data?.user ?? null),
      needsEmailConfirmation: !data?.session
    };
  } catch (err) {
    return { ok: false, error: err?.message || "Unable to create account right now." };
  }
}

export async function signOut() {
  if (!client) {
    return { ok: false, error: "Supabase is not configured." };
  }
  try {
    const { error } = await client.auth.signOut();
    if (error) {
      return { ok: false, error: error.message };
    }
    return { ok: true };
  } catch (err) {
    return { ok: false, error: err?.message || "Unable to sign out right now." };
  }
}

export async function ensureAndLoadProfile(prefs) {
  if (!client) return { ok: false, error: "Supabase is not configured." };
  try {
    const user = await getCurrentAuthUser();
    if (!user) return { ok: false, error: "Not signed in." };
    const profile = await ensureProfileRow(user, prefs);
    return { ok: true, data: toProfileDto(profile) };
  } catch (err) {
    return { ok: false, error: err?.message || "Could not load profile." };
  }
}

export async function updateProfilePreferences(prefs) {
  if (!client) return { ok: false, error: "Supabase is not configured." };
  try {
    const user = await getCurrentAuthUser();
    if (!user) return { ok: false, error: "Not signed in." };
    await ensureProfileRow(user, prefs);
    const { data, error } = await client
      .from("profiles")
      .update({
        theme: prefs?.theme === "dark" ? "dark" : "light",
        empty_string_symbol: prefs?.emptyStringSymbol || "e",
        blank_tape_symbol: prefs?.blankTapeSymbol || "#",
        snap_motion: Boolean(prefs?.snapMotion),
        updated_at: new Date().toISOString()
      })
      .eq("id", user.id)
      .select("id, display_name, theme, empty_string_symbol, blank_tape_symbol, snap_motion")
      .single();

    if (error) return { ok: false, error: error.message };
    return { ok: true, data: toProfileDto(data) };
  } catch (err) {
    return { ok: false, error: err?.message || "Could not save preferences." };
  }
}

export async function listNotes() {
  if (!client) return { ok: false, error: "Supabase is not configured.", data: [] };
  try {
    const user = await getCurrentAuthUser();
    if (!user) return { ok: true, data: [] };
    const { data, error } = await client
      .from("study_notes")
      .select("id, title, studio, topic, content, is_pinned, created_at, updated_at")
      .order("is_pinned", { ascending: false })
      .order("updated_at", { ascending: false });

    if (error) return { ok: false, error: error.message, data: [] };
    return { ok: true, data: (data || []).map(toNoteDto) };
  } catch (err) {
    return { ok: false, error: err?.message || "Could not load study notes.", data: [] };
  }
}

export async function createNote(input) {
  if (!client) return { ok: false, error: "Supabase is not configured." };
  try {
    const user = await getCurrentAuthUser();
    if (!user) return { ok: false, error: "Please log in to save notes to Supabase." };
    await ensureProfileRow(user, null);

    const { data, error } = await client
      .from("study_notes")
      .insert({
        user_id: user.id,
        title: (input?.title || "").trim(),
        studio: input?.studio || "automata",
        topic: (input?.topic || "").trim(),
        content: (input?.content || "").trim(),
        is_pinned: Boolean(input?.isPinned)
      })
      .select("id, title, studio, topic, content, is_pinned, created_at, updated_at")
      .single();

    if (error) return { ok: false, error: error.message };
    return { ok: true, data: toNoteDto(data) };
  } catch (err) {
    return { ok: false, error: err?.message || "Could not create note." };
  }
}

export async function updateNote(id, input) {
  if (!client) return { ok: false, error: "Supabase is not configured." };
  try {
    const user = await getCurrentAuthUser();
    if (!user) return { ok: false, error: "Please log in to update notes." };

    const { data, error } = await client
      .from("study_notes")
      .update({
        title: (input?.title || "").trim(),
        studio: input?.studio || "automata",
        topic: (input?.topic || "").trim(),
        content: (input?.content || "").trim(),
        is_pinned: Boolean(input?.isPinned),
        updated_at: new Date().toISOString()
      })
      .eq("id", id)
      .select("id, title, studio, topic, content, is_pinned, created_at, updated_at")
      .single();

    if (error) return { ok: false, error: error.message };
    return { ok: true, data: toNoteDto(data) };
  } catch (err) {
    return { ok: false, error: err?.message || "Could not update note." };
  }
}

export async function deleteNote(id) {
  if (!client) return { ok: false, error: "Supabase is not configured." };
  try {
    const user = await getCurrentAuthUser();
    if (!user) return { ok: false, error: "Please log in to delete notes." };

    const { error } = await client
      .from("study_notes")
      .delete()
      .eq("id", id);

    if (error) return { ok: false, error: error.message };
    return { ok: true };
  } catch (err) {
    return { ok: false, error: err?.message || "Could not delete note." };
  }
}
