using Archipelago.MultiClient.Net;
using Archipelago.MultiClient.Net.BounceFeatures.DeathLink;
using Archipelago.MultiClient.Net.Enums;
using Archipelago.MultiClient.Net.Helpers;
using Archipelago.MultiClient.Net.MessageLog.Messages;
using System;
using System.Collections.Concurrent;
using System.Threading.Tasks;


namespace APKingdom2Crown.Archipelago
{
    public class APConnection
    {
        private static readonly ConcurrentQueue<long> PendingItems = new();
        private static readonly ConcurrentQueue<long> PendingCurrency = new();
        private static readonly ConcurrentQueue<string> PendingMessages = new();
        // How many of this session's coin and gem items have been handled. The server resends every item on each connection.
        private static int handledCurrency;
        private static int currencyCooldown;
        private static readonly ConcurrentQueue<DeathLink> PendingDeathLinks = new();

        public ArchipelagoSession Session { get; private set; }
        private DeathLinkService DeathLinkService { get; set; }
        public bool Connected => Session?.Socket?.Connected ?? false;

        public async Task<bool> Connect(string address, string slotName, string password = "")
        {
            try
            {
                if (!Connected)
                {
                    Plugin.Log.LogInfo($"[AP] Opening a session for {slotName} at {address}.");

                    PendingItems.Clear();
                    PendingCurrency.Clear();
                    handledCurrency = 0;
                    Session = ArchipelagoSessionFactory.CreateSession($"{address}");
                    Session.Socket.SocketClosed += SocketClosed;
                    Session.Socket.ErrorReceived += ErrorReceived;
                    Session.Items.ItemReceived += OnItemReceived;
                    Session.Socket.PacketReceived += OnPacktRevieved;
                    Session.MessageLog.OnMessageReceived += OnMessageReceived;

                    Plugin.Log.LogInfo($"Caugh a Session = {Session != null}");
                }
                //the Connect trigger OperationCanceledException causing a "Time out"
                LoginResult result = await Task.Run(() => Session.TryConnectAndLogin(
                    "Kingdom Two Crowns",     // game name (must match your server-side name)
                    slotName,
                    ItemsHandlingFlags.AllItems,
                    new Version("0.6.8"),
                    Array.Empty<string>(),
                    null,
                    password,
                    true
                ));

                if (result is LoginSuccessful success)
                {
                    if (!success.SlotData.ContainsKey("campaign"))
                    {
                        Plugin.Log.LogError("[AP] This game was generated with an APWorld older than 0.4.0. Use plugin 0.3.7 for it.");
                        await Session.Socket.DisconnectAsync();
                        Session = null;
                        return false;
                    }

                    Plugin.ApplySlotData(success.SlotData);
                    ConfigureDeathLink(Plugin.DeathLinkMode);
                    Plugin.Log.LogInfo($"[AP] Connected as {success.Slot} in team {success.Team}");
                    return true;
                }
                else
                {
                    var failure = (LoginFailure)result;
                    Session = null;
                    Plugin.Log.LogError($"[AP] Login failed: {string.Join(", ", failure.Errors)}");
                    return false;
                }
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError($"[AP] Connection failed: {ex}");
                return false;
            }
        }

        private void ConfigureDeathLink(int mode)
        {
            if (Session == null) return;
            try
            {
                DeathLinkService = Session.CreateDeathLinkService();
                DeathLinkService.OnDeathLinkReceived += deathLink => PendingDeathLinks.Enqueue(deathLink);
                if (mode > 0)
                {
                    DeathLinkService.EnableDeathLink();
                    Plugin.Log.LogInfo($"[AP] DeathLink enabled from YAML (mode {mode}).");
                }
                else
                {
                    DeathLinkService.DisableDeathLink();
                    Plugin.Log.LogInfo("[AP] DeathLink is disabled by the generated YAML.");
                }
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError($"[AP] Could not configure DeathLink: {ex}");
            }
        }

        public void SendDeathLink(string cause)
        {
            if (DeathLinkService == null || !Connected || Plugin.DeathLinkMode <= 0) return;
            try
            {
                string source = Plugin.ConfigSlot?.Value ?? "Kingdom Two Crowns";
                DeathLinkService.SendDeathLink(new DeathLink(source, cause));
                Plugin.Log.LogInfo("[AP] Sent DeathLink after the crown was lost.");
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError($"[AP] Could not send DeathLink: {ex.Message}");
            }
        }

        public static void SocketClosed(string reason)
        {
            Console.WriteLine("WS CLOSED");
            Console.WriteLine("Lost connection to Archipelago server. " + reason);
        }

        public static void ErrorReceived(Exception e, string message)
        {
            Console.WriteLine("WS ERRORED");
            Console.WriteLine(message);
            if (e != null) Console.WriteLine(e.ToString());
            //Disconnect();
        }

        private static async void OnPacktRevieved(ArchipelagoPacketBase packet)
        {
            Plugin.Log.LogInfo(packet.ToJObject().ToString());
        }

        private static void OnItemReceived(ReceivedItemsHelper helper)
        {
            while (helper.PeekItem() is { } item)
            {
                Plugin.Log.LogInfo($"[AP] Received item {item.ItemId}: {item.ItemGame} from {item.Player}");
                PendingItems.Enqueue(item.ItemId);
                helper.DequeueItem();
            }
        }

        /// <summary>Runs on the network thread, so the text waits here for ShowPendingMessages.</summary>
        private static void OnMessageReceived(LogMessage message)
        {
            if (message is TutorialLogMessage or TagsChangedLogMessage) return;
            if (message is ItemSendLogMessage { IsRelatedToActivePlayer: false }) return;
            PendingMessages.Enqueue(message.ToString());
        }

        public static void ShowPendingMessages()
        {
            if (PluginUI.Logger == null) return;
            while (PendingMessages.TryDequeue(out string message))
                PluginUI.Logger.AddLog(message);
        }

        public static void ProcessPendingItems()
        {
            if (!Plugin.APconnected) return;

            while (PendingItems.TryDequeue(out long itemId))
            {
                // Unlocks are not saved, so they are applied again. Coins and gems must only be given once.
                if (!Plugin.IsCurrencyItem(itemId))
                    Plugin.ApplyUnlockItem(itemId);
                else if (++handledCurrency > APCheckTracker.DeliveredCurrencyCount)
                    PendingCurrency.Enqueue(itemId);
            }

            if (PendingCurrency.IsEmpty || currencyCooldown-- > 0) return;
            currencyCooldown = 30;
            try
            {
                if (!PendingCurrency.TryPeek(out long currencyId) || !Plugin.GiveCurrencyItem(currencyId)) return;
                PendingCurrency.TryDequeue(out _);
                APCheckTracker.SaveDeliveredCurrencyCount(APCheckTracker.DeliveredCurrencyCount + 1);
            }
            catch (Exception ex)
            {
                currencyCooldown = 600;
                Plugin.Log.LogError($"[AP] Could not give coins or gems yet: {ex}");
            }
        }

        public static void ProcessPendingDeathLinks()
        {
            if (PendingDeathLinks.IsEmpty || Plugin.AP?.Connected != true) return;
            try
            {
                if (!PendingDeathLinks.TryPeek(out var deathLink) || !Plugin.ApplyIncomingDeathLink(deathLink)) return;
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError($"[AP] Failed to apply incoming DeathLink: {ex}");
            }
            // Deaths that piled up while the game was paused or loading count as one.
            PendingDeathLinks.Clear();
        }

        public void CompleteLocation(long locationId)
        {
            if (!Connected) return;
            if (!APCheckTracker.TryBeginLocationCheck(locationId))
            {
                Plugin.Log.LogInfo($"[AP] Skipped duplicate location check {locationId}; it is already saved locally or checked on the server.");
                return;
            }

            try
            {
                Session.Locations.CompleteLocationChecks(locationId);
                APCheckTracker.ConfirmLocationCheckSent(locationId);
                Plugin.Log.LogInfo($"[AP] Completed location {locationId} and saved it locally.");
            }
            catch (Exception ex)
            {
                APCheckTracker.CancelLocationCheckSend(locationId);
                Plugin.Log.LogError($"[AP] Could not complete location {locationId}: {ex.Message}");
            }
        }
    }
}
