namespace BlazorApp.Services;

/// <summary>Lets a page tell the top navbar what title to display without prop-drilling through the layout.</summary>
public class PageTitleService
{
    public string Current { get; private set; } = "Dashboard";

    public event Action? Changed;

    public void Set(string title)
    {
        if (Current == title) return;
        Current = title;
        Changed?.Invoke();
    }
}
