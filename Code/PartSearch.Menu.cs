using QoLity;
using StarMap.API;

namespace PartSearch;

// This mod's page in the QoLity menu
public partial class Mod
{
    private const string PageName = "Part Search";

    private readonly IDisposable? _menuItem;

    public Mod(IServiceProvider services) => _menuItem = QoLityMenu.AddToModsMenu(services, Log);

    [StarMapAfterGui]
    public void OnAfterGui(double dt) => QoLityMenu.Draw();

    private static void DrawPage()
    {
        QoLityMenu.Header("KEYS IN THE VEHICLE EDITOR");
        QoLityMenu.Row("Go to the search box", "Ctrl+F");
        QoLityMenu.Row("Clear the search box and leave it", "Escape");
        QoLityMenu.Note("It finds parts of every category. Type more than one word to find less, such as \"engine sea\".");
    }
}
