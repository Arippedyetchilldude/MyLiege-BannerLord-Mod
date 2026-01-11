using System;
using TaleWorlds.Engine.GauntletUI;
using TaleWorlds.ScreenSystem;
using TaleWorlds.InputSystem;
using TaleWorlds.Library;
using MyLiege.ViewModels;

namespace MyLiege.UI
{
    /// <summary>
    /// Manages the chat screen overlay for the MyLiege AI companion.
    /// </summary>
    public static class ChatScreenManager
    {
        private static GauntletLayer? _gauntletLayer;
        private static GauntletMovieIdentifier? _movie;
        private static ChatViewModel? _viewModel;
        private static bool _isOpen = false;

        /// <summary>
        /// Toggle the chat screen on/off.
        /// </summary>
        public static void ToggleChatScreen()
        {
            if (_isOpen)
            {
                CloseChatScreen();
            }
            else
            {
                OpenChatScreen();
            }
        }

        /// <summary>
        /// Open the chat screen.
        /// </summary>
        public static void OpenChatScreen()
        {
            if (_isOpen) return;

            try
            {
                var screenManager = ScreenManager.TopScreen;
                if (screenManager == null) return;

                // Create the ViewModel
                _viewModel = new ChatViewModel();

                // Create a new Gauntlet layer (higher number = on top)
                _gauntletLayer = new GauntletLayer("MyLiegeLayer", 1000);

                // Load the movie (UI prefab)
                _movie = _gauntletLayer.LoadMovie("MyLiegeChat", _viewModel);

                // Add input handling - capture mouse clicks for this layer
                _gauntletLayer.InputRestrictions.SetInputRestrictions(true, InputUsageMask.Mouse);
                _gauntletLayer.IsFocusLayer = true;
                ScreenManager.TrySetFocus(_gauntletLayer);

                // Add the layer to the current screen
                screenManager.AddLayer(_gauntletLayer);

                _isOpen = true;
            }
            catch (Exception ex)
            {
                InformationManager.DisplayMessage(new InformationMessage($"MyLiege: Error opening chat - {ex.Message}", Colors.Red));
            }
        }

        /// <summary>
        /// Close the chat screen.
        /// </summary>
        public static void CloseChatScreen()
        {
            if (!_isOpen) return;

            try
            {
                var screenManager = ScreenManager.TopScreen;
                if (screenManager == null) return;

                if (_gauntletLayer != null)
                {
                    _gauntletLayer.InputRestrictions.ResetInputRestrictions();
                    screenManager.RemoveLayer(_gauntletLayer);

                    if (_movie != null)
                    {
                        _gauntletLayer.ReleaseMovie(_movie);
                        _movie = null;
                    }

                    _gauntletLayer = null;
                }

                _viewModel = null;
                _isOpen = false;
            }
            catch (Exception ex)
            {
                InformationManager.DisplayMessage(new InformationMessage($"MyLiege: Error closing chat - {ex.Message}", Colors.Red));
            }
        }

        /// <summary>
        /// Check if the chat screen is currently open.
        /// </summary>
        public static bool IsOpen => _isOpen;
    }
}
