using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Library.Core.Models;
using Library.Services;
using System.Collections.ObjectModel;

namespace Library.ViewModels;

public partial class SelectAuthorViewModel : ObservableObject, IQueryAttributable
{
    private readonly IAuthorService _authorService;
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialog;

    private List<Author> _allAuthors = new();
    private HashSet<int> _excludedAuthorIds = new();

    [ObservableProperty]
    private ObservableCollection<Author> _authors = new();

    [ObservableProperty]
    private string _searchText = string.Empty;

    [ObservableProperty]
    private bool _isEmpty;

    [ObservableProperty]
    private bool _hasAuthors;

    [ObservableProperty]
    private bool _canCreateAuthor;

    public SelectAuthorViewModel(IAuthorService authorService, INavigationService navigation, IDialogService dialog)
    {
        _authorService = authorService;
        _navigation = navigation;
        _dialog = dialog;
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("excludedAuthorIds", out var value))
        {
            var idsText = value switch
            {
                string s => s,
                int i => i.ToString(),
                _ => value?.ToString() ?? string.Empty
            };

            _excludedAuthorIds = ParseExcludedIds(idsText);
        }
    }

    [RelayCommand]
    private async Task LoadDataAsync()
    {
        _allAuthors = await _authorService.GetAllAuthorsAsync();
        ApplyFilter();
    }

    partial void OnSearchTextChanged(string value)
    {
        ApplyFilter();
    }

    private void ApplyFilter()
    {
        var filtered = _allAuthors
            .Where(a => !_excludedAuthorIds.Contains(a.Id))
            .AsEnumerable();

        if (!string.IsNullOrWhiteSpace(SearchText))
        {
            filtered = filtered.Where(a => a.Name.Contains(SearchText, StringComparison.OrdinalIgnoreCase));
        }

        Authors.Clear();
        foreach (var author in filtered.OrderBy(a => a.Name))
            Authors.Add(author);

        IsEmpty = Authors.Count == 0;
        HasAuthors = Authors.Count > 0;

        var trimmed = SearchText.Trim();
        CanCreateAuthor = !string.IsNullOrWhiteSpace(trimmed)
            && !_allAuthors.Any(a => string.Equals(a.Name, trimmed, StringComparison.OrdinalIgnoreCase));
    }

    [RelayCommand]
    private async Task SelectAuthorAsync(Author? author)
    {
        if (author == null)
            return;

        await ReturnWithAuthorAsync(author.Id);
    }

    [RelayCommand]
    private async Task CreateAuthorAsync()
    {
        var name = SearchText.Trim();
        if (string.IsNullOrWhiteSpace(name))
            return;

        if (_allAuthors.Any(a => string.Equals(a.Name, name, StringComparison.OrdinalIgnoreCase)))
        {
            await _dialog.ShowAlertAsync("Внимание", "Такой автор уже существует", "OK");
            ApplyFilter();
            return;
        }

        var newAuthor = await _authorService.AddAuthorAsync(new Author { Name = name });
        await ReturnWithAuthorAsync(newAuthor.Id);
    }

    [RelayCommand]
    private async Task CancelAsync()
    {
        await _navigation.GoBackAsync();
    }

    private async Task ReturnWithAuthorAsync(int authorId)
    {
        await _navigation.GoToAsync("..", new Dictionary<string, object>
        {
            { "selectedAuthorId", authorId }
        });
    }

    private static HashSet<int> ParseExcludedIds(string? idsText)
    {
        if (string.IsNullOrWhiteSpace(idsText))
            return new HashSet<int>();

        return idsText
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(s => int.TryParse(s, out var id) ? id : (int?)null)
            .Where(id => id.HasValue)
            .Select(id => id!.Value)
            .ToHashSet();
    }
}