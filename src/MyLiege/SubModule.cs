using System;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;
using TaleWorlds.CampaignSystem;
using TaleWorlds.InputSystem;
using TaleWorlds.ScreenSystem;
using MyLiege.Behaviors;
using MyLiege.UI;

namespace MyLiege
{
    /// <summary>
    /// Main entry point for the MyLiege mod.
    /// This mod provides an AI companion that can answer questions about game data.
    /// </summary>
    public class SubModule : MBSubModuleBase
    {
        private static readonly string ModName = "MyLiege";
        private static readonly string ModVersion = "0.1.0";

        /// <summary>
        /// Called when the module is first loaded.
        /// </summary>
        protected override void OnSubModuleLoad()
        {
            base.OnSubModuleLoad();
            InformationManager.DisplayMessage(new InformationMessage($"{ModName} v{ModVersion} loaded!", Colors.Green));
        }

        /// <summary>
        /// Called when the module is unloaded.
        /// </summary>
        protected override void OnSubModuleUnloaded()
        {
            base.OnSubModuleUnloaded();
        }

        /// <summary>
        /// Called before the initial module screen is set as root.
        /// </summary>
        protected override void OnBeforeInitialModuleScreenSetAsRoot()
        {
            base.OnBeforeInitialModuleScreenSetAsRoot();
        }

        /// <summary>
        /// Called when a game is started (campaign, custom battle, etc.)
        /// </summary>
        protected override void OnGameStart(Game game, IGameStarter gameStarter)
        {
            base.OnGameStart(game, gameStarter);

            if (game.GameType is Campaign)
            {
                CampaignGameStarter campaignStarter = (CampaignGameStarter)gameStarter;

                // Register our campaign behavior for handling game data queries
                campaignStarter.AddBehavior(new MyLiegeCampaignBehavior());

                InformationManager.DisplayMessage(new InformationMessage($"{ModName}: AI Companion ready! Press F9 to open chat.", Colors.Cyan));
            }
        }

        /// <summary>
        /// Called every application tick. Use sparingly for performance.
        /// </summary>
        protected override void OnApplicationTick(float dt)
        {
            base.OnApplicationTick(dt);

            // Check for hotkey to open chat window (F9 key)
            if (Campaign.Current != null && Input.IsKeyPressed(InputKey.F9))
            {
                ChatScreenManager.ToggleChatScreen();
            }
        }
    }
}
