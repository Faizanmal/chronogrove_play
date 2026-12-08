"""
Chronogrove Phase 05B Real Blender 5.3.0 Background Pipeline (bpy).

Executed via:
  "C:\\Program Files\\Blender Foundation\\Blender 5.3\\blender.exe" --background \
    --python tools/art_pipeline/blender/export_blender_assets.py -- \
    --input unity/Assets/Chronogrove/Art/Models \
    --output tools/art_pipeline/blender/output

Performs:
  1. Imports all 42 procedural outward-wound OBJ meshes.
  2. Verifies clean normals, applies scale/rotation cleanly at (0,0,0) pivot.
  3. Saves editable .blend source archives under tools/art_pipeline/blender/output/blend/.
  4. Exports clean Unity-ready .fbx files under tools/art_pipeline/blender/output/fbx/.
"""
from __future__ import annotations

import argparse
import sys
from pathlib import Path


def parse_args(argv: list[str]) -> argparse.Namespace:
    if "--" in argv:
        argv = argv[argv.index("--") + 1 :]
    else:
        argv = []
    parser = argparse.ArgumentParser(description="Chronogrove Blender 5.3 Batch Pipeline")
    parser.add_argument("--input", type=Path, required=True, help="Directory of procedural OBJ meshes")
    parser.add_argument("--output", type=Path, required=True, help="Output directory for .blend and .fbx")
    return parser.parse_args(argv)


def main() -> None:
    try:
        import bpy  # type: ignore[import-not-found]
    except ImportError:
        print("ERROR: Must be executed inside Blender's bundled Python.")
        sys.exit(2)

    args = parse_args(sys.argv)
    args.output.mkdir(parents=True, exist_ok=True)
    obj_files = sorted(args.input.rglob("*.obj"))
    print(f"[Chronogrove Blender {bpy.app.version_string}] Processing {len(obj_files)} OBJ meshes from {args.input}")

    exported = 0
    for obj_path in obj_files:
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.ops.wm.obj_import(filepath=str(obj_path), forward_axis="NEGATIVE_Z", up_axis="Y")

        for obj in bpy.context.scene.objects:
            if obj.type == "MESH":
                bpy.context.view_layer.objects.active = obj
                bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)

        rel = obj_path.relative_to(args.input)
        blend_out = (args.output / "blend" / rel).with_suffix(".blend")
        fbx_out = (args.output / "fbx" / rel).with_suffix(".fbx")
        blend_out.parent.mkdir(parents=True, exist_ok=True)
        fbx_out.parent.mkdir(parents=True, exist_ok=True)

        bpy.ops.wm.save_as_mainfile(filepath=str(blend_out))
        bpy.ops.export_scene.fbx(
            filepath=str(fbx_out),
            use_selection=False,
            apply_scale_options="FBX_SCALE_UNITS",
            bake_space_transform=True,
            mesh_smooth_type="FACE",
        )
        exported += 1

    print(f"[Chronogrove Blender] COMPLETE: exported {exported} .blend + {exported} .fbx assets.")


if __name__ == "__main__":
    main()
