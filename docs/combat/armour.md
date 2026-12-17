# Armour

Armour cuts down the damage enemies do to you. You can wear one full set and one helmet at the
same time. A full set swaps your whole character for the armoured model, and a helmet sits on
your head and hides your hair. Nobody starts with armour (Cole's idea), so you get it from the
blacksmith.

## Wearing it

Open the inventory, hover over an armour piece and press **7**. It comes out of the grid and goes
in the Armour or Helmet box on the left of the inventory, so it isn't taking up space any more.
Under the boxes it shows your total damage reduction. To take it off, hover over its box and
press 7 again and it goes back in the grid. If the grid is too full for it, it stays on and you
get an "Inventory full" message. Putting on a new set while you're wearing one swaps them over.
Clicking a box shows the piece's stats like any other item.

The boxes are made by Player Armour when the game starts by copying one of the inventory slots,
so they look the same as the rest of the inventory and work in every scene without setting
anything up. If they're in the wrong place, change **Boxes Offset** on Player Armour.

To test armour, fill the **Give On Start** list on the **Player Armour** component on the Player
(Tools > Portaland > Add Armour To Player does it for you) and it goes in your inventory when
the game starts. Empty it again before committing the scene.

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

## Equip load

Weight works like equip load in Elden Ring. Your set's weight and your helmet's weight add up,
and the total decides how well you can roll:

| Load | Total weight | Roll | Roll stamina |
| --- | --- | --- | --- |
| Light | under 8 | normal | normal |
| Medium | 8 to under 15 | 15% slower | 25% more |
| Heavy | 15 or more | 35% slower | 60% more |

The roll still lasts the same time, so a slower roll also goes less far. With what we have,
Crusader Mail on its own is light, Crusader with a helmet or Solus on its own is medium, and
Solus with a helmet or anything with the Juggernaut is heavy. So the heavier sets block more
damage but make you worse at dodging, which is the point.

Your load shows under the armour boxes in the inventory. The numbers are all under "Equip load"
on Player Armour if they need tuning. Only the roll changes for now, sprinting and stamina
regen are the same in any armour.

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
Juggernaut's bonus. The only change to Uliana's inventory is one small function, `PutBack`, which
puts armour back in the grid when you take it off without counting as picking it up, so it
doesn't tick collect quests or the journal again.

## Credits

The models aren't ours. The Solus, Crusader and Juggernaut models and the fantasy weapons are
from CGTrader under their Royalty Free licence. The helmets are from Stuffin3D and are CC0. The
creators and links are in `Assets/Third Party Imports/CGTrader/README.md` and
`Assets/Third Party Imports/Stuffin3D/README.md`, and they all need to go in the game's credits.

## Still to do

- Prices at the blacksmith. All 3 sets and both helmets are in the blacksmith's shop now, but
  they're free (one of each) until Cole and I decide what they should cost.
