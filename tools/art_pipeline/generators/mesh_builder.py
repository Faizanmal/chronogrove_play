"""
Chronogrove Phase 05B Deterministic Procedural 3D Mesh Builder (Enchanted Miniature Engineering).

Coordinate & Winding Standard (Mathematically Verified for Unity & Blender 5.3 FBX):
  - Authoring space: Y-up, +X East, +Z North, 1.0 unit = 1.0 meter.
  - Pointy-top hex: HEX_OUTER_RADIUS = 1.0, HEX_INNER_RADIUS = sqrt(3)/2 ≈ 0.8660254.
  - Winding convention inside MeshBuilder:
      Every triangle (p0, p1, p2) is stored in CW order when viewed from OUTSIDE in Unity's
      left-handed (X=right, Y=up, Z=forward) space, i.e., (p1 - p0) x_RH (p2 - p0) points OUTWARD!
      Example top-cap triangle: (0,0,0) -> (0,0,1) -> (1,0,0) => (0,0,1) x (1,0,0) = (0, +1, 0) (UP!).
  - When exporting OBJ (right-handed, X-flipped for Unity/Blender import):
      We write vertices as (-x, y, z) and faces as (v0, v2, v1) with outward normals (-nx, ny, nz).
      Both Unity OBJ importer AND Blender FBX pipeline preserve exact outward-facing winding!
"""
from __future__ import annotations

import math
from dataclasses import dataclass, field
from pathlib import Path
from typing import Dict, List, Optional, Tuple

from .palette import swatch_uv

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


def _dot(a: Vec3, b: Vec3) -> float:
    return a[0] * b[0] + a[1] * b[1] + a[2] * b[2]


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
    """Pointy-top hex corners in CLOCKWISE order when viewed from +Y (starting at 90 deg North)."""
    pts: List[Vec3] = []
    for i in range(6):
        ang = math.radians(90.0 - 60.0 * i)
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
        """Add outward-wound triangle (CW in Unity left-handed view, i.e. (p1-p0)x(p2-p0) points outward)."""
        e1 = _sub(p1, p0)
        e2 = _sub(p2, p0)
        c = _cross(e1, e2)
        if _dot(c, c) < 1e-12:
            return  # Skip degenerate zero-area triangles
        a = self.add_vertex(p0, swatch, u0, v_lo)
        b = self.add_vertex(p1, swatch, u1, v_lo)
        cc = self.add_vertex(p2, swatch, 0.5, v_hi)
        self.triangles.append((self._current_group, self._current_material, a, b, cc))

    def add_quad(self, p0: Vec3, p1: Vec3, p2: Vec3, p3: Vec3, swatch: str) -> None:
        """Add outward-wound quad (p0->p1->p2->p3 CW from outside in Unity)."""
        self.add_tri(p0, p1, p2, swatch, 0.15, 0.85, 0.85, 0.15)
        self.add_tri(p0, p2, p3, swatch, 0.15, 0.85, 0.85, 0.15)

    def add_box(
        self,
        center: Vec3,
        size: Vec3,
        swatch: str,
        rot_deg: float = 0.0,
        top_swatch: Optional[str] = None,
        bevel: float = 0.0,
    ) -> None:
        """Add an outward-wound solid box with optional top bevel."""
        hx, hy, hz = size[0] * 0.5, size[1] * 0.5, size[2] * 0.5
        cx, cy, cz = center
        ts = top_swatch or swatch

        def xf(x: float, y: float, z: float) -> Vec3:
            rx, ry, rz = rot_y((x, y, z), rot_deg)
            return (cx + rx, cy + ry, cz + rz)

        b = min(bevel, hx * 0.4, hz * 0.4, hy * 0.4)
        # Bottom ring (CW from +Y: (-x,+z), (+x,+z), (+x,-z), (-x,-z))
        b0 = xf(-hx, -hy, +hz)
        b1 = xf(+hx, -hy, +hz)
        b2 = xf(+hx, -hy, -hz)
        b3 = xf(-hx, -hy, -hz)
        # Upper ring
        u0 = xf(-hx, hy - b, +hz)
        u1 = xf(+hx, hy - b, +hz)
        u2 = xf(+hx, hy - b, -hz)
        u3 = xf(-hx, hy - b, -hz)

        # Outward side quads (CW from outside: b_i -> u_i -> u_ni -> b_ni)
        self.add_quad(b0, u0, u1, b1, swatch)
        self.add_quad(b1, u1, u2, b2, swatch)
        self.add_quad(b2, u2, u3, b3, swatch)
        self.add_quad(b3, u3, u0, b0, swatch)
        # Bottom cap (outward -Y)
        self.add_quad(b0, b1, b2, b3, swatch)

        if b > 1e-4:
            t0 = xf(-(hx - b), hy, +(hz - b))
            t1 = xf(+(hx - b), hy, +(hz - b))
            t2 = xf(+(hx - b), hy, -(hz - b))
            t3 = xf(-(hx - b), hy, -(hz - b))
            self.add_quad(u0, t0, t1, u1, ts)
            self.add_quad(u1, t1, t2, u2, ts)
            self.add_quad(u2, t2, t3, u3, ts)
            self.add_quad(u3, t3, t0, u0, ts)
            # Top cap (outward +Y: CW from +Y is t0->t1->t2->t3)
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
        """Add an outward-wound vertical n-sided prism/cylinder/cone."""
        cx, cz = center_xz
        ts = top_swatch or swatch
        bot_pts: List[Vec3] = []
        top_pts: List[Vec3] = []
        # Generate ring in CW order from +Y (decreasing angle)
        for i in range(sides):
            ang = math.radians(90.0 + angle_offset_deg - (360.0 * i) / sides)
            bx, bz = r_bottom * math.cos(ang), r_bottom * math.sin(ang)
            tx, tz = r_top * math.cos(ang), r_top * math.sin(ang)
            b_rot = rot_y((bx, y_bottom, bz), rot_deg)
            t_rot = rot_y((tx, y_top, tz), rot_deg)
            bot_pts.append((cx + b_rot[0], b_rot[1], cz + b_rot[2]))
            top_pts.append((cx + t_rot[0], t_rot[1], cz + t_rot[2]))

        for i in range(sides):
            ni = (i + 1) % sides
            if r_top > 1e-5 and r_bottom > 1e-5:
                self.add_quad(bot_pts[i], top_pts[i], top_pts[ni], bot_pts[ni], swatch)
            elif r_top <= 1e-5:
                self.add_tri(bot_pts[i], (cx, y_top, cz), bot_pts[ni], ts)
            else:
                self.add_tri((cx, y_bottom, cz), top_pts[i], top_pts[ni], swatch)

        if cap_top and r_top > 1e-5:
            tc = (cx, y_top, cz)
            for i in range(sides):
                ni = (i + 1) % sides
                # CW from +Y: tc -> top_pts[i] -> top_pts[ni]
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
        segments: int = 10,
        full_sphere: bool = False,
    ) -> None:
        """Add an outward-wound stylized faceted dome or oblate sphere."""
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
                ang = math.radians(90.0 - (360.0 * s) / segments)
                pts.append((cx + rr * math.cos(ang), ry, cz + rr * math.sin(ang)))
            ring_pts.append(pts)

        for r_idx in range(total_rings):
            a = ring_pts[r_idx]
            b = ring_pts[r_idx + 1]
            for s in range(segments):
                ns = (s + 1) % segments
                if r_idx == 0 and full_sphere:
                    self.add_tri((cx, cy - radius_y, cz), b[s], b[ns], swatch)
                elif r_idx == total_rings - 1:
                    self.add_tri(a[s], (cx, cy + radius_y, cz), a[ns], swatch)
                else:
                    self.add_quad(a[s], b[s], b[ns], a[ns], swatch)

        # Close bottom of hemisphere dome so it is watertight
        if not full_sphere:
            bc = (cx, cy, cz)
            base_ring = ring_pts[0]
            for s in range(segments):
                ns = (s + 1) % segments
                self.add_tri(bc, base_ring[ns], base_ring[s], swatch)

    def add_gable_roof(
        self,
        center: Vec3,
        width_x: float,
        height_y: float,
        length_z: float,
        swatch: str,
        rot_deg: float = 0.0,
        overhang: float = 0.04,
    ) -> None:
        """Add an outward-wound pitched gable roof with ridge along Z."""
        hx = width_x * 0.5 + overhang
        hz = length_z * 0.5 + overhang
        cx, cy, cz = center

        def xf(x: float, y: float, z: float) -> Vec3:
            rx, ry, rz = rot_y((x, y, z), rot_deg)
            return (cx + rx, cy + ry, cz + rz)

        fl = xf(-hx, 0.0, +hz)
        fr = xf(+hx, 0.0, +hz)
        bl = xf(-hx, 0.0, -hz)
        br = xf(+hx, 0.0, -hz)
        rf = xf(0.0, height_y, +hz)
        rb = xf(0.0, height_y, -hz)

        # Left slope (outward -X/+Y)
        self.add_quad(bl, rb, rf, fl, swatch)
        # Right slope (outward +X/+Y)
        self.add_quad(fr, rf, rb, br, swatch)
        # Front gable (+Z)
        self.add_tri(fl, rf, fr, swatch)
        # Back gable (-Z)
        self.add_tri(br, rb, bl, swatch)
        # Bottom soffit
        self.add_quad(fl, fr, br, bl, swatch)

    def add_beveled_hex_tile(
        self,
        top_swatch: str,
        strata_swatch: str,
        side_swatch: str,
        cliff_swatch: str,
        *,
        outer_radius: float = HEX_OUTER_RADIUS,
        bevel_inset: float = 0.04,
        bevel_drop: float = 0.03,
        strata_depth: float = 0.16,
        skirt_depth: float = 0.44,
        underside_depth: float = 1.65,
        underside_tip_offset: Tuple[float, float] = (0.0, 0.0),
        include_underside: bool = True,
    ) -> None:
        """
        Build a solid, watertight, outward-wound pointy-top hex tile with:
          - Crisp top cap at y=0 (normal = +Y)
          - Smooth top bevel
          - Upper geological soil/turf strata lip
          - Flush full-radius hex wall (so adjacent occupied tiles form a coherent island!)
          - Layered tapered floating cliff underside
        """
        inner_top = hex_corners(outer_radius - bevel_inset, 0.0)
        outer_rim = hex_corners(outer_radius, -bevel_drop)
        strata_bot = hex_corners(outer_radius * 0.995, -strata_depth)
        skirt_bot = hex_corners(outer_radius * 0.96, -skirt_depth)

        # Top surface (6 triangles, CW from +Y => normal = (0, +1, 0)!)
        tc = (0.0, 0.0, 0.0)
        for i in range(6):
            ni = (i + 1) % 6
            self.add_tri(tc, inner_top[i], inner_top[ni], top_swatch)

        # Top bevel (outward & upward)
        for i in range(6):
            ni = (i + 1) % 6
            self.add_quad(outer_rim[i], inner_top[i], inner_top[ni], outer_rim[ni], top_swatch)

        # Upper geological strata lip
        for i in range(6):
            ni = (i + 1) % 6
            self.add_quad(strata_bot[i], outer_rim[i], outer_rim[ni], strata_bot[ni], strata_swatch)

        # Main vertical stone skirt
        for i in range(6):
            ni = (i + 1) % 6
            self.add_quad(skirt_bot[i], strata_bot[i], strata_bot[ni], skirt_bot[ni], side_swatch)

        if include_underside:
            mid1 = hex_corners(outer_radius * 0.74, -skirt_depth - (underside_depth - skirt_depth) * 0.38)
            mid2 = hex_corners(outer_radius * 0.42, -skirt_depth - (underside_depth - skirt_depth) * 0.72)
            tip = (underside_tip_offset[0], -underside_depth, underside_tip_offset[1])
            for i in range(6):
                ni = (i + 1) % 6
                self.add_quad(mid1[i], skirt_bot[i], skirt_bot[ni], mid1[ni], cliff_swatch)
                self.add_quad(mid2[i], mid1[i], mid1[ni], mid2[ni], side_swatch)
                self.add_tri(tip, mid2[i], mid2[ni], cliff_swatch)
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
        # Count upward-facing top triangles near y=0 for terrain cap verification
        up_tris = 0
        for _, _, (v0, _), (v1, _), (v2, _) in self.triangles:
            p0, p1, p2 = self.vertices[v0], self.vertices[v1], self.vertices[v2]
            n = _norm(_cross(_sub(p1, p0), _sub(p2, p0)))
            if n[1] > 0.85:
                up_tris += 1
        return {
            "vertices": len(self.vertices),
            "triangles": len(self.triangles),
            "upwardTriangles": up_tris,
            "boundsMin": [round(min(xs), 4), round(min(ys), 4), round(min(zs), 4)],
            "boundsMax": [round(max(xs), 4), round(max(ys), 4), round(max(zs), 4)],
            "groups": groups,
            "materials": materials,
        }

    def export_obj(self, obj_path: Path, mtl_filename: str = "chronogrove_master.mtl") -> Dict[str, object]:
        """Export deterministic Wavefront OBJ with verified outward right-handed winding & normals."""
        obj_path.parent.mkdir(parents=True, exist_ok=True)
        lines: List[str] = [
            f"# Chronogrove Procedural 3D Asset (Phase 05B Outward-Wound): {self.name}",
            f"mtllib {mtl_filename}",
            f"o {self.name}",
        ]
        for v in self.vertices:
            # Flip X for right-handed OBJ space so Unity & Blender import maps back to exact +X East!
            lines.append(f"v {-v[0]:.5f} {v[1]:.5f} {v[2]:.5f}")
        for uv in self.uvs:
            lines.append(f"vt {uv[0]:.5f} {uv[1]:.5f}")

        for _, _, (v0, _), (v1, _), (v2, _) in self.triangles:
            p0, p1, p2 = self.vertices[v0], self.vertices[v1], self.vertices[v2]
            n = _norm(_cross(_sub(p1, p0), _sub(p2, p0)))
            # Flip normal X to match X-flipped OBJ vertex space
            lines.append(f"vn {-n[0]:.5f} {n[1]:.5f} {n[2]:.5f}")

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
            # In right-handed OBJ (X-flipped), (v0, v1, v2) has CCW outward winding matching (-nx, ny, nz)!
            # When Unity imports OBJ, Unity negates X and reverses (v0,v1,v2)->(v0,v2,v1)? Wait:
            # Verify: p0=(0,0,0), p1=(0,0,1), p2=(1,0,0) -> OBJ v0=(0,0,0), v1=(0,0,1), v2=(-1,0,0).
            # In RH OBJ: (v1-v0) x (v2-v0) = (0,0,1) x (-1,0,0) = (0, -1, 0) -> so RH CCW is (v0, v2, v1)!
            # (v2-v0) x (v1-v0) = (-1,0,0) x (0,0,1) = (0, +1, 0) (UP in Blender AND Unity!).
            lines.append(f"f {v0 + 1}/{u0 + 1}/{ni} {v2 + 1}/{u2 + 1}/{ni} {v1 + 1}/{u1 + 1}/{ni}")

        obj_path.write_text("\n".join(lines) + "\n", encoding="utf-8")
        return self.stats()


def write_master_mtl(mtl_path: Path, texture_rel_path: str = "../Textures/T_Chronogrove_Palette_D.png") -> None:
    mtl_path.parent.mkdir(parents=True, exist_ok=True)
    content = "\n".join(
        [
            "# Chronogrove Master Material Library",
            "newmtl MAT_Chronogrove_Master",
            "Kd 1.000 1.000 1.000",
            "Ka 0.250 0.250 0.250",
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
