#!/usr/bin/env python3
"""Convert every Assets/3d model/*.blend to a sibling .fbx via Blender's
background CLI.  Skips ones already converted.  Writes a log.
"""
import subprocess
import sys
from pathlib import Path

PROJECT = Path(r"C:\Users\User\unity\Dark Brine_Rot")
BLENDER = PROJECT / "Tools" / "blender" / "blender.exe"
SRC_DIR = PROJECT / "Assets" / "3d model"
LOG = PROJECT / "Temp" / "blend_to_fbx.log"


PY_EXPR = (
    "import bpy, sys;"
    "out = sys.argv[-1];"
    "bpy.ops.export_scene.fbx("
    "filepath=out, use_selection=False, apply_unit_scale=True,"
    "bake_space_transform=True, object_types={'MESH','ARMATURE'},"
    "use_mesh_modifiers=True, mesh_smooth_type='FACE', use_tspace=True)"
)


def convert(blend: Path) -> tuple[bool, str]:
    out = blend.with_suffix(".fbx")
    if out.exists() and out.stat().st_mtime > blend.stat().st_mtime:
        return True, f"skip (up-to-date): {out.name}"
    if not BLENDER.exists():
        return False, f"blender.exe missing: {BLENDER}"
    cmd = [str(BLENDER), "-b", str(blend), "--python-expr", PY_EXPR, "--", str(out)]
    try:
        proc = subprocess.run(
            cmd, capture_output=True, text=True, timeout=180, encoding="utf-8", errors="replace"
        )
        if proc.returncode != 0:
            return False, f"exit={proc.returncode}\nSTDOUT:\n{proc.stdout[-1500:]}\nSTDERR:\n{proc.stderr[-1500:]}"
        if not out.exists() or out.stat().st_size < 100:
            return False, f"fbx not written or too small ({out.stat().st_size if out.exists() else 0} bytes)\nSTDOUT:\n{proc.stdout[-1500:]}"
        return True, f"OK {out.name} ({out.stat().st_size // 1024} KB)"
    except subprocess.TimeoutExpired:
        return False, f"TIMEOUT after 180s on {blend.name}"
    except Exception as e:
        return False, f"EX: {e!r}"


def main():
    LOG.parent.mkdir(exist_ok=True)
    LOG.write_text("", encoding="utf-8")
    blends = sorted(SRC_DIR.rglob("*.blend"))
    print(f"found {len(blends)} .blend")
    ok = 0
    with LOG.open("w", encoding="utf-8") as log:
        for b in blends:
            success, msg = convert(b)
            status = "OK " if success else "FAIL"
            line = f"{status} {b.relative_to(PROJECT)} -> {b.with_suffix('.fbx').name} | {msg}\n"
            print(line.strip())
            log.write(line)
            if success:
                ok += 1
    print(f"\n{ok}/{len(blends)} converted")
    return 0 if ok == len(blends) else 1


if __name__ == "__main__":
    sys.exit(main())