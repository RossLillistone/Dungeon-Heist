import bpy, bmesh, math, random, os, sys
from mathutils import Vector, Matrix, Euler
OUT = os.path.dirname(os.path.abspath(__file__)); random.seed(7)
C = dict(Stone="8A7560", StoneDark="5E5042", Floor="5B4C3E", FloorDark="4B3F34", Wood="7A4A2A", WoodDark="4E2F1C",
  Iron="5D636B", Steel="A9B0B8", Gold="F0B429", Skin="D9A07A", Leather="6B4630", Cloak="2E5E5A", CloakDark="1F3F3D",
  Tabard="E8E2D6", Flame="FF8A2B", Ruby="C72A3F", Dark="1C181A", Rubble="8C8274", Glow="7BE0B0")
def mat(n):
    if n in bpy.data.materials: return bpy.data.materials[n]
    m = bpy.data.materials.new(n); h = C[n]; c = [(int(h[i:i+2], 16) / 255) ** 2.2 for i in (0, 2, 4)] + [1]
    m.diffuse_color = c; m.use_nodes = True; b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = c; b.inputs["Roughness"].default_value = .8
    return m
# Parts are built with z up and the character facing -Y.
class Part:
    def __init__(s, name, origin=(0, 0, 0)): s.n, s.o, s.b, s.m = name, Vector(origin), bmesh.new(), []
    def _fin(s, geom, m, loc, rot, scale, jit=0):
        vs = list({v for f in geom for v in f.verts}); M = Matrix.Translation(Vector(loc) - s.o) @ Euler([math.radians(a) for a in rot]).to_matrix().to_4x4() @ Matrix.Diagonal((*scale, 1))
        for v in vs:
            v.co = M @ v.co
            if jit: v.co += Vector([random.uniform(-jit, jit) for _ in range(3)])
        if m not in s.m: s.m.append(m)
        for f in geom: f.material_index = s.m.index(m)
        return s
    def _new(s, op, **k):
        old = set(s.b.faces); op(s.b, **k); return [f for f in s.b.faces if f not in old]
    def box(s, m, loc, size, rot=(0, 0, 0), bev=0, jit=0, taper=1):
        t = bmesh.new(); bmesh.ops.create_cube(t, size=1)
        for v in t.verts:
            if v.co.z > 0: v.co.x *= taper; v.co.y *= taper
            v.co = Vector(a * b for a, b in zip(v.co, size))
        if bev: bmesh.ops.bevel(t, geom=t.edges[:], offset=bev, segments=1, affect='EDGES')
        me = bpy.data.meshes.new("t"); t.to_mesh(me); old = set(s.b.faces); s.b.from_mesh(me)
        return s._fin([f for f in s.b.faces if f not in old], m, loc, rot, (1, 1, 1), jit)
    def cone(s, m, loc, r1, r2, h, seg=8, rot=(0, 0, 0), scale=(1, 1, 1)):
        return s._fin(s._new(bmesh.ops.create_cone, cap_ends=True, segments=seg, radius1=r1, radius2=r2, depth=h), m, loc, rot, scale)
    def ball(s, m, loc, r, scale=(1, 1, 1), sub=1, jit=0, rot=(0, 0, 0)):
        return s._fin(s._new(bmesh.ops.create_icosphere, subdivisions=sub, radius=r), m, loc, rot, scale, jit)
    def ring(s, m, loc, R, r, seg=12, rot=(0, 0, 0)):
        vs = []
        for i in range(seg):
            a = 2 * math.pi * i / seg
            vs.append([s.b.verts.new(((R + r * math.cos(q)) * math.cos(a), (R + r * math.cos(q)) * math.sin(a), r * math.sin(q))) for q in (0, math.pi / 2, math.pi, 3 * math.pi / 2)])
        fs = [s.b.faces.new((vs[i][j], vs[(i + 1) % seg][j], vs[(i + 1) % seg][(j + 1) % 4], vs[i][(j + 1) % 4])) for i in range(seg) for j in range(4)]
        return s._fin(fs, m, loc, rot, (1, 1, 1))
    def done(s, parent=None):
        bmesh.ops.recalc_face_normals(s.b, faces=s.b.faces); me = bpy.data.meshes.new(s.n); s.b.to_mesh(me)
        for m in s.m: me.materials.append(mat(m))
        o = bpy.data.objects.new(s.n, me); bpy.context.collection.objects.link(o)
        if parent: o.parent = parent; o.location = s.o - Vector(parent["o"])
        else: o.location = s.o
        o["o"] = list(s.o); return o
def empty(n):
    o = bpy.data.objects.new(n, None); bpy.context.collection.objects.link(o); o["o"] = [0, 0, 0]; return o

def limbs(root, body, legm, bootm, armm, handm, w=.17, sh=1.18, shw=.36, thick=1):
    for s, n in ((-1, "R"), (1, "L")):   # facing -Y, the character's left is +X
        Part("Leg" + n, (s * w, 0, .62)).box(legm, (s * w, 0, .42), (.2 * thick, .22 * thick, .42)).box(bootm, (s * w, -.05, .11), (.24 * thick, .36, .22), bev=.03).done(root)
    for s, n in ((-1, "R"), (1, "L")):
        p = Part("Arm" + n, (s * shw, 0, sh)).box(armm, (s * (shw + .05), 0, sh - .2), (.17 * thick, .2 * thick, .44), rot=(0, -s * 8, 0), bev=.03).ball(handm, (s * (shw + .09), -.02, sh - .47), .1 * thick)
        yield n, p
def thief():
    r = empty("Thief"); b = Part("Body", (0, 0, .6))
    b.cone("Cloak", (0, .02, .92), .38, .24, .72, 8, scale=(1, .8, 1)).box("Leather", (0, 0, .78), (.6, .5, .09), bev=.02).box("Gold", (0, -.26, .78), (.12, .05, .12))
    b.cone("CloakDark", (0, .2, .82), .36, .16, .85, 7, scale=(1, .45, 1), rot=(-10, 0, 0)).ball("Leather", (.2, .3, .62), .17, (1, .8, 1.1)).done(r)
    h = Part("Head", (0, 0, 1.28)); h.ball("Skin", (0, -.03, 1.46), .22, (1, .95, 1.05), 2).ball("Cloak", (0, .05, 1.5), .29, (1, 1, 1.08), 2)
    h.cone("Cloak", (0, .24, 1.64), .17, .02, .36, 6, rot=(-58, 0, 0)).ball("Skin", (0, -.1, 1.45), .2, (1, .9, 1), 2).box("Dark", (0, -.245, 1.5), (.3, .08, .09), bev=.02).box("Tabard", (-.07, -.29, 1.5), (.06, .02, .04)).box("Tabard", (.07, -.29, 1.5), (.06, .02, .04))
    h.ring("Ruby", (0, 0, 1.25), .22, .07, 10).done(r)
    for n, p in limbs(r, b, "Dark", "Leather", "Cloak", "Skin"): p.done(r)
def guard():
    r = empty("Guard"); b = Part("Body", (0, 0, .62))
    b.box("Steel", (0, 0, 1.0), (.66, .42, .58), bev=.08, taper=1.08).box("Leather", (0, 0, .72), (.64, .44, .12), bev=.02).box("Gold", (0, -.23, .72), (.14, .04, .12))
    for s in (-1, 1): b.ball("Steel", (s * .42, 0, 1.25), .18, (1, 1, .8))
    b.done(r)
    t = Part("Tabard", (0, 0, .62)); t.box("Tabard", (0, -.235, .98), (.38, .05, .52)).box("Tabard", (0, -.24, .55), (.36, .04, .28)).box("Tabard", (0, .235, .98), (.38, .05, .52)).box("Tabard", (0, .24, .5), (.42, .04, .4))
    t.cone("Tabard", (0, .1, 2.04), .07, .15, .34, 5, rot=(-25, 0, 0), scale=(.6, 1.5, 1)).done(r)
    h = Part("Head", (0, 0, 1.3)); h.cone("Steel", (0, 0, 1.52), .25, .23, .36, 8).cone("Steel", (0, 0, 1.79), .24, .07, .2, 8).box("Dark", (0, -.225, 1.56), (.34, .06, .07)).box("Steel", (0, -.25, 1.48), (.06, .05, .3)).ring("Gold", (0, 0, 1.7), .24, .025, 8).done(r)
    for n, p in limbs(r, b, "Iron", "Iron", "Leather", "Iron", w=.18, sh=1.2, shw=.4, thick=1.12):
        if n == "R": p.cone("Wood", (-.5, -.1, .98), .03, .03, 1.9, 6).cone("Steel", (-.5, -.1, 2.08), .09, 0, .34, 4)
        else: p.cone("Iron", (.52, -.14, .78), .02, .02, .1, 5).box("Iron", (.52, -.14, .56), (.17, .17, .05)).box("Flame", (.52, -.14, .66), (.12, .12, .16)).box("Iron", (.52, -.14, .76), (.17, .17, .05))
        p.done(r)
def wall():
    for v in range(3):
        p = Part(f"Wall{v+1}"); p.box("StoneDark", (0, 0, .7), (1.94, 1.94, 1.4))
        for z, k in ((.02, 2), (.5, 3), (.98, 2)):
            xs = [-1, 0, 1] if k == 2 else [-1, -.5, .5, 1]
            for side in range(4):
                for a, c in zip(xs, xs[1:]):
                    w = c - a; M = Euler((0, 0, side * math.pi / 2)).to_matrix() @ Vector(((a + c) / 2, -.95, z + .23))
                    p.box("Stone" if random.random() < .8 else "StoneDark", M, (w - .05, .1, .44), rot=(0, 0, side * 90), bev=.025, jit=.008)
        for x in (-.5, .5):
            for y in (-.5, .5): p.box("Stone" if random.random() < .75 else "StoneDark", (x, y, 1.44 + random.uniform(-.02, .03)), (.97, .97, .12), bev=.03, jit=.01)
        p.done()
def floor():
    for v in range(4):
        p = Part(f"Floor{v+1}"); p.box("FloorDark", (0, 0, -.12), (2, 2, .1))
        cells = [((-.5, -.5), (1, 1)), ((.5, -.5), (1, 1)), ((-.5, .5), (1, 1)), ((.5, .5), (1, 1))] if v != 1 else [((-.5, 0), (1, 2)), ((.5, -.5), (1, 1)), ((.5, .5), (1, 1))]
        if v == 3: cells = [((0, 0), (2, 2))]
        for (x, y), (w, h) in cells: p.box("Floor" if random.random() < .8 else "FloorDark", (x, y, -.05), (w - .04, h - .04, .1), bev=.015)
        p.done()
def one(f):
    p = Part(f.__name__.title()); f(p); p.done()
def pillar(p):
    p.box("StoneDark", (0, 0, .12), (1.4, 1.4, .24), bev=.04); p.cone("Stone", (0, 0, .95), .55, .5, 1.5, 8); p.ring("StoneDark", (0, 0, .5), .55, .05, 8)
    p.box("StoneDark", (0, 0, 1.75), (1.25, 1.25, .2), bev=.05); p.box("Stone", (0, 0, 1.88), (1.05, 1.05, .1), bev=.03)
def crate(p):
    p.box("Wood", (0, 0, .7), (1.46, 1.46, 1.36))
    for x in (-.7, .7):
        for y in (-.7, .7): p.box("WoodDark", (x, y, .72), (.18, .18, 1.44), bev=.02)
        for z in (.1, 1.36): p.box("WoodDark", (x, 0, z), (.16, 1.3, .16)); p.box("WoodDark", (0, x, z), (1.3, .16, .16))
    for s in (-1, 1): p.box("WoodDark", (0, s * .735, .73), (.14, .05, 1.6), rot=(0, 45, 0)); p.box("WoodDark", (s * .735, 0, .73), (.05, .14, 1.6), rot=(45, 0, 0))
    for y in (-.45, 0, .45): p.box("WoodDark", (0, y, 1.385), (1.3, .03, .02))
def torch(p):   # back against a wall at y=0, sticks out to -Y
    p.box("Iron", (0, -.04, 1.1), (.16, .08, .3)); p.cone("Wood", (0, -.2, 1.15), .045, .06, .55, 6, rot=(25, 0, 0)); p.cone("Iron", (0, -.31, 1.4), .07, .13, .16, 6, rot=(25, 0, 0))
    p.ball("Flame", (0, -.35, 1.58), .13, (1, 1, 1.5)); p.cone("Flame", (0, -.35, 1.8), .09, 0, .26, 5)
def door(p):
    for x in (-.72, -.24, .24, .72): p.box("Wood", (x, 0, .8), (.46, .3, 1.6), bev=.02)
    for z in (.35, 1.25): p.box("Iron", (0, 0, z), (1.96, .38, .16), bev=.02)
    for x in (-.8, -.4, .4, .8):
        for z in (.35, 1.25):
            for s in (-1, 1): p.ball("Steel", (x, s * .2, z), .05)
    for s in (-1, 1): p.box("Gold", (0, s * .19, .8), (.34, .06, .42), bev=.03); p.box("Dark", (0, s * .225, .8), (.08, .02, .18))
def key(p):
    p.ring("Gold", (0, 0, .35), .17, .045, 10, rot=(90, 0, 0)); p.cone("Gold", (0, 0, -.05), .04, .04, .5, 6); p.box("Gold", (.1, 0, -.24), (.16, .05, .07)); p.box("Gold", (.08, 0, -.1), (.12, .05, .07)); p.ball("Ruby", (0, 0, .56), .06)
def rubble(p):
    for i in range(26):
        s = random.uniform(.08, .26); p.ball(random.choice(["Rubble", "Rubble", "StoneDark"]), (random.uniform(-.85, .85), random.uniform(-.85, .85), s * .2), s, (1, random.uniform(.7, 1), .6), jit=s * .12, rot=(0, 0, random.uniform(0, 360)))
def exitgate(p):
    for i in range(4): p.box("Stone", (0, .75 - i * .45, .05 + .12 * (3 - i) * 0 + .03), (1.7, .4, .06), bev=.015)
    p.ring("Glow", (0, 0, .09), .78, .05, 24); p.cone("Glow", (0, .22, .12), .34, .3, .05, 3, rot=(0, 0, 0)); p.box("Glow", (0, -.24, .12), (.2, .5, .05))
# the five things worth stealing, smallest to grandest
def treasure1(p): p.cone("Leather", (0, 0, .2), .3, .16, .4, 8); p.ring("Gold", (0, 0, .4), .15, .035, 8); p.ball("Leather", (0, 0, .48), .15, (1, 1, .6)); [p.cone("Gold", (random.uniform(-.4, .4), random.uniform(-.4, .4), .03), .09, .09, .03, 8) for _ in range(8)]
def treasure2(p): p.cone("Gold", (0, 0, .04), .24, .2, .08, 10); p.cone("Gold", (0, 0, .24), .05, .05, .34, 8); p.ball("Ruby", (0, 0, .26), .08); p.cone("Gold", (0, 0, .55), .1, .28, .32, 10); p.cone("Ruby", (0, 0, .705), .24, .24, .02, 10)
def treasure3(p):
    p.box("StoneDark", (0, 0, .08), (.5, .5, .16), bev=.03); p.box("Gold", (0, 0, .42), (.34, .28, .52), bev=.05, taper=.8); p.ball("Gold", (0, -.02, .82), .2, (1, .95, 1.05), 1)
    for s in (-1, 1): p.box("Ruby", (s * .08, -.19, .85), (.06, .05, .05)); p.box("Gold", (s * .22, -.05, .45), (.1, .14, .36), rot=(20, 0, 0)); p.cone("Gold", (s * .17, 0, 1.0), .05, 0, .2, 5, rot=(0, s * 25, 0))
def treasure4(p):
    p.box("Wood", (0, 0, .26), (.95, .62, .5), bev=.03); p.cone("Wood", (0, .2, .72), .31, .31, .95, 8, rot=(0, 90, 0), scale=(1, 1, 1)); p.box("Gold", (0, -.02, .5), (.8, .46, .12), bev=.04)
    for x in (-.4, 0, .4): p.box("Gold", (x, 0, .27), (.09, .66, .54))
    for i in range(9): p.ball(random.choice(["Gold", "Ruby", "Glow"]), (random.uniform(-.32, .32), random.uniform(-.2, .05), .6), .07)
def treasure5(p):
    p.ring("Gold", (0, 0, .3), .36, .05, 14); p.ring("Gold", (0, 0, .48), .36, .035, 14)
    for i in range(7):
        a = 2 * math.pi * i / 7; x, y = .36 * math.sin(a), -.36 * math.cos(a); p.cone("Gold", (x, y, .58), .09, 0, .5, 4); p.ball("Ruby" if i % 2 == 0 else "Glow", (x * 1.06, y * 1.06, .4), .06); p.ball("Gold", (x, y, .84), .04)
    p.cone("Ruby", (0, 0, .36), .31, .26, .2, 12); p.ball("Ruby", (0, 0, .5), .25, (1, 1, .7))
def column_moon(p): pass
MODELS = dict(Thief=thief, Guard=guard, Walls=wall, Floors=floor, **{n.title(): (lambda f=globals()[n]: one(f)) for n in "pillar crate torch door key rubble exitgate treasure1 treasure2 treasure3 treasure4 treasure5".split()})
def clear():
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
if __name__ == "__main__":
    clear(); allo = []
    for n, f in MODELS.items():
        clear(); f(); bpy.ops.object.select_all(action='SELECT')
        bpy.ops.export_scene.fbx(filepath=f"{OUT}/{n}.fbx", use_selection=True, object_types={'MESH', 'EMPTY'}, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', bake_space_transform=True, mesh_smooth_type='FACE', bake_anim=False, use_custom_props=False)
    clear(); x = 0
    for n, f in MODELS.items():
        before = set(bpy.data.objects); f(); new = [o for o in bpy.data.objects if o not in before and not o.parent]
        for k, o in enumerate(new):
            row = allo and len(allo) // 7 or 0; i = len(allo); o.location += Vector(((i % 7) * 2.6, (i // 7) * 3.2 , 0)); allo.append(o)
    bpy.ops.wm.save_as_mainfile(filepath=f"{OUT}/DungeonHeistModels.blend")
    s = bpy.context.scene; s.render.engine = 'CYCLES'; s.cycles.samples = 24; s.cycles.device = 'CPU'; s.render.resolution_x, s.render.resolution_y = 1500, 1000
    w = bpy.data.worlds.new("w"); s.world = w; w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (.25, .27, .32, 1)
    l = bpy.data.objects.new("sun", bpy.data.lights.new("sun", 'SUN')); l.data.energy = 3.5; l.rotation_euler = (.7, .2, .5); s.collection.objects.link(l)
    c = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); c.data.type = 'ORTHO'; c.data.ortho_scale = 19; s.collection.objects.link(c); s.camera = c
    c.rotation_euler = (math.radians(50), 0, 0); c.location = Vector((7.8, 3.5, .5)) + Vector((0, -math.sin(math.radians(50)), math.cos(math.radians(50)))) * 30
    s.render.filepath = f"{OUT}/sheet.png"; bpy.ops.render.render(write_still=True)
