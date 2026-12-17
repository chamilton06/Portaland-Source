# Project Name
    Portaland

# Team Members
    Uliana, Cole, James, Kartik

# Project Description

Players should feel the disorientation and wonder of a scientist trapped in a strange, magical new world that goes against everything they thought they knew, and should learn to survive its dangers while exploring its mysteries. Through cataloguing new discoveries, exploring far and wide, and searching for mystical artifacts, the player will move from a newcomer to a foreign land to an expert who finds their way home.

# Getting Started

# Default Controls & Keybinds

| Key | What it does |
| --- | --- |
| W A S D | Move |
| Mouse | Look around and turn |
| Shift | Sprint (forward only) |
| Space | Jump |
| Ctrl | Crouch |
| Q | Roll |
| Left click | Light attack (keep tapping for a combo) |
| Hold left click | Heavy attack |
| Left click while jumping, sprinting or crouching | Jump, sprint or crouch attack |
| G | Weapon art |
| Hold right click | Block |
| Tap right click just before a hit | Parry |
| Middle click or C | Lock on (flick the mouse to switch target) |
| 1 to 6 | Pick a hotbar slot |
| Tab | Open or close the inventory |
| 1 to 6 (inventory open, hovering over an item) | Put the item on that hotbar slot |
| 7 (inventory open, hovering over armour) | Put the armour on, or take it off by hovering over its box |
| E | Talk to an NPC |
| J | Open or close the journal |
| M | Open or close the map |
| Esc | Close the journal or shop, or free the mouse |

Testing only:

| Key | What it does |
| --- | --- |
| R / Y / T | Give yourself a sword / axe / apple |
| F | Refill hunger |
| P | Take 25% off hunger |
| K | Kill the player |
| F8 | Skip ahead an hour |
| F10 | Skip the pinned quest |

# Features

## Movement

### Overview

Third-person movement with WASD, sprinting (Shift, forward only), jumping (Space) and crouching (Ctrl). Sprint-jumping goes a bit higher and further, and you can't stand up under a low ceiling. The mouse turns the player and tilts the camera, which stays behind the player.

### Third-Party Content

None. The movement and camera scripts are our own code.

### Our Contribution

Uliana built the movement prototype: `Playermovement.cs` (walking, sprinting, jumping, crouching and the ceiling check), `Playerturn.cs` (mouse turning) and `Camerafollow.cs` (third-person camera). The scripts were later moved into `Assets/Scripts/Movement` and extended by teammates for rolling, combat and the character animations.

## Player Living (Health & Statistics)

### Overview

The player has health, hunger and stamina, shown as three bars in the top left. Hunger drops over time (faster when sprinting); at zero the player starts losing health, and when well fed they slowly heal. Sprinting and jumping use stamina, which refills after a short pause. At zero health a death screen appears.

### Third-Party Content

None.

### Our Contribution

Uliana wrote `Playerstats.cs` (hunger, stamina and health rules), `Statbar.cs` (the bars) and `DeathScreen.cs`. The stamina and regen numbers were later tuned by teammates for combat.

## Player UI

### Overview

A main menu with glowing buttons, an inventory and item info panel, a journal styled like an old book, a parchment map, slide-in "Journal updated" cards and a quest tracker. Opening any menu frees the mouse and stops camera turning and attacking.

### Third-Party Content

**Asset:** SteampunkUI by Gentleland (https://assetstore.unity.com/packages/2d/gui/icons/steampunkui-238976)
* **Used For:** Panel frames, buttons and the journal and inventory look.

**Asset:** Free Ui Pack by Valley Land Games (https://assetstore.unity.com/packages/2d/gui/icons/free-ui-pack-170878)
* **Used For:** Extra UI sprites for slots and buttons.

### Our Contribution

Uliana made `MainMenu.cs`, `MenuButtonGlow.cs`, `MenuState.cs` (one place that tracks whether any menu is open), `ItemInfoPanel.cs` (item stats panel that slides in next to the inventory) and `JournalToast.cs` (slide-in notification card), and laid out and styled all of these screens.

## Inventory

### Overview

A grid inventory (Tab) with a 6-slot hotbar (1–6). Items can take up more than one cell (e.g. a 1×3 sword). You drag items anywhere on their icon to move them, they can't overlap, and a frame shows each item's full size. Clicking an item opens its info panel with stats and a description, with a button to its journal page.

### Third-Party Content

**Asset:** Free Food icons by Angelina Avgustova (https://assetstore.unity.com/packages/2d/gui/icons/free-food-icons-133577)
* **Used For:** Food item icons (e.g. meat).

**Asset:** RPG icons free starter pack by icreatepixels (https://assetstore.unity.com/packages/2d/gui/icons/rpg-icons-free-starter-pack-245521)
* **Used For:** Item icons (bones, bottles, tools).

**Asset:** HD icons pack LITE by Mori no oku no kakurezato (https://assetstore.unity.com/packages/2d/gui/icons/hd-icons-pack-lite-321591)
* **Used For:** Item icons (fang, potions, herbs).

### Our Contribution

James created the base inventory (`Inventory.cs`, `Slot.cs`, `HotbarSlot.cs`, `Item.cs`). Uliana reworked it into the 8×5 grid with multi-cell items: the cell-blocking logic in `Inventory.cs`, drag and drop (`InventoryDrag.cs`, `SlotDrag.cs`), the item footprint frame (`SlotFootprint.cs`), stacking and hotbar fixes, and `FoodItem.cs`. Part of the grid cell logic was written with AI help (see Uliana's AI declaration below).

## Journal & Map

### Overview

**Journal (J):** tabs for Notes, Enemies, Materials, Crafting, Weapons and Quests. New entries show a red NEW! tag and a "Journal updated" card. Picking up an item adds its page automatically, using a hand-written lore page if the item has one.

**Map (M):** a parchment map drawn from the terrain, with forests drawn as ink trees, the player icon that turns with the player, zoom and drag, and pins you can place by left-clicking and remove by right-clicking. Places start hidden. When the player first comes close to a building or village, it is drawn on the map with its own icon, a "Map updated" card slides in, and the place's lore page is added to the journal's Notes tab. Left-clicking a pin or a found place tracks it (the tracked icon shows slightly bigger), and clicking it again stops tracking. The tracked target is shown on a compass bar at the top of the screen, which turns with the player and points towards it.

### Third-Party Content

**Asset:** Fantasy Map Assets Pack Lite by Amanz (https://assetstore.unity.com/packages/2d/gui/fantasy-map-assets-pack-lite-259318)
* **Used For:** Map paper, tree drawings, compass and pin icons. `ZoomAndPan.cs` in that folder comes from the pack.

### Our Contribution

Uliana wrote `JournalEntry.cs`, `JournalUI.cs`, `JournalToast.cs`, `MapUI.cs`, `MapMarker.cs`, `MapForests.cs` (draws the forests from the terrain's painted trees), `MapZoom.cs` and `MapPins.cs`. Discovery (`MapDiscovery.cs`, `MapPlaceIcon.cs`): each place has a reach radius. Reaching it for the first time draws it on the map, shows a card and unlocks its lore entry, and the map redraws when something new is found. Tracking (`MapPins.cs`): left click a pin or found place to track it, click again to stop, and the tracked one is shown larger. `MapUI.MapToWorld` turns a map position back into a world position for the compass. Compass bar: shows the directions and the tracked target at the top of the screen

## Quests

### Overview

Quests live in the journal's Quests tab with a task list. A tracker on screen shows the pinned quest, and tasks tick off on their own when you pick up an item, reach a place or kill a target.

### Third-Party Content

None.

### Our Contribution

Uliana built the quest system: `Quest.cs`, `QuestLog.cs`, `QuestTracker.cs`, `QuestPinButton.cs`, and the task triggers `QuestTaskCollect.cs`, `QuestTaskOnReach.cs` and `QuestTaskOnDeath.cs`. Cole wrote the story quests that use it.

## Crafting

### Overview

A crafting page in the journal lists recipes. If you have the ingredients you can craft the item, and the ingredients are removed from the inventory.

### Third-Party Content

None (uses the icons listed under Inventory).

### Our Contribution

Uliana wrote `Recipe.cs` (recipe assets), `Crafting.cs` (checks and safely removes ingredients) and `CraftingPage.cs` (the UI).

## Wildlife & Day/Night

### Overview

Rabbits, squirrels, wolves and bears spawn in areas around the map. Rabbits and squirrels wander and run from the player. Wolves and bears chase and bite; you can block, parry or roll their attacks. Killing an animal puts loot straight into the inventory (meat, fur, bones, hide, fangs), with rare drops like a Rabbit's Foot or Bear Claw. A day/night cycle turns the sun, darkens the world and adds moonlight. At night, fireflies come out in some areas; they blink, light up the grass, and can be caught (some need a jump).

### Third-Party Content

**Asset:** White Rabbit by Niwashi Games (https://assetstore.unity.com/packages/3d/characters/animals/white-rabbit-138709)
* **Used For:** Rabbit model and animations.

**Asset:** FREE Stylized Bear - RPG Forest Animal by Blink (https://assetstore.unity.com/packages/3d/characters/animals/free-stylized-bear-rpg-forest-animal-228910)
* **Used For:** Bear model and animations.

**Asset:** Realistic Furry Wolf (FREE sample REALISTIC FOREST ANIMALS) by Rip Vertices Studio (https://assetstore.unity.com/packages/3d/characters/animals/realistic-furry-wolf-free-sample-realistic-forest-animals-311465)
* **Used For:** Wolf model and animations (built-in pipeline version).

**Asset:** Furry Squirrel - FurBrush Showcase (URP + HDRP) by Rip Vertices Studio (https://assetstore.unity.com/packages/3d/characters/animals/mammals/furry-squirrel-furbrush-showcase-urp-hdrp-393316)
* **Used For:** Squirrel model and animations (we use the base mesh with a Standard material, not the fur shader).

**Asset:** Free RPG Hunting Game Icons by Free Game Assets / CraftPix (https://free-game-assets.itch.io/free-rpg-hunting-game-512512-icons)
* **Used For:** Animal drop icons (meat, fur, bone, hide, fang, claw, tails).

**Asset:** Free Alchemical Ingredient Icons Pack by Free Game Assets / CraftPix (https://free-game-assets.itch.io/free-alchemical-ingredient-icons-pack)
* **Used For:** Firefly icon.

**Asset:** Free RPG Wing Game Icons by Free Game Assets / CraftPix (https://free-game-assets.itch.io/free-rpg-wing-game-icons)
* **Used For:** Spare icons for future items.

### Our Contribution

The models and animation clips come from the packs. Uliana wrote all of the behaviour: `AnimalAI.cs` (wander, flee, chase, bite through `PlayerDefence` so block and parry work), `AnimalDrops.cs` (random loot with drop chances), `AnimalSpawner.cs` (weighted random spawns per area, gradual fill, respawn after kills), `DayNight.cs` (sun, ambient light, moon, `IsNight` for other scripts) and `FireflySwarm.cs`. Uliana also made the animal prefabs: own animators without the packs' demo transitions, fitted colliders, and material fixes so the URP and HDRP assets render in our built-in pipeline.

## Character Creation & Player Characters

### Overview

Pressing New Game takes you to the character creator. You can choose your name, class, keepsake and appearance (body, skin, eyes, hair and outfit) before starting Main Game. The model updates as you change things, and you can drag it to turn it around. Your class sets your starting health, stamina and items. In the game there are male and female player models with directional movement and combat animations, and weapons sit in the character's hand and move with the animations.

### Third-Party Content

**Asset:** Universal Base Characters by Quaternius (https://quaternius.itch.io/universal-base-characters)
* **Used For:** The male and female player bodies, heads and hairstyles. CC0.

**Asset:** Modular Character Outfits - Fantasy by Quaternius (https://quaternius.itch.io/modular-character-outfits-fantasy)
* **Used For:** The Ranger and Peasant clothes the player wears. CC0.

**Asset:** Universal Animation Library by Quaternius (https://quaternius.itch.io/universal-animation-library)
* **Used For:** Player movement animations, the jump attack, the hit flinch, death and the sword idle used to hold the sword steady. CC0.

**Asset:** KayKit Character Animations by Kay Lousberg (https://kaylousberg.itch.io/kaykit-character-animations)
* **Used For:** Strafing and walking backwards animations. CC0.

More detail is in the [character and animation credits](Assets/Third%20Party%20Imports/Quaternius/README.md) and the [source links](docs/character-animation/asset-selection.md).

### Our Contribution

Kartik made the character creator (`CharacterCreator.cs`, `CharacterAppearance.cs`), saving the choices and loading the character into the game with the right stats and equipment (`PlayerCharacterLook.cs`), the player prefabs, the preparation tools (`PrepareRangerCharacters.cs`) and the animation setup. Some of this had AI help, see Kartik's AI assistance below. The packs only have one face and two outfits, so the options are limited to those, and the colour options tint the textures so they can't make them lighter. The [character creator notes](docs/character-animation/character-creator.md), [animation notes](docs/character-animation/README.md) and [character preparation notes](docs/character-animation/character-preparation.md) have more detail.

## Combat

### Overview

Third-person melee combat with swords and axes. You can do light attacks and combos, heavy attacks, jump, sprint and crouch attacks, and a weapon art (G) that uses a lot of stamina. You can block (hold right click), parry with a timed tap, and roll (Q). A good parry staggers the enemy so you can riposte, and hitting an enemy from behind does a backstab. Lock-on (middle click or C) keeps the camera on one enemy. Enemies and animals fight back through the same block, parry and roll system, and the vampire in the church is the first boss, with a health bar, music and doors that close during the fight. You can also wear armour to take less damage.

### Third-Party Content

**Asset:** Universal Animation Library 2 by Quaternius (https://quaternius.itch.io/universal-animation-library-2)
* **Used For:** The sword attacks, weapon art, blocking, parrying, guard break and knockback animations. CC0.

**Asset:** Low Poly Medieval Weapons by Quaternius (https://quaternius.itch.io/lowpoly-medieval-weapons)
* **Used For:** The sword and other weapons the player holds. CC0.

**Asset:** Vampire Rigged 3D by Zain.2407 (https://sketchfab.com/3d-models/vampire-rigged-3d-1e543399464e4f5180c5d2f3486d3cd4)
* **Used For:** The vampire boss in the church. CC BY 4.0.

**Asset:** Solus the Knight by manoeldarochadeoliveira (https://www.cgtrader.com/free-3d-models/character/man/solus-the-knight-low-poly-character)
* **Used For:** The Solus Armour set. CGTrader Royalty Free.

**Asset:** Crusader with a club by dremorn (https://www.cgtrader.com/free-3d-models/character/man/crusader-with-a-club)
* **Used For:** The Crusader Mail armour set. CGTrader Royalty Free.

**Asset:** Iron Juggernaut by IronSpearStudio (https://www.cgtrader.com/free-3d-models/character/fantasy-character/iron-juggernaut-game-ready-free)
* **Used For:** The Juggernaut armour set. CGTrader Royalty Free.

**Asset:** Free Low Poly Fantasy RPG Weapons by PurePoly (https://www.cgtrader.com/free-3d-models/military/other/free-low-poly-fantasy-rpg-weapons)
* **Used For:** Imported for more weapons the blacksmith can sell later, not in the game yet. CGTrader Royalty Free.

**Asset:** Knight Armor & Medieval Weapons by Stuffin3D (https://stuffin3dcom.itch.io/free-knight-armor-medieval-weapons-3d)
* **Used For:** The Great Helm and Dwarf Warrior Helmet. CC0.

**Asset:** Impact Sounds and RPG Audio by Kenney (https://kenney.nl/assets/impact-sounds, https://kenney.nl/assets/rpg-audio)
* **Used For:** Hit, block, parry and roll sounds, and parts of the victory and death stings. CC0.

**Asset:** Swishes Sound Pack by artisticdude (https://opengameart.org/content/swishes-sound-pack)
* **Used For:** Sword swing and claw swipe sounds. CC0.

**Asset:** Monster Sound Pack by Ogrebane (https://opengameart.org/content/monster-sound-pack-volume-1)
* **Used For:** The vampire's growls and shrieks. CC0.

**Asset:** Boss Battle Music by Juhani Junkala (https://opengameart.org/content/boss-battle-music)
* **Used For:** The vampire boss music. CC0.

The full credits, licences and what we changed are in the [weapon credits](Assets/Third%20Party%20Imports/Quaternius/MedievalWeapons/README.md), [vampire credits](Assets/Third%20Party%20Imports/Sketchfab/Vampire/README.md), [CGTrader credits](Assets/Third%20Party%20Imports/CGTrader/README.md), [Stuffin3D credits](Assets/Third%20Party%20Imports/Stuffin3D/README.md) and [audio credits](Assets/Third%20Party%20Imports/Audio/README.md).

### Our Contribution

Kartik made most of the combat: health, weapon stats and attacks (`PlayerCombat.cs`, `Health.cs`), blocking, parrying and rolling (`PlayerDefence.cs`), lock-on, the combat animations, the enemies, the vampire boss, the combat sounds and armour (`Armour.cs`, `PlayerArmour.cs`). James connected the weapons to the inventory so the equipped item sets the weapon's stats, and Cole added food drops when enemies die. The [combat guide](docs/combat/README.md), [boss notes](docs/combat/boss-fight.md) and [armour notes](docs/combat/armour.md) explain how they work and how to change them.

## Storyline & NPCs

### Overview
    
Describe the feature here

### Third-Party Content

List any assets below, in the following format:

**Asset:** Asset Name by Asset Author (link)
* **Used For:** Describe what the asset was used for.

### Our Contribution

Describe what we did, specifically. Use script names, etc.

## Terrain & Physical Environment

### Overview

The player spawns at a mysterious teleportation monument within sight of a village. The village has several buildings and NPCs, including a blacksmith's shop where the player can start their first quest.

A path leads from the village to a lake and a small lakeside settlement, where a family lives and farms. Along the way, the forest gets denser and the trees more varied. At the settlement, a father asks the player to help save his daughter.

Past the settlement, the path continues to an old church. The landscape briefly shifts back to the open forest around the starting village, then returns to the denser woods. At the church, the player faces the area's final boss, a vampire, to rescue the daughter.

Players who explore the woods can find a hidden cabin, home to a potion maker NPC.

The environment is built with terrain stamps, textures, materials, trees, grass, bushes and rocks from various asset packs.

### Third-Party Content

**Asset:** Terrain Asset Pack | Terrain Sample by Unity Technologies (https://assetstore.unity.com/packages/3d/environments/landscapes/terrain-asset-pack-terrain-sample-145808)
* **Used For**: Terrain Tools, Terrain Stamps and Brushes, Terrain Textures, Terrain Vegetation

**Asset:** Free Medieval Village Pack Vol.1 by MyDreamGameStudio (https://assetstore.unity.com/packages/3d/environments/fantasy/free-medieval-village-pack-vol-1-374316)
* **Used For**: Village content including buildings and some props.

**Asset:** Tree Collection Pack 2017 by ALIyerEdon (https://assetstore.unity.com/packages/3d/vegetation/trees/tree-collection-pack-2017-76974#content)
* **Used For:** Two tree prefabs used in the Village biome, grass used throughout.

**Asset:** Blacksmith by 3DForge (https://assetstore.unity.com/packages/3d/environments/fantasy/blacksmith-46265)
* **Used For:** Buildings, fences, and stables at the lakeside settlement.

**Asset:** Procedural Water Shader by Pedro Verpha (https://assetstore.unity.com/packages/vfx/shaders/procedural-water-shader-353486)
* **Used For:** Water texturing for Lake

**Asset:** Flooded Grounds by Sandro T (https://assetstore.unity.com/packages/3d/environments/flooded-grounds-48529)
* **Used For:** Trees and vegetation in Lake environment and Church environment, Church building & props, Potionmaker Hut building and props.

**Asset:** Altar Ruins Free by Underhill Labz (https://assetstore.unity.com/packages/3d/environments/fantasy/altar-ruins-free-109065)
* **Used For:** Teleportation Monument

### Our Contribution

The environment's raw materials (terrain textures, stamps, trees, grass, rocks and building models) come from third-party asset packs. The environment itself was built by hand. We did not import a pre-made scene or model. All of the following was done by us:

- **Terrain:** sculpted the height map and shaped hills and valleys with brushes and stamps
- **Texturing:** painted ground textures by hand to define paths, clearings and the two biomes
- **Layout:** placed every building, and designed the village, lakeside settlement, church and cabin to fit the story
- **Paths:** built the routes that connect each location and guide the player through the quest
- **Water:** created and shaped the lake
- **Vegetation:** placed the trees, bushes, grass and rocks, varying how dense they are to mark the change between biomes

In short, the assets are the building blocks and the world is our design.

# Our contribution

## Uliana

I worked on the player's core systems and most of the game's UI. In short:

- **Movement and stats:** the first playable prototype, with third-person movement, the camera, sprinting, jumping and crouching, and the health, hunger and stamina bars
- **Player UI:** main menu, shared menu rules (mouse unlock, no attacking in menus), item info panel, slide-in notification cards and the overall UI styling
- **Inventory:** rebuilt James' inventory into an 8×5 grid with multi-cell items, drag and drop from any part of an item, and stacking and hotbar fixes
- **Journal:** a book with tabs that fills itself in as you discover items, with NEW! tags and lore pages, plus the quest system and crafting page
- **Map:** a parchment map generated from the terrain, with drawn forests, zoom and drag, and placeable pins. Buildings appear on the map when you first reach them, with a "Map updated" card and a lore page in the journal. Pins and found places can be tracked and shown on a compass bar at the top of the screen
- **Wildlife and world:** animals that spawn in areas and flee or hunt the player, stronger at night with night-only bosses, animal drops with rare loot, a day/night cycle and catchable fireflies

The sections below go into each feature in more detail.

### AI assistance

I used Claude Code with Claude Opus 5.5 on medium for help with the inventory grid. In the earlier version of the inventory, cells under multi-cell items disappeared, and items could only be moved by grabbing one specific corner. I struggled to fix the cell maths behind this, so I used AI as assistance.

In `Assets/Scripts/Inventory/Inventory.cs` it helped with `RefreshBlocked`, `CheckValidSlotForItem`, `IsCellFree` and `GetOwner`: working out which cells an item covers, keeping those cells instead of hiding them, and checking whether an item fits. In `Assets/Scripts/Inventory/InventoryDrag.cs` it helped with `GetTargetSlot` and `NearestCell`, so an item can be grabbed from any of its cells and dropped on the cell under the mouse. I reviewed the generated code and adapted it to our goals and to the existing slot, hotbar and stacking logic.

The snippets are marked with comments in the scripts. I'm responsible for these parts in the group and for understanding how they work.

## Cole

## James

## Kartik (kartikeyapro1)

I worked on combat and the player character. In short:

- **Character creator:** picking your name, class, keepsake and look, saved and loaded into Main Game with the right stats and starting items
- **Player characters and animation:** the male and female player prefabs, their movement and combat animations, and weapons held in the hand
- **Combat:** light, heavy and jump attacks, weapon arts, blocking, parrying, rolling, ripostes, backstabs, lock-on and combat sounds
- **Enemies and the vampire boss:** enemy AI and the boss fight in the church, with a health bar, music and doors that close during the fight
- **Armour:** three armour sets and two helmets you can wear from the inventory, which cut the damage you take

Each of these has its own section above.

### AI assistance

I used Claude Code in VS Code with Claude Opus 5.5 on medium for help with the mesh preparation and loading the selected character into gameplay. I struggled with those parts and copied the generated snippets into the project.

In `Assets/Editor/PrepareRangerCharacters.cs`, I used it to help keep just the head from the base mesh and get the clothes working on the same skeleton, including the bone mapping and bind poses. In `Assets/Scripts/Player/Character Selector/PlayerCharacterLook.cs`, it helped with loading the new model first, pointing the animation scripts at it and waiting for the inventory before giving items. I copied those marked snippets from its answers and added them to the project.

I've put the prompts and explanations next to the snippets and checked the wording against my Claude Code messages. I'm responsible for these parts in the group and for understanding how they work.
