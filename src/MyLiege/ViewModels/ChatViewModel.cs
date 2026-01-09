using System;
using System.Collections.Generic;
using TaleWorlds.Library;
using TaleWorlds.Core.ViewModelCollection.Information;
using MyLiege.Services;
using MyLiege.UI;

namespace MyLiege.ViewModels
{
    /// <summary>
    /// ViewModel for the MyLiege chat interface.
    /// Handles user input and displays AI responses.
    /// </summary>
    public class ChatViewModel : ViewModel
    {
        private string _inputText = "";
        private string _chatHistory = "Welcome to MyLiege! Ask me anything about your game.\n\nExamples:\n- Who is in the Vlandia kingdom?\n- How do I get a Vlandian Sharpshooter?\n- What is my clan's influence?\n\n";
        private bool _isProcessing = false;
        private readonly GameDataService _gameDataService;
        private readonly AIQueryService _aiQueryService;

        public ChatViewModel()
        {
            _gameDataService = new GameDataService();
            _aiQueryService = new AIQueryService(_gameDataService);
        }

        /// <summary>
        /// The user's input text.
        /// </summary>
        [DataSourceProperty]
        public string InputText
        {
            get => _inputText;
            set
            {
                if (_inputText != value)
                {
                    _inputText = value;
                    OnPropertyChangedWithValue(value, nameof(InputText));
                }
            }
        }

        /// <summary>
        /// The chat history display.
        /// </summary>
        [DataSourceProperty]
        public string ChatHistory
        {
            get => _chatHistory;
            set
            {
                if (_chatHistory != value)
                {
                    _chatHistory = value;
                    OnPropertyChangedWithValue(value, nameof(ChatHistory));
                }
            }
        }

        /// <summary>
        /// Whether the AI is currently processing a query.
        /// </summary>
        [DataSourceProperty]
        public bool IsProcessing
        {
            get => _isProcessing;
            set
            {
                if (_isProcessing != value)
                {
                    _isProcessing = value;
                    OnPropertyChangedWithValue(value, nameof(IsProcessing));
                }
            }
        }

        /// <summary>
        /// Hint text for the input field.
        /// </summary>
        [DataSourceProperty]
        public string InputHint => IsProcessing ? "Processing..." : "Type your question here...";

        /// <summary>
        /// Title for the chat window.
        /// </summary>
        [DataSourceProperty]
        public string Title => "MyLiege - AI Companion";

        /// <summary>
        /// Called when the user submits a question.
        /// </summary>
        public void ExecuteSubmitQuery()
        {
            if (string.IsNullOrWhiteSpace(InputText) || IsProcessing)
                return;

            string question = InputText.Trim();
            InputText = "";

            // Add the question to chat history
            ChatHistory += $"\nYou: {question}\n";

            // Process the query
            ProcessQuery(question);
        }

        /// <summary>
        /// Process the user's query and get a response.
        /// </summary>
        private void ProcessQuery(string question)
        {
            IsProcessing = true;

            try
            {
                // Get the AI response
                string response = _aiQueryService.ProcessQuery(question);
                ChatHistory += $"\nMyLiege: {response}\n";
            }
            catch (Exception ex)
            {
                ChatHistory += $"\nMyLiege: Sorry, I encountered an error: {ex.Message}\n";
            }
            finally
            {
                IsProcessing = false;
            }
        }

        /// <summary>
        /// Called when the user clicks the close button.
        /// </summary>
        public void ExecuteClose()
        {
            ChatScreenManager.CloseChatScreen();
        }

        /// <summary>
        /// Clear the chat history.
        /// </summary>
        public void ExecuteClearHistory()
        {
            ChatHistory = "Chat cleared. Ask me anything!\n";
        }
    }
}
