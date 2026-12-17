# Armour

Everything for the armour is in here. Sets has the full armour sets, Helmets has the helmets, Models has our prefab of each one's model, and Icons has the inventory pictures. You can wear one set and one helmet at the same time.

To sell armour at the blacksmith, open the blacksmith's Shop asset, add a trade offer and drag the armour item from Sets or Helmets into the reward list, then put whatever you want it to cost in the cost list. You don't need the prefab for that, the item already knows which model to use. When the player buys it, it just goes in their inventory and they wear it by hovering over it and pressing 7, which moves it into the Armour or Helmet box next to the inventory.

The prefabs in Models are our own versions of the downloaded models (the originals are in ThirdParty/CGTrader and ThirdParty/Stuffin3D and shouldn't be edited). They already have the bits we don't want hidden, like the Crusader's mace. If you want to change how an armour looks, change the prefab here, not the original.

To make a new set, right click in Sets and go Create > New Armour, set the damage reduction, weight and inventory size, and drag the model's prefab into Armour Model. The model has to be rigged as Humanoid or it won't work with our animations. A helmet is made the same way but with Slot set to Helmet, and it doesn't need a rig because it just sits on the head bone. Its Helmet Offset, Rotation and Scale move it around on the head, and you can tune them in Play mode because they save straight onto the item.
