using System;
using TaleWorlds.CampaignSystem;

namespace MyLiege.Behaviors
{
    /// <summary>
    /// Campaign behavior that hooks into game events for the MyLiege mod.
    /// This enables us to track game state and respond to game events.
    /// </summary>
    public class MyLiegeCampaignBehavior : CampaignBehaviorBase
    {
        /// <summary>
        /// Register for campaign events we want to track.
        /// </summary>
        public override void RegisterEvents()
        {
            // Register for events that we might want to track
            // This can be expanded to track more game state changes
            CampaignEvents.OnSessionLaunchedEvent.AddNonSerializedListener(this, OnSessionLaunched);
        }

        /// <summary>
        /// Called when the campaign session is launched.
        /// </summary>
        private void OnSessionLaunched(CampaignGameStarter campaignGameStarter)
        {
            // Initialize any session-specific data here
        }

        /// <summary>
        /// Sync data for save/load operations.
        /// </summary>
        public override void SyncData(IDataStore dataStore)
        {
            // If we need to persist any mod data between saves, we do it here
            // For now, we don't need to save anything
        }
    }
}
