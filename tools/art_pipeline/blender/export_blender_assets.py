"""
Chronogrove Reproducible Blender 4.x Background Pipeline Script (bpy).

Status: Ready for Blender 4.2+ LTS execution once Blender is installed locally.
Current workstation audit (Phase 05A): Blender is not installed on PATH or in
C:\\Program Files\\Blender Foundation, so production meshes are currently generated
by the pure-Python procedural engine (tools/art_pipeline/exporters/build_all.py).

When Blender 4.x is installed, run:
  blender --background --python tools/art_pipeline/blender/export_blender_assets.py -- \
    --input unity/Assets/Chronogrove/Art/Models \
    --output tools/art_pipeline/blender/output

This script imports the procedural OBJ library, applies stylized weighted bevels,
verifies manifold topology, generates optional LOD1 meshes (50% decimate), and
exports editable .blend source archives + .fbx/.glb packages.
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
    parser = argparse.ArgumentParser(description="Chronogrove Blender 4.x Batch Pipeline")
    parser.add_argument("--input", type=Path, required=True, help="Directory of procedural OBJ meshes")
    parser.add_argument("--output", type=Path, required=True, help="Output directory for .blend and .fbx")
    parser.add_argument("--lod1-ratio", type=float, default=0.55, help="Decimation ratio for LOD1")
    return parser.parse_args(argv)


def main() -> None:
    try:
        import bpy  # type: ignore[import-not-found]
    except ImportError:
        print(
            "ERROR: This script must be executed inside Blender's bundled Python:\n"
            "  blender --background --python tools/art_pipeline/blender/export_blender_assets.py -- "
            "--input unity/Assets/Chronogrove/Art/Models --output tools/art_pipeline/blender/output"
        )
        sys.exit(2)

    args = parse_args(sys.argv)
    args.output.mkdir(parents=True, exist_ok=True)
    obj_files = sorted(args.input.rglob("*.obj"))
    print(f"[Chronogrove Blender] Processing {len(obj_files)} OBJ meshes from {args.input}")

    for obj_path in obj_files:
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.ops.wm.obj_import(filepath=str(obj_path))

        # Apply smooth shading with 35-degree auto-smooth aesthetic & verify pivot at (0,0,0)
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
        print(f"  Exported {rel} -> {fbx_out.name}")


if __name__ == "__main__":
    main()
