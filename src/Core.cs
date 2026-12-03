using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.API.Server;

namespace ShiftCraftFix;

public class Core : ModSystem
{
    public const string ModId = "shiftcraftfix";

    private const string ConfigFile = "shiftcraftfix.json";

    private static Harmony? harmony;

    // Only the server drops anything, so only its config counts; the client keeps the default
    public static ShiftCraftConfig Config { get; private set; } = new();

    public override void StartServerSide(ICoreServerAPI api)
    {
        try
        {
            Config = api.LoadModConfig<ShiftCraftConfig>(ConfigFile) ?? new ShiftCraftConfig();
        }
        catch (System.Exception e)
        {
            Mod.Logger.Error("Failed to read {0}, using default settings: {1}", ConfigFile, e.Message);
            Config = new ShiftCraftConfig();
            return;
        }

        // Writes the file on first start and adds settings that newer versions introduced
        api.StoreModConfig(Config, ConfigFile);
    }

    public override void Start(ICoreAPI api)
    {
        // Singleplayer runs Start for the server and the client in the same process, patch only the first time
        if (harmony != null) return;
        harmony = new Harmony(ModId);
        try
        {
            harmony.PatchCategory(typeof(Core).Assembly, ShiftCraftPatch.PatchCategory);
        }
        catch (System.Exception e)
        {
            // A game update changed what this patches, so it is taken back out and vanilla shift-click stays
            harmony.UnpatchAll(harmony.Id);
            Mod.Logger.Error("Shift-click crafting fix not applied, the game changed: {0}", e.Message);
        }
    }

    public override void Dispose()
    {
        harmony?.UnpatchAll(harmony.Id);
        harmony = null;
    }
}
