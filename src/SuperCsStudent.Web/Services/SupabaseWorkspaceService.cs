using Microsoft.JSInterop;

namespace SuperCsStudent.Web.Services;

public sealed record AuthUserDto(string Id, string Email, string? DisplayName);

public sealed record ProfilePreferencesDto(
    string Id,
    string? DisplayName,
    string Theme,
    string EmptyStringSymbol,
    string BlankTapeSymbol,
    bool SnapMotion);

public sealed record StudyNoteDto(
    string Id,
    string Title,
    string Studio,
    string Topic,
    string Content,
    bool IsPinned,
    string CreatedAt,
    string UpdatedAt);

public sealed record StudyNoteInput(
    string Title,
    string Studio,
    string Topic,
    string Content,
    bool IsPinned);

public sealed record SupabaseResult<T>(bool Ok, T? Data, string? Error);

public sealed class SupabaseWorkspaceService
{
    private readonly IJSRuntime _js;
    private readonly AppStateService _appState;

    public SupabaseWorkspaceService(IJSRuntime js, AppStateService appState)
    {
        _js = js;
        _appState = appState;
    }

    public AuthUserDto? CurrentUser { get; private set; }
    public bool IsAuthenticated => CurrentUser is not null;
    public bool IsLoadingNotes { get; private set; }
    public string? LastError { get; private set; }
    public List<StudyNoteDto> Notes { get; } = new();

    public event Action? OnChange;

    public async Task SetCurrentUserAsync(AuthUserDto? user)
    {
        var previousId = CurrentUser?.Id;
        CurrentUser = user;
        LastError = null;

        if (user is null)
        {
            Notes.Clear();
            IsLoadingNotes = false;
            Notify();
            return;
        }

        Notify();

        if (!string.Equals(previousId, user.Id, StringComparison.Ordinal))
        {
            await LoadCloudProfileAsync();
            await LoadNotesAsync();
        }
    }

    public async Task LoadCloudProfileAsync()
    {
        if (!IsAuthenticated) return;
        try
        {
            var res = await _js.InvokeAsync<SupabaseResult<ProfilePreferencesDto>>(
                "SuperCs.auth.ensureAndLoadProfile",
                new
                {
                    theme = _appState.Theme,
                    emptyStringSymbol = _appState.EmptyStringSymbol,
                    blankTapeSymbol = _appState.BlankTapeSymbol,
                    snapMotion = _appState.SnapMotion
                });

            if (res.Ok && res.Data is not null)
            {
                _appState.SetTheme(res.Data.Theme);
                _appState.EmptyStringSymbol = res.Data.EmptyStringSymbol;
                _appState.BlankTapeSymbol = res.Data.BlankTapeSymbol;
                _appState.SnapMotion = res.Data.SnapMotion;
                _appState.Notify();
                await _js.InvokeVoidAsync("SuperCs.storage.applyTheme", _appState.Theme);
            }
        }
        catch
        {
            // Keep local preferences if cloud profile load fails
        }
    }

    public async Task<bool> SyncPreferencesAsync()
    {
        if (!IsAuthenticated) return false;
        try
        {
            var res = await _js.InvokeAsync<SupabaseResult<ProfilePreferencesDto>>(
                "SuperCs.auth.updateProfilePreferences",
                new
                {
                    theme = _appState.Theme,
                    emptyStringSymbol = _appState.EmptyStringSymbol,
                    blankTapeSymbol = _appState.BlankTapeSymbol,
                    snapMotion = _appState.SnapMotion
                });
            return res.Ok;
        }
        catch
        {
            return false;
        }
    }

    public async Task LoadNotesAsync()
    {
        if (!IsAuthenticated)
        {
            Notes.Clear();
            Notify();
            return;
        }

        IsLoadingNotes = true;
        LastError = null;
        Notify();

        try
        {
            var res = await _js.InvokeAsync<SupabaseResult<List<StudyNoteDto>>>("SuperCs.auth.listNotes");
            if (res.Ok)
            {
                Notes.Clear();
                if (res.Data is not null)
                {
                    Notes.AddRange(res.Data);
                }
            }
            else
            {
                LastError = res.Error ?? "Could not load study notes.";
            }
        }
        catch (Exception ex)
        {
            LastError = ex.Message;
        }
        finally
        {
            IsLoadingNotes = false;
            Notify();
        }
    }

    public async Task<SupabaseResult<StudyNoteDto>> CreateNoteAsync(StudyNoteInput input)
    {
        try
        {
            var res = await _js.InvokeAsync<SupabaseResult<StudyNoteDto>>("SuperCs.auth.createNote", input);
            if (res.Ok && res.Data is not null)
            {
                Notes.Insert(0, res.Data);
                SortNotes();
                Notify();
            }
            return res;
        }
        catch (Exception ex)
        {
            return new SupabaseResult<StudyNoteDto>(false, null, ex.Message);
        }
    }

    public async Task<SupabaseResult<StudyNoteDto>> UpdateNoteAsync(string id, StudyNoteInput input)
    {
        try
        {
            var res = await _js.InvokeAsync<SupabaseResult<StudyNoteDto>>("SuperCs.auth.updateNote", id, input);
            if (res.Ok && res.Data is not null)
            {
                var idx = Notes.FindIndex(n => n.Id == id);
                if (idx >= 0) Notes[idx] = res.Data;
                else Notes.Insert(0, res.Data);
                SortNotes();
                Notify();
            }
            return res;
        }
        catch (Exception ex)
        {
            return new SupabaseResult<StudyNoteDto>(false, null, ex.Message);
        }
    }

    public async Task<SupabaseResult<bool>> DeleteNoteAsync(string id)
    {
        try
        {
            var res = await _js.InvokeAsync<SupabaseResult<bool>>("SuperCs.auth.deleteNote", id);
            if (res.Ok)
            {
                Notes.RemoveAll(n => n.Id == id);
                Notify();
            }
            return res;
        }
        catch (Exception ex)
        {
            return new SupabaseResult<bool>(false, false, ex.Message);
        }
    }

    private void SortNotes()
    {
        Notes.Sort((a, b) =>
        {
            var pinCmp = b.IsPinned.CompareTo(a.IsPinned);
            if (pinCmp != 0) return pinCmp;
            return string.Compare(b.UpdatedAt, a.UpdatedAt, StringComparison.Ordinal);
        });
    }

    private void Notify() => OnChange?.Invoke();
}
