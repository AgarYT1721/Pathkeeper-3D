# Teaser tile visuals

Hazard placement and upgrades now call TeaserHazardVisuals automatically. The URP surface uses object-local procedural cracks, so it follows tile rotation without stretched textures. Burn has molten channels; Freeze has icy reflective stone; Slow has wet dark stone; Poison and Curse have mist; Static has branching electrical arcs; Spike has a metal plate and nine rising steel spikes. Normal/immutable tiles retain their original material.

This is a real-time recreation of the Blender look, not a baked export of Blender shader nodes. No Blender files are needed in a player build. The shader is in Resources to retain it in builds. Glow is emissive; enable Bloom in the scene volume for a visible halo. Existing hazard damage, upgrade costs, and path rules are unchanged.

Adjust _Glow and Glow() in TeaserHazardVisuals.cs for intensity/colors. Mist is capped at 24 particles per tile. Static arcs update about 11 times per second. Spike geometry/materials are shared. Open the project in Unity 6000.3.16f1 and inspect Burn, Freeze, Poison, Static, Curse, Slow and Spike tiles in Play mode.
