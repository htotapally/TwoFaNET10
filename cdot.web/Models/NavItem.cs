namespace cdotweb.Models;

public class NavItem
{
    public string Title { get; set; } = string.Empty;
    public string Href { get; set; } = "#";
    public string Icon { get; set; } = string.Empty;
    public string? Policy { get; set; } // Null means public to any logged-in user
    public bool IsDisabled { get; set; }
    public List<NavSubItem> SubItems { get; set; } = [];
    public bool IsDropdown => SubItems.Count > 0;
}