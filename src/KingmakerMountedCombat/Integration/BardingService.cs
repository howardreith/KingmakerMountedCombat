using System;
using System.Collections.Generic;
using Kingmaker.Blueprints;
using Kingmaker.Items;
using Kingmaker.Localization;
using Kingmaker.PubSubSystem;
using KingmakerMountedCombat.Logging;
using UnityEngine;

namespace KingmakerMountedCombat.Integration
{
    // Registers the suits as soon as the native library and its texts exist, and again after either is replaced. They are always registered,
    // offered or not: a save that names a suit has to load. Nothing here puts a suit where a player could get it.
    // Unity Mod Manager asks a mod that is switched off for no update any more. What has to hold then as well hangs on the game's own events: a campaign that is loaded, a suit that is sold.
    internal sealed class BardingService : IDisposable, IResourcePreloadHandler, IItemsCollectionHandler
    {
        private const float RetrySeconds = 30;
        private readonly IModLogger logger;
        private readonly BardingInventoryPanel panel;
        private readonly BardingCustody custody;
        private readonly BardingMerchants merchants;
        private readonly BardingSites sites;
        private IDictionary<string, BlueprintScriptableObject> library;
        private LocalizationPack pack;
        private string reported;
        private float nextTry, nextLook;

        internal BardingService(IModLogger logger)
        {
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
            panel = new BardingInventoryPanel(logger);
            custody = new BardingCustody(logger);
            merchants = new BardingMerchants(logger);
            sites = new BardingSites(logger);
            events = EventBus.Subscribe(this);
        }

        private readonly IDisposable events;
        private bool on = true;

        internal void Watch(bool servicesEnabled)
        {
            // The merchants follow at once: there may be no next update.
            if (servicesEnabled != on) { on = servicesEnabled; nextLook = 0f; Offer(); }
            panel.Watch(servicesEnabled);
        }

        private void Offer()
        {
            if (BardingOffer.Open && Graph != null && ReferenceEquals(ResourcesLibrary.LibraryObject?.BlueprintsByAssetId, library)) { merchants.Publish(Graph, library, on); sites.Publish(Graph, library, on); }
        }

        // Before anything of an area is made: the campaign may be another one, and its merchants open their tables later than this.
        public void OnPreloadResources() => Offer();

        public void HandleItemsAdded(ItemsCollection collection, ItemEntity item, int count) => BardingMerchants.Keep(item);
        public void HandleItemsRemoved(ItemsCollection collection, ItemEntity item, int count) { }

        public void Dispose()
        {
            events?.Dispose();
            merchants.Withdraw();
            sites.Dispose();
            custody.Dispose();
            panel.Dispose();
        }

        internal BardingGraph Graph { get; private set; }

        internal void Update()
        {
            var active = ResourcesLibrary.LibraryObject?.BlueprintsByAssetId;
            var texts = LocalizationManager.CurrentPack;
            if (active == null || active.Count == 0 || texts?.Strings == null) return;
            if (Graph != null && !(ReferenceEquals(active, library) && Registered(active))) Graph = null;
            if (Graph == null && !TryRegister(active)) return;
            if (ReferenceEquals(texts, pack)) return;
            foreach (var entry in BardingBlueprints.EnglishText) if (!texts.Strings.ContainsKey(entry.Key)) texts.Strings.Add(entry.Key, entry.Value);
            pack = texts;
        }

        // One identity stands for all in the check of every frame, because a library is replaced or rebuilt whole; all of them are looked up once a second.
        private bool Registered(IDictionary<string, BlueprintScriptableObject> active)
        {
            if (Time.unscaledTime >= nextLook)
            {
                nextLook = Time.unscaledTime + 1;
                if (!BardingBlueprints.Holds(Graph, active)) return false;
                if (BardingOffer.Open) { merchants.Publish(Graph, active, on); if (on) merchants.Deliver(Graph, active); sites.Publish(Graph, active, on); }
                return true;
            }
            foreach (var item in Graph.Items.Values) return active.TryGetValue(item.AssetGuid, out var held) && ReferenceEquals(held, item);
            return false;
        }

        // A picture that cannot be read costs nobody a suit: it keeps the picture of its kind.
        private UnityEngine.Sprite Picture(string resource, ICollection<UnityEngine.Object> created)
        {
            try { return HorseCompanionBlueprintService.CreateEmbeddedSprite(resource, "KMC_" + resource, created); }
            catch (Exception exception)
            {
                logger.Warning("A suit keeps the picture of its kind: " + exception.GetBaseException().Message);
                return null;
            }
        }

        private bool TryRegister(IDictionary<string, BlueprintScriptableObject> active)
        {
            if (ReferenceEquals(active, library) && Time.unscaledTime < nextTry) return false;
            library = active;
            nextTry = Time.unscaledTime + RetrySeconds;
            var created = new List<UnityEngine.Object>();
            try
            {
                Graph = BardingBlueprints.Register(active, ResourcesLibrary.LibraryObject.GetAllBlueprints(), new CavalierBlueprintHost((type, name) =>
                {
                    var value = ScriptableObject.CreateInstance(type);
                    created.Add(value);
                    value.name = name;
                    value.hideFlags = HideFlags.HideAndDontSave;
                    return value;
                }, value => value == null ? "<destroyed>" : value.name, CavalierClassService.NewText) { OwnPicture = resource => Picture(resource, created) });
            }
            catch (Exception exception)
            {
                foreach (var value in created) UnityEngine.Object.Destroy(value);
                var message = "Barding is not available; Mounted Combat continues without it: " + exception.GetBaseException().Message + ".";
                if (message != reported) logger.Error(message);
                reported = message;
                return false;
            }
            reported = null;
            if (BardingOffer.Open) { merchants.Publish(Graph, active, on); sites.Publish(Graph, active, on); }
            logger.Info("Registered " + Graph.Items.Count + " suits of barding. " + (BardingOffer.Open ? merchants.Rows + " rows at the merchants, " + sites.Rows + " finds." : "Not offered in ordinary play."));
            return true;
        }
    }
}
