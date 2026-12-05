# Character creator

When you press New on the main menu you now go to a character creator before the game starts.
It's based on the Elden Ring one. You pick an origin and then how your character looks, and
Begin takes you into Main Game as that character.

## What you can choose

On the Origin page you type a name and pick a class, a keepsake, and your height and build.

The class sets your health and stamina and your starting weapon. The Knight has 120 health and
90 stamina and starts with a sword, the Ranger has 95 health and 120 stamina and starts with an
axe, and the Wanderer has 105 of both and starts with a sword and two healing potions. You start
holding your weapon and it's already on hotbar 1. The keepsake is one extra thing to start with:
two healing potions, five apples or three crafting herbs.

At the moment you get your starting items every time Main Game loads, including after you die.
That's because we don't have a save system yet, so dying reloads the scene and the inventory
starts empty again. It also means your potions refill when you die, a bit like the Estus Flask.
Once we have saving, the items should only be given once on a new game.

On the Appearance page you pick male or female, light or dark skin and a skin tint, eye
colour, a hairstyle and hair colour, a beard (male only), and your outfit. The outfit is split
into top, legs and boots, and each one can be Ranger or Peasant, so you can mix them. You can
also put the hood up or down, take the shoulder pads off, pick one of the two colour schemes
and tint the clothes.

Randomise changes your looks but keeps your name, class and size.

## How it works

Begin saves everything to PlayerPrefs. When Main Game loads, the `PlayerCharacterLook`
component on the Player reads it, swaps the default Ranger for your character, sets your
health and stamina for your class and gives you your starting items. If you go straight into
Main Game without making a character, you're just the normal Ranger.

The characters are `PlayerCharacterMale` and `PlayerCharacterFemale` in
`Assets/Art/Characters/Player`. Each one has every outfit piece and hairstyle on it already,
and `CharacterAppearance` turns the right ones on and sets the colours. If you drag one into a
scene you can change its Look in the Inspector and see it update without pressing Play.

The scripts are in `Assets/Scripts/Player/Character Selector`. The class stats and what each class and
keepsake gives are in `Origins.cs`. The actual items (sword, axe, potion, apple and the herbs)
are linked on the Player Character Look component, so moving the item files doesn't break it.

## Adding it to another scene

Tools → Portaland → Add Combat Player To Open Scene adds `PlayerCharacterLook` to the Player
along with the combat stuff. Main Game already has it.

## Limits

The free Quaternius packs only have one face and two outfits, so that's what we've got for
now. Colour tints can only make things darker or more coloured, not lighter, so you can't get
really pale hair. With light skin, bare arms on the Peasant top use the pack's own skin
texture because there isn't a light version of the body texture.

## Sources and AI assistance

The models, hair and outfit textures come from Quaternius; see the
[asset credits](../../Assets/Third%20Party%20Imports/Quaternius/README.md).
Kartik used Claude Code in VS Code with Claude Opus 5.5 on medium for the marked
mesh preparation and gameplay-loading snippets. These cover head extraction,
clothing bone mapping and bind poses in `PrepareRangerCharacters.cs`, and early
initialisation, model/Animator replacement and inventory timing in `PlayerCharacterLook.cs`.
Comments beside the snippets record the prompts used and explain their purpose.
See the [README disclosure](../../README.md#ai-assistance) for ownership and scope.
