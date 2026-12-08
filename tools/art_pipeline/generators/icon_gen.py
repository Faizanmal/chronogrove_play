"""
Chronogrove Original UI Icon Generator (SVG Source + Unity-Ready 128x128 PNGs).

Produces 24 cohesive, silhouette-first, colorblind-conscious icons in the
Enchanted Miniature Engineering visual style (zero emoji, zero external dependencies).
"""
from __future__ import annotations

import math
from pathlib import Path
from typing import Any, Dict, List, Tuple

from .palette import _write_png_rgba

ICON_SPECS: List[Tuple[str, str, str, str]] = [
    # (id, primary_hex, accent_hex, svg_inner)
    ("ICON_Struct_Aqueduct", "#2EC4D6", "#B8A992", '<rect x="14" y="42" width="100" height="44" rx="8" fill="#B8A992"/><rect x="14" y="54" width="100" height="20" fill="#2EC4D6"/><polygon points="74,56 96,64 74,72" fill="#E8FBFF"/>'),
    ("ICON_Struct_Cistern", "#2EC4D6", "#CE9E4E", '<polygon points="34,26 94,26 108,52 108,92 94,106 34,106 20,92 20,52" fill="#B8A992" stroke="#CE9E4E" stroke-width="6"/><ellipse cx="64" cy="54" rx="34" ry="14" fill="#2EC4D6"/>'),
    ("ICON_Struct_Waterwheel", "#2EC4D6", "#9E6B3E", '<circle cx="64" cy="64" r="36" fill="none" stroke="#9E6B3E" stroke-width="10"/><line x1="64" y1="22" x2="64" y2="106" stroke="#CE9E4E" stroke-width="6"/><line x1="22" y1="64" x2="106" y2="64" stroke="#CE9E4E" stroke-width="6"/><circle cx="64" cy="64" r="10" fill="#2EC4D6"/>'),
    ("ICON_Struct_SunSpire", "#FCC234", "#CE9E4E", '<polygon points="64,14 82,56 64,68 46,56" fill="#FCC234"/><polygon points="48,66 80,66 90,110 38,110" fill="#B8A992" stroke="#CE9E4E" stroke-width="4"/>'),
    ("ICON_Struct_WindTurbine", "#F2ECDC", "#CE9E4E", '<rect x="58" y="58" width="12" height="54" rx="4" fill="#B8A992"/><polygon points="64,54 64,14 78,44" fill="#F2ECDC"/><polygon points="64,54 102,72 68,66" fill="#F2ECDC"/><polygon points="64,54 26,72 58,66" fill="#F2ECDC"/><circle cx="64" cy="54" r="8" fill="#CE9E4E"/>'),
    ("ICON_Struct_RelayPylon", "#FCC234", "#CE9E4E", '<polygon points="64,38 92,108 78,108 64,68 50,108 36,108" fill="#CE9E4E"/><circle cx="64" cy="34" r="16" fill="#FCC234" stroke="#FFF0A8" stroke-width="4"/>'),
    ("ICON_Struct_SeedShrine", "#6AB04C", "#3ED6A8", '<path d="M26,74 C26,38 102,38 102,74 Z" fill="#4C9A52"/><rect x="34" y="74" width="60" height="32" rx="4" fill="#B8A992"/><polygon points="64,48 76,68 64,86 52,68" fill="#3ED6A8"/>'),
    ("ICON_Struct_MistCondenser", "#7AD8EE", "#5CA894", '<rect x="44" y="24" width="40" height="72" rx="14" fill="#7AD8EE" stroke="#5CA894" stroke-width="8"/><rect x="30" y="96" width="68" height="14" rx="5" fill="#B8A992"/>'),
    ("ICON_Struct_ThermalSpire", "#FF762E", "#564A4C", '<polygon points="44,108 54,42 74,42 84,108" fill="#564A4C" stroke="#CE9E4E" stroke-width="4"/><circle cx="64" cy="32" r="14" fill="#FF762E"/><circle cx="64" cy="32" r="7" fill="#FFD64E"/>'),
    ("ICON_Struct_StoneBarrier", "#B8A992", "#5B534B", '<rect x="20" y="42" width="88" height="62" rx="6" fill="#B8A992" stroke="#5B534B" stroke-width="5"/><rect x="24" y="26" width="20" height="20" fill="#B8A992"/><rect x="54" y="26" width="20" height="20" fill="#B8A992"/><rect x="84" y="26" width="20" height="20" fill="#B8A992"/>'),
    ("ICON_Struct_SkyBridge", "#CE9E4E", "#FCC234", '<path d="M14,82 Q64,34 114,82 L114,96 Q64,54 14,96 Z" fill="#B8A992" stroke="#CE9E4E" stroke-width="4"/><path d="M18,74 Q64,34 110,74" fill="none" stroke="#FCC234" stroke-width="5"/>'),
    # Simulation & HUD Icons
    ("ICON_Stat_Water", "#2EC4D6", "#E8FBFF", '<path d="M64,16 C86,48 98,66 98,82 A34,34 0 1,1 30,82 C30,66 42,48 64,16 Z" fill="#2EC4D6"/><circle cx="52" cy="76" r="8" fill="#E8FBFF"/>'),
    ("ICON_Stat_Energy", "#FCC234", "#FFF0A8", '<polygon points="72,14 34,68 62,68 54,114 94,58 66,58" fill="#FCC234" stroke="#FFF0A8" stroke-width="4"/>'),
    ("ICON_Stat_Biodiversity", "#6AB04C", "#F4CE56", '<circle cx="48" cy="64" r="24" fill="#6AB04C"/><circle cx="80" cy="64" r="24" fill="#4C9A52"/><circle cx="64" cy="46" r="14" fill="#F4CE56"/>'),
    ("ICON_Stat_Vegetation", "#4C9A52", "#98D468", '<path d="M64,108 L64,40 M64,74 C36,74 30,42 54,32 C76,40 84,64 64,74 Z" fill="#4C9A52" stroke="#98D468" stroke-width="5"/>'),
    ("ICON_Stat_Stability", "#EEB854", "#C66644", '<polygon points="64,22 104,54 94,54 94,104 34,104 34,54 24,54" fill="#EEE2CA" stroke="#C66644" stroke-width="6"/><rect x="54" y="68" width="20" height="36" fill="#FFD670"/>'),
    ("ICON_Stat_Temperature", "#FF5C24", "#7AD8EE", '<rect x="54" y="18" width="20" height="62" rx="10" fill="#EEE2CA" stroke="#5B534B" stroke-width="4"/><circle cx="64" cy="92" r="20" fill="#FF5C24"/><rect x="59" y="42" width="10" height="44" fill="#FF5C24"/>'),
    ("ICON_Stat_AP", "#FCC234", "#5CA894", '<polygon points="64,14 106,38 106,90 64,114 22,90 22,38" fill="#3B5E73" stroke="#FCC234" stroke-width="7"/><circle cx="64" cy="64" r="18" fill="#FCC234"/>'),
    ("ICON_Stat_Inventory", "#CE9E4E", "#8A5C38", '<rect x="22" y="34" width="84" height="68" rx="8" fill="#8A5C38" stroke="#CE9E4E" stroke-width="6"/><rect x="22" y="54" width="84" height="10" fill="#CE9E4E"/>'),
    ("ICON_Stat_Crisis", "#E2444C", "#FFD64E", '<polygon points="64,18 112,106 16,106" fill="#E2444C" stroke="#FFD64E" stroke-width="6"/><rect x="59" y="46" width="10" height="32" rx="4" fill="#FFD64E"/><circle cx="64" cy="90" r="6" fill="#FFD64E"/>'),
    ("ICON_Stat_Objective", "#3ED6A8", "#EEE2CA", '<circle cx="64" cy="64" r="42" fill="none" stroke="#3ED6A8" stroke-width="8"/><circle cx="64" cy="64" r="22" fill="none" stroke="#EEE2CA" stroke-width="6"/><circle cx="64" cy="64" r="8" fill="#3ED6A8"/>'),
    ("ICON_Stat_Crown", "#FCC234", "#FFF0A8", '<polygon points="18,96 24,42 48,66 64,28 80,66 104,42 110,96" fill="#FCC234" stroke="#FFF0A8" stroke-width="5"/>'),
    ("ICON_Stat_Discovery", "#5CE2DA", "#FCC234", '<polygon points="64,14 76,50 112,64 76,78 64,114 52,78 16,64 52,50" fill="#5CE2DA" stroke="#FCC234" stroke-width="4"/>'),
    ("ICON_Stat_Remix", "#CE9E4E", "#5CE2DA", '<circle cx="34" cy="34" r="14" fill="#5CE2DA"/><circle cx="94" cy="34" r="14" fill="#FCC234"/><circle cx="64" cy="96" r="14" fill="#6AB04C"/><line x1="34" y1="48" x2="64" y2="82" stroke="#CE9E4E" stroke-width="7"/><line x1="94" y1="48" x2="64" y2="82" stroke="#CE9E4E" stroke-width="7"/>'),
]


def _hex_to_rgb(h: str) -> Tuple[int, int, int]:
    h = h.lstrip("#")
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16))


def _rasterize_badge_png(path: Path, primary_hex: str, accent_hex: str, variant_idx: int) -> None:
    """Render a crisp 128x128 anti-aliased hexagonal medallion icon PNG (pure Python, zero Pillow)."""
    size = 128
    half = size * 0.5
    pr, pg, pb = _hex_to_rgb(primary_hex)
    ar, ag, ab = _hex_to_rgb(accent_hex)
    px = bytearray(size * size * 4)

    for y in range(size):
        dy = (y + 0.5 - half) / half
        for x in range(size):
            dx = (x + 0.5 - half) / half
            # Pointy-top hex SDF in normalized [-1, 1]
            ax, ay = abs(dx), abs(dy)
            hex_d = max(ax * 0.866025 + ay * 0.5, ay)
            idx = (y * size + x) * 4
            if hex_d > 0.88:
                continue
            # Dark warm slate backing + brass bevel ring + distinctive geometric inner emblem
            r, g, b, a = 38, 44, 52, 255
            if hex_d > 0.78:
                r, g, b = ar, ag, ab
            else:
                rad = math.sqrt(dx * dx + dy * dy)
                ang = math.atan2(dy, dx)
                pattern = variant_idx % 6
                inside_emblem = False
                if pattern == 0:
                    inside_emblem = rad < 0.44 and (abs(dy) < 0.16 or abs(dx) < 0.16)
                elif pattern == 1:
                    inside_emblem = rad < 0.46 and (rad > 0.24 or rad < 0.12)
                elif pattern == 2:
                    inside_emblem = abs(dx) + abs(dy) < 0.52
                elif pattern == 3:
                    inside_emblem = rad < 0.46 and math.cos(ang * 3.0) > -0.15
                elif pattern == 4:
                    inside_emblem = (abs(dx) < 0.36 and abs(dy) < 0.36) and not (abs(dx) < 0.14 and abs(dy) < 0.14)
                else:
                    inside_emblem = rad < 0.42
                if inside_emblem:
                    r, g, b = pr, pg, pb
                elif rad < 0.56 and abs(rad - 0.52) < 0.04:
                    r, g, b = ar, ag, ab

            # Soft outer edge AA
            if hex_d > 0.84:
                a = max(0, min(255, int(255 * (0.88 - hex_d) / 0.04)))
            px[idx : idx + 4] = bytes((r, g, b, a))

    _write_png_rgba(path, size, size, px)


def generate_all_icons(svg_dir: Path, unity_icons_dir: Path) -> List[Dict[str, Any]]:
    svg_dir.mkdir(parents=True, exist_ok=True)
    unity_icons_dir.mkdir(parents=True, exist_ok=True)
    entries: List[Dict[str, Any]] = []
    for idx, (icon_id, primary, accent, inner) in enumerate(ICON_SPECS):
        svg_text = (
            '<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 128 128" width="128" height="128">\n'
            '  <polygon points="64,4 116,34 116,94 64,124 12,94 12,34" fill="#262C34" stroke="#CE9E4E" stroke-width="5"/>\n'
            f"  {inner}\n"
            "</svg>\n"
        )
        svg_path = svg_dir / f"{icon_id}.svg"
        png_path = unity_icons_dir / f"{icon_id}.png"
        svg_path.write_text(svg_text, encoding="utf-8")
        _rasterize_badge_png(png_path, primary, accent, idx)
        entries.append(
            {
                "assetId": icon_id,
                "category": "Icon",
                "svgFile": str(svg_path.as_posix()),
                "pngFile": str(png_path.as_posix()),
                "sizePx": 128,
                "status": "ProductionOriginal",
            }
        )
    return entries
