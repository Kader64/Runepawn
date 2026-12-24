"""Writes effect scenes in Godot's text format. A scene has no script: its AnimationPlayer starts by itself,
switches on the delayed parts and frees the scene at the end. A loop goes on until somebody frees it."""
import json

from paths import EFFECTS

SPRITE, FLAT, BEAM = "sprite", "flat", "beam"  # faces the camera, lies on the tile, stands on the tile


def text(value):
    if isinstance(value, bool):
        return str(value).lower()
    if isinstance(value, float):
        return f"{value:.5g}" if value % 1 else f"{value:.1f}"
    if isinstance(value, tuple):
        return f"Vector3({', '.join(text(v) for v in value)})"
    if isinstance(value, str) and not value.startswith(("SubResource", "ExtResource", "Packed", "Color", "Transform3D", "{", "[", "&", "NodePath", "Vector", "AABB")):
        return json.dumps(value)
    return str(value)


def color(code, alpha=1.0):
    r, g, b = (int(code[i:i + 2], 16) / 255 for i in (1, 3, 5))
    return f"{r:.4g}, {g:.4g}, {b:.4g}, {alpha:.4g}"


class Effect:
    def __init__(self, name, length, moment=None, place="pawn", loop=False):
        """length: seconds after which the scene frees itself.
        moment, place: metadata of ability and commander effects, explained in the README.
        loop: the length is one round, and the scene is never freed by itself."""
        self.name, self.length, self.loop = name, length, loop
        self.metadata = "" if moment is None else f'\nmetadata/moment = {text(float(moment))}\nmetadata/place = "{place}"'
        self.textures, self.resources, self.nodes, self.tracks = {}, {}, [], []

    # Resources

    def resource(self, kind, **values):
        body = "\n".join(f"{key} = {text(value)}" for key, value in values.items())
        known = self.resources.setdefault((kind, body), f"{kind}_{len(self.resources) + 1}")
        return f'SubResource("{known}")'

    def texture(self, name):
        self.textures[name] = f"texture_{name}"
        return f'ExtResource("texture_{name}")'

    def curve(self, points):
        """points: [(time 0-1, value 0-1)], joined with straight lines."""
        slopes = [(b[1] - a[1]) / (b[0] - a[0]) for a, b in zip(points, points[1:])]
        data = []
        for i, (x, y) in enumerate(points):
            left, right = slopes[i - 1] if i else 0.0, slopes[i] if i < len(slopes) else 0.0
            data.append(f"Vector2({x:.4g}, {y:.4g}), {text(round(left, 4) + 0.0)}, {text(round(right, 4) + 0.0)}, 1, 1")
        return self.resource("Curve", _data=f"[{', '.join(data)}]", point_count=len(points))

    def ramp(self, colors):
        """colors: [(time 0-1, '#rrggbb', alpha)]"""
        return self.resource("Gradient", offsets=f"PackedFloat32Array({', '.join(f'{c[0]:.4g}' for c in colors)})",
                             colors=f"PackedColorArray({', '.join(color(*c[1:]) for c in colors)})")

    def picture(self, texture, facing, add, on_top, tint=None):
        """A textured quad, one unit wide. tint: colour and alpha, only for a mesh that no particle colours."""
        values = dict(transparency=1, shading_mode=0, vertex_color_use_as_albedo=True, vertex_color_is_srgb=True,
                      albedo_texture=self.texture(texture), cull_mode=2)
        if tint:
            values["albedo_color"] = f"Color({color(*tint)})"
        if add:
            values["blend_mode"] = 1
        if on_top:
            values.update(no_depth_test=True, render_priority=1)
        if facing != FLAT:
            values.update(billboard_mode=3 if facing == SPRITE else 2, billboard_keep_scale=True)
        material = self.resource("StandardMaterial3D", **values)
        if facing == FLAT:
            return self.resource("PlaneMesh", material=material, size="Vector2(1, 1)")
        if facing == BEAM:
            return self.resource("QuadMesh", material=material, size="Vector2(0.62, 1)", center_offset=(0.0, .47, 0.0))
        return self.resource("QuadMesh", material=material)

    def solid(self, kind, paint=None, metal=0.0, **size):
        """A shaded mesh. Without paint it takes the colour of the particle."""
        values = dict(vertex_color_use_as_albedo=True, vertex_color_is_srgb=True) if paint is None else dict(albedo_color=f"Color({color(paint)})")
        values["roughness"] = .4 if metal else .8
        if metal:
            values["metallic"] = metal
        return self.resource(kind, material=self.resource("StandardMaterial3D", **values), **size)

    def ball(self):
        return self.solid("SphereMesh", radial_segments=14, rings=7)

    # Nodes

    def add(self, name, kind, parent=".", **values):
        body = "".join(f"{key} = {text(value)}\n" for key, value in values.items())
        self.nodes.append(f'[node name="{name}" type="{kind}" parent="{parent}"]\n{body}')

    def particles(self, name, mesh, colors, life, amount=1, size=(1.0, 1.0), grow=((0, 1), (1, 1)), at=(0.0, 0.0, 0.0), start=0.0,
                  spread_out=1.0, direction=(0.0, 1.0, 0.0), spread=0.0, speed=(0.0, 0.0), gravity=0.0, damping=0.0,
                  area=None, spin=0.0, turn=(0.0, 0.0), along=False, outward=0.0, flat=False, uneven=0.0):
        """One burst. spread_out: 1 releases everything at once, 0 one after another.
        area: ("ring", radius, inner radius, height) or ("ball", radius)."""
        values = dict(cast_shadow=0, emitting=start == 0, amount=amount, lifetime=float(life), one_shot=True, explosiveness=float(spread_out),
                      lifetime_randomness=uneven, fixed_fps=0, local_coords=True, mesh=mesh, direction=direction, spread=float(spread),
                      gravity=(0.0, float(gravity), 0.0), initial_velocity_min=float(speed[0]), initial_velocity_max=float(speed[1]),
                      damping_min=float(damping), damping_max=float(damping), scale_amount_min=float(size[0]), scale_amount_max=float(size[1]),
                      scale_amount_curve=self.curve(grow), color_ramp=self.ramp(colors),
                      angle_min=float(turn[0]), angle_max=float(turn[1]),
                      # Godot would otherwise guess the visible area on the first frame.
                      custom_aabb="AABB(-3, -1, -3, 6, 6, 6)")
        if any(at):
            values["transform"] = f"Transform3D(1, 0, 0, 0, 1, 0, 0, 0, 1, {at[0]:.4g}, {at[1]:.4g}, {at[2]:.4g})"
        if spin:
            values.update(angular_velocity_min=float(spin), angular_velocity_max=float(spin))
        if along:
            values["particle_flag_align_y"] = True
        if flat:
            values["particle_flag_rotate_y"] = True
        if outward:
            values.update(radial_accel_min=float(outward), radial_accel_max=float(outward))
        if area and area[0] == "ring":
            values.update(emission_shape=6, emission_ring_axis=(0.0, 1.0, 0.0), emission_ring_radius=float(area[1]),
                          emission_ring_inner_radius=float(area[2]), emission_ring_height=float(area[3]))
        elif area:
            values.update(emission_shape=1, emission_sphere_radius=float(area[1]))
        self.add(name, "CPUParticles3D", **values)
        if start:
            self.track(name, "emitting", [(start, "true")], steps=True)
        assert start + life * (2 - spread_out) <= self.length + .001, f"{self.name}/{name} is cut off"

    def track(self, node, value, keys, steps=False):
        """keys: [(second, value in Godot's text format)] or [(second, value, easing)]"""
        self.tracks.append(f'''tracks/#/type = "value"
tracks/#/imported = false
tracks/#/enabled = true
tracks/#/path = NodePath("{node}:{value}")
tracks/#/interp = 1
tracks/#/loop_wrap = false
tracks/#/keys = {{
"times": PackedFloat32Array({", ".join(f"{k[0]:.4g}" for k in keys)}),
"transitions": PackedFloat32Array({", ".join(f"{k[2] if len(k) > 2 else 1:.4g}" for k in keys)}),
"update": {int(steps)},
"values": [{", ".join(text(k[1]) if not isinstance(k[1], str) else k[1] for k in keys)}]
}}''')

    def save(self):
        if not self.loop:
            self._free_at_the_end()
        self._write()

    def _free_at_the_end(self):
        self.tracks.append(f'''tracks/#/type = "method"
tracks/#/imported = false
tracks/#/enabled = true
tracks/#/path = NodePath(".")
tracks/#/interp = 1
tracks/#/loop_wrap = false
tracks/#/keys = {{
"times": PackedFloat32Array({self.length:.4g}),
"transitions": PackedFloat32Array(1),
"values": [{{
"args": [],
"method": &"queue_free"
}}]
}}''')

    def _write(self):
        parts = ["[gd_scene format=3]"]
        parts.append("\n".join(f'[ext_resource type="Texture2D" path="res://Assets/Effects/Textures/{name}.png" id="{key}"]'
                               for name, key in self.textures.items()))
        parts += [f'[sub_resource type="{kind}" id="{key}"]\n{body}' for (kind, body), key in self.resources.items()]
        # One frame longer than the last key, so that the player never skips it.
        length = f"{self.length:.4g}\nloop_mode = 1" if self.loop else f"{self.length + .05:.4g}"
        parts.append(f'[sub_resource type="Animation" id="play"]\nlength = {length}\n' +
                     "\n".join(track.replace("#", str(i)) for i, track in enumerate(self.tracks)))
        parts.append('[sub_resource type="AnimationLibrary" id="library"]\n_data = {\n&"play": SubResource("play")\n}')
        parts.append(f'[node name="{self.name.title().replace("_", "")}" type="Node3D"]{self.metadata}')
        parts += [node.rstrip() for node in self.nodes]
        parts.append('[node name="Player" type="AnimationPlayer" parent="."]\nlibraries = {\n&"": SubResource("library")\n}\nautoplay = &"play"')
        EFFECTS.mkdir(parents=True, exist_ok=True)
        (EFFECTS / f"{self.name}.tscn").write_text("\n\n".join(part for part in parts if part) + "\n")
