using GenericModConfigMenu;
using StardewModdingAPI;

namespace StardewModTemplate.Config;

public sealed class ModConfig
{
    public bool SearchUndiscoveredItems { get; set; } = true;
    
    public ModConfig()
    {
        Init();
    }

    private void Init()
    {
        this.SearchUndiscoveredItems = true;
    }

    public void SetupConfig(IGenericModConfigMenuApi configMenu, IManifest ModManifest, IModHelper Helper)
    {
        configMenu.Register(
            mod: ModManifest,
            reset: Init,
            save: () => Helper.WriteConfig(this)
        );
        
        configMenu.AddBoolOption(
            mod: ModManifest,
            name: () => "Search Undiscovered Items",
            tooltip: () => "If enabled, items that have not been discovered will be included in the search results, but they will still remain grayed out. If disabled, searching will only show items you have already discovered.",
            getValue: () => this.SearchUndiscoveredItems,
            setValue: value => this.SearchUndiscoveredItems = value
        );
    }
}