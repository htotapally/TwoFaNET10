using cdotweb.Models;

namespace cdotweb.Services;

public class NavigationService(IConfiguration configuration)
{
    private readonly IConfiguration _configuration = configuration;

    public List<NavItem> GetMenuBarItems()
    {
        var menuItems = new List<NavItem>();

        _configuration.GetSection("Menu").Bind(menuItems);

        return menuItems;
    }
}
