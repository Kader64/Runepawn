"""Shared helpers for building Runepawn models in Blender (bpy)."""
import math
import random

import bmesh
import bpy
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree

# Four materials shared by all pawns. Surface colour lives in vertex colours.
MATERIALS = ("Painted", "Metal", "PlayerColor", "Rune")
PAINTED, METAL, PLAYER, RUNE = range(4)
PLAYER_BLUE, PLAYER_RED = (0.035, 0.20, 0.85), (0.80, 0.035, 0.045)
SEAT_COLORS = {"_1": PLAYER_RED, "_2": (0.05, 0.42, 0.10), "_3": (0.90, 0.50, 0.03)}  # the game sets its own colours
RUNE_GLOW = (0.10, 0.85, 0.72)  # neutral: the client recolours only PlayerColor
WHITE = (1.0, 1.0, 1.0)


def srgb(hex_color):
    """'#rrggbb' -> linear RGB."""
    raw = [int(hex_color[i:i + 2], 16) / 255 for i in (1, 3, 5)]
    return tuple(c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4 for c in raw)


def screen(hex_color):
    """Vertex colour that looks like hex_color in the light of the match, measured on screenshots of the game."""
    return tuple((c / 2.2) ** (1 / 2.2) for c in srgb(hex_color))


def mix(a, b, t):
    t = max(0.0, min(1.0, t))
    return tuple(x + (y - x) * t for x, y in zip(a, b))


def polar(r, a, z):
    """Angle 0 is the front (-Y) and grows towards +X."""
    return Vector((r * math.sin(a), -r * math.cos(a), z))


def make_materials(player=PLAYER_BLUE, suffix="", names=MATERIALS):
    """Creates the materials; suffix allows a second player colour in previews."""
    result = []
    for name in names:
        mat = bpy.data.materials.new(name + suffix)
        mat.use_nodes = True
        nodes, links = mat.node_tree.nodes, mat.node_tree.links
        bsdf = next(n for n in nodes if n.type == "BSDF_PRINCIPLED")
        if name == "Rune" or name.startswith("PlayerRune"):
            owner = SEAT_COLORS.get(name[-2:], player)
            glow = RUNE_GLOW if name == "Rune" else mix(owner, WHITE, .04)
            bsdf.inputs["Base Color"].default_value = (*glow, 1)
            bsdf.inputs["Emission Color"].default_value = (*glow, 1)
            bsdf.inputs["Emission Strength"].default_value = 0.8 if name == "Rune" else 0.3
            bsdf.inputs["Roughness"].default_value = 0.4
        else:
            col = nodes.new("ShaderNodeVertexColor")
            col.layer_name = "Col"
            source = col.outputs["Color"]
            if name.startswith("PlayerColor"):
                mul = nodes.new("ShaderNodeMix")
                mul.data_type, mul.blend_type = "RGBA", "MULTIPLY"
                mul.inputs["Factor"].default_value = 1
                mul.inputs[7].default_value = (*(SEAT_COLORS.get(name[-2:], player)), 1)
                links.new(source, mul.inputs[6])
                source = mul.outputs[2]
            links.new(source, bsdf.inputs["Base Color"])
            bsdf.inputs["Roughness"].default_value = 0.36 if name == "Metal" else 0.62
            bsdf.inputs["Metallic"].default_value = 0.35 if name == "Metal" else 0.0
        result.append(mat)
    return result


class Builder:
    """Collects parts and joins them into one object using the four materials."""

    def __init__(self, name, materials):
        self.name, self.materials, self.objects = name, materials, []
        self.transform = None  # extra transform applied to all following parts

    def add(self, verts, faces, mat, color, subdiv=0, bevel=0.0, solid=0.0,
            sharp=40, matrix=None, mirror=False):
        """color: RGB, a function(position) -> RGB (smooth blend, evaluated before `matrix`)
        or a list of RGB, one per input face (sharp borders along mesh edges)."""
        palette = sorted(set(color)) if isinstance(color, list) else None
        mesh = bpy.data.meshes.new("part")
        mesh.from_pydata([tuple(v) for v in verts], [], faces)
        bm = bmesh.new()
        bm.from_mesh(mesh)
        if palette:
            bm.faces.ensure_lookup_table()
            for i, c in enumerate(color):
                bm.faces[i].material_index = palette.index(c)
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        bm.to_mesh(mesh)
        bm.free()
        obj = bpy.data.objects.new("part", mesh)
        bpy.context.collection.objects.link(obj)
        if solid:
            m = obj.modifiers.new("s", "SOLIDIFY")
            m.thickness, m.offset = solid, 0
        if bevel:
            m = obj.modifiers.new("b", "BEVEL")
            m.width, m.segments, m.limit_method = bevel, 1, "ANGLE"
        if subdiv:
            m = obj.modifiers.new("d", "SUBSURF")
            m.levels = m.render_levels = subdiv
        final = bpy.data.meshes.new_from_object(obj.evaluated_get(bpy.context.evaluated_depsgraph_get()))
        bpy.data.objects.remove(obj)
        bpy.data.meshes.remove(mesh)
        slots = [p.material_index for p in final.polygons]
        final.materials.clear()
        for m in self.materials:
            final.materials.append(m)
        attr = final.color_attributes.new("Col", "FLOAT_COLOR", "CORNER")
        for poly in final.polygons:
            poly.material_index = mat
            for li in poly.loop_indices:
                if palette:
                    c = palette[slots[poly.index]]
                else:
                    c = color(final.vertices[final.loops[li].vertex_index].co) if callable(color) else color
                attr.data[li].color = (*c, 1)
        copies = [final]
        if mirror:
            other = final.copy()
            other.transform(Matrix.Scale(-1, 4, (1, 0, 0)))
            other.flip_normals()
            copies.append(other)
        for m in copies:
            for x in (matrix, self.transform):
                if x is not None:
                    m.transform(x)
            m.shade_smooth()
            m.set_sharp_from_angle(angle=math.radians(sharp))
            o = bpy.data.objects.new("part", m)
            bpy.context.collection.objects.link(o)
            self.objects.append(o)

    def finish(self, ao_distance=0.22, ao_strength=0.75):
        with bpy.context.temp_override(active_object=self.objects[0], object=self.objects[0],
                                       selected_objects=self.objects,
                                       selected_editable_objects=self.objects):
            bpy.ops.object.join()
        obj = self.objects[0]
        obj.name = obj.data.name = self.name
        _bake_ao(obj.data, ao_distance, ao_strength)
        return obj


def _bake_ao(mesh, distance, strength, rays=40):
    """Soft shadows in crevices stored in vertex colours, without textures."""
    mesh.calc_loop_triangles()
    tree = BVHTree.FromPolygons([v.co for v in mesh.vertices], [p.vertices[:] for p in mesh.polygons])
    rng = random.Random(7)
    dirs = []
    while len(dirs) < rays:
        d = Vector((rng.uniform(-1, 1), rng.uniform(-1, 1), rng.uniform(-1, 1)))
        if 0.1 < d.length < 1:
            dirs.append(d.normalized())
    shade = []
    for v in mesh.vertices:
        blocked = 0.0
        for d in dirs:
            ray = (v.normal * 1.02 + d).normalized()
            hit = tree.ray_cast(v.co + v.normal * 0.004, ray, distance)
            if hit[0] is not None:
                blocked += 1 - hit[3] / distance
        shade.append(1 - strength * blocked / rays)
    col = mesh.color_attributes["Col"]
    for loop in mesh.loops:
        k = shade[loop.vertex_index]
        c = col.data[loop.index].color
        col.data[loop.index].color = (c[0] * k, c[1] * k, c[2] * k, 1)


# --- shapes: every function returns (vertices, faces) ---

def lathe(profile, seg=32, shape=None):
    """Solid of revolution from (radius, z) pairs. shape(angle, index) -> (radius factor, z offset)."""
    verts, faces = [], []
    for i, (r, z) in enumerate(profile):
        for s in range(seg):
            a = 2 * math.pi * s / seg
            k, dz = shape(a, i) if shape else (1, 0)
            verts.append((r * k * math.sin(a), -r * k * math.cos(a), z + dz))
    for i in range(len(profile) - 1):
        for s in range(seg):
            t = (s + 1) % seg
            faces.append((i * seg + s, i * seg + t, (i + 1) * seg + t, (i + 1) * seg + s))
    faces.append(tuple(range(seg)))
    faces.append(tuple((len(profile) - 1) * seg + s for s in range(seg)))
    return verts, faces


def loft(rings, seg=16, power=2.2):
    """Solid along the Y axis. Ring: (y, centre z, half width, up, down)."""
    verts, faces = [], []
    for y, zc, w, up, down in rings:
        for s in range(seg):
            a = 2 * math.pi * s / seg
            c, n = math.cos(a), math.sin(a)
            x = math.copysign(abs(c) ** (2 / power), c) * w
            z = math.copysign(abs(n) ** (2 / power), n) * (up if n > 0 else down)
            verts.append((x, y, zc + z))
    for i in range(len(rings) - 1):
        for s in range(seg):
            t = (s + 1) % seg
            faces.append((i * seg + s, i * seg + t, (i + 1) * seg + t, (i + 1) * seg + s))
    faces.append(tuple(range(seg)))
    faces.append(tuple((len(rings) - 1) * seg + s for s in range(seg)))
    return verts, faces


def tube(path, radius, seg=6, closed=False):
    """Tube along a polyline; radius is a number or a function(0..1)."""
    pts = [Vector(p) for p in path]
    n = len(pts)
    verts, faces, u = [], [], None
    for i, p in enumerate(pts):
        a = pts[(i - 1) % n] if closed or i else p
        b = pts[(i + 1) % n] if closed or i < n - 1 else p
        t = (b - a).normalized()
        if u is None:
            u = t.cross(Vector((0, 0, 1)) if abs(t.z) < 0.9 else Vector((0, 1, 0)))
        u = (u - t * u.dot(t)).normalized()  # carry the previous direction over, so the tube never twists
        w = u.cross(t)
        r = radius(i / (n - 1)) if callable(radius) else radius
        for s in range(seg):
            q = 2 * math.pi * s / seg
            verts.append(p + u * math.cos(q) * r + w * math.sin(q) * r)
    for i in range(n if closed else n - 1):
        j = (i + 1) % n
        for s in range(seg):
            t = (s + 1) % seg
            faces.append((i * seg + s, i * seg + t, j * seg + t, j * seg + s))
    if not closed:
        faces.append(tuple(range(seg)))
        faces.append(tuple((n - 1) * seg + s for s in range(seg)))
    return verts, faces


def tuft(root, tip, width, thick, normal, bend=0.0):
    """Fur tuft: a flattened, curved spike from root to tip."""
    root, tip, normal = Vector(root), Vector(tip), Vector(normal).normalized()
    axis = tip - root
    side = axis.cross(normal).normalized()
    out = side.cross(axis).normalized()
    verts, faces = [], []
    steps = ((0.0, 0.8), (0.28, 1.0), (0.55, 0.82), (0.8, 0.45))
    last = len(steps) - 1
    for t, k in steps:
        c = root + axis * t + out * bend * math.sin(math.pi * t)
        for sx, sy in ((1, 0), (0.4, 1), (-0.4, 1), (-1, 0), (-0.4, -1), (0.4, -1)):
            verts.append(c + side * sx * width * k + out * sy * thick * k)
    verts.append(tip)
    for i in range(last):
        for s in range(6):
            t = (s + 1) % 6
            faces.append((i * 6 + s, i * 6 + t, i * 6 + 6 + t, i * 6 + 6 + s))
    faces += [(last * 6 + s, last * 6 + (s + 1) % 6, last * 6 + 6) for s in range(6)]
    faces.append(tuple(range(6)))
    return verts, faces


def ball(center, radii, seg=14, rings=8):
    prof = []
    for i in range(rings + 1):
        a = -math.pi / 2 + math.pi * i / rings
        prof.append((max(math.cos(a), 0.02), math.sin(a)))
    v, f = lathe(prof, seg)
    c = Vector(center)
    return [(c.x + x * radii[0], c.y + y * radii[1], c.z + z * radii[2]) for x, y, z in v], f


# Original Runepawn signs, deliberately not historical runes: segments on a -1..1 grid.
GLYPHS = (
    (((0, -1), (0, 1)), ((0, 1), (.6, .4)), ((0, -.1), (-.6, .5))),
    (((-.5, -1), (-.5, .5)), ((-.5, .5), (.5, 1)), ((.5, 1), (.5, -.4))),
    (((0, 1), (.6, 0)), ((.6, 0), (0, -1)), ((0, -1), (-.6, 0)), ((-.25, .45), (.2, 0))),
    (((-.5, .7), (.5, .7)), ((.5, .7), (.5, -.7)), ((.5, -.7), (-.5, -.2))),
    (((-.5, 1), (0, .2)), ((.5, 1), (0, .2)), ((0, .2), (0, -1)), ((0, -1), (.5, -.5))),
    (((-.5, -1), (0, 1)), ((0, 1), (.5, -1)), ((-.1, -.3), (.5, .4))),
    (((-.5, 1), (-.5, -1)), ((-.5, 0), (.5, .7)), ((.5, .7), (.5, -.2))),
    (((0, 1), (.6, 0)), ((.6, 0), (-.6, 0)), ((-.6, 0), (0, 1)), ((0, 0), (0, -1))),
)


def _line(*points):
    return tuple(zip(points, points[1:]))


# One sign for each player colour, drawn in the same way.
SIGNS = {
    # Drop with a wave.
    "blue": _line((0, 1), (.52, .25), (.78, -.30), (.50, -.82), (0, -1), (-.50, -.82), (-.78, -.30), (-.52, .25), (0, 1))
    + _line((-.36, -.22), (0, -.46), (.36, -.22)),
    # Flame with three tips.
    "red": _line((-.72, .45), (-.62, -.50), (0, -1), (.62, -.50), (.72, .45), (.30, .05), (0, 1), (-.30, .05), (-.72, .45)),
    # Leaf with a stem and veins.
    "green": _line((0, 1), (.62, .55), (.72, .02), (0, -.55), (-.72, .02), (-.62, .55), (0, 1)) + _line((0, .45), (0, -1)),
    # Sun with eight rays.
    "yellow": _line((.20, .45), (.45, .20), (.45, -.20), (.20, -.45), (-.20, -.45), (-.45, -.20), (-.45, .20), (-.20, .45), (.20, .45))
    + (((0, .74), (0, 1)), ((0, -.74), (0, -1)), ((.88, 0), (1.2, 0)), ((-.88, 0), (-1.2, 0)),
       ((.64, .56), (.86, .74)), ((-.64, .56), (-.86, .74)), ((.64, -.56), (.86, -.74)), ((-.64, -.56), (-.86, -.74))),
}


def glyph(index, size, stroke, height):
    return strokes(GLYPHS[index % len(GLYPHS)], size, stroke, height)


def strokes(segments, size, stroke, height):
    """Sign lying on the XY plane, raised by height towards +Z."""
    verts, faces = [], []
    for i, ((x0, y0), (x1, y1)) in enumerate(segments):
        top = height + i * .0008  # strokes at the same height would flicker where they cross
        a, b = Vector((x0 * .8, y0)) * size, Vector((x1 * .8, y1)) * size
        t = (b - a).normalized()
        n = Vector((-t.y, t.x)) * stroke
        e = t * stroke
        loop = [a - e, a + n, b + n, b + e, b - n, a - n]
        k = len(verts)
        verts += [(p.x, p.y, -height) for p in loop] + [(p.x, p.y, top) for p in loop]
        faces += [tuple(k + 6 + j for j in range(6))]
        faces += [(k + j, k + (j + 1) % 6, k + 6 + (j + 1) % 6, k + 6 + j) for j in range(6)]
    return verts, faces


def frame(origin, normal, up):
    """Matrix placing the XY plane on a surface with the given normal."""
    z = Vector(normal).normalized()
    x = Vector(up).cross(z).normalized()
    y = z.cross(x)
    return Matrix.Translation(origin) @ Matrix((x, y, z)).transposed().to_4x4()


def shell(center, radii, open_deg, seg=28, rows=9, warp=None, floor=.085):
    """Ellipsoid with a round opening facing the front (-Y). floor keeps it above the collar.

    Returns (vertices, faces, rim path).
    """
    c, start = Vector(center), math.radians(open_deg)
    verts, faces = [], []
    for r in range(rows + 1):
        t = start + (math.pi - .06 - start) * r / rows
        for s in range(seg):
            a = 2 * math.pi * s / seg
            p = c + Vector((math.sin(t) * math.cos(a) * radii[0], -math.cos(t) * radii[1],
                            math.sin(t) * math.sin(a) * radii[2]))
            p = warp(p) if warp else p
            verts.append(Vector((p.x, p.y, max(p.z, floor))))
    for r in range(rows):
        for s in range(seg):
            t = (s + 1) % seg
            faces.append((r * seg + s, r * seg + t, (r + 1) * seg + t, (r + 1) * seg + s))
    faces.append(tuple(rows * seg + s for s in range(seg)))
    return verts, faces, verts[:seg]


def on_ball(center, radii, x, z, lift=0.0):
    """Point on the front of an ellipsoid at the given x, z, and the normal there."""
    dx, dz = (x - center[0]) / radii[0], (z - center[2]) / radii[2]
    dy = -math.sqrt(max(0.0, 1 - dx * dx - dz * dz))
    n = Vector((dx / radii[0], dy / radii[1], dz / radii[2])).normalized()
    return Vector((x, center[1] + dy * radii[1], z)) + n * lift, n


def band(center, radii, half_width, low, high, lift, seg=16, rows=3):
    """Patch lying on the front of an ellipsoid. low and high: function(-1..1) -> z."""
    verts, faces = [], []
    for i in range(seg + 1):
        u = 2 * i / seg - 1
        for j in range(rows + 1):
            z = low(u) + (high(u) - low(u)) * j / rows
            verts.append(on_ball(center, radii, u * half_width, z, lift)[0])
    w = rows + 1
    for i in range(seg):
        for j in range(rows):
            faces.append((i * w + j, i * w + j + 1, i * w + w + j + 1, i * w + w + j))
    return verts, faces


def curve(a, b, c, steps=8):
    """Points of a quadratic Bezier curve."""
    a, b, c = Vector(a), Vector(b), Vector(c)
    return [a * (1 - t) ** 2 + b * 2 * t * (1 - t) + c * t * t for t in (i / steps for i in range(steps + 1))]
