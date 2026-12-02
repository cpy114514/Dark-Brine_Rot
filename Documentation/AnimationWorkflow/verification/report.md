# Blender and Unity animation workflow verification

The October 2026 setup check used Blender 5.2.2, Python 3.12, Unity 6000.3.23f1 and the Blender MCP addon. The connection exposed 21 configured Blender tools. [Workflow README](../README.md)

| Check | Result |
| --- | --- |
| Blender | The two-bone fixture supported pose edits, F-curve changes, playback and a 49-frame FBX export. The review captured four views. |
| Unity Generic import | Valid Generic Avatar, one clip, 30 transform curves at 24 FPS. [Import check](unity-generic-import.json) |
| Unity Humanoid import | The existing standing melee clip imported with a compatible Mixamo Avatar. An incompatible Sahur Avatar was rejected. [Import check](unity-humanoid-import.json) |
| Cleanup | The Blender fixture and Unity staging assets were removed. The source files retained their original hashes. [Environment record](environment-verification.json) |

The setup check used an isolated fixture and made no production animation or controller changes. Action reviews still check silhouette, timing, foot support, weapon contact and root motion in the actual scene. [Action sources and credits](../project-animation-context.md)
