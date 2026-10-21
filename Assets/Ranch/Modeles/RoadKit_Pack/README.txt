ROAD KIT (modular low-poly roads) - how to use
================================================
Models/   4 tiles (FBX, meters, +Z up):
  Road_Straight  8 x 8 m, along X, origin at the center
  Road_Curve90   90 deg curve, centerline radius 8 m, origin at the arc center (tile corner), footprint 12 x 12 m
  Road_T         16 x 16 m, main road along X, side road toward -Y, origin at the center
  Road_Cross     16 x 16 m, origin at the center
  Place them on a 4 m grid, rotations in 90 deg steps.

Every tile has 6 material slots:
  0 road surface  <- THIS ONE IS SWAPPED to change the markings (see Textures/Surface)
  1 M_Road_Concrete  2 M_Road_Palette  3 M_Road_Dirt  4 M_Road_SidewalkRelief  5 M_Road_Slab   (same on every tile)

Textures/Surface/ = the swappable road-surface materials (asphalt + painted markings, white or yellow). Name = material name:
  M_Road_*      work on straight AND curve tiles:
                Plain, EdgeOnly, Solid_White/Yellow, Broken_White/Yellow, Double_White/Yellow
  M_Straight_*  straight tiles ONLY: Zebra, StopLine, Arrow_Left/Right/Straight, and arrows combined with a center line
                (Arrow_<Left|Right|Straight>_<Solid|Broken|Double>_<White|Yellow>; no left arrow with Solid/Double lines)
  M_Junction_*  T and cross tiles: Cross_Marked / Cross_Plain, T_Marked / T_Plain
Texture UVs: straights u along the road, v across; curve: u along the arc; junctions: planar top view.
Right-hand traffic. Markings are in the textures, not in the meshes.

Unity setup:
  1. Copy this folder into Assets/. In each FBX > Materials tab, use External Materials and extract/create materials.
  2. Create one material per texture (name = texture name without the leading "T_"), Base Map = the PNG.
  3. Textures: sRGB, mipmaps ON, anisotropic filtering 4-8, wrap mode Repeat (concrete, dirt, relief) / Clamp (surface).
  4. Put a tile prefab in the scene and drag another material from Textures/Surface onto its slot 0.
Not yet tested in Unity.
