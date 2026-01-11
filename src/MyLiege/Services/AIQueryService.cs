using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace MyLiege.Services
{
    /// <summary>
    /// Service for processing natural language queries about game data.
    /// Uses Claude AI for intelligent understanding when available,
    /// falls back to pattern matching otherwise.
    /// </summary>
    public class AIQueryService
    {
        private readonly GameDataService _gameDataService;
        private readonly ClaudeApiService _claudeApiService;

        public AIQueryService(GameDataService gameDataService)
        {
            _gameDataService = gameDataService;
            _claudeApiService = new ClaudeApiService(gameDataService);
        }

        /// <summary>
        /// Process a natural language query and return a response.
        /// </summary>
        public string ProcessQuery(string query)
        {
            if (string.IsNullOrWhiteSpace(query))
                return "Please ask me a question about your game!";

            // Try using Claude AI if available
            if (_claudeApiService.IsAvailable)
            {
                try
                {
                    var aiResponse = _claudeApiService.ProcessQueryWithAI(query);
                    if (!string.IsNullOrEmpty(aiResponse))
                    {
                        // Show errors so we can debug
                        if (aiResponse.StartsWith("AI Error") || aiResponse.StartsWith("API Error"))
                        {
                            return "[brain error] " + aiResponse;
                        }
                        return aiResponse;
                    }
                    // Empty response - fall through
                    return "[brain empty] No response from AI";
                }
                catch (Exception ex)
                {
                    return "[brain error] " + ex.Message;
                }
            }

            // No API key set - show message
            string normalizedQuery = query.ToLowerInvariant().Trim();

            // Fallback to pattern matching - prefix with "no brain" so user knows AI isn't active
            const string NO_BRAIN = "[no API key] ";

            try
            {
                // Troop queries - check FIRST because "how do i get" contains "i" which would match player query
                if (IsTroopQuery(normalizedQuery))
                    return NO_BRAIN + HandleTroopQuery(normalizedQuery, query);

                // Player/Self queries
                if (IsPlayerQuery(normalizedQuery))
                    return NO_BRAIN + HandlePlayerQuery(normalizedQuery);

                // Clan queries
                if (IsClanQuery(normalizedQuery))
                    return NO_BRAIN + HandleClanQuery(normalizedQuery, query);

                // Kingdom queries
                if (IsKingdomQuery(normalizedQuery))
                    return NO_BRAIN + HandleKingdomQuery(normalizedQuery, query);

                // Hero/Character queries
                if (IsHeroQuery(normalizedQuery))
                    return NO_BRAIN + HandleHeroQuery(normalizedQuery, query);

                // Settlement queries
                if (IsSettlementQuery(normalizedQuery))
                    return NO_BRAIN + HandleSettlementQuery(normalizedQuery, query);

                // Party queries
                if (IsPartyQuery(normalizedQuery))
                    return NO_BRAIN + HandlePartyQuery(normalizedQuery);

                // Default response
                return NO_BRAIN + "I'm not sure what you're asking about. Try asking about:\n" +
                       "- Your character (e.g., 'What is my gold?')\n" +
                       "- Clans (e.g., 'Who is in the Vlandia clan?')\n" +
                       "- Kingdoms (e.g., 'What kingdoms exist?')\n" +
                       "- Troops (e.g., 'How do I get a Vlandian Sharpshooter?')\n" +
                       "- Settlements (e.g., 'Tell me about Pravend')";
            }
            catch (Exception ex)
            {
                return NO_BRAIN + $"Sorry, I encountered an error while looking that up: {ex.Message}";
            }
        }

        #region Query Type Detection

        private bool IsPlayerQuery(string query)
        {
            return query.Contains("my ") || query.Contains("me ") || query.Contains("i have") ||
                   query.Contains("my?") || query.Contains("am i") || query.Contains("do i") ||
                   query.StartsWith("what is my") || query.StartsWith("how much") ||
                   query.Contains("myself") || query.Contains("player");
        }

        private bool IsClanQuery(string query)
        {
            return query.Contains("clan") || query.Contains("family") ||
                   (query.Contains("who") && query.Contains("member"));
        }

        private bool IsKingdomQuery(string query)
        {
            return query.Contains("kingdom") || query.Contains("faction") ||
                   query.Contains("nation") || query.Contains("empire") ||
                   query.Contains("vlandia") || query.Contains("sturgia") ||
                   query.Contains("battania") || query.Contains("khuzait") ||
                   query.Contains("aserai");
        }

        private bool IsHeroQuery(string query)
        {
            return query.Contains("lord") || query.Contains("lady") ||
                   query.Contains("ruler") || query.Contains("leader") ||
                   (query.Contains("who is") && !query.Contains("clan") && !query.Contains("kingdom"));
        }

        private bool IsSettlementQuery(string query)
        {
            return query.Contains("town") || query.Contains("castle") ||
                   query.Contains("village") || query.Contains("fief") ||
                   query.Contains("settlement") || query.Contains("city");
        }

        private bool IsTroopQuery(string query)
        {
            return query.Contains("troop") || query.Contains("soldier") ||
                   query.Contains("upgrade") || query.Contains("recruit") ||
                   query.Contains("how do i get") || query.Contains("how to get") ||
                   query.Contains("sharpshooter") || query.Contains("infantry") ||
                   query.Contains("cavalry") || query.Contains("archer") ||
                   query.Contains("tier");
        }

        private bool IsPartyQuery(string query)
        {
            return query.Contains("party") || query.Contains("army") ||
                   query.Contains("troops") || query.Contains("soldiers") ||
                   query.Contains("morale") || query.Contains("food");
        }

        #endregion

        #region Query Handlers

        private string HandlePlayerQuery(string query)
        {
            var player = _gameDataService.GetPlayerInfo();

            if (query.Contains("gold") || query.Contains("money") || query.Contains("denars"))
                return $"You have {player.Gold:N0} gold.";

            if (query.Contains("influence"))
                return $"Your clan has {player.Influence:N0} influence.";

            if (query.Contains("level"))
                return $"You are level {player.Level}.";

            if (query.Contains("clan"))
                return $"You are the leader of {player.ClanName} clan.";

            if (query.Contains("kingdom") || query.Contains("faction"))
                return player.KingdomName != "None"
                    ? $"You are part of the {player.KingdomName}."
                    : "You are not part of any kingdom.";

            if (query.Contains("renown"))
                return $"Your clan has {player.Renown:N0} renown.";

            if (query.Contains("age"))
                return $"You are {player.Age} years old.";

            if (query.Contains("troop") || query.Contains("army") || query.Contains("soldier"))
                return $"You have {player.TroopCount} troops in your party.";

            if (query.Contains("fief"))
                return player.FiefCount > 0
                    ? $"Your clan owns {player.FiefCount} fief(s)."
                    : "Your clan does not own any fiefs yet.";

            // General info - compact format
            return $"{player.Name} | {player.ClanName} | {player.KingdomName}\n" +
                   $"Gold: {player.Gold:N0} | Influence: {player.Influence:N0} | Level {player.Level}\n" +
                   $"Troops: {player.TroopCount} | Fiefs: {player.FiefCount}";
        }

        private string HandleClanQuery(string query, string originalQuery)
        {
            // Extract clan name from query
            string? clanName = ExtractEntityName(originalQuery, new[] { "clan", "family" });

            if (string.IsNullOrEmpty(clanName))
            {
                // List all clans
                if (query.Contains("all") || query.Contains("list") || query.Contains("what clans"))
                {
                    var clans = _gameDataService.GetAllClans().Take(10);
                    return "Here are some clans:\n" +
                           string.Join("\n", clans.Select(c => $"• {c.Name} (Tier {c.Tier}, {c.KingdomName})"));
                }

                return "Which clan would you like to know about? Try asking 'Who is in the [clan name] clan?'";
            }

            var clan = _gameDataService.FindClan(clanName);
            if (clan == null)
                return $"I couldn't find a clan matching '{clanName}'.";

            // If asking about members
            if (query.Contains("member") || query.Contains("who is in") || query.Contains("who's in"))
            {
                var members = _gameDataService.GetClanMembers(clanName);
                if (members.Count == 0)
                    return $"I couldn't find any members of {clan.Name}.";

                return $"Members of {clan.Name}:\n" + string.Join("\n", members.Select(m => $"• {m}"));
            }

            // General clan info - compact
            return $"Clan {clan.Name} (Tier {clan.Tier}) - {clan.KingdomName}\n" +
                   $"Leader: {clan.LeaderName} | Members: {clan.MemberCount}\n" +
                   $"Renown: {clan.Renown:N0} | Influence: {clan.Influence:N0}\n" +
                   (clan.Fiefs.Count > 0 ? $"Fiefs: {string.Join(", ", clan.Fiefs)}" : "No fiefs");
        }

        private string HandleKingdomQuery(string query, string originalQuery)
        {
            // Check for specific kingdom name
            string? kingdomName = ExtractKingdomName(originalQuery);

            if (string.IsNullOrEmpty(kingdomName))
            {
                // List all kingdoms
                if (query.Contains("all") || query.Contains("list") || query.Contains("what kingdoms") ||
                    query.Contains("kingdoms exist"))
                {
                    var kingdoms = _gameDataService.GetAllKingdoms();
                    return "Kingdoms of Calradia:\n" +
                           string.Join("\n", kingdoms.Select(k =>
                               $"• {k.Name} - Ruler: {k.RulerName}, {k.ClanCount} clans, {k.FiefCount} fiefs"));
                }

                return "Which kingdom would you like to know about? (Vlandia, Sturgia, Battania, Northern Empire, Southern Empire, Western Empire, Khuzait, Aserai)";
            }

            var kingdom = _gameDataService.FindKingdom(kingdomName);
            if (kingdom == null)
                return $"I couldn't find a kingdom matching '{kingdomName}'.";

            // If asking about wars
            if (query.Contains("war") || query.Contains("enemy") || query.Contains("fighting"))
            {
                return kingdom.AtWarWith.Count > 0
                    ? $"{kingdom.Name} is at war with: {string.Join(", ", kingdom.AtWarWith)}"
                    : $"{kingdom.Name} is not currently at war with anyone.";
            }

            // If asking about clans
            if (query.Contains("clan") && kingdom.Clans.Count > 0)
            {
                return $"Clans of {kingdom.Name}:\n" + string.Join("\n", kingdom.Clans.Select(c => $"• {c}"));
            }

            // General kingdom info - compact
            return $"{kingdom.Name} ({kingdom.Culture})\n" +
                   $"Ruler: {kingdom.RulerName}\n" +
                   $"Clans: {kingdom.ClanCount} | Fiefs: {kingdom.FiefCount}\n" +
                   (kingdom.AtWarWith.Count > 0 ? $"At war with: {string.Join(", ", kingdom.AtWarWith)}" : "At peace");
        }

        private string HandleHeroQuery(string query, string originalQuery)
        {
            string? heroName = ExtractEntityName(originalQuery, new[] { "who is", "about", "find", "where is" });

            if (string.IsNullOrEmpty(heroName))
                return "Which character would you like to know about? Try 'Who is [name]?'";

            var hero = _gameDataService.FindHero(heroName);
            if (hero == null)
                return $"I couldn't find anyone named '{heroName}'.";

            return $"{hero.Name} ({hero.Age}yo, {hero.Culture})\n" +
                   $"Clan: {hero.ClanName} | {hero.Occupation}\n" +
                   $"Location: {hero.Location}";
        }

        private string HandleSettlementQuery(string query, string originalQuery)
        {
            // Check if asking for a list
            if (query.Contains("all") || query.Contains("list"))
            {
                string? type = null;
                if (query.Contains("town")) type = "town";
                else if (query.Contains("castle")) type = "castle";
                else if (query.Contains("village")) type = "village";

                var settlements = _gameDataService.GetSettlements(type).Take(15);
                string typeLabel = type ?? "settlements";
                return $"Here are some {typeLabel}:\n" +
                       string.Join("\n", settlements.Select(s => $"• {s.Name} ({s.Type}, {s.OwnerClan})"));
            }

            // Looking for specific settlement
            string? settlementName = ExtractEntityName(originalQuery, new[] { "about", "tell me", "town", "castle", "village" });

            if (string.IsNullOrEmpty(settlementName))
                return "Which settlement would you like to know about?";

            var settlement = _gameDataService.FindSettlement(settlementName);
            if (settlement == null)
                return $"I couldn't find a settlement named '{settlementName}'.";

            return $"{settlement.Name} ({settlement.Type})\n" +
                   $"Owner: {settlement.OwnerClan} | {settlement.Culture}" +
                   (settlement.Prosperity > 0 ? $"\nProsperity: {settlement.Prosperity:N0}" : "");
        }

        private string HandleTroopQuery(string query, string originalQuery)
        {
            // Extract troop name
            string? troopName = ExtractTroopName(originalQuery);

            if (string.IsNullOrEmpty(troopName))
                return "Which troop would you like to know about? Try 'How do I get a Vlandian Sharpshooter?'";

            // "How to get" query - show upgrade path
            if (query.Contains("how") && (query.Contains("get") || query.Contains("recruit") || query.Contains("upgrade")))
            {
                string path = _gameDataService.GetUpgradePathTo(troopName);
                return $"To get {troopName}:\n{path}";
            }

            // Show troop info and upgrades
            var troop = _gameDataService.GetTroopUpgradePath(troopName);
            if (troop == null)
                return $"I couldn't find a troop called '{troopName}'.";

            string response = $"{troop.TroopName} (Tier {troop.Tier}, {troop.Culture})\n";

            if (troop.UpgradeTargets.Count > 0)
                response += $"Upgrades to: {string.Join(", ", troop.UpgradeTargets)}";
            else
                response += "Max-tier troop";

            var predecessors = _gameDataService.FindTroopPredecessors(troopName);
            if (predecessors.Count > 0 && !predecessors[0].Contains("base tier"))
                response += $"\nFrom: {string.Join(", ", predecessors)}";

            return response;
        }

        private string HandlePartyQuery(string query)
        {
            var party = _gameDataService.GetPlayerPartyInfo();

            if (query.Contains("morale"))
                return $"Your party morale is {party.Morale:N0}.";

            if (query.Contains("food"))
                return party.Food >= 0
                    ? $"You have {party.Food:N0} days of food."
                    : "Your party is out of food!";

            if (query.Contains("speed"))
                return $"Your party speed is {party.Speed:N1}.";

            if (query.Contains("troop") || query.Contains("soldier") || query.Contains("composition"))
            {
                if (party.Troops.Count == 0)
                    return "You have no troops in your party.";

                return $"Your troops:\n" + string.Join("\n", party.Troops.Take(20).Select(t => $"• {t}"));
            }

            // General party info - compact
            return $"Party: {party.TotalTroops} troops ({party.WoundedCount} wounded)\n" +
                   $"Prisoners: {party.PrisonerCount} | Morale: {party.Morale:N0}\n" +
                   $"Food: {party.Food:N0} days | Speed: {party.Speed:N1}";
        }

        #endregion

        #region Entity Extraction Helpers

        private string? ExtractEntityName(string query, string[] markers)
        {
            query = query.ToLowerInvariant();

            foreach (var marker in markers)
            {
                int index = query.IndexOf(marker);
                if (index >= 0)
                {
                    string afterMarker = query.Substring(index + marker.Length).Trim();
                    // Remove common words
                    afterMarker = Regex.Replace(afterMarker, @"^(the|a|an|about|called|named)\s+", "", RegexOptions.IgnoreCase);
                    // Take until punctuation or end
                    var match = Regex.Match(afterMarker, @"^[\w\s]+");
                    if (match.Success)
                    {
                        string result = match.Value.Trim();
                        // Remove trailing question mark artifacts
                        result = result.TrimEnd('?', '.', '!');
                        if (!string.IsNullOrEmpty(result) && result.Length > 1)
                            return result;
                    }
                }
            }

            return null;
        }

        private string? ExtractKingdomName(string query)
        {
            query = query.ToLowerInvariant();

            string[] kingdoms = { "vlandia", "sturgia", "battania", "khuzait", "aserai",
                                  "northern empire", "southern empire", "western empire",
                                  "empire" };

            foreach (var kingdom in kingdoms)
            {
                if (query.Contains(kingdom))
                    return kingdom;
            }

            return ExtractEntityName(query, new[] { "kingdom", "faction", "about" });
        }

        private string? ExtractTroopName(string query)
        {
            // Common troop patterns
            string[] patterns = {
                @"get\s+(?:a\s+)?(.+?)(?:\?|$)",
                @"recruit\s+(?:a\s+)?(.+?)(?:\?|$)",
                @"about\s+(?:the\s+)?(.+?)(?:\?|$)",
                @"upgrade\s+to\s+(?:a\s+)?(.+?)(?:\?|$)"
            };

            foreach (var pattern in patterns)
            {
                var match = Regex.Match(query, pattern, RegexOptions.IgnoreCase);
                if (match.Success && match.Groups.Count > 1)
                {
                    string result = match.Groups[1].Value.Trim();
                    result = result.TrimEnd('?', '.', '!');
                    if (!string.IsNullOrEmpty(result))
                        return result;
                }
            }

            // Try to find known troop keywords
            string[] troopKeywords = { "sharpshooter", "infantry", "cavalry", "archer", "crossbow",
                                       "vanguard", "champion", "sergeant", "recruit", "militia",
                                       "legionary", "cataphract", "palatine", "bucellarii" };

            string lowerQuery = query.ToLowerInvariant();
            foreach (var keyword in troopKeywords)
            {
                if (lowerQuery.Contains(keyword))
                {
                    // Try to extract the full troop name around this keyword
                    var match = Regex.Match(query, $@"([\w\s]*{keyword}[\w\s]*)", RegexOptions.IgnoreCase);
                    if (match.Success)
                    {
                        return match.Groups[1].Value.Trim();
                    }
                }
            }

            return null;
        }

        #endregion
    }
}
