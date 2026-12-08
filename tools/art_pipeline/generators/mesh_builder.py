"""
Deterministic Procedural 3D Mesh Builder for Chronogrove (Enchanted Miniature Engineering).

Coordinate Standard (matching Unity Y-up left-handed + Pointy-Top Axial HexGrid):
  - 1.0 unit = 1.0 meter
  - Hex outer radius (center -> vertex): HEX_OUTER_RADIUS = 1.0
  - Hex inner radius (center -> flat edge midpoint): HEX_INNER_RADIUS = sqrt(3)/2 ≈ 0.8660254
  - Pointy-top vertices at angles: 30, 90, 150, 210, 270, 330 deg (in XZ plane, +X = East, +Z = North)
  - Flat edge midpoints (HexDirection 0..5):
      0 East      = (+0.866025, 0,  0.000000)
      1 Southeast = (+0.433013, 0, -0.750000)
      2 Southwest = (-0.433013, 0, -0.750000)
      3 West      = (-0.866025, 0,  0.000000)
      4 Northwest = (-0.433013, 0, +0.750000)
      5 Northeast = (+0.433013, 0, +0.750000)
  - Elevation step = 0.35 units
  - Terrain pivot = (0, 0, 0) at buildable top surface center
  - Structure / Landmark / Vegetation / Companion pivot = (0, 0, 0) at ground contact center
"""
from __future__ import annotations

import math
from dataclasses import dataclass, field
from pathlib import Path
from typing import Dict, List, Optional, Sequence, Tuple

from .palette import PALETTE_SWATCHES, swatch_uv

HEX_OUTER_RADIUS = 1.0
HEX_INNER_RADIUS = math.sqrt(3.0) * 0.5  # 0.8660254037844386
ELEVATION_STEP = 0.35

Vec3 = Tuple[float, float, float]
Vec2 = Tuple[float, float]


def _sub(a: Vec3, b: Vec3) -> Vec3:
    return (a[0] - b[0], a[1] - b[1], a[2] - b[2])


def _cross(a: Vec3, b: Vec3) -> Vec3:
    return (
        a[1] * b[2] - a[2] * b[1],
        a[2] * b[0] - a[0] * b[2],
        a[0] * b[1] - a[1] * b[0],
    )


def _norm(v: Vec3) -> Vec3:
    l = math.sqrt(v[0] * v[0] + v[1] * v[1] + v[2] * v[2])
    if l < 1e-8:
        return (0.0, 1.0, 0.0)
    return (v[0] / l, v[1] / l, v[2] / l)


def rot_y(v: Vec3, deg: float) -> Vec3:
    """Rotate clockwise around +Y (matching Unity Euler(0, deg, 0))."""
    rad = math.radians(deg)
    c = math.cos(rad)
    s = math.sin(rad)
    return (v[0] * c + v[2] * s, v[1], -v[0] * s + v[2] * c)


def hex_corners(radius: float = HEX_OUTER_RADIUS, y: float = 0.0) -> List[Vec3]:
    """Pointy-top hex corners in CCW order when viewed from +Y."""
    pts: List[Vec3] = []
    for i in range(6):
        ang = math.radians(30.0 + 60.0 * i)
        pts.append((radius * math.cos(ang), y, radius * math.sin(ang)))
    return pts


def hex_direction_vector(direction: int) -> Vec3:
    """Unit vector pointing toward HexDirection 0..5 (E, SE, SW, W, NW, NE)."""
    return rot_y((1.0, 0.0, 0.0), direction * 60.0)


@dataclass
class MeshBuilder:
    name: str
    vertices: List[Vec3] = field(default_factory=list)
    uvs: List[Vec2] = field(default_factory=list)
    # List of (group_name, material_name, (v0, uv0), (v1, uv1), (v2, uv2))
    triangles: List[Tuple[str, str, Tuple[int, int], Tuple[int, int], Tuple[int, int]]] = field(default_factory=list)
    _current_group: str = "main"
    _current_material: str = "MAT_Chronogrove_Master"

    def set_group(self, group_name: str) -> None:
        self._current_group = group_name

    def set_material(self, mat_name: str) -> None:
        self._current_material = mat_name

    def add_vertex(self, v: Vec3, swatch: str, u_local: float = 0.5, v_local: float = 0.5) -> Tuple[int, int]:
        vi = len(self.vertices)
        self.vertices.append((round(v[0], 5), round(v[1], 5), round(v[2], 5)))
        ui = len(self.uvs)
        self.uvs.append(swatch_uv(swatch, u_local, v_local))
        return (vi, ui)

    def add_tri(self, p0: Vec3, p1: Vec3, p2: Vec3, swatch: str, u0: float = 0.2, u1: float = 0.8, v_hi: float = 0.8, v_lo: float = 0.2) -> None:
        a = self.add_vertex(p0, swatch, u0, v_lo)
        b = self.add_vertex(p1, swatch, u1, v_lo)
        c = self.add_vertex(p2, swatch, 0.5, v_hi)
        # Unity OBJ importer flips X for handedness conversion; emit standard CCW right-handed winding
        self.triangles.append((self._current_group, self._current_material, a, b, c))

    def add_quad(self, p0: Vec3, p1: Vec3, p2: Vec3, p3: Vec3, swatch: str) -> None:
        a = self.add_vertex(p0, swatch, 0.15, 0.15)
        b = self.add_vertex(p1, swatch, 0.85, 0.15)
        c = self.add_vertex(p2, swatch, 0.85, 0.85)
        d = self.add_vertex(p3, swatch, 0.15, 0.85)
        self.triangles.append((self._current_group, self._current_material, a, b, c))
        self.triangles.append((self._current_group, self._current_material, a, c, d))

    def add_box(
        self,
        center: Vec3,
        size: Vec3,
        swatch: str,
        rot_deg: float = 0.0,
        top_swatch: Optional[str] = None,
        bevel: float = 0.0,
    ) -> None:
        """Add an oriented box (optionally top-beveled for stylized miniature crispness)."""
        hx, hy, hz = size[0] * 0.5, size[1] * 0.5, size[2] * 0.5
        cx, cy, cz = center
        ts = top_swatch or swatch

        def xf(x: float, y: float, z: float) -> Vec3:
            rx, ry, rz = rot_y((x, y, z), rot_deg)
            return (cx + rx, cy + ry, cz + rz)

        b = min(bevel, hx * 0.4, hz * 0.4, hy * 0.4)
        # Bottom ring
        b0 = xf(-hx, -hy, -hz)
        b1 = xf(+hx, -hy, -hz)
        b2 = xf(+hx, -hy, +hz)
        b3 = xf(-hx, -hy, +hz)
        # Upper ring (at top - b)
        u0 = xf(-hx, hy - b, -hz)
        u1 = xf(+hx, hy - b, -hz)
        u2 = xf(+hx, hy - b, +hz)
        u3 = xf(-hx, hy - b, +hz)
        # Sides
        self.add_quad(b0, b1, u1, u0, swatch)
        self.add_quad(b1, b2, u2, u1, swatch)
        self.add_quad(b2, b3, u3, u2, swatch)
        self.add_quad(b3, b0, u0, u3, swatch)
        # Bottom cap
        self.add_quad(b3, b2, b1, b0, swatch)

        if b > 1e-4:
            t0 = xf(-(hx - b), hy, -(hz - b))
            t1 = xf(+(hx - b), hy, -(hz - b))
            t2 = xf(+(hx - b), hy, +(hz - b))
            t3 = xf(-(hx - b), hy, +(hz - b))
            self.add_quad(u0, u1, t1, t0, ts)
            self.add_quad(u1, u2, t2, t1, ts)
            self.add_quad(u2, u3, t3, t2, ts)
            self.add_quad(u3, u0, t0, t3, ts)
            self.add_quad(t0, t1, t2, t3, ts)
        else:
            self.add_quad(u0, u1, u2, u3, ts)

    def add_prism(
        self,
        center_xz: Tuple[float, float],
        y_bottom: float,
        y_top: float,
        r_bottom: float,
        r_top: float,
        sides: int,
        swatch: str,
        top_swatch: Optional[str] = None,
        angle_offset_deg: float = 0.0,
        cap_bottom: bool = True,
        cap_top: bool = True,
        rot_deg: float = 0.0,
    ) -> None:
        """Add a vertical n-sided tapered prism/cylinder/cone."""
        cx, cz = center_xz
        ts = top_swatch or swatch
        bot_pts: List[Vec3] = []
        top_pts: List[Vec3] = []
        for i in range(sides):
            ang = math.radians(angle_offset_deg + (360.0 * i) / sides)
            bx, bz = r_bottom * math.cos(ang), r_bottom * math.sin(ang)
            tx, tz = r_top * math.cos(ang), r_top * math.sin(ang)
            b_rot = rot_y((bx, y_bottom, bz), rot_deg)
            t_rot = rot_y((tx, y_top, tz), rot_deg)
            bot_pts.append((cx + b_rot[0], b_rot[1], cz + b_rot[2]))
            top_pts.append((cx + t_rot[0], t_rot[1], cz + t_rot[2]))

        for i in range(sides):
            ni = (i + 1) % sides
            if r_top > 1e-5 and r_bottom > 1e-5:
                self.add_quad(bot_pts[i], bot_pts[ni], top_pts[ni], top_pts[i], swatch)
            elif r_top <= 1e-5:
                self.add_tri(bot_pts[i], bot_pts[ni], (cx, y_top, cz), ts)
            else:
                self.add_tri((cx, y_bottom, cz), top_pts[ni], top_pts[i], swatch)

        if cap_top and r_top > 1e-5:
            tc = (cx, y_top, cz)
            for i in range(sides):
                ni = (i + 1) % sides
                self.add_tri(tc, top_pts[i], top_pts[ni], ts)

        if cap_bottom and r_bottom > 1e-5:
            bc = (cx, y_bottom, cz)
            for i in range(sides):
                ni = (i + 1) % sides
                self.add_tri(bc, bot_pts[ni], bot_pts[i], swatch)

    def add_dome(
        self,
        center: Vec3,
        radius_xz: float,
        radius_y: float,
        swatch: str,
        rings: int = 3,
        segments: int = 8,
        full_sphere: bool = False,
    ) -> None:
        """Add a stylized low-poly faceted dome or oblate sphere."""
        cx, cy, cz = center
        start_phi = -math.pi * 0.5 if full_sphere else 0.0
        end_phi = math.pi * 0.5
        total_rings = rings * 2 if full_sphere else rings

        ring_pts: List[List[Vec3]] = []
        for r_idx in range(total_rings + 1):
            t = r_idx / total_rings
            phi = start_phi + (end_phi - start_phi) * t
            ry = cy + radius_y * math.sin(phi)
            rr = radius_xz * math.cos(phi)
            pts: List[Vec3] = []
            for s in range(segments):
                ang = (2.0 * math.pi * s) / segments
                pts.append((cx + rr * math.cos(ang), ry, cz + rr * math.sin(ang)))
            ring_pts.append(pts)

        for r_idx in range(total_rings):
            a = ring_pts[r_idx]
            b = ring_pts[r_idx + 1]
            for s in range(segments):
                ns = (s + 1) % segments
                if r_idx == 0 and full_sphere:
                    self.add_tri((cx, cy - radius_y, cz), b[ns], b[s], swatch)
                elif r_idx == total_rings - 1:
                    self.add_tri(a[s], a[ns], (cx, cy + radius_y, cz), swatch)
                else:
                    self.add_quad(a[s], a[ns], b[ns], b[s], swatch)

    def add_beveled_hex_tile(
        self,
        top_swatch: str,
        side_swatch: str,
        cliff_swatch: str,
        *,
        outer_radius: float = HEX_OUTER_RADIUS,
        bevel_inset: float = 0.045,
        bevel_drop: float = 0.035,
        skirt_depth: float = 0.42,
        underside_depth: float = 1.65,
        underside_tip_offset: Tuple[float, float] = (0.0, 0.0),
        include_underside: bool = True,
    ) -> None:
        """Build a canonical pointy-top hex tile with soft top bevel and floating cliff underside."""
        inner_top = hex_corners(outer_radius - bevel_inset, 0.0)
        outer_rim = hex_corners(outer_radius, -bevel_drop)
        skirt_bot = hex_corners(outer_radius * 0.96, -skirt_depth)

        # Top surface (6 triangles from center)
        tc = (0.0, 0.0, 0.0)
        for i in range(6):
            ni = (i + 1) % 6
            self.add_tri(tc, inner_top[i], inner_top[ni], top_swatch)

        # Bevel rim
        for i in range(6):
            ni = (i + 1) % 6
            self.add_quad(outer_rim[i], outer_rim[ni], inner_top[ni], inner_top[i], top_swatch)

        # Vertical hex skirt
        for i in range(6):
            ni = (i + 1) % 6
            self.add_quad(skirt_bot[i], skirt_bot[ni], outer_rim[ni], outer_rim[i], side_swatch)

        if include_underside:
            mid_under = hex_corners(outer_radius * 0.62, -skirt_depth - (underside_depth - skirt_depth) * 0.55)
            tip = (underside_tip_offset[0], -underside_depth, underside_tip_offset[1])
            for i in range(6):
                ni = (i + 1) % 6
                self.add_quad(mid_under[i], mid_under[ni], skirt_bot[ni], skirt_bot[i], cliff_swatch)
                self.add_tri(tip, mid_under[ni], mid_under[i], cliff_swatch)
        else:
            bc = (0.0, -skirt_depth, 0.0)
            for i in range(6):
                ni = (i + 1) % 6
                self.add_tri(bc, skirt_bot[ni], skirt_bot[i], side_swatch)

    def stats(self) -> Dict[str, object]:
        if not self.vertices:
            return {"vertices": 0, "triangles": 0, "boundsMin": [0, 0, 0], "boundsMax": [0, 0, 0], "groups": []}
        xs = [v[0] for v in self.vertices]
        ys = [v[1] for v in self.vertices]
        zs = [v[2] for v in self.vertices]
        groups = sorted({t[0] for t in self.triangles})
        materials = sorted({t[1] for t in self.triangles})
        return {
            "vertices": len(self.vertices),
            "triangles": len(self.triangles),
            "boundsMin": [round(min(xs), 4), round(min(ys), 4), round(min(zs), 4)],
            "boundsMax": [round(max(xs), 4), round(max(ys), 4), round(max(zs), 4)],
            "groups": groups,
            "materials": materials,
        }

    def export_obj(self, obj_path: Path, mtl_filename: str = "chronogrove_master.mtl") -> Dict[str, object]:
        """Export deterministic Wavefront OBJ with per-face flat/stylized normals and UVs."""
        obj_path.parent.mkdir(parents=True, exist_ok=True)
        lines: List[str] = [
            f"# Chronogrove Procedural 3D Asset: {self.name}",
            f"# Generator: tools/art_pipeline/generators (Enchanted Miniature Engineering)",
            f"mtllib {mtl_filename}",
            f"o {self.name}",
        ]
        for v in self.vertices:
            # Flip X for Unity OBJ importer left-handed conversion so Unity +X == our +X!
            lines.append(f"v {-v[0]:.5f} {v[1]:.5f} {v[2]:.5f}")
        for uv in self.uvs:
            lines.append(f"vt {uv[0]:.5f} {uv[1]:.5f}")

        # Precompute crisp stylized face normals
        face_normals: List[Vec3] = []
        for _, _, (v0, _), (v1, _), (v2, _) in self.triangles:
            p0 = (-self.vertices[v0][0], self.vertices[v0][1], self.vertices[v0][2])
            p1 = (-self.vertices[v1][0], self.vertices[v1][1], self.vertices[v1][2])
            p2 = (-self.vertices[v2][0], self.vertices[v2][1], self.vertices[v2][2])
            # Reverse winding when flipping X so outward normals remain outward!
            n = _norm(_cross(_sub(p2, p0), _sub(p1, p0)))
            face_normals.append(n)
            lines.append(f"vn {n[0]:.5f} {n[1]:.5f} {n[2]:.5f}")

        cur_g = None
        cur_m = None
        for idx, (grp, mat, (v0, u0), (v1, u1), (v2, u2)) in enumerate(self.triangles):
            if grp != cur_g:
                lines.append(f"g {grp}")
                cur_g = grp
            if mat != cur_m:
                lines.append(f"usemtl {mat}")
                cur_m = mat
            ni = idx + 1
            # Reversed winding (v0, v2, v1) compensates for X-flip in Unity OBJ import
            lines.append(f"f {v0 + 1}/{u0 + 1}/{ni} {v2 + 1}/{u2 + 1}/{ni} {v1 + 1}/{u1 + 1}/{ni}")

        obj_path.write_text("\n".join(lines) + "\n", encoding="utf-8")
        return self.stats()


def write_master_mtl(mtl_path: Path, texture_rel_path: str = "../Textures/T_Chronogrove_Palette_D.png") -> None:
    """Write shared MTL referenced by all Chronogrove OBJ assets."""
    mtl_path.parent.mkdir(parents=True, exist_ok=True)
    content = "\n".join(
        [
            "# Chronogrove Master Material Library",
            "newmtl MAT_Chronogrove_Master",
            "Kd 1.000 1.000 1.000",
            "Ka 0.200 0.200 0.200",
            "Ks 0.150 0.150 0.150",
            "Ns 32.0",
            f"map_Kd {texture_rel_path}",
            "",
            "newmtl MAT_Chronogrove_Water",
            "Kd 0.180 0.770 0.840",
            "Ks 0.600 0.600 0.600",
            "Ns 96.0",
            "d 0.88",
            "",
            "newmtl MAT_Chronogrove_Energy",
            "Kd 0.990 0.760 0.200",
            "Ke 0.950 0.680 0.150",
            "Ns 64.0",
            "",
            "newmtl MAT_Chronogrove_Foliage",
            "Kd 1.000 1.000 1.000",
            "Ks 0.080 0.080 0.080",
            "Ns 16.0",
            f"map_Kd {texture_rel_path}",
            "",
        ]
    )
    mtl_path.write_text(content + "\n", encoding="utf-8")
