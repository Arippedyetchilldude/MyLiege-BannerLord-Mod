using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;

namespace MyLiege.Services
{
    /// <summary>
    /// Service for accessing game data from the Bannerlord Campaign System.
    /// Provides methods to query heroes, clans, kingdoms, settlements, troops, and more.
    /// </summary>
    public class GameDataService
    {
        #region Player Information

        /// <summary>
        /// Get information about the main hero (player character).
        /// </summary>
        public PlayerInfo GetPlayerInfo()
        {
            var hero = Hero.MainHero;
            if (hero == null)
                return new PlayerInfo { Name = "Unknown" };

            return new PlayerInfo
            {
                Name = hero.Name?.ToString() ?? "Unknown",
                ClanName = hero.Clan?.Name?.ToString() ?? "None",
                KingdomName = hero.Clan?.Kingdom?.Name?.ToString() ?? "None",
                Gold = hero.Gold,
                Influence = hero.Clan?.Influence ?? 0,
                Level = hero.Level,
                Age = (int)hero.Age,
                Culture = hero.Culture?.Name?.ToString() ?? "Unknown",
                Renown = hero.Clan?.Renown ?? 0,
                TroopCount = MobileParty.MainParty?.MemberRoster?.TotalManCount ?? 0,
                FiefCount = hero.Clan?.Fiefs?.Count ?? 0
            };
        }

        #endregion

        #region Clan Queries

        /// <summary>
        /// Get all clans in the game.
        /// </summary>
        public List<ClanInfo> GetAllClans()
        {
            var clans = Clan.All;
            return clans.Select(c => new ClanInfo
            {
                Name = c.Name?.ToString() ?? "Unknown",
                LeaderName = c.Leader?.Name?.ToString() ?? "Unknown",
                KingdomName = c.Kingdom?.Name?.ToString() ?? "Independent",
                Tier = c.Tier,
                Renown = c.Renown,
                Influence = c.Influence,
                MemberCount = c.Heroes?.Count ?? 0,
                Fiefs = c.Fiefs?.Select(f => f.Name?.ToString() ?? "Unknown").ToList() ?? new List<string>()
            }).ToList();
        }

        /// <summary>
        /// Find a clan by name (partial match).
        /// </summary>
        public ClanInfo? FindClan(string name)
        {
            var clan = Clan.All.FirstOrDefault(c =>
                c.Name?.ToString()?.IndexOf(name, StringComparison.OrdinalIgnoreCase) >= 0);

            if (clan == null) return null;

            return new ClanInfo
            {
                Name = clan.Name?.ToString() ?? "Unknown",
                LeaderName = clan.Leader?.Name?.ToString() ?? "Unknown",
                KingdomName = clan.Kingdom?.Name?.ToString() ?? "Independent",
                Tier = clan.Tier,
                Renown = clan.Renown,
                Influence = clan.Influence,
                MemberCount = clan.Heroes?.Count ?? 0,
                Fiefs = clan.Fiefs?.Select(f => f.Name?.ToString() ?? "Unknown").ToList() ?? new List<string>(),
                Members = clan.Heroes?.Select(h => h.Name?.ToString() ?? "Unknown").ToList() ?? new List<string>()
            };
        }

        /// <summary>
        /// Get members of a specific clan.
        /// </summary>
        public List<string> GetClanMembers(string clanName)
        {
            var clan = Clan.All.FirstOrDefault(c =>
                c.Name?.ToString()?.IndexOf(clanName, StringComparison.OrdinalIgnoreCase) >= 0);

            if (clan == null) return new List<string>();

            return clan.Heroes?
                .Where(h => h.IsAlive)
                .Select(h => $"{h.Name} ({GetHeroRole(h)})")
                .ToList() ?? new List<string>();
        }

        private string GetHeroRole(Hero hero)
        {
            if (hero.IsClanLeader) return "Clan Leader";
            if (hero.IsKingdomLeader) return "Ruler";
            if (hero.IsChild) return "Child";
            if (hero.Spouse != null) return "Spouse";
            return "Member";
        }

        #endregion

        #region Kingdom Queries

        /// <summary>
        /// Get all kingdoms in the game.
        /// </summary>
        public List<KingdomInfo> GetAllKingdoms()
        {
            var kingdoms = Kingdom.All.Where(k => !k.IsEliminated);
            return kingdoms.Select(k => new KingdomInfo
            {
                Name = k.Name?.ToString() ?? "Unknown",
                RulerName = k.Leader?.Name?.ToString() ?? "Unknown",
                ClanCount = k.Clans?.Count ?? 0,
                FiefCount = k.Fiefs?.Count ?? 0,
                Strength = k.TotalStrength,
                Culture = k.Culture?.Name?.ToString() ?? "Unknown",
                AtWarWith = k.Stances?
                    .Where(s => s.IsAtWar)
                    .Select(s => s.Faction2?.Name?.ToString() ?? "Unknown")
                    .ToList() ?? new List<string>()
            }).ToList();
        }

        /// <summary>
        /// Find a kingdom by name.
        /// </summary>
        public KingdomInfo? FindKingdom(string name)
        {
            var kingdom = Kingdom.All.FirstOrDefault(k =>
                k.Name?.ToString()?.IndexOf(name, StringComparison.OrdinalIgnoreCase) >= 0);

            if (kingdom == null) return null;

            return new KingdomInfo
            {
                Name = kingdom.Name?.ToString() ?? "Unknown",
                RulerName = kingdom.Leader?.Name?.ToString() ?? "Unknown",
                ClanCount = kingdom.Clans?.Count ?? 0,
                FiefCount = kingdom.Fiefs?.Count ?? 0,
                Strength = kingdom.TotalStrength,
                Culture = kingdom.Culture?.Name?.ToString() ?? "Unknown",
                Clans = kingdom.Clans?.Select(c => c.Name?.ToString() ?? "Unknown").ToList() ?? new List<string>(),
                AtWarWith = kingdom.Stances?
                    .Where(s => s.IsAtWar)
                    .Select(s => s.Faction2?.Name?.ToString() ?? "Unknown")
                    .ToList() ?? new List<string>()
            };
        }

        #endregion

        #region Hero Queries

        /// <summary>
        /// Find a hero by name.
        /// </summary>
        public HeroInfo? FindHero(string name)
        {
            var hero = Hero.AllAliveHeroes.FirstOrDefault(h =>
                h.Name?.ToString()?.IndexOf(name, StringComparison.OrdinalIgnoreCase) >= 0);

            if (hero == null) return null;

            return new HeroInfo
            {
                Name = hero.Name?.ToString() ?? "Unknown",
                ClanName = hero.Clan?.Name?.ToString() ?? "None",
                Age = (int)hero.Age,
                Culture = hero.Culture?.Name?.ToString() ?? "Unknown",
                Occupation = hero.Occupation.ToString(),
                Location = hero.CurrentSettlement?.Name?.ToString() ?? "Traveling",
                IsFemale = hero.IsFemale,
                IsAlive = hero.IsAlive
            };
        }

        /// <summary>
        /// Get all lords in a specific kingdom.
        /// </summary>
        public List<string> GetKingdomLords(string kingdomName)
        {
            var kingdom = Kingdom.All.FirstOrDefault(k =>
                k.Name?.ToString()?.IndexOf(kingdomName, StringComparison.OrdinalIgnoreCase) >= 0);

            if (kingdom == null) return new List<string>();

            return kingdom.Lords?
                .Where(h => h.IsAlive && !h.IsChild)
                .Select(h => $"{h.Name} (Clan {h.Clan?.Name})")
                .ToList() ?? new List<string>();
        }

        #endregion

        #region Settlement Queries

        /// <summary>
        /// Get all settlements of a specific type.
        /// </summary>
        public List<SettlementInfo> GetSettlements(string? type = null)
        {
            IEnumerable<Settlement> settlements = Settlement.All;

            if (!string.IsNullOrEmpty(type))
            {
                if (type.Equals("town", StringComparison.OrdinalIgnoreCase))
                    settlements = settlements.Where(s => s.IsTown);
                else if (type.Equals("castle", StringComparison.OrdinalIgnoreCase))
                    settlements = settlements.Where(s => s.IsCastle);
                else if (type.Equals("village", StringComparison.OrdinalIgnoreCase))
                    settlements = settlements.Where(s => s.IsVillage);
            }

            return settlements.Take(50).Select(s => new SettlementInfo
            {
                Name = s.Name?.ToString() ?? "Unknown",
                Type = s.IsTown ? "Town" : s.IsCastle ? "Castle" : s.IsVillage ? "Village" : "Other",
                OwnerClan = s.OwnerClan?.Name?.ToString() ?? "Unknown",
                Culture = s.Culture?.Name?.ToString() ?? "Unknown",
                Prosperity = s.IsTown || s.IsCastle ? s.Town?.Prosperity ?? 0 : 0
            }).ToList();
        }

        /// <summary>
        /// Find a settlement by name.
        /// </summary>
        public SettlementInfo? FindSettlement(string name)
        {
            var settlement = Settlement.All.FirstOrDefault(s =>
                s.Name?.ToString()?.IndexOf(name, StringComparison.OrdinalIgnoreCase) >= 0);

            if (settlement == null) return null;

            return new SettlementInfo
            {
                Name = settlement.Name?.ToString() ?? "Unknown",
                Type = settlement.IsTown ? "Town" : settlement.IsCastle ? "Castle" : settlement.IsVillage ? "Village" : "Other",
                OwnerClan = settlement.OwnerClan?.Name?.ToString() ?? "Unknown",
                Culture = settlement.Culture?.Name?.ToString() ?? "Unknown",
                Prosperity = settlement.IsTown || settlement.IsCastle ? settlement.Town?.Prosperity ?? 0 : 0
            };
        }

        #endregion

        #region Troop Queries

        /// <summary>
        /// Get upgrade path information for a troop type.
        /// </summary>
        public TroopUpgradePath? GetTroopUpgradePath(string troopName)
        {
            var troop = CharacterObject.All.FirstOrDefault(c =>
                c.Name?.ToString()?.IndexOf(troopName, StringComparison.OrdinalIgnoreCase) >= 0 &&
                !c.IsHero);

            if (troop == null) return null;

            var path = new TroopUpgradePath
            {
                TroopName = troop.Name?.ToString() ?? "Unknown",
                Tier = troop.Tier,
                Culture = troop.Culture?.Name?.ToString() ?? "Unknown",
                UpgradeTargets = new List<string>()
            };

            // Get upgrade targets
            if (troop.UpgradeTargets != null)
            {
                foreach (var target in troop.UpgradeTargets)
                {
                    path.UpgradeTargets.Add(target.Name?.ToString() ?? "Unknown");
                }
            }

            return path;
        }

        /// <summary>
        /// Find what troop leads to a specific unit.
        /// </summary>
        public List<string> FindTroopPredecessors(string troopName)
        {
            var targetTroop = CharacterObject.All.FirstOrDefault(c =>
                c.Name?.ToString()?.IndexOf(troopName, StringComparison.OrdinalIgnoreCase) >= 0 &&
                !c.IsHero);

            if (targetTroop == null) return new List<string> { $"Could not find troop: {troopName}" };

            var predecessors = CharacterObject.All
                .Where(c => !c.IsHero && c.UpgradeTargets != null &&
                            c.UpgradeTargets.Any(t => t == targetTroop))
                .Select(c => c.Name?.ToString() ?? "Unknown")
                .ToList();

            if (predecessors.Count == 0)
            {
                // This might be a base tier troop
                return new List<string> { $"{targetTroop.Name} is a base tier troop (Tier {targetTroop.Tier}) - recruit from villages of {targetTroop.Culture?.Name} culture." };
            }

            return predecessors;
        }

        /// <summary>
        /// Get the full upgrade tree to reach a specific troop.
        /// </summary>
        public string GetUpgradePathTo(string targetTroopName)
        {
            var targetTroop = CharacterObject.All.FirstOrDefault(c =>
                c.Name?.ToString()?.IndexOf(targetTroopName, StringComparison.OrdinalIgnoreCase) >= 0 &&
                !c.IsHero);

            if (targetTroop == null) return $"Could not find troop: {targetTroopName}";

            var path = new List<string>();
            var current = targetTroop;

            path.Add(current.Name?.ToString() ?? "Unknown");

            while (true)
            {
                var predecessor = CharacterObject.All
                    .FirstOrDefault(c => !c.IsHero && c.UpgradeTargets != null &&
                                         c.UpgradeTargets.Any(t => t == current));

                if (predecessor == null) break;

                path.Add(predecessor.Name?.ToString() ?? "Unknown");
                current = predecessor;
            }

            path.Reverse();
            return string.Join(" → ", path);
        }

        #endregion

        #region Party Information

        /// <summary>
        /// Get information about the player's party.
        /// </summary>
        public PartyInfo GetPlayerPartyInfo()
        {
            var party = MobileParty.MainParty;
            if (party == null)
                return new PartyInfo { Name = "Unknown" };

            var troops = new List<string>();
            if (party.MemberRoster != null)
            {
                foreach (var element in party.MemberRoster.GetTroopRoster())
                {
                    if (!element.Character.IsHero)
                    {
                        troops.Add($"{element.Character.Name}: {element.Number}");
                    }
                }
            }

            return new PartyInfo
            {
                Name = party.Name?.ToString() ?? "Unknown",
                TotalTroops = party.MemberRoster?.TotalManCount ?? 0,
                WoundedCount = party.MemberRoster?.TotalWounded ?? 0,
                PrisonerCount = party.PrisonRoster?.TotalManCount ?? 0,
                Food = party.Food,
                Morale = party.Morale,
                Speed = party.Speed,
                Troops = troops
            };
        }

        #endregion
    }

    #region Data Classes

    public class PlayerInfo
    {
        public string Name { get; set; } = "";
        public string ClanName { get; set; } = "";
        public string KingdomName { get; set; } = "";
        public int Gold { get; set; }
        public float Influence { get; set; }
        public int Level { get; set; }
        public int Age { get; set; }
        public string Culture { get; set; } = "";
        public float Renown { get; set; }
        public int TroopCount { get; set; }
        public int FiefCount { get; set; }
    }

    public class ClanInfo
    {
        public string Name { get; set; } = "";
        public string LeaderName { get; set; } = "";
        public string KingdomName { get; set; } = "";
        public int Tier { get; set; }
        public float Renown { get; set; }
        public float Influence { get; set; }
        public int MemberCount { get; set; }
        public List<string> Fiefs { get; set; } = new List<string>();
        public List<string> Members { get; set; } = new List<string>();
    }

    public class KingdomInfo
    {
        public string Name { get; set; } = "";
        public string RulerName { get; set; } = "";
        public int ClanCount { get; set; }
        public int FiefCount { get; set; }
        public float Strength { get; set; }
        public string Culture { get; set; } = "";
        public List<string> Clans { get; set; } = new List<string>();
        public List<string> AtWarWith { get; set; } = new List<string>();
    }

    public class HeroInfo
    {
        public string Name { get; set; } = "";
        public string ClanName { get; set; } = "";
        public int Age { get; set; }
        public string Culture { get; set; } = "";
        public string Occupation { get; set; } = "";
        public string Location { get; set; } = "";
        public bool IsFemale { get; set; }
        public bool IsAlive { get; set; }
    }

    public class SettlementInfo
    {
        public string Name { get; set; } = "";
        public string Type { get; set; } = "";
        public string OwnerClan { get; set; } = "";
        public string Culture { get; set; } = "";
        public float Prosperity { get; set; }
    }

    public class TroopUpgradePath
    {
        public string TroopName { get; set; } = "";
        public int Tier { get; set; }
        public string Culture { get; set; } = "";
        public List<string> UpgradeTargets { get; set; } = new List<string>();
    }

    public class PartyInfo
    {
        public string Name { get; set; } = "";
        public int TotalTroops { get; set; }
        public int WoundedCount { get; set; }
        public int PrisonerCount { get; set; }
        public float Food { get; set; }
        public float Morale { get; set; }
        public float Speed { get; set; }
        public List<string> Troops { get; set; } = new List<string>();
    }

    #endregion
}
