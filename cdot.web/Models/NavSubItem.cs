namespace cdotweb.Models;

public class NavSubItem
{
    public string Title { get; set; } = string.Empty;
    public string Href { get; set; } = "#";
    public string Icon { get; set; } = string.Empty;
    public bool IsDisabled { get; set; }
}
