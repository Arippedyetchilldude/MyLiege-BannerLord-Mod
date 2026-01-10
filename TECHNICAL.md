# MyLiege - Technical Documentation

This document is for developers who need to understand, modify, or extend the MyLiege mod.

## Architecture Overview

MyLiege is a Mount & Blade II: Bannerlord mod that provides an in-game AI companion for querying game data using natural language. The mod follows Bannerlord's standard modding patterns and uses the Gauntlet UI system.

### Core Components

```
src/MyLiege/
├── SubModule.cs              # Mod entry point, registers behaviors and handles hotkeys
├── Behaviors/
│   └── MyLiegeCampaignBehavior.cs  # Campaign event hooks
├── UI/
│   └── ChatScreenManager.cs  # Manages the chat overlay lifecycle
├── ViewModels/
│   └── ChatViewModel.cs      # MVVM ViewModel for chat UI
├── Services/
│   ├── GameDataService.cs    # Queries Bannerlord's CampaignSystem
│   └── AIQueryService.cs     # Natural language query processing
└── Data/                     # (Reserved for data models)

_Module/
├── SubModule.xml             # Mod configuration for Bannerlord launcher
└── GUI/
    └── Prefabs/
        └── MyLiegeChat.xml   # Gauntlet UI definition
```

## Technical Decisions

### Framework & Language
- **C# 9.0** with .NET Framework 4.7.2 (required by Bannerlord)
- **Nullable reference types** enabled for better null safety
- Standard Bannerlord modding patterns (MBSubModuleBase, CampaignBehaviorBase)

### UI System
- **Gauntlet** - Bannerlord's built-in MVVM UI framework
- XML-based prefabs with C# ViewModels
- GauntletLayer for overlay management

### AI/NLP Approach
For Phase 1, we use a **local pattern-matching system** instead of cloud AI:

**Rationale:**
1. No API key management for end users
2. No internet dependency
3. No per-query costs
4. Faster response times
5. Works offline

The `AIQueryService` uses:
- Keyword detection for query categorization
- Regex patterns for entity extraction
- Rule-based routing to appropriate data handlers

**Future Enhancement:** Phase 2+ could add optional cloud AI integration for more sophisticated natural language understanding.

### Data Access
The `GameDataService` accesses Bannerlord's `TaleWorlds.CampaignSystem` namespace:
- `Hero.All`, `Hero.MainHero` - Character data
- `Clan.All` - Clan information
- `Kingdom.All` - Kingdom/faction data
- `Settlement.All` - Towns, castles, villages
- `CharacterObject.All` - Troop types and upgrade trees
- `MobileParty.MainParty` - Player's party data

All queries are read-only and don't modify game state.

## Building the Mod

### Prerequisites
- Visual Studio 2019+ or .NET SDK 5.0+
- Mount & Blade II: Bannerlord installed
- TaleWorlds assemblies from game installation

### Setup

1. Set the `BANNERLORD_GAME_DIR` environment variable to your Bannerlord installation path, OR
2. Modify the `GameFolder` property in `MyLiege.csproj`

### Build Commands

```bash
cd src/MyLiege
dotnet build -c Debug
dotnet build -c Release
```

### Output
The built DLL is automatically copied to `Modules/MyLiege/bin/Win64_Shipping_Client/`

## Key Classes

### SubModule.cs
Entry point that:
- Displays load message
- Registers `MyLiegeCampaignBehavior` when campaign starts
- Listens for L key to toggle chat

### ChatScreenManager.cs
Static manager for the chat UI overlay:
- Creates/destroys GauntletLayer
- Loads the MyLiegeChat movie (prefab)
- Manages input focus

### ChatViewModel.cs
MVVM ViewModel with data-bound properties:
- `InputText` - User's typed question
- `ChatHistory` - Conversation display
- `IsProcessing` - Loading state
- `ExecuteSubmitQuery()` - Handles submission
- `ExecuteClose()` - Closes chat

### GameDataService.cs
Data access layer with methods for:
- Player info (`GetPlayerInfo`)
- Clan queries (`GetAllClans`, `FindClan`, `GetClanMembers`)
- Kingdom queries (`GetAllKingdoms`, `FindKingdom`, `GetKingdomLords`)
- Hero queries (`FindHero`)
- Settlement queries (`GetSettlements`, `FindSettlement`)
- Troop queries (`GetTroopUpgradePath`, `FindTroopPredecessors`, `GetUpgradePathTo`)
- Party info (`GetPlayerPartyInfo`)

### AIQueryService.cs
Natural language processor that:
- Normalizes and categorizes queries
- Extracts entity names (clans, kingdoms, troops, etc.)
- Routes to appropriate GameDataService methods
- Formats responses for display

## Extending the Mod

### Adding New Query Types

1. Add detection method in `AIQueryService` (e.g., `IsNewQueryType()`)
2. Add handler method (e.g., `HandleNewQuery()`)
3. Add data access method in `GameDataService`
4. Update the router in `ProcessQuery()`

### Adding New Data Sources

1. Add data class in `GameDataService.cs` (bottom of file)
2. Add query method to `GameDataService`
3. Wire up in `AIQueryService`

### Modifying the UI

Edit `_Module/GUI/Prefabs/MyLiegeChat.xml`:
- Gauntlet uses XAML-like syntax
- `@PropertyName` binds to ViewModel properties
- `Command.Click="MethodName"` binds click handlers
- Refer to Bannerlord modding docs for Brush/Widget details

## Distribution

For Steam Workshop / Nexus Mods:

1. Build in Release mode
2. Package contents of `_Module/` folder
3. Include:
   - `SubModule.xml`
   - `bin/Win64_Shipping_Client/MyLiege.dll`
   - `bin/Win64_Shipping_Client/Newtonsoft.Json.dll`
   - `GUI/Prefabs/MyLiegeChat.xml`

## Dependencies

- **TaleWorlds.*** - Game assemblies (not distributed, referenced from game install)
- **Newtonsoft.Json** - JSON handling (bundled with mod)

## Version Compatibility

Designed for Bannerlord 1.0+ (stable release). May require updates for major game patches that change CampaignSystem APIs.

## Known Limitations

1. Pattern matching is English-only
2. Some edge cases in entity name extraction
3. Troop upgrade paths may not cover all custom troops from other mods
4. UI positioning is fixed (not draggable)

## Future Roadmap

### Phase 2
- Push-to-talk voice input
- Text-to-speech responses
- Cloud AI integration (optional)

### Phase 3
- "What should I do?" advice system
- Deep game UI integration (open menus, highlight values)
- Image/screenshot responses

## Contributing

1. Fork the repository
2. Create a feature branch
3. Follow existing code patterns
4. Test with a running game
5. Submit a pull request

## License

MIT License - See LICENSE file
