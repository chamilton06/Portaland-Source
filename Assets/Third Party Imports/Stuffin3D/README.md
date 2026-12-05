# Stuffin3D models

These two helmets are from Stuffin3D's free Knight Armor & Medieval Weapons pack (https://stuffin3dcom.itch.io/free-knight-armor-medieval-weapons-3d). The models are by Stuffin3D (https://stuffin3d.com) and are released under CC0 1.0 Universal, so they're public domain and we don't technically have to credit them, but I'm doing it anyway and they should go in the game's credits too.

The Great Helm is here: https://stuffin3d.com/en/model/knight-great-helm and the Dwarf Warrior Helmet is here: https://stuffin3d.com/en/model/dwarven-helmet-hammered

The pack only came as GLB files, which Unity can't open without an extra package, so I converted the two helmets to OBJ so we didn't have to add one. The textures were huge so I shrank them to 1024, and their packed metal/roughness map got split into a metallic map and an occlusion map so they work with the Standard shader. The materials in Materials are ones I made for them. I only brought in the helmets because the rest of the armour pieces aren't rigged, so they'd clip through the body when you move.

Same as the CGTrader folder, don't edit these here. Our own prefabs are in Posessions/Armour/Models.
