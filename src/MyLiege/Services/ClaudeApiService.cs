using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace MyLiege.Services
{
    /// <summary>
    /// Service for communicating with Claude API to provide intelligent query understanding.
    /// </summary>
    public class ClaudeApiService
    {
        private static readonly HttpClient _httpClient = new HttpClient() { Timeout = TimeSpan.FromSeconds(25) };
        private readonly string? _apiKey;
        private readonly GameDataService _gameDataService;
        private const string API_URL = "https://api.anthropic.com/v1/messages";

        public bool IsAvailable => !string.IsNullOrEmpty(_apiKey);

        public ClaudeApiService(GameDataService gameDataService)
        {
            _gameDataService = gameDataService;
            _apiKey = LoadApiKey();
        }

        private string? LoadApiKey()
        {
            // Try config file first (in mod folder)
            try
            {
                // Check multiple possible locations for the config file
                string[] possiblePaths = new[]
                {
                    Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", "apikey.txt"),
                    Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "apikey.txt"),
                    @"C:\Program Files (x86)\Steam\steamapps\common\Mount & Blade II Bannerlord\Modules\MyLiege\apikey.txt"
                };

                foreach (var path in possiblePaths)
                {
                    if (File.Exists(path))
                    {
                        string key = File.ReadAllText(path).Trim();
                        if (!string.IsNullOrEmpty(key))
                            return key;
                    }
                }
            }
            catch
            {
                // Ignore file errors, try environment variable
            }

            // Fall back to environment variable
            return Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY")
                ?? Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY", EnvironmentVariableTarget.User)
                ?? Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY", EnvironmentVariableTarget.Machine);
        }

        /// <summary>
        /// Process a query using Claude AI for intelligent understanding.
        /// </summary>
        public string ProcessQueryWithAI(string userQuery)
        {
            if (!IsAvailable)
                return null!;

            try
            {
                // Run on background thread with timeout to avoid freezing game
                var task = Task.Run(() => ProcessQueryAsync(userQuery));

                // Wait max 30 seconds
                if (task.Wait(TimeSpan.FromSeconds(30)))
                {
                    return task.Result;
                }
                else
                {
                    return "AI Error: Request timed out (30s)";
                }
            }
            catch (AggregateException ae)
            {
                var innerMsg = ae.InnerException?.Message ?? ae.Message;
                return $"AI Error: {innerMsg}";
            }
            catch (Exception ex)
            {
                return $"AI Error: {ex.Message}";
            }
        }

        private async Task<string> ProcessQueryAsync(string userQuery)
        {
            // Build the system prompt with available tools
            string systemPrompt = BuildSystemPrompt();

            // First, ask Claude what data it needs
            var requestBody = new
            {
                model = "claude-sonnet-4-20250514",
                max_tokens = 1024,
                system = systemPrompt,
                messages = new[]
                {
                    new { role = "user", content = userQuery }
                },
                tools = GetToolDefinitions()
            };

            var json = JsonConvert.SerializeObject(requestBody);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            _httpClient.DefaultRequestHeaders.Clear();
            _httpClient.DefaultRequestHeaders.Add("x-api-key", _apiKey);
            _httpClient.DefaultRequestHeaders.Add("anthropic-version", "2023-06-01");

            var response = await _httpClient.PostAsync(API_URL, content);
            var responseText = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                // Include the actual error message from API
                return $"API Error ({response.StatusCode}): {responseText}";
            }

            var result = JObject.Parse(responseText);
            return ProcessApiResponse(result, userQuery);
        }

        private string ProcessApiResponse(JObject response, string originalQuery)
        {
            var stopReason = response["stop_reason"]?.ToString();
            var contentArray = response["content"] as JArray;

            if (contentArray == null || contentArray.Count == 0)
                return "I couldn't process that question.";

            // Check if Claude wants to use tools
            if (stopReason == "tool_use")
            {
                return HandleToolUse(contentArray, originalQuery);
            }

            // Otherwise, return the text response
            foreach (var block in contentArray)
            {
                if (block["type"]?.ToString() == "text")
                {
                    return block["text"]?.ToString() ?? "No response";
                }
            }

            return "I couldn't understand the response.";
        }

        private string HandleToolUse(JArray contentArray, string originalQuery)
        {
            var toolResults = new List<object>();
            string? textResponse = null;

            foreach (var block in contentArray)
            {
                var blockType = block["type"]?.ToString();

                if (blockType == "text")
                {
                    textResponse = block["text"]?.ToString();
                }
                else if (blockType == "tool_use")
                {
                    var toolName = block["name"]?.ToString();
                    var toolId = block["id"]?.ToString();
                    var toolInput = block["input"] as JObject;

                    string toolResult = ExecuteTool(toolName, toolInput);
                    toolResults.Add(new
                    {
                        type = "tool_result",
                        tool_use_id = toolId,
                        content = toolResult
                    });
                }
            }

            // If we have tool results, send them back to Claude for final response
            if (toolResults.Count > 0)
            {
                return GetFinalResponse(originalQuery, contentArray, toolResults);
            }

            return textResponse ?? "I couldn't process that.";
        }

        private string GetFinalResponse(string originalQuery, JArray assistantContent, List<object> toolResults)
        {
            try
            {
                var task = GetFinalResponseAsync(originalQuery, assistantContent, toolResults);
                task.Wait();
                return task.Result;
            }
            catch (Exception ex)
            {
                return $"Error getting response: {ex.Message}";
            }
        }

        private async Task<string> GetFinalResponseAsync(string originalQuery, JArray assistantContent, List<object> toolResults)
        {
            string systemPrompt = BuildSystemPrompt();

            // Convert assistant content to proper format
            var assistantContentList = new List<object>();
            foreach (var block in assistantContent)
            {
                var blockType = block["type"]?.ToString();
                if (blockType == "text")
                {
                    assistantContentList.Add(new { type = "text", text = block["text"]?.ToString() });
                }
                else if (blockType == "tool_use")
                {
                    assistantContentList.Add(new
                    {
                        type = "tool_use",
                        id = block["id"]?.ToString(),
                        name = block["name"]?.ToString(),
                        input = block["input"]
                    });
                }
            }

            var requestBody = new
            {
                model = "claude-sonnet-4-20250514",
                max_tokens = 1024,
                system = systemPrompt,
                messages = new object[]
                {
                    new { role = "user", content = originalQuery },
                    new { role = "assistant", content = assistantContentList },
                    new { role = "user", content = toolResults }
                }
            };

            var json = JsonConvert.SerializeObject(requestBody);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            _httpClient.DefaultRequestHeaders.Clear();
            _httpClient.DefaultRequestHeaders.Add("x-api-key", _apiKey);
            _httpClient.DefaultRequestHeaders.Add("anthropic-version", "2023-06-01");

            var response = await _httpClient.PostAsync(API_URL, content);
            var responseText = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                return $"API Error: {response.StatusCode}";
            }

            var result = JObject.Parse(responseText);
            var resultContent = result["content"] as JArray;

            if (resultContent != null)
            {
                foreach (var block in resultContent)
                {
                    if (block["type"]?.ToString() == "text")
                    {
                        return block["text"]?.ToString() ?? "No response";
                    }
                }
            }

            return "I couldn't formulate a response.";
        }

        private string ExecuteTool(string? toolName, JObject? input)
        {
            if (string.IsNullOrEmpty(toolName))
                return "Unknown tool";

            try
            {
                switch (toolName)
                {
                    case "get_player_info":
                        var player = _gameDataService.GetPlayerInfo();
                        return JsonConvert.SerializeObject(player);

                    case "get_all_clans":
                        var clans = _gameDataService.GetAllClans();
                        return JsonConvert.SerializeObject(clans);

                    case "find_clan":
                        var clanName = input?["clan_name"]?.ToString();
                        var clan = _gameDataService.FindClan(clanName ?? "");
                        return clan != null ? JsonConvert.SerializeObject(clan) : "Clan not found";

                    case "get_clan_members":
                        var clanForMembers = input?["clan_name"]?.ToString();
                        var members = _gameDataService.GetClanMembers(clanForMembers ?? "");
                        return JsonConvert.SerializeObject(members);

                    case "get_all_kingdoms":
                        var kingdoms = _gameDataService.GetAllKingdoms();
                        return JsonConvert.SerializeObject(kingdoms);

                    case "find_kingdom":
                        var kingdomName = input?["kingdom_name"]?.ToString();
                        var kingdom = _gameDataService.FindKingdom(kingdomName ?? "");
                        return kingdom != null ? JsonConvert.SerializeObject(kingdom) : "Kingdom not found";

                    case "find_hero":
                        var heroName = input?["hero_name"]?.ToString();
                        var hero = _gameDataService.FindHero(heroName ?? "");
                        return hero != null ? JsonConvert.SerializeObject(hero) : "Hero not found";

                    case "get_settlements":
                        var settlementType = input?["type"]?.ToString();
                        var settlements = _gameDataService.GetSettlements(settlementType);
                        return JsonConvert.SerializeObject(settlements);

                    case "find_settlement":
                        var settlementName = input?["settlement_name"]?.ToString();
                        var settlement = _gameDataService.FindSettlement(settlementName ?? "");
                        return settlement != null ? JsonConvert.SerializeObject(settlement) : "Settlement not found";

                    case "get_troop_upgrade_path":
                        var troopName = input?["troop_name"]?.ToString();
                        var troop = _gameDataService.GetTroopUpgradePath(troopName ?? "");
                        return troop != null ? JsonConvert.SerializeObject(troop) : "Troop not found";

                    case "get_upgrade_path_to":
                        var targetTroop = input?["target_troop_name"]?.ToString();
                        var path = _gameDataService.GetUpgradePathTo(targetTroop ?? "");
                        return path;

                    case "get_player_party_info":
                        var party = _gameDataService.GetPlayerPartyInfo();
                        return JsonConvert.SerializeObject(party);

                    case "get_keybindings":
                        return GetKeybindingsInfo();

                    case "get_game_mechanics_help":
                        var topic = input?["topic"]?.ToString();
                        return GetGameMechanicsHelp(topic ?? "");

                    default:
                        return $"Unknown tool: {toolName}";
                }
            }
            catch (Exception ex)
            {
                return $"Error executing {toolName}: {ex.Message}";
            }
        }

        private string GetKeybindingsInfo()
        {
            // Common Bannerlord keybindings
            return JsonConvert.SerializeObject(new
            {
                movement = new { forward = "W", back = "S", left = "A", right = "D" },
                combat = new { attack = "Left Mouse", block = "Right Mouse", kick = "E" },
                camera = new { freelook = "Alt", zoom = "Mouse Wheel" },
                interaction = new { talk = "F", pick_up = "F", mount_dismount = "F" },
                party = new { inventory = "I", party = "P", character = "C", clan = "L", kingdom = "K", quests = "J", encyclopedia = "N" },
                map = new { open_map = "M", pause = "Space (on map)" },
                battle = new {
                    command_menu = "F1-F7",
                    charge = "F1 then F3",
                    follow = "F1 then F2",
                    hold = "F1 then F1",
                    delegate_control = "F6",
                    retreat = "Tab (hold)"
                },
                towns = new {
                    highlight_interactables = "Alt",
                    walk_run_toggle = "Caps Lock",
                    enter_exit = "Tab or click door"
                },
                misc = new {
                    quicksave = "F5",
                    quickload = "F9",
                    screenshot = "Print Screen",
                    toggle_hud = "Backspace"
                }
            });
        }

        private string GetGameMechanicsHelp(string topic)
        {
            // Basic game mechanics help
            var mechanics = new Dictionary<string, string>
            {
                ["trading"] = "Buy low in villages (production), sell high in towns (demand). Check prices in trade screen. Goods like grain, fish are cheap in producing villages.",
                ["recruiting"] = "Visit villages to recruit troops. Higher relation = more/better recruits. Troops upgrade with experience from battles.",
                ["influence"] = "Earned from battles, completing quests, and owning fiefs. Spent on kingdom decisions, calling armies, and proposing policies.",
                ["renown"] = "Earned from winning battles, tournaments, and completing quests. Higher renown = higher clan tier = more party size and privileges.",
                ["smithing"] = "Smelt weapons for materials, craft new weapons. Level up by crafting. Refine materials at higher levels.",
                ["companions"] = "Found in taverns. Can lead parties, govern fiefs, or fight alongside you. Each has unique skills.",
                ["marriage"] = "Talk to nobles, build relation, then propose. Spouse can lead parties and govern.",
                ["fiefs"] = "Awarded by ruler or captured in war. Generate income and provide recruits. Keep prosperity high."
            };

            if (mechanics.ContainsKey(topic.ToLower()))
                return mechanics[topic.ToLower()];

            return JsonConvert.SerializeObject(mechanics.Keys);
        }

        private string BuildSystemPrompt()
        {
            return @"You are MyLiege, an AI companion for Mount & Blade II: Bannerlord. You help players by answering questions about their game.

You have access to tools that can retrieve real-time data from the player's current game. Use these tools when the player asks about:
- Their character stats, gold, influence, troops
- Clans, kingdoms, and their members
- Heroes and characters in the game
- Settlements (towns, castles, villages)
- Troop types and upgrade paths
- Party composition and status

You also have tools for:
- Keybindings and controls
- Game mechanics explanations

IMPORTANT GUIDELINES:
- Keep responses SHORT and concise (2-4 lines max)
- Use the tools to get real data when relevant
- For gameplay questions (controls, how-to), use get_keybindings or get_game_mechanics_help
- Be helpful and friendly
- If you don't know something, say so briefly";
        }

        private object[] GetToolDefinitions()
        {
            return new object[]
            {
                new {
                    name = "get_player_info",
                    description = "Get the player's current stats including name, clan, gold, influence, level, troops, and fiefs",
                    input_schema = new { type = "object", properties = new { }, required = new string[] { } }
                },
                new {
                    name = "get_all_clans",
                    description = "Get a list of all clans in the game",
                    input_schema = new { type = "object", properties = new { }, required = new string[] { } }
                },
                new {
                    name = "find_clan",
                    description = "Find information about a specific clan by name",
                    input_schema = new {
                        type = "object",
                        properties = new { clan_name = new { type = "string", description = "The name of the clan to find" } },
                        required = new[] { "clan_name" }
                    }
                },
                new {
                    name = "get_clan_members",
                    description = "Get the members of a specific clan",
                    input_schema = new {
                        type = "object",
                        properties = new { clan_name = new { type = "string", description = "The name of the clan" } },
                        required = new[] { "clan_name" }
                    }
                },
                new {
                    name = "get_all_kingdoms",
                    description = "Get a list of all kingdoms in the game",
                    input_schema = new { type = "object", properties = new { }, required = new string[] { } }
                },
                new {
                    name = "find_kingdom",
                    description = "Find information about a specific kingdom",
                    input_schema = new {
                        type = "object",
                        properties = new { kingdom_name = new { type = "string", description = "The name of the kingdom" } },
                        required = new[] { "kingdom_name" }
                    }
                },
                new {
                    name = "find_hero",
                    description = "Find information about a specific character/hero",
                    input_schema = new {
                        type = "object",
                        properties = new { hero_name = new { type = "string", description = "The name of the hero" } },
                        required = new[] { "hero_name" }
                    }
                },
                new {
                    name = "get_settlements",
                    description = "Get a list of settlements, optionally filtered by type (town, castle, village)",
                    input_schema = new {
                        type = "object",
                        properties = new { type = new { type = "string", description = "Optional: 'town', 'castle', or 'village'" } },
                        required = new string[] { }
                    }
                },
                new {
                    name = "find_settlement",
                    description = "Find information about a specific settlement",
                    input_schema = new {
                        type = "object",
                        properties = new { settlement_name = new { type = "string", description = "The name of the settlement" } },
                        required = new[] { "settlement_name" }
                    }
                },
                new {
                    name = "get_troop_upgrade_path",
                    description = "Get upgrade information for a specific troop type",
                    input_schema = new {
                        type = "object",
                        properties = new { troop_name = new { type = "string", description = "The name of the troop" } },
                        required = new[] { "troop_name" }
                    }
                },
                new {
                    name = "get_upgrade_path_to",
                    description = "Get the full upgrade path to reach a specific troop type from recruits",
                    input_schema = new {
                        type = "object",
                        properties = new { target_troop_name = new { type = "string", description = "The target troop to get" } },
                        required = new[] { "target_troop_name" }
                    }
                },
                new {
                    name = "get_player_party_info",
                    description = "Get information about the player's party including troops, morale, food, and speed",
                    input_schema = new { type = "object", properties = new { }, required = new string[] { } }
                },
                new {
                    name = "get_keybindings",
                    description = "Get information about game controls and keybindings. Use this for questions about how to do things, controls, buttons, keys.",
                    input_schema = new { type = "object", properties = new { }, required = new string[] { } }
                },
                new {
                    name = "get_game_mechanics_help",
                    description = "Get help about game mechanics like trading, recruiting, influence, renown, smithing, companions, marriage, fiefs",
                    input_schema = new {
                        type = "object",
                        properties = new { topic = new { type = "string", description = "The game mechanic topic" } },
                        required = new[] { "topic" }
                    }
                }
            };
        }
    }
}
