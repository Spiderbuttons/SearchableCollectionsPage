using GenericModConfigMenu;
using StardewModdingAPI;

namespace SearchableCollectionsPage.Config;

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
            name: i18n.Config_SearchUndiscovered_Name,
            tooltip: i18n.Config_SearchUndiscovered_Description,
            getValue: () => this.SearchUndiscoveredItems,
            setValue: value => this.SearchUndiscoveredItems = value
        );
    }
}