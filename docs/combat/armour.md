# Armour

Armour cuts down the damage enemies do to you. You can wear one full set and one helmet at the
same time. A full set swaps your whole character for the armoured model, and a helmet sits on
your head and hides your hair. Nobody starts with armour (Cole's idea), so the plan is you buy
it from the blacksmith or find it.

## Wearing it

Open the inventory, hover over an armour piece and press **7**. Press 7 on it again to take it
off. Whatever you're wearing gets a small WORN tag in the corner of its slot. If you drop or
use up a worn piece it comes off by itself.

For now all the armour is put in your inventory when Main Game starts so we can test it. That's
the **Give On Start** list on the **Player Armour** component on the Player. Once the blacksmith
sells it, that list should be emptied.

## What there is

| Armour | Type | Damage reduction | Weight | Notes |
| --- | --- | --- | --- | --- |
| Crusader Mail | Full set | 20% | 7 | Medium armour, mail and a tabard |
| Solus Armour | Full set | 30% | 12 | Heavy plate |
| Juggernaut | Full set | 35% | 16 | Heaviest, and its mace fists give +20% damage |
| Great Helm | Helmet | 10% | 3 | |
| Dwarf Helmet | Helmet | 8% | 3.5 | |

A set and a helmet add together, then your class changes how good armour is for you. The
Knight gets 1.25x, the Wanderer 1.1x and the Ranger 1x. So a Knight in Solus Armour and a Great
Helm blocks (30 + 10) x 1.25 = 50% of damage. It can never go over 60% so you can't become
unkillable.

The Juggernaut is the only one with a damage bonus. Its fists have spiked maces built in, so
instead of hiding them I made the set make all your hits do 20% more. It stacks with ripostes
and backstabs.

Weight doesn't do anything yet. That's the next thing I want to add, so heavy armour makes you
roll slower and use more stamina, like equip load in Elden Ring.

## Holding the sword

While doing armour I also fixed the sword going through your body when you walk and through
your head when you sprint. When a weapon is out, your right arm now holds it steady at your
side instead of swinging it with the walk and run animations. It's a "Sword Arm" layer in
`RangerDirectional.controller` that only moves the right arm, and it sits under the Combat
layer so attacks, blocking and getting hit still take over the arm. The settings are under
"Holding the sword" on Player Combat Animation if you want to change how the arm is held.

## Files

The armour items are in `Assets/Data/Items/Armour`. Sets has the full sets, Helmets has the
helmets, Models has our prefab of each armour's model and Icons has the inventory pictures.
There's a README in there that explains how to make a new piece and how to add armour to a
shop.

The code is `Armour.cs` and `PlayerArmour.cs` in `Assets/Scripts/Combat/Armour`. Player Defence
calls `ReduceDamage` on every enemy hit and Player Combat uses `DamageMultiplier` for the
Juggernaut's bonus. Player Armour only uses the inventory's public functions, so none of
Uliana's inventory scripts were changed.

## Credits

The models aren't ours. The Solus, Crusader and Juggernaut models and the fantasy weapons are
from CGTrader under their Royalty Free licence. The helmets are from Stuffin3D and are CC0. The
creators and links are in `Assets/Third Party Imports/CGTrader/README.md` and
`Assets/Third Party Imports/Stuffin3D/README.md`, and they all need to go in the game's credits.

## Still to do

- Make armour weight slow you down and cost stamina.
- A light armour set, since there's only medium and heavy right now.
- Check the helmets line up on the head properly. You can move them with Helmet Offset,
  Rotation and Scale on the helmet item, even in Play mode.
- Cole adding the armour to the blacksmith, then emptying Give On Start.
