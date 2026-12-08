"""
Chronogrove Master Stylized Color Palette Atlas Generator (Enchanted Miniature Engineering).

Generates deterministic 512x512 PNG textures (Albedo _D and Material Mask _M) using pure Python
zlib/struct (zero external Pillow dependency) with subtle handcrafted tonal gradients inside each
64x64 swatch cell so stylized meshes read as tactile miniature ceramics, sunlit stone, timber,
emerald foliage, turquoise water, and luminous ancient brass.
"""
from __future__ import annotations

import math
import struct
import zlib
from pathlib import Path
from typing import Dict, Tuple

ATLAS_SIZE = 512
GRID_DIM = 8
CELL_PX = ATLAS_SIZE // GRID_DIM  # 64 px per swatch

# (grid_col, grid_row) -> (name, (R, G, B), metallic_0_255, smoothness_0_255, emission_0_255)
PALETTE_SWATCHES: Dict[str, Tuple[int, int, Tuple[int, int, int], int, int, int]] = {
    # Row 0: Stone, Cliffs & Ruins
    "stone_limestone": (0, 0, (148, 138, 124), 0, 65, 0),
    "stone_warm": (1, 0, (186, 172, 150), 0, 75, 0),
    "stone_shadow": (2, 0, (96, 88, 80), 0, 50, 0),
    "stone_ruins": (3, 0, (164, 158, 144), 0, 70, 0),
    "basalt_dark": (4, 0, (56, 52, 58), 10, 60, 0),
    "basalt_rim": (5, 0, (86, 74, 72), 10, 65, 0),
    "bedrock_slate": (6, 0, (112, 108, 104), 0, 55, 0),
    "cliff_under": (7, 0, (108, 96, 86), 0, 45, 0),
    # Row 1: Soils, Earth & Scorched
    "arid_ochre": (0, 1, (202, 156, 106), 0, 40, 0),
    "arid_crack": (1, 1, (146, 104, 68), 0, 35, 0),
    "fertile_loam": (2, 1, (124, 92, 66), 0, 55, 0),
    "fertile_rich": (3, 1, (98, 72, 50), 0, 60, 0),
    "scorched_char": (4, 1, (54, 46, 44), 0, 30, 0),
    "scorched_ember": (5, 1, (196, 74, 38), 0, 50, 110),
    "volcanic_ash": (6, 1, (116, 110, 114), 0, 35, 0),
    "wet_mud": (7, 1, (82, 92, 76), 0, 115, 0),
    # Row 2: Vegetation & Ecology
    "meadow_sage": (0, 2, (108, 178, 78), 0, 55, 0),
    "meadow_sunlit": (1, 2, (152, 212, 104), 0, 60, 0),
    "forest_deep": (2, 2, (54, 124, 68), 0, 55, 0),
    "forest_canopy": (3, 2, (76, 154, 82), 0, 60, 0),
    "wetland_moss": (4, 2, (74, 144, 112), 0, 85, 0),
    "wetland_reed": (5, 2, (128, 166, 94), 0, 65, 0),
    "moss_guardian": (6, 2, (88, 162, 86), 0, 65, 0),
    "flower_gold": (7, 2, (244, 206, 86), 0, 70, 0),
    # Row 3: Water, Ice & Frost
    "water_turquoise": (0, 3, (46, 196, 214), 0, 225, 0),
    "water_deep": (1, 3, (28, 132, 168), 0, 235, 0),
    "water_foam": (2, 3, (232, 250, 255), 0, 160, 20),
    "permafrost_ice": (3, 3, (172, 216, 238), 0, 185, 0),
    "snow_fresh": (4, 3, (236, 244, 252), 0, 120, 0),
    "frost_crystal": (5, 3, (132, 198, 236), 0, 210, 35),
    "ripple_spirit": (6, 3, (74, 216, 238), 0, 230, 85),
    "mist_glass": (7, 3, (194, 232, 244), 20, 230, 25),
    # Row 4: Wood, Settlements & Craft
    "wood_timber": (0, 4, (138, 92, 56), 0, 65, 0),
    "wood_warm": (1, 4, (172, 118, 72), 0, 75, 0),
    "wood_dark": (2, 4, (92, 62, 40), 0, 55, 0),
    "roof_terracotta": (3, 4, (198, 102, 68), 0, 70, 0),
    "roof_slate": (4, 4, (86, 104, 124), 0, 80, 0),
    "plaster_cream": (5, 4, (238, 226, 202), 0, 60, 0),
    "cloth_sail": (6, 4, (242, 236, 220), 0, 45, 0),
    "window_warm": (7, 4, (255, 214, 112), 0, 120, 210),
    # Row 5: Ancient Metals, Brass & Energy
    "brass_ancient": (0, 5, (206, 164, 82), 210, 175, 0),
    "bronze_aged": (1, 5, (142, 114, 72), 185, 145, 0),
    "copper_patina": (2, 5, (92, 168, 148), 160, 130, 0),
    "iron_forged": (3, 5, (78, 84, 92), 200, 140, 0),
    "energy_gold": (4, 5, (252, 194, 52), 40, 200, 245),
    "energy_core": (5, 5, (255, 236, 148), 0, 220, 255),
    "solar_crystal": (6, 5, (248, 178, 56), 80, 235, 160),
    "thermal_core": (7, 5, (255, 118, 46), 40, 190, 230),
    # Row 6: Hazards, Blight, Wildfire & Semantics
    "wildfire_orange": (0, 6, (255, 92, 36), 0, 120, 235),
    "wildfire_yellow": (1, 6, (255, 214, 78), 0, 140, 255),
    "blight_violet": (2, 6, (146, 42, 172), 0, 95, 120),
    "blight_spore": (3, 6, (206, 98, 232), 0, 120, 190),
    "lava_magma": (4, 6, (248, 84, 28), 0, 140, 245),
    "valid_teal": (5, 6, (62, 214, 168), 0, 140, 160),
    "invalid_crimson": (6, 6, (226, 68, 76), 0, 120, 170),
    "disabled_gray": (7, 6, (124, 126, 132), 0, 45, 0),
    # Row 7: Accents, Relics & Companions
    "monolith_rune": (0, 7, (92, 226, 218), 40, 220, 225),
    "flower_coral": (1, 7, (238, 118, 108), 0, 70, 0),
    "flower_violet": (2, 7, (162, 128, 228), 0, 70, 0),
    "shell_stone": (3, 7, (118, 128, 108), 0, 75, 0),
    "ember_eye": (4, 7, (255, 188, 66), 0, 210, 250),
    "void_ring": (5, 7, (84, 118, 152), 80, 170, 85),
    "sky_gold": (6, 7, (234, 196, 106), 190, 180, 40),
    "highlight_white": (7, 7, (248, 248, 246), 0, 150, 0),
}


def swatch_uv(name: str, u_local: float = 0.5, v_local: float = 0.5) -> Tuple[float, float]:
    """Return Unity-space UV (origin bottom-left) inside a 64x64 swatch cell with safe margin."""
    col, row, _, _, _, _ = PALETTE_SWATCHES[name]
    pad = 0.14
    lu = pad + (1.0 - 2.0 * pad) * max(0.0, min(1.0, u_local))
    lv = pad + (1.0 - 2.0 * pad) * max(0.0, min(1.0, v_local))
    u = (col + lu) / GRID_DIM
    # PNG row 0 is top; Unity UV v=1 is top, v=0 is bottom
    v = 1.0 - (row + lv) / GRID_DIM
    return (round(u, 5), round(v, 5))


def _write_png_rgba(path: Path, width: int, height: int, pixels: bytearray) -> None:
    """Write a deterministic RGBA PNG using stdlib zlib + struct."""
    raw = bytearray()
    stride = width * 4
    for y in range(height):
        raw.append(0)  # Filter type 0 (None)
        row_start = y * stride
        raw.extend(pixels[row_start : row_start + stride])

    def chunk(tag: bytes, data: bytes) -> bytes:
        crc = zlib.crc32(tag + data) & 0xFFFFFFFF
        return struct.pack(">I", len(data)) + tag + data + struct.pack(">I", crc)

    ihdr = struct.pack(">IIBBBBB", width, height, 8, 6, 0, 0, 0)
    idat = zlib.compress(bytes(raw), level=9)
    png = b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", ihdr) + chunk(b"IDAT", idat) + chunk(b"IEND", b"")
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_bytes(png)


def generate_palette_atlases(textures_dir: Path) -> Dict[str, str]:
    """Generate T_Chronogrove_Palette_D.png (Albedo) and T_Chronogrove_Palette_M.png (R=Metal, G=Smooth, B=Emissive)."""
    albedo = bytearray(ATLAS_SIZE * ATLAS_SIZE * 4)
    mask = bytearray(ATLAS_SIZE * ATLAS_SIZE * 4)

    # Default neutral fill
    for i in range(0, len(albedo), 4):
        albedo[i : i + 4] = bytes((180, 175, 165, 255))
        mask[i : i + 4] = bytes((0, 70, 0, 255))

    for _, (col, row, (r0, g0, b0), metal, smooth, emis) in PALETTE_SWATCHES.items():
        x0 = col * CELL_PX
        y0 = row * CELL_PX
        for dy in range(CELL_PX):
            # Subtle top-to-bottom painterly light gradient (+6% top, -8% bottom)
            grad = 1.06 - 0.14 * (dy / (CELL_PX - 1))
            for dx in range(CELL_PX):
                # Very gentle handcrafted micro-variation (deterministic sine hash)
                micro = 1.0 + 0.018 * math.sin((dx * 0.41 + dy * 0.27))
                factor = grad * micro
                r = max(0, min(255, int(round(r0 * factor))))
                g = max(0, min(255, int(round(g0 * factor))))
                b = max(0, min(255, int(round(b0 * factor))))
                idx = ((y0 + dy) * ATLAS_SIZE + (x0 + dx)) * 4
                albedo[idx] = r
                albedo[idx + 1] = g
                albedo[idx + 2] = b
                albedo[idx + 3] = 255
                mask[idx] = metal
                mask[idx + 1] = smooth
                mask[idx + 2] = emis
                mask[idx + 3] = 255

    d_path = textures_dir / "T_Chronogrove_Palette_D.png"
    m_path = textures_dir / "T_Chronogrove_Palette_M.png"
    _write_png_rgba(d_path, ATLAS_SIZE, ATLAS_SIZE, albedo)
    _write_png_rgba(m_path, ATLAS_SIZE, ATLAS_SIZE, mask)
    return {"albedo": str(d_path), "mask": str(m_path)}
