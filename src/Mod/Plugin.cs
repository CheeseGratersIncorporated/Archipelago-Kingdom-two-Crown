using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Archipelago.MultiClient.Net;
using Archipelago.MultiClient.Net.BounceFeatures.DeathLink;
using Archipelago.MultiClient.Net.Enums;
using Archipelago.MultiClient.Net.Helpers;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using Coatsink.Common;
using HarmonyLib;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.Attributes;
using Il2CppInterop.Runtime.Injection;
using Il2CppInterop.Runtime.Runtime;
using JetBrains.Annotations;
using LibCpp2IL.Elf;
using Newtonsoft.Json;
using PlayFab.Internal;
using TMPro;
using UnityEngine; // For Input
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static APKingdom2Crown.KeyHandler;

//344 x 160
//1920 x 1080

// AP STARTED ID OFFSET START 755067

namespace APKingdom2Crown;

[BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
public class Plugin : BasePlugin
{
    internal static bool APconnected = false;
    internal static new ManualLogSource Log;
    internal static Archipelago.APConnection AP;

    public static ConfigEntry<string> ConfigHost;
    public static ConfigEntry<string> ConfigSlot;
    public static ConfigEntry<string> ConfigPassword;
    public static ConfigEntry<KeyCode> ConfigCountsKey;
    internal static int DeathLinkMode;
    // A crown lost this soon after a received DeathLink came from it, so it is not sent on to the other games.
    private const float DeathLinkEchoSeconds = 30f;
    private static float lastDeathLinkAt = float.NegativeInfinity;

    internal static readonly string[] MilestoneFamilies =
    {
        "Residents", "Archers", "Workers", "Basic Knights", "Iron Knights",
        "Farmers", "Pikemen", "Catapults", "Treasury", "Shields", "Towers"
    };
    internal static readonly int[][] MilestoneThresholds =
    {
        new[] { 5, 10, 15, 20, 30, 40, 50, 65, 80, 95, 100, 115, 135, 150 },
        new[] { 5, 10, 15, 20, 30, 40, 50, 65, 80, 95, 100, 115, 135, 150 },
        new[] { 5, 10, 15, 20, 30, 40, 50, 65, 80, 95, 100, 115, 135, 150 },
        new[] { 1, 2, 4, 8, 12, 20 },
        new[] { 1, 2, 4, 8, 12, 20 },
        // 5, 10 and 15 are only in seeds made before the smaller steps replaced them.
        new[] { 2, 4, 5, 6, 8, 10, 12, 15, 16, 20, 30, 40, 50, 65, 75 },
        new[] { 5, 10, 15, 20, 30, 40, 50, 65, 75 },
        new[] { 1, 2, 4, 6, 8, 10 },
        new[]
        {
            5, 10, 15, 20, 30, 40, 50, 65, 80, 95, 100, 115, 135, 150,
            200, 250, 300, 400, 500, 650, 800, 1000
        },
        new[] { 5, 10, 15, 20, 30, 40, 50, 65, 80, 95, 100, 115, 135, 150 },
        new[] { 2, 4, 6, 8, 12, 16, 20, 25, 30, 40, 50 }
    };
    // The highest threshold in use per family; 0 means the family is off.
    internal static int[] MilestoneLimits = new int[MilestoneFamilies.Length];
    internal static int GoalMode;
    internal static int GoalIslandCount = 5;
    internal static int GoalPortalCount = 23;
    internal static bool LighthouseChecksEnabled = true;

    public static Plugin Instance { get; private set; }

    public override void Load()
    {
        Log = base.Log;
        Log.LogInfo("Loading Archipelago integration...");
        Instance = this;

        ConfigHost = Config.Bind("Archipelago", "Host", "archipelago.gg:38281",
    "The address and port of the Archipelago server.");

        ConfigSlot = Config.Bind("Archipelago", "Slot", "Monarch",
            "Your Archipelago slot name.");

        ConfigPassword = Config.Bind("Archipelago", "Password", "",
            "Your Archipelago game password.");

        ConfigCountsKey = Config.Bind("Display", "CountsKey", KeyCode.F7,
            "Shows or hides the people counts on screen.");

        TouchTypes();

        ClassInjector.RegisterTypeInIl2Cpp<ProgressUpdateChecks>();
        ClassInjector.RegisterTypeInIl2Cpp<StatueBlocker>();
        ClassInjector.RegisterTypeInIl2Cpp<ArchipelagoPauseUI>();
        ClassInjector.RegisterTypeInIl2Cpp<InGameLogger>();


        var harmony = new Harmony(MyPluginInfo.PLUGIN_GUID);
        harmony.PatchAll();

        APIDsRegisterClass.RegisterAllIds();

        AddComponent<KeyHandler>();

        AP = new Archipelago.APConnection();

        Log.LogInfo("Archipelago Kingdom Two Crowns mod Fully initialized!");
    }
    public static void OpenConfig()
    {
        System.Diagnostics.Process.Start("notepad.exe", Instance.Config.ConfigFilePath);
    }
    public static void ReloadConfig()
    {
        Instance.Config.Reload();
    }

    internal static void ApplySlotData(Dictionary<string, object> slotData)
    {
        if (slotData == null) return;

        APCampaign.Apply(slotData);
        string[] optionKeys =
        {
            "population_checks", "archer_checks", "worker_checks", "basic_knight_checks", "iron_knight_checks",
            "farmer_checks", "pikeman_checks", "catapult_checks", "treasury_checks", "shield_checks",
            "tower_checks"
        };
        for (int i = 0; i < optionKeys.Length; i++)
            MilestoneLimits[i] = ReadSlotInt(slotData, optionKeys[i], 0);

        TreeTracker.Limit = ReadSlotInt(slotData, "tree_checks", 0);

        GoalMode = ReadSlotInt(slotData, "goal", 0);
        GoalIslandCount = ReadSlotInt(slotData, "goal_island_count", 5);
        GoalPortalCount = ReadSlotInt(slotData, "goal_portal_count", 23);
        LighthouseChecksEnabled = ReadSlotInt(slotData, "lighthouse_checks", 1) != 0;
        DeathLinkMode = ReadSlotInt(slotData, "deathlink_mode", 0);
        BoatLock.Enabled = ReadSlotInt(slotData, "boat_locks", 0) != 0;
        WallLock.Enabled = ReadSlotInt(slotData, "wall_lock", 0) != 0;
        APCheckTracker.LoadProgress();
        APGoalTracker.Reset();
    }

    internal static int ReadSlotInt(Dictionary<string, object> slotData, string key, int fallback)
    {
        try
        {
            return slotData.TryGetValue(key, out var value) ? Convert.ToInt32(value) : fallback;
        }
        catch (Exception ex)
        {
            Log.LogWarning($"[AP] Invalid slot option '{key}'; using {fallback}. {ex.Message}");
            return fallback;
        }
    }

    /// <summary>Returns false while no game is being played, so the DeathLink waits.</summary>
    internal static bool ApplyIncomingDeathLink(DeathLink deathLink)
    {
        if (DeathLinkMode <= 0) return true;

        var managers = Managers.Inst;
        if (managers?.game == null || managers.kingdom == null || !NetworkBigBoss.HasWorldAuth
            || managers.game.state != Game.State.Playing || managers.game.blockStateProgression
            || APCampaign.IsWrongCampaignLoaded()) return false;

        lastDeathLinkAt = Time.unscaledTime;
        switch (DeathLinkMode)
        {
            case 1: // Standard: drop the coin purse.
            case 2: // Hard: knock the crown off. It can still be picked up again.
                foreach (var player in new[] { managers.kingdom.playerOne, managers.kingdom.playerTwo })
                {
                    // The second monarch exists but is switched off in solo games.
                    if (player == null || !player.isActiveAndEnabled) continue;
                    if (DeathLinkMode == 2)
                    {
                        if (player.hasCrown) player.LoseCrownDebug();
                        continue;
                    }
                    int coinsToDrop = player.wallet.Coins;
                    for (int i = 0; i < coinsToDrop && player.wallet.Coins > 0; i++)
                        player.TryDropCurrency(CurrencyType.Coins);
                }
                break;
            case 3: // Extreme: the reign ends. Monarchs have no health, so damage alone cannot do this.
                managers.game.Lose();
                break;
        }

        string cause = string.IsNullOrWhiteSpace(deathLink.Cause) ? $"{deathLink.Source} died." : deathLink.Cause;
        Log.LogInfo($"[AP] DeathLink received from {deathLink.Source}; mode {DeathLinkMode} applied.");
        PluginUI.Logger?.AddLog($"DeathLink: {cause}");
        return true;
    }

    /// <summary>Losing the crown for good is the only way a monarch dies.</summary>
    internal static void ReportLocalDeath()
    {
        if (DeathLinkMode <= 0 || Time.unscaledTime - lastDeathLinkAt < DeathLinkEchoSeconds) return;
        AP?.SendDeathLink($"{ConfigSlot.Value} lost the crown in Kingdom Two Crowns.");
    }

    internal static bool IsCurrencyItem(long itemId) => itemId is 755300 or 755301 or 755303;

    internal static void ApplyUnlockItem(long itemId)
    {
        if (itemId >= int.MinValue && itemId <= int.MaxValue)
            APItemRegistry.CollectItem((int)itemId);
        else
            Log.LogWarning($"[AP] Ignored item with out-of-range ID {itemId}.");
    }

    /// <summary>Returns false when nobody can receive it yet, so the item stays queued.</summary>
    internal static bool GiveCurrencyItem(long itemId) => itemId switch
    {
        755300 => GiveCurrency(CurrencyType.Coins, UnityEngine.Random.Range(5, 11)),
        755301 => GiveCurrency(CurrencyType.Gems, 3),
        _ => GiveCurrency(CurrencyType.Coins, 1)
    };

    private static bool GiveCurrency(CurrencyType currency, int amount)
    {
        var wallet = LocalWallet();
        if (wallet == null) return false;

        int before = wallet.GetCurrency(currency);
        wallet.AddCurrency(currency, amount);
        int after = wallet.GetCurrency(currency);
        if (after <= before) return false;

        string name = currency == CurrencyType.Gems ? "gem" : "coin";
        Log.LogInfo($"[AP] Added {amount} {name}(s) to the bag ({before} to {after}).");
        PluginUI.Logger?.AddLog($"Received {amount} {name}{(amount == 1 ? "" : "s")}.");
        return true;
    }

    /// <summary>
    /// The bag of the monarch played on this computer, or null while no game is being played. The second monarch
    /// always exists, switched off, in solo games, so searching the scene for a Player can find the wrong one.
    /// </summary>
    internal static Wallet LocalWallet()
    {
        var managers = Managers.Inst;
        var campaign = CampaignSaveData.current;
        if (managers == null || managers.game == null || managers.kingdom == null || campaign == null
            || ChallengeData.Current != null || APCampaign.IsWrongCampaignLoaded()) return null;

        if (!NetworkBigBoss.HasWorldAuth)
            return managers.game.state == Game.State.NetworkClientPlaying ? managers.kingdom.playerTwo?.wallet : null;

        // The game sets lastPlayedReign right after it has filled or emptied the bag for the loaded island.
        if (managers.game.state != Game.State.Playing
            || campaign.CurrentIsland?.lastPlayedReign != campaign.reign) return null;
        return managers.kingdom.playerOne?.wallet;
    }

    public static void TouchTypes()
    {
        _ = typeof(ProgressUpdateChecks);
        _ = typeof(StatueBlocker);
        _ = typeof(ArchipelagoPauseUI);
        _ = typeof(InGameLogger);
    }

}



[HarmonyPatch(typeof(SteedSpawn), "Pay")]
public class SteedSpawnPayPatch
{
    static void Postfix(SteedSpawn __instance)
    {
        if (!Plugin.APconnected || __instance == null) return;
        foreach (var steed in __instance.steeds)
            SteedPayPatch.CompleteUnlock(steed);
    }
}

[HarmonyPatch(typeof(Steed), "Pay")]
public class SteedPayPatch
{
    static void Postfix(Steed __instance)
    {
        if (!Plugin.APconnected) return;
        CompleteUnlock(__instance);
    }

    internal static void CompleteUnlock(Steed steed)
    {
        if (steed == null) return;
        string mount = APCampaign.MountName(steed);
        Plugin.Log.LogInfo($"[AP] Paid for mount '{steed.name}' (type {steed.steedType}, check '{mount ?? "none"}').");
        if (mount != null)
            APCheckTracker.CompleteLocationIfNeeded($"{mount} Unlocks");
    }
}

/// <summary>
/// The game's ReceiveOpenCall and ReceiveCompleteCall only run on an online co-op guest. For everyone else a
/// chest opens inside OnTriggerStay2D, so that is where the check has to come from.
/// </summary>
[HarmonyPatch(typeof(Chest), "OnTriggerStay2D")]
public class ChestTriggerPatch
{
    static void Prefix(Chest __instance, out bool __state) => __state = __instance._wasTriggered;

    static void Postfix(Chest __instance, bool __state)
    {
        if (!__state && __instance._wasTriggered) ChestOpenPatch.SendCheck(__instance);
    }
}

[HarmonyPatch(typeof(Chest), "ReceiveCompleteCall")]
public class ChestOpenPatch
{
    static void Postfix(Chest __instance) => SendCheck(__instance);

    internal static void SendCheck(Chest __instance)
    {
        if (!Plugin.APconnected) return;
        if (__instance.currencyType == CurrencyType.Coins)
        {
            APHelper.SendNextProgressiveCheck("Progressive Coin Chest", APCampaign.CoinChestCount);
        }
        else if (__instance.currencyType == CurrencyType.Gems)
        {
            APHelper.SendNextProgressiveCheck("Progressive Coin Gem", APCampaign.GemChestCount);
        }
    }
}

// The game calls this only when a portal is beaten. Portal.OnDestroy also runs whenever an island unloads.
[HarmonyPatch(typeof(EnemyManager), nameof(EnemyManager.PortalDestroyed))]
public class PortalDestroyedPatch
{
    static void Prefix(Portal portal)
    {
        if (!Plugin.APconnected || portal == null || portal.type == Portal.Type.Cliff) return;
        // A portal that falls once the crown is lost is standing again in the next reign, so it would count twice.
        if (Managers.Inst?.game?.state == Game.State.Loss) return;

        Plugin.Log.LogInfo($"[AP] {portal.type} portal destroyed.");
        APHelper.SendNextProgressiveCheck("Destroy Portal Progressive", APCampaign.PortalCount);
    }
}

[HarmonyPatch(typeof(Steed), "Update")]
public class SteedUpdatePatch
{
    static void Postfix(Steed __instance)
    {
        if (!Plugin.APconnected) return;
        string mount = APCampaign.MountName(__instance);
        if (mount != null)
            __instance.forceBlockPayment = APCampaign.ShouldBlockUse($"{mount} Unlocks", $"{mount} Use");
    }
}

[HarmonyPatch(typeof(Hermit), "Update")]
public class HermitUpdatePatch
{
    static void Postfix(Hermit __instance)
    {
        if (!Plugin.APconnected) return;
        string hermit = APCampaign.HermitName(__instance.Type);
        if (hermit != null)
            __instance.forceBlockPayment = !APItemRegistry.IsCollected(APIDRegistry.Get($"{hermit} Use"));
    }
}

[HarmonyPatch(typeof(Cabin), "Pay")]
public class CabinOnPayPatch
{
    static void Prefix(Cabin __instance)
    {
        if (!Plugin.APconnected) return;
        string hermit = APCampaign.HermitName(__instance.hermitType);
        Plugin.Log.LogInfo($"[AP] Paid for hermit type {__instance.hermitType} (check '{hermit ?? "none"}').");
        if (hermit == null) return;

        __instance.hermitPrefab.forceBlockPayment = true;
        APCheckTracker.CompleteLocationIfNeeded($"{hermit} Unlock");
    }
}

[HarmonyPatch(typeof(Statue), "Awake")]
public class StatueAwakePatch
{
    static void Postfix(Statue __instance)
    {
        var go = __instance.gameObject;

        if (go.GetComponent(Il2CppType.Of<StatueBlocker>()) == null)
        {
            go.AddComponent(Il2CppType.Of<StatueBlocker>());
            Plugin.Log.LogInfo($"[AP] StatueBlocker added to {__instance.deity}");
        }
    }
}

[HarmonyPatch(typeof(Statue), "Pay")]
public class StatueOnPayPatch
{
    static void Prefix(Statue __instance)
    {
        if (!Plugin.APconnected || __instance.deityStatus != Statue.DeityStatus.GemLocked) return;
        string statue = StatueBlocker.StatueName(__instance.deity);
        Plugin.Log.LogInfo($"[AP] Unlocked statue {__instance.deity} (check '{statue ?? "none"}').");
        if (statue != null)
            APCheckTracker.CompleteLocationIfNeeded($"{statue} Unlocks");
    }
}

/// <summary>
/// Makes the stone and iron items decide what can be built. The game's own setters do not store anything for the
/// host, whose answer comes from the save file, so the getters have to be overridden instead.
/// </summary>
public static class TechnologyPatch
{
    private static (IntPtr kingdom, bool stone, bool iron) lastShared;

    private static bool HasStone => APItemRegistry.IsCollected(APIDRegistry.Get("Stone Technology"));
    private static bool HasIron => APItemRegistry.IsCollected(APIDRegistry.Get("Iron Technology"));

    [HarmonyPatch(typeof(Kingdom), nameof(Kingdom.StoneBuildingUnlocked), MethodType.Getter)]
    public static class StoneGetter
    {
        static void Postfix(ref bool __result)
        {
            if (Plugin.APconnected) __result = HasStone;
        }
    }

    [HarmonyPatch(typeof(Kingdom), nameof(Kingdom.IronBuildingUnlocked), MethodType.Getter)]
    public static class IronGetter
    {
        static void Postfix(ref bool __result)
        {
            if (Plugin.APconnected) __result = HasIron;
        }
    }

    /// <summary>The setters send the state to an online co-op guest.</summary>
    public static void ShareWithGuest(Kingdom kingdom)
    {
        var current = (kingdom.Pointer, HasStone, HasIron);
        if (current == lastShared) return;
        lastShared = current;
        kingdom.StoneBuildingUnlocked = current.Item2;
        kingdom.IronBuildingUnlocked = current.Item3;
        Plugin.Log.LogInfo($"[AP] Building technology: stone {current.Item2}, iron {current.Item3}.");
    }
}

[HarmonyPatch(typeof(Kingdom), "Update")]
public class KingdomUpdatePatch
{
    static void Postfix(Kingdom __instance)
    {
        if (!Plugin.APconnected) return;
        APCheckTracker.Update(__instance);
        TechnologyPatch.ShareWithGuest(__instance);
        BoatLock.Update(__instance);

        // Handle campfire when castle not yet built
        if (!__instance.castle)
        {
            var campfireUpgrade = __instance.campfire?.GetComponent<PayableUpgrade>();
            if (campfireUpgrade != null)
                campfireUpgrade.forceBlockPayment = false;
            return;
        }

        // Get the upgrade component once
        var upgrade = __instance.castle.GetComponent<PayableUpgrade>();
        if (upgrade == null)
            return;

        string unlockName = __instance.castle.level switch
        {
            Castle.Level.Castle1 => "Progressive Castle Unlock T1",
            Castle.Level.Castle2 => "Progressive Castle Unlock T2",
            Castle.Level.Castle3 => "Progressive Castle Unlock T3",
            Castle.Level.Castle4 => "Progressive Castle Unlock T4",
            Castle.Level.Castle5 => "Progressive Castle Unlock T5",
            Castle.Level.Castle6 => "Progressive Castle Unlock T6",
            _ => null
        };

        if (unlockName != null)
            upgrade.forceBlockPayment = !APItemRegistry.IsCollected(APIDRegistry.Get(unlockName));
    }
}

public static class APCheckTracker
{
    private static readonly PropertyInfo BankedCoinsProperty = typeof(Banker).GetProperty(
        "_stashedCoins", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
    private static readonly PropertyInfo WasPromotedProperty = typeof(Knight).GetProperty(
        "_wasPromoted", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
    private static int updateCounter;
    private static ProgressHelper progressHelper;
    // The latest count on each island. An island keeps the count it had when the player left it.
    private static readonly int[,] islandCounts = new int[APCampaign.MaxIslands, Plugin.MilestoneFamilies.Length];
    private static ConfigEntry<string> savedCounts;
    private static int lastCountedIsland = -1;
    private static float nextCountSave;
    private static ConfigEntry<string> savedLocations;
    private static ConfigEntry<int> savedCurrencyCount;
    private static readonly HashSet<long> KnownCheckedLocationIds = new();
    private static readonly HashSet<long> LocationsBeingSent = new();

    public static void SetProgressHelper(ProgressHelper helper) => progressHelper = helper;

    public static void LoadProgress()
    {
        updateCounter = 0;
        KnownCheckedLocationIds.Clear();
        LocationsBeingSent.Clear();
        Array.Clear(islandCounts, 0, islandCounts.Length);
        lastCountedIsland = -1;
        string seed = "unknown";
        try
        {
            var session = Plugin.AP?.Session;
            var roomState = session?.GetType().GetProperty("RoomState")?.GetValue(session);
            seed = roomState?.GetType().GetProperty("Seed")?.GetValue(roomState)?.ToString() ?? seed;
        }
        catch { }

        string safeKey = new string((seed + "_" + (Plugin.ConfigSlot?.Value ?? "Monarch"))
            .Where(char.IsLetterOrDigit).ToArray());
        savedCounts = Plugin.Instance.Config.Bind("AP Check Progress", "IslandCounts_" + safeKey,
            "");
        savedLocations = Plugin.Instance.Config.Bind("AP Check Progress", "CheckedLocations_" + safeKey, "");
        savedCurrencyCount = Plugin.Instance.Config.Bind("AP Check Progress", "DeliveredCurrency_" + safeKey, 0);
        GemRefund.Load(safeKey);
        TreeTracker.Load(safeKey);
        string[] values = savedCounts.Value.Split(',');
        // Families are only ever added at the end, so counts saved by an older version have shorter rows.
        int savedFamilies = Math.Min(values.Length / APCampaign.MaxIslands, Plugin.MilestoneFamilies.Length);
        for (int i = 0; i < savedFamilies * APCampaign.MaxIslands; i++)
            if (int.TryParse(values[i], out int value))
                islandCounts[i / savedFamilies, i % savedFamilies] = Math.Max(0, value);
        foreach (string value in savedLocations.Value.Split(','))
            if (long.TryParse(value, out long locationId) && locationId >= 0)
                KnownCheckedLocationIds.Add(locationId);
        ImportServerCheckedLocations();
        Plugin.Instance.Config.Save();
    }

    // The game unlocks each of these when the monarch takes it from its solved puzzle.
    private static readonly (ItemOfPower.ItemType item, string location)[] Artifacts =
    {
        (ItemOfPower.ItemType.HeimdalItem, "Horn of Portals"),
        (ItemOfPower.ItemType.ThorItem, "Thor's Hammer"),
        (ItemOfPower.ItemType.HelItem, "Hel's Trophy"),
        (ItemOfPower.ItemType.LokiItem, "Loki's Staff")
    };

    public static void Update(Kingdom kingdom)
    {
        if (++updateCounter % 15 != 0 || kingdom == null || Plugin.AP?.Session == null) return;
        int island = CurrentIslandIndex();
        if (island < 0) return;
        // People come and go while an island is loading, being left or being closed.
        if (Managers.Inst?.game?.state is not (Game.State.Playing or Game.State.NetworkClientPlaying)) return;

        int residents = (kingdom.Workers?.Count ?? 0) + (kingdom.Archers?.Count ?? 0)
                        + (kingdom.Knights?.Count ?? 0) + (kingdom.Farmers?.Count ?? 0)
                        + (kingdom.Pikemen?.Count ?? 0) + (kingdom.Berserkers?.Count ?? 0);
        // Inactive peasants are spares in the game's object pool, not residents.
        int currentScene = kingdom.gameObject.scene.handle;
        foreach (var obj in UnityEngine.Object.FindObjectsOfType(Il2CppType.Of<Peasant>()))
            if (obj != null && Il2CppObjectPool.Get<Component>(obj.Pointer).gameObject.scene.handle == currentScene)
                residents++;
        int ironKnights = CountIronKnights(kingdom);
        int allKnights = kingdom.Knights?.Count ?? 0;
        int[] current =
        {
            residents,
            kingdom.Archers?.Count ?? 0,
            kingdom.Workers?.Count ?? 0,
            Math.Max(0, allKnights - ironKnights),
            ironKnights,
            kingdom.Farmers?.Count ?? 0,
            kingdom.Pikemen?.Count ?? 0,
            (kingdom.catapults?.left != null ? 1 : 0) + (kingdom.catapults?.right != null ? 1 : 0),
            GetStoredCoins(FindBanker(kingdom)),
            APCampaign.IsNorseLands ? CountShields() : 0,
            CountTowers(currentScene)
        };
        lastCountedIsland = island;
        bool changed = false;
        for (int category = 0; category < current.Length; category++)
        {
            changed |= islandCounts[island, category] != current[category];
            islandCounts[island, category] = current[category];
        }
        if (changed && Time.unscaledTime >= nextCountSave) SaveProgress();

        // Everything is added up over every island except banked coins, which belong to one island.
        var totals = (int[])current.Clone();
        for (int category = 0; category < totals.Length; category++)
            if (Plugin.MilestoneFamilies[category] != "Treasury")
                totals[category] = Enumerable.Range(0, APCampaign.MaxIslands).Sum(i => islandCounts[i, category]);
        PluginUI.ShowCounts(totals);
        TreeTracker.SendChecks();

        for (int category = 0; category < Plugin.MilestoneFamilies.Length; category++)
            foreach (int threshold in Plugin.MilestoneThresholds[category])
                if (threshold <= Plugin.MilestoneLimits[category] && totals[category] >= threshold)
                    CompleteLocationIfNeeded($"{Plugin.MilestoneFamilies[category]} {threshold}");

        if (Plugin.LighthouseChecksEnabled && kingdom.lighthouse != null
            && kingdom.lighthouse.techAge != TechnologyAge.None)
        {
            CompleteLocationIfNeeded($"Island {island + 1} Lighthouse T1");
        }

        if (APCampaign.IsNorseLands && CampaignSaveData.current is { } save)
            foreach (var (item, location) in Artifacts)
                if (save.GetRulerItemStatus(item).lockState == Player.LockState.Unlocked)
                    CompleteLocationIfNeeded(location);
    }

    private static int CountTowers(int scene)
    {
        int count = 0;
        foreach (var obj in UnityEngine.Object.FindObjectsOfType(Il2CppType.Of<Tower>()))
        {
            var tower = Il2CppObjectPool.Get<Tower>(obj.Pointer);
            // Level 0 is an empty spot. The tag leaves out other things built on the same component.
            if (tower.level > 0 && tower.gameObject.scene.handle == scene && tower.CompareTag("Tower")) count++;
        }
        return count;
    }

    /// <summary>
    /// Takes the people aboard the boat off the island being left, since they are counted on the next one.
    /// </summary>
    public static void RemovePeopleAboard()
    {
        if (lastCountedIsland < 0) return;
        var aboard = new int[Plugin.MilestoneFamilies.Length];
        foreach (var obj in UnityEngine.Object.FindObjectsOfType(Il2CppType.Of<Embarkee>()))
        {
            var person = Il2CppObjectPool.Get<Embarkee>(obj.Pointer);
            if (!person.IsEmbarked || person.EmbarkableTarget?.SpawnOnDisembark != true) continue;

            var knight = person.GetComponent<Knight>();
            string family = person.GetComponent<Archer>() != null ? "Archers"
                : person.GetComponent<Worker>() != null ? "Workers"
                : knight != null ? (IsIronKnight(knight) ? "Iron Knights" : "Basic Knights")
                : person.GetComponent<Farmer>() != null ? "Farmers"
                : person.GetComponent<Pikeman>() != null ? "Pikemen"
                : null;
            if (family == null) continue;
            aboard[Array.IndexOf(Plugin.MilestoneFamilies, family)]++;
            aboard[Array.IndexOf(Plugin.MilestoneFamilies, "Residents")]++;
            if (APCampaign.IsNorseLands && person.GetComponent<NpcShieldUser>()?.HasShield() == true)
                aboard[Array.IndexOf(Plugin.MilestoneFamilies, "Shields")]++;
        }
        for (int category = 0; category < aboard.Length; category++)
            islandCounts[lastCountedIsland, category] =
                Math.Max(0, islandCounts[lastCountedIsland, category] - aboard[category]);
        SaveProgress();
    }

    public static bool IsLocationChecked(int locationId)
    {
        var checkedLocations = Plugin.AP?.Session?.Locations?.AllLocationsChecked;
        return checkedLocations != null && checkedLocations.Contains(locationId);
    }

    public static bool IsLocationRecorded(long locationId) => KnownCheckedLocationIds.Contains(locationId);

    public static bool TryBeginLocationCheck(long locationId)
    {
        ImportServerCheckedLocations();
        // The slot only has the checks that exist in its campaign and options.
        if (!IsLocationInSeed(locationId)) return false;
        if (locationId < 0 || KnownCheckedLocationIds.Contains(locationId)) return false;
        return LocationsBeingSent.Add(locationId);
    }

    public static void ConfirmLocationCheckSent(long locationId)
    {
        LocationsBeingSent.Remove(locationId);
        if (KnownCheckedLocationIds.Add(locationId)) SaveCheckedLocations();
    }

    public static bool IsLocationInSeed(long locationId) =>
        Plugin.AP?.Session?.Locations?.AllLocations.Contains(locationId) == true;

    public static void CancelLocationCheckSend(long locationId) => LocationsBeingSent.Remove(locationId);

    public static void ImportServerCheckedLocations()
    {
        if (savedLocations == null) return;
        bool changed = false;
        foreach (int locationId in APIDRegistry.All.Values)
            if (IsLocationChecked(locationId) && KnownCheckedLocationIds.Add(locationId))
                changed = true;
        if (changed) SaveCheckedLocations();
    }

    private static void SaveCheckedLocations()
    {
        if (savedLocations == null) return;
        savedLocations.Value = string.Join(",", KnownCheckedLocationIds.OrderBy(id => id));
        Plugin.Instance.Config.Save();
    }

    public static void CompleteLocationIfNeeded(string locationName)
    {
        if (Plugin.AP?.Connected != true || Plugin.AP.Session == null) return;
        int locationId = APIDRegistry.Get(locationName);
        if (locationId < 0 || IsLocationChecked(locationId) || IsLocationRecorded(locationId)) return;
        Plugin.AP.CompleteLocation(locationId);
    }

    public static int CountChecked(Func<int, string> locationName, int count)
    {
        int found = 0;
        for (int i = 1; i <= count; i++)
            if (IsLocationChecked(APIDRegistry.Get(locationName(i)))) found++;
        return found;
    }

    /// <summary>
    /// How many coin and gem items this slot has already been given, so that reconnecting does not repeat them.
    /// </summary>
    public static int DeliveredCurrencyCount => savedCurrencyCount?.Value ?? 0;

    public static void SaveDeliveredCurrencyCount(int count)
    {
        if (savedCurrencyCount == null || count <= savedCurrencyCount.Value) return;
        savedCurrencyCount.Value = count;
        Plugin.Instance.Config.Save();
    }

    private static int CurrentIslandIndex()
    {
        try
        {
            int currentLand = progressHelper != null ? progressHelper.CurrentLand : -1;
            if (currentLand >= 0 && currentLand < APCampaign.IslandCount) return currentLand;
            if (currentLand == APCampaign.IslandCount) return currentLand - 1;
        }
        catch { }
        return -1;
    }

    private static bool IsIronKnight(Knight knight) =>
        WasPromotedProperty != null && Convert.ToBoolean(WasPromotedProperty.GetValue(knight));

    private static int CountIronKnights(Kingdom kingdom)
    {
        if (kingdom.Knights == null || WasPromotedProperty == null) return 0;
        var knightType = Il2CppSystem.Type.GetType("Knight, Assembly-CSharp");
        if (knightType == null) return 0;
        var knights = UnityEngine.Object.FindObjectsOfType(knightType, true);
        if (knights == null) return 0;
        int count = 0;
        for (int i = 0; i < knights.Length; i++)
        {
            var rawKnight = knights[i];
            if (rawKnight == null) continue;
            try
            {
                var knight = Il2CppObjectPool.Get<Knight>(rawKnight.Pointer);
                if (knight != null && knight.gameObject.activeInHierarchy && IsIronKnight(knight)) count++;
            }
            catch { }
        }
        return count;
    }

    private static int CountShields()
    {
        // Builders and archers are the only people who pick up shields.
        var shieldUsers = UnityEngine.Object.FindObjectsOfType(Il2CppType.Of<NpcShieldUser>());
        int count = 0;
        foreach (var obj in shieldUsers)
            if (obj != null && Il2CppObjectPool.Get<NpcShieldUser>(obj.Pointer).HasShield()) count++;
        return count;
    }

    /// <summary>
    /// The game only sets kingdom.banker when the castle first creates the banker, not when an island with a banker
    /// is loaded.
    /// </summary>
    private static Banker FindBanker(Kingdom kingdom)
    {
        if (kingdom.banker != null) return kingdom.banker;
        var found = UnityEngine.Object.FindObjectsOfType(Il2CppType.Of<Banker>());
        return found.Length > 0 ? Il2CppObjectPool.Get<Banker>(found[0].Pointer) : null;
    }

    private static int GetStoredCoins(Banker banker)
    {
        if (banker == null || BankedCoinsProperty == null) return 0;
        try { return Convert.ToInt32(BankedCoinsProperty.GetValue(banker)); }
        catch (Exception ex)
        {
            Plugin.Log.LogWarning($"[AP] Could not read the castle treasury balance: {ex.Message}");
            return 0;
        }
    }

    private static void SaveProgress()
    {
        if (savedCounts == null) return;
        nextCountSave = Time.unscaledTime + 5f;
        var values = new List<string>(islandCounts.Length);
        for (int island = 0; island < APCampaign.MaxIslands; island++)
            for (int category = 0; category < Plugin.MilestoneFamilies.Length; category++)
                values.Add(islandCounts[island, category].ToString());
        savedCounts.Value = string.Join(",", values);
        Plugin.Instance.Config.Save();
    }
}

/// <summary>
/// Keeps islands off the sailing map until their boat item arrives. The map cannot be closed once the boat has left,
/// so the boat itself stays put while there is nowhere to go.
/// </summary>
[HarmonyPatch(typeof(MapTimelineMenu), nameof(MapTimelineMenu.UpdateLands))]
public static class BoatLock
{
    public static bool Enabled;
    private static bool toldAboutBoat;

    private static bool Active =>
        Plugin.APconnected && Enabled && ChallengeData.Current == null && !APCampaign.IsWrongCampaignLoaded();

    // Counted from 0, like the game does. Islands open in order, so the first missing boat stops everything after it.
    private static int FurthestIsland
    {
        get
        {
            int island = 0;
            while (island + 1 < APCampaign.IslandCount
                   && APItemRegistry.IsCollected(APIDRegistry.Get($"Island {island + 2} Boat"))) island++;
            return Math.Max(island, Managers.Inst.game.currentLand);
        }
    }

    public static void Update(Kingdom kingdom)
    {
        var boatSpot = kingdom.boatSailPosition;
        if (!Enabled || boatSpot == null) return;
        bool stranded = Active && FurthestIsland == 0;
        boatSpot.forceBlockPayment = stranded;

        bool waiting = stranded && boatSpot._boat != null;
        if (waiting && !toldAboutBoat) Tell("You need the Island 2 Boat item to sail.");
        toldAboutBoat = waiting;
    }

    static void Postfix(MapTimelineMenu __instance)
    {
        if (!Active) return;
        try
        {
            int furthest = FurthestIsland;
            bool hidden = false;
            for (int i = furthest + 1; i < __instance.lands.Count; i++)
            {
                var land = __instance.lands[i].gameObject;
                hidden |= land.activeSelf;
                land.SetActive(false);
            }
            // The map opens on the newest island, which may be one of those.
            __instance.targetFocusedLand = Math.Min(__instance.targetFocusedLand, furthest);
            if (hidden) Tell($"Island {furthest + 2} stays locked until you receive its Boat item.");
        }
        catch (Exception ex)
        {
            Plugin.Log.LogError($"[AP] Could not lock islands on the map: {ex}");
        }
    }

    private static void Tell(string message)
    {
        Plugin.Log.LogInfo($"[AP] {message}");
        PluginUI.Logger?.AddLog(message);
    }
}

/// <summary>Keeps every wall spot, and the ruins of old walls, from being built on until Basic Walls arrives.</summary>
public static class WallLock
{
    public static bool Enabled;
    private static float nextMessage;
    // The spots closed here, so that the game's own payment blocks are left alone.
    private static readonly HashSet<IntPtr> Closed = new();

    private static bool Active =>
        Plugin.APconnected && Enabled && ChallengeData.Current == null && !APCampaign.IsWrongCampaignLoaded()
        && !APItemRegistry.IsCollected(APIDRegistry.Get("Basic Walls"));

    private static void Refresh(PayableUpgrade spot)
    {
        if (!Enabled && Closed.Count == 0) return;
        if (!spot.CompareTag("WallFoundation") && !spot.CompareTag("WallWreck")) return;
        if (Active)
        {
            spot.forceBlockPayment = true;
            Closed.Add(spot.Pointer);
        }
        else if (Closed.Remove(spot.Pointer)) spot.forceBlockPayment = false;
    }

    [HarmonyPatch(typeof(PayableUpgrade), nameof(PayableUpgrade.CanSelect))]
    public static class SelectPatch
    {
        static void Prefix(PayableUpgrade __instance, Player player)
        {
            Refresh(__instance);
            // A closed spot shows no coins at all, so say why to a monarch standing at it.
            if (player != null && Closed.Contains(__instance.Pointer) && Math.Abs(
                    __instance.PlayerPayPoint() - player.transform.position.x) <= __instance.playerPayDistance)
                Tell();
        }
    }

    [HarmonyPatch(typeof(PayableUpgrade), nameof(PayableUpgrade.CanPay))]
    public static class PayPatch
    {
        static void Prefix(PayableUpgrade __instance) => Refresh(__instance);
    }

    /// <summary>Castle upgrades raise the two innermost walls for free, even on empty spots.</summary>
    [HarmonyPatch(typeof(Castle), nameof(Castle.UpgradeWallsOrWrecks))]
    public static class FreeWallsPatch
    {
        static bool Prefix()
        {
            if (!Active) return true;
            Tell();
            return false;
        }
    }

    private static void Tell()
    {
        if (Time.unscaledTime < nextMessage) return;
        nextMessage = Time.unscaledTime + 120f;
        const string message = "You need the Basic Walls item to build walls.";
        Plugin.Log.LogInfo($"[AP] {message}");
        PluginUI.Logger?.AddLog(message);
    }
}

[HarmonyPatch(typeof(CampaignSaveData), nameof(CampaignSaveData.PopulateCarryForward))]
public static class SailAwayPatch
{
    static void Prefix()
    {
        if (!Plugin.APconnected) return;
        try
        {
            APCheckTracker.RemovePeopleAboard();
        }
        catch (Exception ex)
        {
            Plugin.Log.LogError($"[AP] Could not count the people on the boat: {ex}");
        }
    }
}

/// <summary>Counts trees felled while connected, over every island and reign of this seed.</summary>
[HarmonyPatch(typeof(WorkableTree), "CollapseTree")]
public static class TreeTracker
{
    internal static readonly int[] Thresholds = { 10, 25, 50, 75, 100, 150, 200, 250, 300, 400 };
    // The highest threshold in use; 0 means tree checks are off.
    internal static int Limit;
    private static ConfigEntry<int> saved;

    public static int Count => saved?.Value ?? 0;

    public static void Load(string safeKey) =>
        saved = Plugin.Instance.Config.Bind("AP Check Progress", "TreesCut_" + safeKey, 0);

    static void Postfix()
    {
        if (!Plugin.APconnected || saved == null) return;
        try
        {
            if (ChallengeData.Current != null || APCampaign.IsWrongCampaignLoaded()) return;
        }
        catch (Exception ex)
        {
            Plugin.Log.LogWarning($"[AP] Could not count a felled tree: {ex.Message}");
            return;
        }
        saved.Value++;
        Plugin.Instance.Config.Save();
    }

    public static void SendChecks()
    {
        foreach (int threshold in Thresholds)
            if (threshold <= Limit && Count >= threshold)
                APCheckTracker.CompleteLocationIfNeeded($"Trees {threshold}");
    }
}

public static class APGoalTracker
{
    private static bool GoalSent;

    public static void Reset() => GoalSent = false;

    public static void Evaluate(ProgressHelper progress, bool[] liberatedIslands)
    {
        if (!Plugin.APconnected || Plugin.AP?.Connected != true || Plugin.AP.Session == null) return;
        bool complete = false;
        int liberatedFromChecks = liberatedIslands?.Count(value => value) ?? 0;
        int liberatedFromGame = liberatedFromChecks;
        bool allLandsComplete = false;
        try
        {
            if (progress != null)
            {
                liberatedFromGame = Math.Max(0, progress.NumIslandsCompleted);
                allLandsComplete = progress.AreAllLandsComplete;
            }
        }
        catch (Exception ex)
        {
            Plugin.Log.LogWarning($"[AP] Could not read the game's island completion status: {ex.Message}");
        }
        int liberated = Math.Max(liberatedFromChecks, liberatedFromGame);
        int lighthouses = APCheckTracker.CountChecked(i => $"Island {i} Lighthouse T1", APCampaign.IslandCount);
        int portals = APCheckTracker.CountChecked(i => $"Destroy Portal Progressive {i}", APCampaign.PortalCount);

        switch (Plugin.GoalMode)
        {
            case 0: complete = allLandsComplete || liberated >= APCampaign.IslandCount; break;
            case 1: complete = lighthouses >= APCampaign.IslandCount; break;
            case 2: complete = liberated >= Plugin.GoalIslandCount; break;
            case 3: complete = lighthouses >= Plugin.GoalIslandCount; break;
            case 4: complete = portals >= Plugin.GoalPortalCount; break;
        }

        if (!complete) return;
        APCheckTracker.CompleteLocationIfNeeded("Archipelago Goal");
        if (GoalSent) return;
        GoalSent = true;
        Plugin.Log.LogInfo($"[AP] Selected Archipelago goal reached (mode {Plugin.GoalMode}).");
        Plugin.AP.Session.SetGoalAchieved();
    }
}

[HarmonyPatch(typeof(ProgressHelper), "Awake")]
public class ProgressHelperAwakePatch
{
    static void Postfix(ProgressHelper __instance)
    {
        APCheckTracker.SetProgressHelper(__instance);
        var go = __instance.gameObject;

        // Check if component exists
        if (go.GetComponent(Il2CppType.Of<ProgressUpdateChecks>()) == null)
        {
            go.AddComponent(Il2CppType.Of<ProgressUpdateChecks>());
            Plugin.Log.LogInfo("[AP] ProgressUpDateChecks added to ProgressHelper");
        }
    }
}

[HarmonyPatch(typeof(ScreenManager), "Awake")]
public class ScreenManagerAwakePatch
{
    static void Postfix(ScreenManager __instance)
    {
        if (PluginUI.UILogCanvas == null) PluginUI.SetupUI();

        var go = __instance.transform.GetChild(5).gameObject;

        // Check if component exists
        if (go.GetComponent(Il2CppType.Of<ArchipelagoPauseUI>()) == null)
        {
            go.AddComponent(Il2CppType.Of<ArchipelagoPauseUI>());
            Plugin.Log.LogInfo("[AP] APConnectionUI added to ScreenManager → Pause Menue");
        }
    }
}

[HarmonyPatch(typeof(DogSpawn), "FreeDog")]
public class DogSpawnFreeDogPatch
{
    static void Postfix(DogSpawn __instance)
    {
        if (!Plugin.APconnected) return;
        Plugin.AP?.CompleteLocation(APIDRegistry.Get("Island 2 Dog"));
        Plugin.Log.LogInfo($"[AP] Dog acquired  → Island 2 Dog");
    }
}

/// <summary>
/// The game wipes carried gems when a reign ends, which could leave a needed purchase unaffordable. This takes
/// the gems aside at that moment and returns them once the next reign has started.
/// </summary>
[HarmonyPatch(typeof(CampaignSaveData), nameof(CampaignSaveData.StartNewReign))]
public static class GemRefund
{
    // "reign that ended,gems owed"
    private static ConfigEntry<string> saved;
    private static int checkCooldown;

    public static void Load(string safeKey) =>
        saved = Plugin.Instance.Config.Bind("AP Check Progress", "GemsOwed_" + safeKey, "");

    private static (int reign, int gems) Owed
    {
        get
        {
            string[] parts = (saved?.Value ?? "").Split(',');
            return parts.Length == 2 && int.TryParse(parts[0], out int reign) && int.TryParse(parts[1], out int gems)
                ? (reign, gems)
                : (0, 0);
        }
        set
        {
            saved.Value = value.gems > 0 ? $"{value.reign},{value.gems}" : "";
            Plugin.Instance.Config.Save();
        }
    }

    static void Prefix(CampaignSaveData __instance)
    {
        if (!Plugin.APconnected || saved == null) return;
        try
        {
            if (!NetworkBigBoss.HasWorldAuth || ChallengeData.Current != null
                || APCampaign.IsWrongCampaignLoaded()) return;

            Plugin.ReportLocalDeath();
            var kingdom = Managers.Inst.kingdom;
            int bag = TakeFrom(kingdom.playerOne) + TakeFrom(kingdom.playerTwo);
            int held = TakeHeldGems();
            int loose = TakeLooseGems();
            // Gems the Greed ran off with would otherwise stay locked behind this island's cave.
            int stolen = kingdom.NumStolenGems;
            kingdom.NumStolenGems = 0;
            int gems = bag + held + loose + stolen;

            var owed = Owed;
            // The same reign ending twice means the game closed before saving the first loss, which undid it.
            if (owed.reign != __instance.reign) gems += owed.gems;
            Owed = (__instance.reign, gems);
            Plugin.Log.LogInfo($"[AP] Crown lost; {gems} gems will be returned in the next reign "
                + $"(bag {bag}, held by Greed {held}, on the ground {loose}, through a portal {stolen}).");
        }
        catch (Exception ex)
        {
            Plugin.Log.LogError($"[AP] Could not set aside gems after losing the crown: {ex}");
        }
    }

    private static int TakeFrom(Player player)
    {
        if (player == null || player.wallet == null) return 0;
        int gems = player.wallet.Gems;
        if (gems > 0) player.wallet.Gems = 0;
        return gems;
    }

    /// <summary>Gems the Greed are carrying off. The game marks these fake, so TakeLooseGems skips them.</summary>
    private static int TakeHeldGems()
    {
        int gems = 0;
        foreach (var obj in UnityEngine.Object.FindObjectsOfType(Il2CppType.Of<Enemy>()))
        {
            var enemy = Il2CppObjectPool.Get<Enemy>(obj.Pointer);
            var currency = enemy.loot?.TryCast<DroppableCurrency>();
            if (currency == null || currency.CurrencyType != CurrencyType.Gems) continue;
            enemy.loot = null;
            Remove(currency);
            gems++;
        }
        return gems;
    }

    // Gone at once: the Greed keep running after the loss, and a gem they carry home then would count twice.
    private static void Remove(DroppableCurrency currency)
    {
        currency.Persistent.DontPersistInstance();
        Pool.DespawnOrDestroy(currency.gameObject);
    }

    /// <summary>Gems knocked out of the bag that are still on the ground.</summary>
    private static int TakeLooseGems()
    {
        int gems = 0;
        foreach (var obj in UnityEngine.Object.FindObjectsOfType(Il2CppType.Of<DroppableCurrency>()))
        {
            var currency = Il2CppObjectPool.Get<DroppableCurrency>(obj.Pointer);
            if (currency.CurrencyType != CurrencyType.Gems || currency.IsFake()) continue;
            gems++;
            Remove(currency);
        }
        return gems;
    }

    public static void GiveBack()
    {
        if (!Plugin.APconnected || checkCooldown-- > 0) return;
        checkCooldown = 60;
        var owed = Owed;
        if (owed.gems <= 0) return;
        try
        {
            if (!NetworkBigBoss.HasWorldAuth || CampaignSaveData.current?.reign <= owed.reign) return;
            var wallet = Plugin.LocalWallet();
            if (wallet == null) return;

            wallet.AddCurrency(CurrencyType.Gems, owed.gems);
            Owed = (0, 0);
            string message = $"Returned {owed.gems} gems you had when you lost the crown.";
            Plugin.Log.LogInfo($"[AP] {message}");
            PluginUI.Logger?.AddLog(message);
        }
        catch (Exception ex)
        {
            Plugin.Log.LogError($"[AP] Could not return gems: {ex.Message}");
        }
    }
}

public static class APHelper
{
    public static int? GetNextUncheckedLocation(string baseName, int count)
    {
        if (Plugin.AP?.Session == null)
        {
            Plugin.Log.LogWarning("[AP] Session or location data not ready.");
            return null;
        }

        var checkedLocations = Plugin.AP.Session.Locations.AllLocationsChecked;
        APCheckTracker.ImportServerCheckedLocations();

        for (int i = 1; i <= count; i++)
        {
            string locName = $"{baseName} {i}";
            var id = APIDRegistry.Get(locName);
            if (id == -1)
            {
                Plugin.Log.LogWarning($"[AP] Unknown location name: {locName}");
                continue;
            }

            if ((checkedLocations == null || !checkedLocations.Contains(id))
                && !APCheckTracker.IsLocationRecorded(id))
            {
                Plugin.Log.LogInfo($"[AP] Next unchecked location found: {locName} ({id})");
                return id;
            }
        }

        Plugin.Log.LogInfo($"[AP] All locations for {baseName} already checked.");
        return null;
    }

    public static void SendNextProgressiveCheck(string baseName, int totalCount)
    {
        int? next = GetNextUncheckedLocation(baseName, totalCount);
        if (next == null)
        {
            Plugin.Log.LogInfo($"[AP] No unchecked progressive location for {baseName}.");
            return;
        }

        Plugin.Log.LogInfo($"[AP] Sending check for progressive location: {baseName} ({next})");
        Plugin.AP?.CompleteLocation((int)next);
    }
}
public static class APItemRegistry
{
    // Stores all item IDs and their collected status
    private static readonly Dictionary<int, bool> _items = new();

    // Add an item ID to the registry
    public static void RegisterItem(int itemId)
    {
        if (!_items.ContainsKey(itemId))
            _items[itemId] = false;
    }

    // Mark an item as collected
    public static void CollectItem(int itemId)
    {
        if (_items.ContainsKey(itemId))
            _items[itemId] = true;
    }

    // Check if an item has been collected
    public static bool IsCollected(int itemId)
    {
        return _items.TryGetValue(itemId, out var collected) && collected;
    }

    // Optional: get all collected items
    public static IEnumerable<int> GetCollectedItems()
    {
        foreach (var kvp in _items)
            if (kvp.Value) yield return kvp.Key;
    }

    // Optional: initialize a batch of items
    public static void RegisterItems(IEnumerable<int> itemIds)
    {
        foreach (var id in itemIds)
            RegisterItem(id);
    }
}
public static class APIDRegistry
{
    private const int BASE_ID = 755067;
    private static int _nextId = BASE_ID;
    private static readonly Dictionary<string, int> _ids = new();

    /// <summary>
    /// Register a name → ID mapping.
    /// </summary>
    public static void AddNew(string name, int? id = null)
    {
        if (_ids.ContainsKey(name))
        {
            Plugin.Log.LogWarning($"[AP] Duplicate ID registration skipped for '{name}'");
            return;
        }

        int finalId = id ?? _nextId++;
        _ids[name] = finalId;
        Plugin.Log.LogInfo($"[AP] Registered '{name}' → {finalId}");
    }

    /// <summary>
    /// Retrieve a registered ID by name.
    /// </summary>
    public static int Get(string name)
    {
        if (_ids.TryGetValue(name, out int id))
            return id;

        Plugin.Log.LogError($"[AP] No ID found for '{name}'");
        return -1;
    }

    /// <summary>
    /// Convenience: get all registered IDs.
    /// </summary>
    public static IReadOnlyDictionary<string, int> All => _ids;
}
public static class APIDsRegisterClass
{
    public static void RegisterAllIds()
    {
        // --- Progressive Portals ---
        APIDRegistry.AddNew("Destroy Portal Progressive 1", 755067);            //Location  1
        APIDRegistry.AddNew("Destroy Portal Progressive 2", 755068);            //Location  1
        APIDRegistry.AddNew("Destroy Portal Progressive 3", 755069);            //Location  1
        APIDRegistry.AddNew("Destroy Portal Progressive 4", 755070);            //Location  1
        APIDRegistry.AddNew("Destroy Portal Progressive 5", 755071);            //Location  1
        APIDRegistry.AddNew("Destroy Portal Progressive 6", 755072);            //Location  1
        APIDRegistry.AddNew("Destroy Portal Progressive 7", 755073);            //Location  1
        APIDRegistry.AddNew("Destroy Portal Progressive 8", 755074);            //Location  1
        APIDRegistry.AddNew("Destroy Portal Progressive 9", 755075);            //Location  1
        APIDRegistry.AddNew("Destroy Portal Progressive 10", 755076);           //Location  1
        APIDRegistry.AddNew("Destroy Portal Progressive 11", 755077);           //Location  1
        APIDRegistry.AddNew("Destroy Portal Progressive 12", 755078);           //Location  1
        APIDRegistry.AddNew("Destroy Portal Progressive 13", 755079);           //Location  1
        APIDRegistry.AddNew("Destroy Portal Progressive 14", 755080);           //Location  1
        APIDRegistry.AddNew("Destroy Portal Progressive 15", 755081);           //Location  1
        APIDRegistry.AddNew("Destroy Portal Progressive 16", 755082);           //Location  1
        APIDRegistry.AddNew("Destroy Portal Progressive 17", 755083);           //Location  1
        APIDRegistry.AddNew("Destroy Portal Progressive 18", 755084);           //Location  1
        APIDRegistry.AddNew("Destroy Portal Progressive 19", 755085);           //Location  1
        APIDRegistry.AddNew("Destroy Portal Progressive 20", 755086);           //Location  1
        APIDRegistry.AddNew("Destroy Portal Progressive 21", 755087);           //Location  1
        APIDRegistry.AddNew("Destroy Portal Progressive 22", 755088);           //Location  1
        APIDRegistry.AddNew("Destroy Portal Progressive 23", 755089);           //Location  1
        for (int i = 24; i <= 28; i++)                                          // Norse Lands only
            APIDRegistry.AddNew($"Destroy Portal Progressive {i}", 755286 + i);

        // --- Progressive Castle Unlock ---                        
        APIDRegistry.AddNew("Progressive Castle Unlock T1", 755091);            //Item      1
        APIDRegistry.AddNew("Progressive Castle Unlock T2", 755092);            //Item      1
        APIDRegistry.AddNew("Progressive Castle Unlock T3", 755093);            //Item      1 
        APIDRegistry.AddNew("Progressive Castle Unlock T4", 755094);            //Item      1 
        APIDRegistry.AddNew("Progressive Castle Unlock T5", 755095);  //Stone   //Item      1 
        APIDRegistry.AddNew("Progressive Castle Unlock T6", 755179);  //Stone   //Item      1 

        // --- Hermits ---
        APIDRegistry.AddNew("Hermit Ballista Unlock", 755096);                  //Location  1
        APIDRegistry.AddNew("Hermit Ballista Use", 755097);                     //Item      1
        APIDRegistry.AddNew("Hermit Bakery Unlock", 755098);                    //Location  1
        APIDRegistry.AddNew("Hermit Bakery Use", 755099);                       //Item      1
        APIDRegistry.AddNew("Hermit Horn Unlock", 755100);                      //Location  1
        APIDRegistry.AddNew("Hermit Horn Use", 755101);                         //Item      1
        APIDRegistry.AddNew("Hermit Stable Unlock", 755102);                    //Location  1
        APIDRegistry.AddNew("Hermit Stable Use", 755103);                       //Item      1
        APIDRegistry.AddNew("Hermit Warrior Unlock", 755104);                   //Location  1
        APIDRegistry.AddNew("Hermit Warrior Use", 755105);                      //Item      1

        APIDRegistry.AddNew("Hermit Fire Tower Unlock", 755320);                //Location  1
        APIDRegistry.AddNew("Hermit Fire Tower Use", 755400);                   //Item      1
        APIDRegistry.AddNew("Hermit Berserker Unlock", 755321);                 //Location  1
        APIDRegistry.AddNew("Hermit Berserker Use", 755401);                    //Item      1

        // --- Island 1 ---
        APIDRegistry.AddNew("Island 1 Liberation", 755106);                     //Location  1
        APIDRegistry.AddNew("Progressive Coin Chest 1", 755107);                //Location  1   
        APIDRegistry.AddNew("Progressive Coin Chest 2", 755108);                //Location  1   
        APIDRegistry.AddNew("Progressive Coin Chest 3", 755109);                //Location  1   

        // --- Island 2 ---                     
        APIDRegistry.AddNew("Island 2 Liberation", 755110);                     //Location  1
        APIDRegistry.AddNew("Progressive Coin Chest 4", 755111);                //Location  1   
        APIDRegistry.AddNew("Progressive Coin Chest 5", 755112);                //Location  1   
        APIDRegistry.AddNew("Progressive Coin Gem 1", 755113);                  //Location  1
        APIDRegistry.AddNew("Progressive Coin Gem 2", 755114);                  //Location  1
        APIDRegistry.AddNew("Progressive Coin Gem 3", 755115);                  //Location  1
        APIDRegistry.AddNew("Island 2 Dog", 755116);                            //Location

        // --- Multi-island lighthouse checks ---
        for (int i = 1; i <= APCampaign.MaxIslands; i++)
            APIDRegistry.AddNew($"Island {i} Lighthouse T1", 755279 + i);

        APIDRegistry.AddNew("Archipelago Goal", 755290);

        // --- Multi-island milestone checks (IDs 755180-755270) ---
        int milestoneId = 755180;
        // Added after the other IDs were already in use.
        var laterIds = new Dictionary<string, int> { ["Catapults 8"] = 755370 };
        foreach (string name in new[]
                 {
                     "Treasury 200", "Treasury 250", "Treasury 300", "Treasury 400",
                     "Treasury 500", "Treasury 650", "Treasury 800", "Treasury 1000",
                     "Farmers 2", "Farmers 4", "Farmers 6", "Farmers 8", "Farmers 12", "Farmers 16"
                 })
            laterIds[name] = 755370 + laterIds.Count;
        int[] towers = Plugin.MilestoneThresholds[Array.IndexOf(Plugin.MilestoneFamilies, "Towers")];
        for (int i = 0; i < towers.Length; i++)
            laterIds[$"Towers {towers[i]}"] = 755389 + i;
        for (int family = 0; family < Plugin.MilestoneFamilies.Length; family++)
        {
            if (Plugin.MilestoneFamilies[family] == "Shields") milestoneId = 755340;
            foreach (int threshold in Plugin.MilestoneThresholds[family])
            {
                string name = $"{Plugin.MilestoneFamilies[family]} {threshold}";
                APIDRegistry.AddNew(name, laterIds.TryGetValue(name, out int laterId) ? laterId : milestoneId++);
            }
        }

        for (int i = 0; i < TreeTracker.Thresholds.Length; i++)
            APIDRegistry.AddNew($"Trees {TreeTracker.Thresholds[i]}", 755360 + i);

        // --- Norse Lands puzzle artifacts ---
        APIDRegistry.AddNew("Horn of Portals", 755385);
        APIDRegistry.AddNew("Thor's Hammer", 755386);
        APIDRegistry.AddNew("Hel's Trophy", 755387);
        APIDRegistry.AddNew("Loki's Staff", 755388);

        // --- Island 3 ---                     
        APIDRegistry.AddNew("Island 3 Liberation", 755117);                     //Location
        APIDRegistry.AddNew("Progressive Coin Chest 6", 755118);                //Location  1   
        APIDRegistry.AddNew("Progressive Coin Chest 7", 755119);                //Location  1   
        APIDRegistry.AddNew("Progressive Coin Chest 8", 755120);                //Location  1   
        APIDRegistry.AddNew("Progressive Coin Gem 4", 755121);                  //Location  1
        APIDRegistry.AddNew("Progressive Coin Gem 5", 755122);                  //Location  1
        APIDRegistry.AddNew("Progressive Coin Gem 6", 755123);                  //Location  1

        // --- Island 4 ---                     
        APIDRegistry.AddNew("Island 4 Liberation", 755124);                     //Location
        APIDRegistry.AddNew("Progressive Coin Chest 9", 755125);                //Location  1   
        APIDRegistry.AddNew("Progressive Coin Gem 7", 755126);                  //Location  1
        APIDRegistry.AddNew("Progressive Coin Gem 8", 755127);                  //Location  1
        APIDRegistry.AddNew("Progressive Coin Gem 9", 755128);                  //Location  1

        // --- Island 5 ---                     
        APIDRegistry.AddNew("Island 5 Liberation", 755129);                     //Location  1
        APIDRegistry.AddNew("Progressive Coin Gem 10", 755130);                 //Location  1
        APIDRegistry.AddNew("Progressive Coin Gem 11", 755131);                 //Location  1
        APIDRegistry.AddNew("Progressive Coin Gem 12", 755132);                 //Location  1

        // --- Island 6 (Norse Lands) ---
        APIDRegistry.AddNew("Island 6 Liberation", 755322);                     //Location  1
        APIDRegistry.AddNew("Progressive Coin Chest 10", 755323);               //Location  1
        APIDRegistry.AddNew("Progressive Coin Chest 11", 755324);               //Location  1
        APIDRegistry.AddNew("Progressive Coin Chest 12", 755325);               //Location  1

        // --- Mount ---
        APIDRegistry.AddNew("Bear Unlocks", 755133);                            //Location  1
        APIDRegistry.AddNew("Stag Unlocks", 755134);                            //Location  1
        APIDRegistry.AddNew("Lizard Unlocks", 755135);                          //Location  1
        APIDRegistry.AddNew("Unicorn Unlocks", 755136);                         //Location  1
        APIDRegistry.AddNew("Warhorse P1 Unlocks", 755138);                     //Location  1
        APIDRegistry.AddNew("Griffin P1 Unlocks", 755140);                      //Location  1
        APIDRegistry.AddNew("Draft Horse Unlocks", 755142);                     //Location  1
        APIDRegistry.AddNew("Blue Wolf Unlocks", 755148);                       //Location  1
        APIDRegistry.AddNew("Gamigin Unlocks", 755330);                         //Location  1
        APIDRegistry.AddNew("Golem Unlocks", 755331);                           //Location  1
        APIDRegistry.AddNew("Beetle Unlocks", 755332);                          //Location  1
        APIDRegistry.AddNew("Day-Night Horse Unlocks", 755333);                 //Location  1
        APIDRegistry.AddNew("Cat Chariot Unlocks", 755334);                     //Location  1
        APIDRegistry.AddNew("Sleipnir Unlocks", 755335);                        //Location  1
        APIDRegistry.AddNew("Water Horse Unlocks", 755336);                     //Location  1
        APIDRegistry.AddNew("Golden Boar Unlocks", 755337);                     //Location  1

        APIDRegistry.AddNew("Bear Use", 755150);                                //Items     1
        APIDRegistry.AddNew("Stag Use", 755151);                                //Items     1
        APIDRegistry.AddNew("Lizard Use", 755152);                              //Items     1
        APIDRegistry.AddNew("Unicorn Use", 755153);                             //Items     1
        APIDRegistry.AddNew("Warhorse P1 Use", 755155);                         //Items     1
        APIDRegistry.AddNew("Griffin P1 Use", 755157);                          //Items     1
        APIDRegistry.AddNew("Draft Horse Use", 755159);                         //Items     1
        APIDRegistry.AddNew("Blue Wolf Use", 755165);                           //Items     1
        APIDRegistry.AddNew("Gamigin Use", 755402);                             //Items     1
        APIDRegistry.AddNew("Golem Use", 755403);                               //Items     1
        APIDRegistry.AddNew("Beetle Use", 755404);                              //Items     1
        APIDRegistry.AddNew("Day-Night Horse Use", 755405);                     //Items     1
        APIDRegistry.AddNew("Cat Chariot Use", 755406);                         //Items     1
        APIDRegistry.AddNew("Sleipnir Use", 755407);                            //Items     1
        APIDRegistry.AddNew("Water Horse Use", 755408);                         //Items     1
        APIDRegistry.AddNew("Golden Boar Use", 755409);                         //Items     1

        // --- Status ---
        APIDRegistry.AddNew("Archery Use", 755167);                             //Items     1
        APIDRegistry.AddNew("Scythe Use", 755168);                              //Items     1
        APIDRegistry.AddNew("Building Use", 755169);                            //Items     1
        APIDRegistry.AddNew("Knights Use", 755170);                             //Items     1

        APIDRegistry.AddNew("Archery Unlocks", 755171);                         //Location  1
        APIDRegistry.AddNew("Scythe Unlocks", 755172);                          //Location  1
        APIDRegistry.AddNew("Building Unlocks", 755173);                        //Location  1
        APIDRegistry.AddNew("Knights Unlocks", 755174);                         //Location  1

        // --- Tech Use ---
        APIDRegistry.AddNew("Stone Technology", 755175);                        //Item      1  
        APIDRegistry.AddNew("Iron Technology", 755176);                         //Item      1

        APIDRegistry.AddNew("Gold Pouch", 755300);                              //Random 5-10 coins
        APIDRegistry.AddNew("Gem Pack", 755301);                                //Three gems
        APIDRegistry.AddNew("Victory", 755302);                                //Goal item
        APIDRegistry.AddNew("Single Gold Coin", 755303);                       //Filler: one coin

        // --- Boat locks ---
        int[] boatIds = { 755410, 755411, 755412, 755413, 755414 };
        for (int i = 0; i < boatIds.Length; i++)
            APIDRegistry.AddNew($"Island {i + 2} Boat", boatIds[i]);

        // --- Wall lock ---
        APIDRegistry.AddNew("Basic Walls", 755415);

        int[] hermitUseIds = { 755097, 755099, 755101, 755103, 755105, 755400, 755401 };
        int[] mountUseIds = { 755150, 755151, 755152, 755153, 755155, 755157, 755159, 755165, 755402, 755403, 755404, 755405, 755406, 755407, 755408, 755409 };
        int[] statusUseIds = { 755167, 755168, 755169, 755170 };
        int[] techUseIds = { 755175, 755176 };
        int[] castleUseIds = { 755091, 755092, 755093, 755094, 755095, 755179 };

        APItemRegistry.RegisterItems(hermitUseIds);
        APItemRegistry.RegisterItems(mountUseIds);
        APItemRegistry.RegisterItems(statusUseIds);
        APItemRegistry.RegisterItems(techUseIds);
        APItemRegistry.RegisterItems(castleUseIds);
        APItemRegistry.RegisterItems(boatIds);
        APItemRegistry.RegisterItems(new[] { 755415 });
    }

    public static int GetID(string name) => APIDRegistry.Get(name);
}
public static class PluginUI
{
    public static Canvas UILogCanvas;
    public static TMP_FontAsset KingdomTMPFont;
    public static InGameLogger Logger;
    private static TMP_Text countsText;
    private static bool countsVisible = true;
    private static bool countsLogged;

    public static void SetupUI()
    {
        // Create Canvas
        if (UILogCanvas == null)
        {
            GameObject canvasGO = new GameObject("AP_UI_Canvas");
            UILogCanvas = canvasGO.AddComponent<Canvas>();
            UILogCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            // Above the game's own screens, which use up to 100, and below the connection panel.
            UILogCanvas.sortingOrder = 900;
            var scaler = canvasGO.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGO.AddComponent<GraphicRaycaster>();
            UnityEngine.Object.DontDestroyOnLoad(canvasGO);
        }

        if (KingdomTMPFont != null) return;

        TMP_FontAsset[] fonts = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
        foreach (var font in fonts)
        {
            if (font.name?.Contains("Kingdom", StringComparison.Ordinal) == true)
            {
                KingdomTMPFont = font;
                Plugin.Log.LogInfo("[AP] Kingdom_TMP font found!");
                break;
            }
        }

        if (KingdomTMPFont == null)
            Plugin.Log.LogWarning("[AP] Kingdom_TMP font not found, default font will be used!");

        // Add InGameLogger
        if (Logger == null)
        {
            GameObject go = new GameObject("AP_InGameLogger");
            go.transform.SetParent(UILogCanvas.transform, false);
            Logger = go.AddComponent<InGameLogger>();
        }

        countsText = CreateTextPanel("APCounts", new Vector2(0f, 1f), 300f, 40f, TextAlignmentOptions.TopLeft);
        countsText.transform.parent.gameObject.SetActive(false);
    }

    /// <summary>Creates a dark box with text in the given corner of the screen; the box is the text's parent.</summary>
    public static TMP_Text CreateTextPanel(string name, Vector2 corner, float width, float height,
        TextAlignmentOptions alignment)
    {
        var panelObject = new GameObject(name + "Panel", Il2CppType.Of<RectTransform>());
        panelObject.transform.SetParent(UILogCanvas.transform, false);
        var panel = panelObject.GetComponent<RectTransform>();
        panel.anchorMin = panel.anchorMax = panel.pivot = corner;
        panel.anchoredPosition = new Vector2(corner.x > 0.5f ? -10f : 10f, corner.y > 0.5f ? -10f : 10f);
        panel.sizeDelta = new Vector2(width, height);
        var background = panelObject.AddComponent<Image>();
        background.color = new Color(0f, 0f, 0f, 0.5f);
        background.raycastTarget = false;

        var textObject = new GameObject(name + "Text", Il2CppType.Of<RectTransform>());
        textObject.transform.SetParent(panelObject.transform, false);
        var text = textObject.AddComponent<TextMeshProUGUI>();
        if (KingdomTMPFont != null) text.font = KingdomTMPFont;
        text.color = new Color32(0xff, 0xf2, 0xdb, 255);
        text.enableWordWrapping = true;
        text.richText = false;
        text.alignment = alignment;
        text.fontSize = 20;
        text.raycastTarget = false;

        var textRect = text.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(8f, 6f);
        textRect.offsetMax = new Vector2(-8f, -6f);
        return text;
    }

    public static void ToggleCounts()
    {
        countsVisible = !countsVisible;
        Plugin.Log.LogInfo($"[AP] People counts {(countsVisible ? "shown" : "hidden")} with {Plugin.ConfigCountsKey.Value}.");
        if (countsText != null && !countsVisible) countsText.transform.parent.gameObject.SetActive(false);
    }

    /// <summary>Lists the counts, in the order of Plugin.MilestoneFamilies, and the trees.</summary>
    public static void ShowCounts(int[] counts)
    {
        if (countsText == null || !countsVisible) return;
        var lines = new List<string>();
        for (int i = 0; i < counts.Length; i++)
            AddCount(lines, Plugin.MilestoneFamilies[i], counts[i], Plugin.MilestoneThresholds[i],
                Plugin.MilestoneLimits[i]);
        AddCount(lines, "Trees", TreeTracker.Count, TreeTracker.Thresholds, TreeTracker.Limit);

        string content = string.Join("\n", lines);
        var panel = countsText.transform.parent.GetComponent<RectTransform>();
        if (!panel.gameObject.activeSelf) panel.gameObject.SetActive(true);
        if (countsText.text == content) return;
        countsText.text = content;
        panel.sizeDelta = new Vector2(panel.sizeDelta.x, countsText.GetPreferredValues(content).y + 12f);
        if (countsLogged) return;
        countsLogged = true;
        Plugin.Log.LogInfo($"[AP] People counts drawn: canvas active {UILogCanvas.gameObject.activeInHierarchy}, "
            + $"enabled {UILogCanvas.enabled}, order {UILogCanvas.sortingOrder}, scale {UILogCanvas.scaleFactor}, "
            + $"screen {Screen.width}x{Screen.height}; box active {panel.gameObject.activeInHierarchy}, "
            + $"at {panel.position.x},{panel.position.y}, size {panel.rect.width}x{panel.rect.height}, "
            + $"lossy scale {panel.lossyScale.x}; {lines.Count} lines.");
    }

    /// <summary>Moves the counts below the connection panel while the pause menu is open.</summary>
    public static void PlaceCounts()
    {
        if (countsText == null) return;
        var position = new Vector2(10f, ArchipelagoPauseUI.IsOpen ? -390f : -10f);
        var panel = countsText.transform.parent.GetComponent<RectTransform>();
        if (panel.anchoredPosition != position) panel.anchoredPosition = position;
    }

    private static void AddCount(List<string> lines, string family, int count, int[] thresholds, int limit)
    {
        if (limit == 0 && count == 0) return;
        int next = thresholds.FirstOrDefault(threshold => threshold <= limit
            && APCheckTracker.IsLocationInSeed(APIDRegistry.Get($"{family} {threshold}"))
            && !APCheckTracker.IsLocationRecorded(APIDRegistry.Get($"{family} {threshold}")));
        lines.Add(next > 0 ? $"{family}: {count} (next {next})" : $"{family}: {count}");
    }
}


public class ProgressUpdateChecks : MonoBehaviour
{
    private ProgressHelper PH;
    private bool[] lastStates;
    private int checkTimer = 30;
    private bool hasLoggedIslandStatus;
    private string lastLoggedIslandStatus;
    private bool hasLoggedMissingIslandData;
    private bool hasLoggedIslandApiError;

    private void Awake()
    {
        PH = GetComponent<ProgressHelper>();
        if (PH == null)
        {
            Plugin.Log.LogWarning("[AP] ProgressUpdateChecks added to object without ProgressHelper component!");
            Destroy(this);
            return;
        }
        APCheckTracker.SetProgressHelper(PH);
        lastStates = new bool[APCampaign.MaxIslands];
    }

    private void Update()
    {
        if (!Plugin.APconnected || checkTimer-- > 0) return;
        checkTimer = 30;
        if (PH == null || lastStates == null)
        {
            if (!hasLoggedMissingIslandData)
            {
                Plugin.Log.LogWarning("[AP] Island goal diagnostic: ProgressHelper data is unavailable; liberation checks and the island goal cannot be evaluated.");
                hasLoggedMissingIslandData = true;
            }
            return;
        }

        int islandCount = APCampaign.IslandCount;
        bool[] currentStates = new bool[islandCount];
        var stateParts = new List<string>(islandCount);
        int rawArrayLength = PH.securedIslands?.Length ?? 0;
        int liberatedCount = 0;
        for (int i = 0; i < currentStates.Length; i++)
        {
            bool rawState = i < rawArrayLength && PH.securedIslands[i];
            bool current = rawState;
            bool apiRead = false;
            try
            {
                current = PH.IsLandSecured(i);
                apiRead = true;
            }
            catch (Exception ex)
            {
                if (!hasLoggedIslandApiError)
                {
                    Plugin.Log.LogWarning($"[AP] Island goal diagnostic: IsLandSecured failed; falling back to securedIslands. {ex.Message}");
                    hasLoggedIslandApiError = true;
                }
            }

            if (current) liberatedCount++;
            stateParts.Add($"Island {i + 1}={(current ? "liberated" : "not liberated")} (IsLandSecured{(apiRead ? "" : " fallback")}, securedIslands={rawState})");
            currentStates[i] = current;
        }

        int completedByGameApi = liberatedCount;
        bool allCompleteByGameApi = liberatedCount >= islandCount;
        try
        {
            completedByGameApi = Math.Max(0, PH.NumIslandsCompleted);
            allCompleteByGameApi = PH.AreAllLandsComplete;
        }
        catch (Exception ex)
        {
            if (!hasLoggedIslandApiError)
            {
                Plugin.Log.LogWarning($"[AP] Island goal diagnostic: completion summary API failed. {ex.Message}");
                hasLoggedIslandApiError = true;
            }
        }

        if (allCompleteByGameApi)
        {
            for (int i = 0; i < currentStates.Length; i++) currentStates[i] = true;
            liberatedCount = islandCount;
        }

        string islandStatus = string.Join(", ", stateParts)
            + $" | NumIslandsCompleted={completedByGameApi}; AreAllLandsComplete={allCompleteByGameApi}";
        if (!hasLoggedIslandStatus || islandStatus != lastLoggedIslandStatus)
        {
            Plugin.Log.LogInfo($"[AP] Island goal diagnostic: IsLandSecured={liberatedCount}/{islandCount}, NumIslandsCompleted={completedByGameApi}/{islandCount}, AreAllLandsComplete={allCompleteByGameApi}; goal mode={Plugin.GoalMode}, required islands={Plugin.GoalIslandCount}; raw securedIslands length={rawArrayLength}. {islandStatus}");
            lastLoggedIslandStatus = islandStatus;
            hasLoggedIslandStatus = true;
        }

        for (int i = 0; i < currentStates.Length; i++)
        {
            if (currentStates[i])
                APCheckTracker.CompleteLocationIfNeeded($"Island {i + 1} Liberation");
            lastStates[i] = currentStates[i];
        }
        APGoalTracker.Evaluate(PH, currentStates);
    }
}
public class StatueBlocker : MonoBehaviour
{
    private Statue statue;
    private int checkTimer = 30; // Check roughly twice per second

    private void Awake()
    {
        statue = GetComponent<Statue>();
        if (statue == null)
        {
            Plugin.Log.LogWarning("[AP] StatueBlocker added to object without Statue component!");
            Destroy(this);
            return;
        }
    }

    private void Update()
    {
        if (!Plugin.APconnected) return;
        // Only check occasionally to save performance
        if (checkTimer-- > 0) return;
        checkTimer = 30;

        string name = StatueName(statue.deity);
        if (name != null)
            statue.forceBlockPayment = APCampaign.ShouldBlockUse($"{name} Unlocks", $"{name} Use");
    }

    internal static string StatueName(Statue.Deity deity) => deity switch
    {
        Statue.Deity.Archer => "Archery",
        Statue.Deity.Worker => "Building",
        Statue.Deity.Knight => "Knights",
        Statue.Deity.Farmer => "Scythe",
        _ => null
    };
}

public class ArchipelagoPauseUI : MonoBehaviour
{
    private string host = "archipelago.gg:38281";
    private string slot = "Monarch";
    private string password = "";
    private TMP_InputField hostInput;
    private TMP_InputField slotInput;
    private TMP_InputField passwordInput;
    private TMP_Text statusText;
    private Button connectButton;
    private Button disconnectButton;
    private GameObject connectionCanvasObject;
    private bool connecting;

    internal static bool IsOpen { get; private set; }

    private void Awake()
    {
        host = Plugin.ConfigHost.Value;
        slot = Plugin.ConfigSlot.Value;
        password = Plugin.ConfigPassword.Value;
        CreateConnectionPanel();
    }

    private void CreateConnectionPanel()
    {
        EnsureEventSystem();

        var canvasObject = new GameObject("ArchipelagoConnectionCanvas");
        canvasObject.transform.SetParent(null, false);
        UnityEngine.Object.DontDestroyOnLoad(canvasObject);
        connectionCanvasObject = canvasObject;
        var canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;

        var scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        canvasObject.AddComponent<GraphicRaycaster>();
        var panel = CreateRect(canvasObject.transform, "ArchipelagoConnectionPanel", 28f, 28f, 560f, 350f);
        var panelImage = panel.gameObject.AddComponent<Image>();
        panelImage.color = new Color(0.035f, 0.025f, 0.025f, 0.96f);
        panelImage.raycastTarget = false;

        CreateLabel(panel, "Title", "Archipelago Connect", 20f, 14f, 520f, 38f, 25f, TextAlignmentOptions.Center);

        CreateLabel(panel, "ServerLabel", "Server address:port", 20f, 64f, 170f, 38f, 18f, TextAlignmentOptions.Left);
        hostInput = CreateInput(panel, "ServerInput", 195f, 65f, 340f, 38f, host, false);

        CreateLabel(panel, "SlotLabel", "Slot name", 20f, 112f, 170f, 38f, 18f, TextAlignmentOptions.Left);
        slotInput = CreateInput(panel, "SlotInput", 195f, 113f, 340f, 38f, slot, false);

        CreateLabel(panel, "PasswordLabel", "Password (optional)", 20f, 160f, 170f, 38f, 18f, TextAlignmentOptions.Left);
        passwordInput = CreateInput(panel, "PasswordInput", 195f, 161f, 340f, 38f, password, true);

        CreateLabel(panel, "DeathLinkInfo", "DeathLink mode is selected in the generated YAML.", 20f, 210f, 520f, 30f, 16f, TextAlignmentOptions.Left);
        statusText = CreateLabel(panel, "ConnectionStatus", "Not connected", 20f, 244f, 520f, 28f, 16f, TextAlignmentOptions.Left);

        connectButton = CreateButton(panel, "ConnectButton", "Connect", 20f, 290f, 520f, 42f, Connect);
        disconnectButton = CreateButton(panel, "DisconnectButton", "Disconnect", 20f, 290f, 520f, 42f, Disconnect);
        disconnectButton.gameObject.SetActive(false);
        canvasObject.SetActive(gameObject.activeInHierarchy);
    }

    private void OnEnable()
    {
        IsOpen = true;
        if (connectionCanvasObject != null)
            connectionCanvasObject.SetActive(true);
    }

    private void OnDisable()
    {
        IsOpen = false;
        if (connectionCanvasObject != null)
            connectionCanvasObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (connectionCanvasObject != null)
            UnityEngine.Object.Destroy(connectionCanvasObject);
    }

    private void EnsureEventSystem()
    {
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem == null)
        {
            var eventObject = new GameObject("ArchipelagoConnectionEventSystem");
            eventSystem = eventObject.AddComponent<EventSystem>();
            eventObject.AddComponent<StandaloneInputModule>();
            eventObject.transform.SetParent(transform, false);
        }
        else if (eventSystem.GetComponent<BaseInputModule>() == null)
        {
            eventSystem.gameObject.AddComponent<StandaloneInputModule>();
        }
    }

    private RectTransform CreateRect(Transform parent, string name, float x, float y, float width, float height)
    {
        var child = new GameObject(name, Il2CppType.Of<RectTransform>());
        child.transform.SetParent(parent, false);
        var rect = child.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);
        return rect;
    }

    private TMP_Text CreateLabel(Transform parent, string name, string value, float x, float y, float width, float height,
        float fontSize, TextAlignmentOptions alignment)
    {
        var rect = CreateRect(parent, name, x, y, width, height);
        var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        if (PluginUI.KingdomTMPFont != null) text.font = PluginUI.KingdomTMPFont;
        text.text = value;
        text.fontSize = fontSize;
        text.color = Color.white;
        text.alignment = alignment;
        text.raycastTarget = false;
        return text;
    }

    private TMP_InputField CreateInput(Transform parent, string name, float x, float y, float width, float height,
        string initialValue, bool isPassword)
    {
        var rect = CreateRect(parent, name, x, y, width, height);
        rect.gameObject.SetActive(false);
        var background = rect.gameObject.AddComponent<Image>();
        background.color = new Color(0.22f, 0.22f, 0.22f, 1f);

        var input = rect.gameObject.AddComponent<TMP_InputField>();
        input.targetGraphic = background;
        input.lineType = TMP_InputField.LineType.SingleLine;
        input.contentType = isPassword ? TMP_InputField.ContentType.Password : TMP_InputField.ContentType.Standard;
        input.characterLimit = 256;

        var textRect = CreateRect(rect, name + "Text", 8f, 3f, width - 16f, height - 6f);
        var text = textRect.gameObject.AddComponent<TextMeshProUGUI>();
        if (PluginUI.KingdomTMPFont != null) text.font = PluginUI.KingdomTMPFont;
        text.fontSize = 17f;
        text.color = Color.white;
        text.alignment = TextAlignmentOptions.MidlineLeft;
        text.raycastTarget = false;

        var placeholderRect = CreateRect(rect, name + "Placeholder", 8f, 3f, width - 16f, height - 6f);
        var placeholder = placeholderRect.gameObject.AddComponent<TextMeshProUGUI>();
        if (PluginUI.KingdomTMPFont != null) placeholder.font = PluginUI.KingdomTMPFont;
        placeholder.text = isPassword ? "Optional" : (name == "ServerInput" ? "archipelago.gg:38281" : "Enter slot name");
        placeholder.fontSize = 17f;
        placeholder.color = new Color(0.7f, 0.7f, 0.7f, 1f);
        placeholder.alignment = TextAlignmentOptions.MidlineLeft;
        placeholder.fontStyle = FontStyles.Italic;
        placeholder.raycastTarget = false;

        input.textComponent = text;
        input.placeholder = placeholder;
        input.text = initialValue ?? string.Empty;
        input.enabled = true;
        rect.gameObject.SetActive(true);
        return input;
    }

    private Button CreateButton(Transform parent, string name, string caption, float x, float y, float width, float height,
        Action action)
    {
        var rect = CreateRect(parent, name, x, y, width, height);
        var image = rect.gameObject.AddComponent<Image>();
        image.color = new Color(0.42f, 0.29f, 0.2f, 1f);
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(DelegateSupport.ConvertDelegate<UnityEngine.Events.UnityAction>(action));

        var text = CreateLabel(rect, name + "Text", caption, 0f, 0f, width, height, 20f, TextAlignmentOptions.Center);
        text.raycastTarget = false;
        return button;
    }

    private void Update()
    {
        if (statusText == null) return;
        bool connected = Plugin.APconnected;
        if (hostInput != null) host = hostInput.text;
        if (slotInput != null) slot = slotInput.text;
        if (passwordInput != null) password = passwordInput.text;
        connectButton.gameObject.SetActive(!connected);
        disconnectButton.gameObject.SetActive(connected);
        hostInput.interactable = !connected;
        slotInput.interactable = !connected;
        passwordInput.interactable = !connected;
        if (connected)
            statusText.text = $"Connected to {host} as {slot}";
        else if (!connecting && statusText.text.StartsWith("Connected to", StringComparison.Ordinal))
            statusText.text = "Not connected";
    }

    private async void Connect()
    {
        host = (host ?? string.Empty).Trim();
        slot = (slot ?? string.Empty).Trim();
        password ??= string.Empty;
        if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(slot))
        {
            statusText.text = "Enter a server address and slot name.";
            return;
        }
        Plugin.ConfigHost.Value = host;
        Plugin.ConfigSlot.Value = slot;
        Plugin.ConfigPassword.Value = password;
        Plugin.Instance.Config.Save();
        connecting = true;
        statusText.text = "Connecting...";
        connectButton.interactable = false;
        Plugin.Log.LogInfo($"[AP] Connecting to {host} as {slot}; DeathLink mode comes from the generated YAML.");
        try
        {
            Plugin.APconnected = await Plugin.AP.Connect(host, slot, password);
            if (!Plugin.APconnected) statusText.text = "Connection failed. Check the details and log.";
        }
        finally
        {
            connecting = false;
            if (connectButton != null) connectButton.interactable = true;
        }
    }

    private async void Disconnect()
    {
        Plugin.Log.LogInfo("[AP] Disconnecting from Archipelago");
        try
        {
            await Plugin.AP.Session.Socket.DisconnectAsync();
        }
        finally
        {
            Plugin.APconnected = false;
            statusText.text = "Not connected";
        }
    }
}
/// <summary>Archipelago messages. The box hides after a while and comes back in the pause menu.</summary>
public class InGameLogger : MonoBehaviour
{
    private const float Width = 520f;
    private const float Height = 230f;
    private const float SecondsShown = 15f;

    private TMP_Text text;
    private readonly Queue<string> logs = new Queue<string>();
    private float hideAt;

    private void Awake()
    {
        text = PluginUI.CreateTextPanel("APLog", new Vector2(1f, 0f), Width, Height, TextAlignmentOptions.BottomLeft);
        text.transform.parent.gameObject.SetActive(false);
    }

    private void Update()
    {
        if (text == null) return;
        bool show = logs.Count > 0 && (ArchipelagoPauseUI.IsOpen || Time.unscaledTime < hideAt);
        var panel = text.transform.parent.gameObject;
        if (panel.activeSelf != show) panel.SetActive(show);
    }

    public void AddLog(string message)
    {
        if (text == null) return;
        logs.Enqueue(message);
        // Drop the oldest messages once the box is full.
        while (logs.Count > 1 && text.GetPreferredValues(string.Join("\n", logs), Width - 16f, 0f).y > Height - 12f)
            logs.Dequeue();
        text.text = string.Join("\n", logs);
        hideAt = Time.unscaledTime + SecondsShown;
    }
}

public class KeyHandler : MonoBehaviour
{
    private Managers _managers;
    private int _managerSearchCooldown = 0;
    private bool _loggedManagerSearchFailure;
    private int _campaignCheckCooldown;

    private void Update()
    {
        Archipelago.APConnection.ProcessPendingItems();
        Archipelago.APConnection.ProcessPendingDeathLinks();
        Archipelago.APConnection.ShowPendingMessages();
        if (Input.GetKeyDown(Plugin.ConfigCountsKey.Value)) PluginUI.ToggleCounts();
        PluginUI.PlaceCounts();
        if (PluginUI.UILogCanvas != null && PluginUI.UILogCanvas.gameObject.activeSelf != Plugin.APconnected)
            PluginUI.UILogCanvas.gameObject.SetActive(Plugin.APconnected);

        if (_managers == null)
        {
            TryFindManagers();
            return;
        }
        WarnAboutWrongCampaign();
        GemRefund.GiveBack();
    }

    /// <summary>
    /// Tells the player when the loaded campaign is not the one the slot was generated for.
    /// </summary>
    private void WarnAboutWrongCampaign()
    {
        if (!Plugin.APconnected || _campaignCheckCooldown-- > 0) return;
        _campaignCheckCooldown = 600;
        try
        {
            if (!APCampaign.IsWrongCampaignLoaded()) return;
        }
        catch (Exception ex)
        {
            Plugin.Log.LogWarning($"[AP] Could not read the loaded campaign: {ex.Message}");
            return;
        }
        const string message = "This is not the campaign your Archipelago slot was generated for.";
        Plugin.Log.LogWarning($"[AP] {message}");
        PluginUI.Logger?.AddLog(message);
    }

    private void TryFindManagers()
    {
        if (_managerSearchCooldown > 0)
        {
            _managerSearchCooldown--;
            return;
        }

        try
        {
            _managers = FindObjectOfType<Managers>(true);
        }
        catch (Exception ex)
        {
            _managerSearchCooldown = 100;
            if (!_loggedManagerSearchFailure)
            {
                Plugin.Log.LogWarning($"[AP] Could not locate the game Managers object; retrying periodically. {ex.Message}");
                _loggedManagerSearchFailure = true;
            }
            return;
        }

        if (_managers != null)
        {
            Plugin.Log.LogInfo("Managers found.");
        }
        else
        {
            _managerSearchCooldown = 100; // Retry every 100 frames
        }
    }

}


public static class JsonHelper
{
    private static readonly MethodInfo SerializeMethod;

    static JsonHelper()
    {
        // Get the SerializeObject(object) method from the game’s Newtonsoft
        SerializeMethod = typeof(JsonConvert).GetMethod(
            "SerializeObject", 
            new Type[] { typeof(object) }
        );

        if (SerializeMethod == null)
        {
            throw new Exception("JsonConvert.SerializeObject(object) not found in the game DLL!");
        }
    }

    public static string Serialize(object obj)
    {
        return (string)SerializeMethod.Invoke(null, new object[] { obj });
    }
}


