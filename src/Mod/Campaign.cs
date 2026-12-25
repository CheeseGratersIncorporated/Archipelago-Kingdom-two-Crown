using System;
using System.Collections.Generic;

namespace APKingdom2Crown;

/// <summary>
/// What the connected slot's campaign contains. Filled from slot data; see Campaigns.py in the APWorld.
/// </summary>
public static class APCampaign
{
    public const int MaxIslands = 6;

    private const int DeadLands = 2;
    private const int NorseLands = 3;

    private static readonly HashSet<Hermit.HermitType> LoggedHermitTypes = new();

    public static int Id { get; private set; }
    public static int IslandCount { get; private set; } = 5;
    public static int CoinChestCount { get; private set; } = 9;
    public static int GemChestCount { get; private set; } = 12;
    public static int PortalCount { get; private set; } = 23;

    public static bool IsNorseLands => Id == NorseLands;

    public static void Apply(Dictionary<string, object> slotData)
    {
        Id = Plugin.ReadSlotInt(slotData, "campaign", 0);
        IslandCount = Math.Clamp(Plugin.ReadSlotInt(slotData, "island_count", 5), 1, MaxIslands);
        CoinChestCount = Plugin.ReadSlotInt(slotData, "coin_chest_count", 9);
        GemChestCount = Plugin.ReadSlotInt(slotData, "gem_chest_count", 12);
        PortalCount = Plugin.ReadSlotInt(slotData, "portal_count", 23);
    }

    /// <summary>
    /// True when the loaded game is recognisably a different campaign from the one the slot was generated for.
    /// Europe and Shogun are not told apart.
    /// </summary>
    public static bool IsWrongCampaignLoaded()
    {
        var holder = BiomeHolder.Inst;
        if (holder == null || holder.LoadedBiome == null) return false;

        int biome = holder.BiomeIndex;
        if (Id == NorseLands) return biome != BiomeHolder.NorselandsBiomeIndex;
        if (Id == DeadLands) return biome != BiomeHolder.DeadlandsBiomeIndex;
        return biome == BiomeHolder.NorselandsBiomeIndex
               || biome == BiomeHolder.DeadlandsBiomeIndex
               || biome == BiomeHolder.GreeceBiomeIndex;
    }

    /// <summary>
    /// The name shared by a mount's "Unlocks" check and "Use" item, or null for mounts without a check.
    /// </summary>
    public static string MountName(Steed steed)
    {
        switch (steed.steedType)
        {
            case SteedType.Bear: return "Bear";
            case SteedType.Lizard: return "Lizard";
            case SteedType.Unicorn: return "Unicorn";
            case SteedType.HorseStamina: return "Draft Horse";
            case SteedType.P1Griffin:
            case SteedType.P2Griffin: return "Griffin P1";
            case SteedType.P1Warhorse:
            case SteedType.P2Warhorse: return "Warhorse P1";
            case SteedType.Stag:
            case SteedType.P2Stag:
            case SteedType.Reindeer_Norselands:
            case SteedType.P2Reindeer_Norselands: return "Stag";

            // The Dead Lands mounts are named after their abilities.
            case SteedType.Bloodstained: return "Gamigin";
            case SteedType.Barrier: return "Golem";
            case SteedType.Trap: return "Beetle";

            case SteedType.DayNight: return "Day-Night Horse";
            case SteedType.CatCart: return "Cat Chariot";
            case SteedType.Sleipnir: return "Sleipnir";
            case SteedType.Kelpie:
            case SteedType.P2Kelpie: return "Water Horse";
            case SteedType.Gullinbursti: return "Golden Boar";
            case SteedType.P1Wolf:
            case SteedType.P2Wolf: return IsNorseLands ? "Blue Wolf" : null;

            default: return null;
        }
    }

    /// <summary>
    /// The name shared by a hermit's "Unlock" check and "Use" item, or null for hermits without a check.
    /// </summary>
    public static string HermitName(Hermit.HermitType type)
    {
        switch (type)
        {
            case Hermit.HermitType.Ballista: return "Hermit Ballista";
            case Hermit.HermitType.Baker: return "Hermit Bakery";
            case Hermit.HermitType.Horn: return "Hermit Horn";
            case Hermit.HermitType.Horse: return "Hermit Stable";
            case Hermit.HermitType.Fire: return "Hermit Fire Tower";
            case Hermit.HermitType.Knight: return IsNorseLands ? "Hermit Berserker" : "Hermit Warrior";
        }

        if (LoggedHermitTypes.Add(type))
            Plugin.Log.LogWarning($"[AP] Hermit type '{type}' is not known to the mod.");
        // Norse Lands has five hermits and the other four are matched above.
        return IsNorseLands ? "Hermit Berserker" : null;
    }

    /// <summary>
    /// Blocks a mount or statue only between buying it with gems and receiving its "Use" item.
    /// The gem purchase is the check itself, so it must never be blocked.
    /// </summary>
    public static bool ShouldBlockUse(string unlockName, string useName) =>
        APCheckTracker.IsLocationRecorded(APIDRegistry.Get(unlockName))
        && !APItemRegistry.IsCollected(APIDRegistry.Get(useName));
}
