"""Build 4-drone pack (Shahed-238 Jet, Shahed-136 Prop/RATO, Gerbera UAV, Strike FPV) + 2 launchers in ATL2."""
import bpy
import bmesh
import math
import os
import struct
import gzip
from mathutils import Matrix, Vector, Euler

WORK = r"C:\Users\MSI\Desktop\no-skills\AtlasShahed_work"
FBX_SHAHED = os.path.join(WORK, "assets", "source", "Shahed on Rail.fbx")
TEX_SHAHED = os.path.join(WORK, "assets", "textures", "shahed_co.png")
TEX_RAIL = os.path.join(WORK, "assets", "textures", "shahed_rail_co.png")

FBX_GERBERA = os.path.join(WORK, "assets", "gerbera", "model", "gerbera.fbx")
TEX_GERBERA = os.path.join(WORK, "assets", "gerbera", "textures", "gerbera_tex.png")

OBJ_FPV = os.path.join(WORK, "assets", "fpv", "_uav_inf_strike_drone_shop.obj")
TEX_FPV = os.path.join(WORK, "assets", "fpv", "textures", "uav_scout_c.jpg")

OBJ_LANCET0 = os.path.join(WORK, "assets", "lancet", "model", "model_0.obj")
OBJ_LANCET1 = os.path.join(WORK, "assets", "lancet", "model", "model_1.obj")
TEX_LANCET = os.path.join(WORK, "assets", "lancet", "textures", "Zala52_albedo.png")

OBJ_FPVQUAD = os.path.join(WORK, "assets", "fpv_new", "FPV Drone.obj")
TEX_FPVQUAD = os.path.join(WORK, "assets", "fpv_new", "fpv_kamikaze_drone_c.jpg")

OBJ_GERAN5 = os.path.join(WORK, "assets", "geran5", "geran5.obj")
GLB_FP1 = os.path.join(WORK, "assets", "fp1", "fp1.glb")
TEX_FP1 = os.path.join(WORK, "assets", "fp1", "textures", "Image_5_0.png")
GLB_FP5 = os.path.join(WORK, "assets", "fp5", "fp5.glb")
TEX_FP5 = os.path.join(WORK, "assets", "fp5", "textures", "Image_2_0.png")

OUT_PACK = os.path.join(WORK, "res", "shahed.bin.gz")
OUT_RENDER = os.path.join(WORK, "renders", "shahed_check.png")

RAIL_OBJS = {
    "carriage middle", "carriage.001", "carriage.004", "carriage.008",
    "casette", "handwheel", "launch rail", "launch rail rungs",
    "lifting hook", "lifting hook.001", "lifting hook.002", "lifting hook.003",
    "rocket clip", "rocket clip.003", "worm drive", "x"
}
DRONE_BASE_OBJS = {"aerofoil", "aileron", "aileron top", "control rod", "gnss"}
PISTON_OBJS = {"prop", "prop front", "motor", "motor symmetry", "motor symmetry.001", "engine wires", "rato tube", "rato hooks"}

SCALE = 1.48

bpy.ops.wm.read_factory_settings(use_empty=True)

# Helper materials
def make_mat(name, col, metal=0.2, rough=0.5, emit=(0, 0, 0), emit_str=0.0):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    b = m.node_tree.nodes.get("Principled BSDF")
    if b:
        b.inputs["Base Color"].default_value = col
        b.inputs["Metallic"].default_value = metal
        b.inputs["Roughness"].default_value = rough
        if emit_str > 0:
            b.inputs["Emission Color"].default_value = (emit[0], emit[1], emit[2], 1.0)
            b.inputs["Emission Strength"].default_value = emit_str
    return m

mat_jet_metal = make_mat("Shahed_Jet_Metal", (0.14, 0.15, 0.17, 1.0), 0.65, 0.35)
mat_jet_glow = make_mat("Shahed_Jet_Glow", (1.0, 0.45, 0.1, 1.0), 0.0, 0.2, (1.0, 0.45, 0.08), 2.8)
mat_rack_olive = make_mat("Shahed_Rack_Olive", (0.24, 0.27, 0.20, 1.0), 0.35, 0.55)
mat_sh136 = bpy.data.materials.new("Shahed136_Mat")
mat_gerbera = bpy.data.materials.new("Gerbera_Mat")
mat_fpv = bpy.data.materials.new("LUCAS_Mat")
mat_lancet = bpy.data.materials.new("Lancet_Mat")
mat_fpvquad = bpy.data.materials.new("FPVQuad_Mat")
mat_geran5 = bpy.data.materials.new("Geran5_Mat")
mat_fp1 = make_mat("FP1_Mat", (0.76, 0.79, 0.82, 1.0), 0.12, 0.55)
mat_fp5 = bpy.data.materials.new("FP5_Mat")
mat_optics = make_mat("Optics_Glass", (0.04, 0.06, 0.10, 1.0), 0.25, 0.12)

def add_mesh_obj(name, bm, mat, parent):
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me); bm.free()
    me.materials.append(mat)
    ob = bpy.data.objects.new(name, me)
    ob.parent = parent
    bpy.context.scene.collection.objects.link(ob)
    return ob

def add_box(bm, cx, cy, cz, sx, sy, sz, rx=0.0, ry=0.0, rz=0.0):
    b = bmesh.new()
    bmesh.ops.create_cube(b, size=1.0)
    bmesh.ops.scale(b, vec=(sx, sy, sz), verts=b.verts)
    if abs(rx) > 1e-4:
        bmesh.ops.rotate(b, verts=b.verts, cent=(0, 0, 0), matrix=Matrix.Rotation(rx, 3, 'X'))
    if abs(ry) > 1e-4:
        bmesh.ops.rotate(b, verts=b.verts, cent=(0, 0, 0), matrix=Matrix.Rotation(ry, 3, 'Y'))
    if abs(rz) > 1e-4:
        bmesh.ops.rotate(b, verts=b.verts, cent=(0, 0, 0), matrix=Matrix.Rotation(rz, 3, 'Z'))
    bmesh.ops.translate(b, verts=b.verts, vec=(cx, cy, cz))
    me_t = bpy.data.meshes.new("_tmp")
    b.to_mesh(me_t); b.free()
    bm.from_mesh(me_t)
    bpy.data.meshes.remove(me_t)

def add_cyl(bm, cx, cy, cz, r1, r2, depth, segs=16, rx=0.0, ry=0.0, rz=0.0):
    b = bmesh.new()
    bmesh.ops.create_cone(b, cap_ends=True, cap_tris=False, segments=segs, radius1=r1, radius2=r2, depth=depth)
    if abs(rx) > 1e-4:
        bmesh.ops.rotate(b, verts=b.verts, cent=(0, 0, 0), matrix=Matrix.Rotation(rx, 3, 'X'))
    if abs(ry) > 1e-4:
        bmesh.ops.rotate(b, verts=b.verts, cent=(0, 0, 0), matrix=Matrix.Rotation(ry, 3, 'Y'))
    if abs(rz) > 1e-4:
        bmesh.ops.rotate(b, verts=b.verts, cent=(0, 0, 0), matrix=Matrix.Rotation(rz, 3, 'Z'))
    bmesh.ops.translate(b, verts=b.verts, vec=(cx, cy, cz))
    me_t = bpy.data.meshes.new("_tmp")
    b.to_mesh(me_t); b.free()
    bm.from_mesh(me_t)
    bpy.data.meshes.remove(me_t)

def add_tube(bm, cx, cy, cz, r_outer, r_inner, depth, segs=16, rx=0.0):
    b = bmesh.new()
    verts_o_bot, verts_o_top, verts_i_bot, verts_i_top = [], [], [], []
    hz = depth * 0.5
    for i in range(segs):
        a = 2.0 * math.pi * i / segs
        ca, sa = math.cos(a), math.sin(a)
        verts_o_bot.append(b.verts.new((ca * r_outer, sa * r_outer, -hz)))
        verts_o_top.append(b.verts.new((ca * r_outer, sa * r_outer,  hz)))
        verts_i_bot.append(b.verts.new((ca * r_inner, sa * r_inner, -hz)))
        verts_i_top.append(b.verts.new((ca * r_inner, sa * r_inner,  hz)))
    for i in range(segs):
        j = (i + 1) % segs
        b.faces.new((verts_o_bot[i], verts_o_bot[j], verts_o_top[j], verts_o_top[i]))
        b.faces.new((verts_i_top[i], verts_i_top[j], verts_i_bot[j], verts_i_bot[i]))
        b.faces.new((verts_o_top[i], verts_o_top[j], verts_i_top[j], verts_i_top[i]))
        b.faces.new((verts_i_bot[i], verts_i_bot[j], verts_o_bot[j], verts_o_bot[i]))
    bmesh.ops.recalc_face_normals(b, faces=b.faces)
    if abs(rx) > 1e-4:
        bmesh.ops.rotate(b, verts=b.verts, cent=(0, 0, 0), matrix=Matrix.Rotation(rx, 3, 'X'))
    bmesh.ops.translate(b, verts=b.verts, vec=(cx, cy, cz))
    me_t = bpy.data.meshes.new("_tmp")
    b.to_mesh(me_t); b.free()
    bm.from_mesh(me_t)
    bpy.data.meshes.remove(me_t)

def center_origin_to_bbox(ob):
    pts = [v.co for v in ob.data.vertices]
    if not pts:
        return
    c = Vector((
        (min(p.x for p in pts) + max(p.x for p in pts)) * 0.5,
        (min(p.y for p in pts) + max(p.y for p in pts)) * 0.5,
        (min(p.z for p in pts) + max(p.z for p in pts)) * 0.5,
    ))
    ob.data.transform(Matrix.Translation(-c))
    ob.data.update()
    ob.location = ob.location + c

def project_aircraft_uvs(me, bounds=None):
    if not me or len(me.vertices) == 0:
        return
    if bounds is None:
        pts = [v.co for v in me.vertices]
        min_x = min(p.x for p in pts); max_x = max(p.x for p in pts)
        min_y = min(p.y for p in pts); max_y = max(p.y for p in pts)
        min_z = min(p.z for p in pts); max_z = max(p.z for p in pts)
    else:
        min_x, max_x, min_y, max_y, min_z, max_z = bounds
    mid_x = (min_x + max_x) * 0.5
    mid_z = (min_z + max_z) * 0.5
    span_x = max(0.2, max_x - min_x)
    span_y = max(0.01, max_y - min_y)
    span_z = max(0.2, max_z - min_z)
    uvl = me.uv_layers.active or me.uv_layers.new(name="UVMap")
    for poly in me.polygons:
        for li in poly.loop_indices:
            co = me.vertices[me.loops[li].vertex_index].co
            v_c = min(0.98, max(0.02, (co.y - min_y) / span_y))
            u_c = min(0.98, max(0.02, 0.5 + (co.x - mid_x) / span_x * 0.46 + (co.z - mid_z) / span_z * 0.06))
            uvl.data[li].uv = (u_c, v_c)
    me.update()

# =========================================================================
# 1. Import Shahed on Rail -> Rail Pickup + Shahed-238 + Shahed-136
# =========================================================================
bpy.ops.import_scene.fbx(filepath=FBX_SHAHED)
imported_shahed = list(bpy.context.selected_objects)
bpy.ops.object.select_all(action='DESELECT')
for o in imported_shahed:
    if o.type == 'MESH':
        o.select_set(True)
        bpy.context.view_layer.objects.active = o
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

aero = bpy.data.objects["aerofoil"]
pts = [v.co for v in aero.data.vertices if abs(v.co.y) < 0.18]
aft_pts = [p for p in pts if -1.35 < p.x < -0.6]
fwd_pts = [p for p in pts if 0.2 < p.x < 0.9]
aft_x = sum(p.x for p in aft_pts) / len(aft_pts)
aft_z = sum(p.z for p in aft_pts) / len(aft_pts)
fwd_x = sum(p.x for p in fwd_pts) / len(fwd_pts)
fwd_z = sum(p.z for p in fwd_pts) / len(fwd_pts)
pitch_rad = math.atan2(fwd_z - aft_z, fwd_x - aft_x)
drone_center_fbx = Vector(((aft_x + fwd_x) * 0.5, 0.0, (aft_z + fwd_z) * 0.5))

R_z90 = Matrix.Rotation(-math.pi / 2.0, 4, 'Z')
S_drone = Matrix.Scale(SCALE, 4)
S_pickup = Matrix.Scale(0.86, 4)
M_drone = S_drone @ Matrix.Rotation(pitch_rad, 4, 'X') @ R_z90 @ Matrix.Translation(-drone_center_fbx)

# 1a. Pickup Rail
rail_min_z = 1e9; rail_ys = []
for name in RAIL_OBJS:
    o = bpy.data.objects.get(name)
    if not o or o.type != 'MESH': continue
    for v in o.data.vertices:
        p = S_pickup @ (R_z90 @ v.co)
        rail_min_z = min(rail_min_z, p.z); rail_ys.append(p.y)
rail_mid_y = (min(rail_ys) + max(rail_ys)) * 0.5
M_pickup = Matrix.Translation(Vector((0.0, -0.45 - rail_mid_y, -rail_min_z))) @ S_pickup @ R_z90

pickup_root = bpy.data.objects.new("Shahed_Rail_Pickup", None)
bpy.context.scene.collection.objects.link(pickup_root)
for name in sorted(RAIL_OBJS):
    o = bpy.data.objects.get(name)
    if not o or o.type != 'MESH': continue
    o.data.transform(M_pickup); o.data.update(); o.parent = pickup_root

pt_pick = bpy.data.objects.new("pt_drone_0", None)
pt_pick.location = M_pickup @ drone_center_fbx + Vector((0.0, 0.0, -0.14))
pt_pick.rotation_euler = Euler((-pitch_rad, 0.0, 0.0), 'XYZ')
pt_pick.parent = pickup_root
bpy.context.scene.collection.objects.link(pt_pick)

# 1b. Shahed-136 (clone piston + base airframe BEFORE modifying for Shahed-238)
sh136_root = bpy.data.objects.new("Shahed136_Drone", None)
bpy.context.scene.collection.objects.link(sh136_root)

prop_objs = []
for name in sorted(DRONE_BASE_OBJS | PISTON_OBJS):
    src = bpy.data.objects.get(name)
    if not src or src.type != 'MESH': continue
    dup = src.copy()
    dup.data = src.data.copy()
    dup.name = "sh136_" + name
    dup.data.name = "sh136_mesh_" + name
    dup.data.transform(M_drone); dup.data.update()
    dup.data.materials.clear()
    dup.data.materials.append(mat_sh136)
    bpy.context.scene.collection.objects.link(dup)
    if name in ("prop", "prop front"):
        prop_objs.append(dup)
    else:
        dup.parent = sh136_root

# Merge prop + prop front into one prop_spin centered at hub
if prop_objs:
    bm_p = bmesh.new()
    for po in prop_objs:
        bm_p.from_mesh(po.data)
        bpy.data.objects.remove(po, do_unlink=True)
    me_p = bpy.data.meshes.new("sh136_prop_spin")
    bm_p.to_mesh(me_p); bm_p.free()
    me_p.materials.append(mat_sh136)
    ob_p = bpy.data.objects.new("prop_spin", me_p)
    ob_p.parent = sh136_root
    bpy.context.scene.collection.objects.link(ob_p)
    center_origin_to_bbox(ob_p)

# 1c. Shahed-238 (Jet conversion)
drone_root = bpy.data.objects.new("Shahed_Drone", None)
bpy.context.scene.collection.objects.link(drone_root)
for name in sorted(PISTON_OBJS):
    o = bpy.data.objects.get(name)
    if o: bpy.data.objects.remove(o, do_unlink=True)

d_min_y, d_max_y = 1e9, -1e9
for name in sorted(DRONE_BASE_OBJS):
    o = bpy.data.objects.get(name)
    if not o or o.type != 'MESH': continue
    o.data.transform(M_drone); o.data.update(); o.parent = drone_root
    for v in o.data.vertices:
        d_min_y = min(d_min_y, v.co.y); d_max_y = max(d_max_y, v.co.y)

aero_aft = [v.co for v in aero.data.vertices if v.co.y > d_max_y - 0.35 and abs(v.co.x) < 0.2]
tail_z = sum(p.z for p in aero_aft) / len(aero_aft) if aero_aft else 0.0
tail_y = d_max_y - 0.12

bm = bmesh.new()
bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=True, segments=20, radius1=0.22, radius2=0.15, depth=0.52)
bmesh.ops.rotate(bm, verts=bm.verts, cent=(0, 0, 0), matrix=Matrix.Rotation(-math.pi / 2.0, 3, 'X'))
bmesh.ops.translate(bm, verts=bm.verts, vec=(0.0, tail_y + 0.20, tail_z))
add_mesh_obj("jet_nozzle", bm, mat_jet_metal, drone_root)

bm = bmesh.new()
bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=True, segments=16, radius1=0.12, radius2=0.12, depth=0.05)
bmesh.ops.rotate(bm, verts=bm.verts, cent=(0, 0, 0), matrix=Matrix.Rotation(-math.pi / 2.0, 3, 'X'))
bmesh.ops.translate(bm, verts=bm.verts, vec=(0.0, tail_y + 0.44, tail_z))
add_mesh_obj("jet_core_glow", bm, mat_jet_glow, drone_root)

bm = bmesh.new()
bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=True, segments=14, radius1=0.135, radius2=0.12, depth=0.98)
bmesh.ops.rotate(bm, verts=bm.verts, cent=(0, 0, 0), matrix=Matrix.Rotation(-math.pi / 2.0, 3, 'X'))
for v in bm.verts:
    if v.co.z < -0.02: v.co.z = -0.02
    v.co.z *= 0.92
    if v.co.y < -0.28: v.co.y -= v.co.z * 0.45
bmesh.ops.translate(bm, verts=bm.verts, vec=(0.0, tail_y - 0.58, tail_z + 0.13))
add_mesh_obj("jet_intake", bm, mat_jet_metal, drone_root)

# Tapered fairing collar & dorsal spine bridge to close any gap between fuselage, intake, and nozzle
bm = bmesh.new()
bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=True, segments=20, radius1=0.23, radius2=0.215, depth=0.40)
bmesh.ops.rotate(bm, verts=bm.verts, cent=(0, 0, 0), matrix=Matrix.Rotation(-math.pi / 2.0, 3, 'X'))
bmesh.ops.translate(bm, verts=bm.verts, vec=(0.0, tail_y - 0.04, tail_z + 0.02))
add_mesh_obj("jet_fairing_collar", bm, mat_jet_metal, drone_root)

bm = bmesh.new()
add_box(bm, 0.0, tail_y - 0.08, tail_z + 0.11, 0.18, 0.34, 0.16)
add_mesh_obj("jet_dorsal_bridge", bm, mat_jet_metal, drone_root)

for root_t in (drone_root, sh136_root):
    pe = bpy.data.objects.new("pt_exhaust", None)
    pe.location = (0.0, tail_y + 0.50, tail_z); pe.parent = root_t
    bpy.context.scene.collection.objects.link(pe)
    pc = bpy.data.objects.new("pt_cam_fpv", None)
    pc.location = (0.0, d_min_y - 0.08, tail_z + 0.02); pc.parent = root_t
    bpy.context.scene.collection.objects.link(pc)

    # Custom authored tactical details on both Shahed-238 & Shahed-136
    bm_det = bmesh.new()
    add_cyl(bm_det, 0.0, d_min_y + 0.45, tail_z - 0.10, 0.09, 0.07, 0.14, segs=12) # Chin EO/IR turret
    add_cyl(bm_det, 0.0, 0.10, tail_z + 0.16, 0.12, 0.08, 0.07, segs=12)           # Dorsal SATCOM dome
    add_cyl(bm_det, 0.0, d_min_y - 0.08, tail_z, 0.015, 0.008, 0.20, segs=8, rx=math.pi * 0.5) # Nose pitot
    add_mesh_obj(root_t.name + "_details", bm_det, mat_jet_metal, root_t)

# =========================================================================
# 2. 3-Drone Inline Angled Launch Rack
# =========================================================================
rack_root = bpy.data.objects.new("Shahed_Rack3", None)
bpy.context.scene.collection.objects.link(rack_root)

bm_rack = bmesh.new()
add_box(bm_rack, -0.82, 0.25, 0.07, 0.14, 5.6, 0.14)
add_box(bm_rack,  0.82, 0.25, 0.07, 0.14, 5.6, 0.14)
for cy in (-2.40, -0.75, 0.90, 2.55):
    add_box(bm_rack, 0.0, cy, 0.07, 1.78, 0.16, 0.14)

rack_pitch = math.radians(26.0)
tier_configs = [(0.0, 2.05, 0.95), (0.0, 0.25, 0.95), (0.0, -1.55, 0.95)]
bm_rails = bmesh.new()
for i, (tx, ty, tz) in enumerate(tier_configs):
    add_box(bm_rails, tx - 0.34, ty, tz, 0.07, 2.55, 0.09, rx=-rack_pitch)
    add_box(bm_rails, tx + 0.34, ty, tz, 0.07, 2.55, 0.09, rx=-rack_pitch)
    add_box(bm_rails, tx, ty - 0.85, tz + 0.41, 0.76, 0.10, 0.07, rx=-rack_pitch)
    add_box(bm_rails, tx, ty + 0.85, tz - 0.41, 0.76, 0.10, 0.07, rx=-rack_pitch)
    for sx in (-0.34, 0.34):
        add_box(bm_rack, sx, ty - 0.75, 0.70, 0.08, 0.10, 1.25)
        add_box(bm_rack, sx, ty + 0.65, 0.36, 0.08, 0.10, 0.56)
    add_box(bm_rack, 0.0, ty - 0.75, 0.10, 1.72, 0.10, 0.10)
    add_box(bm_rack, 0.0, ty + 0.65, 0.10, 1.72, 0.10, 0.10)
    pt = bpy.data.objects.new(f"pt_drone_{i}", None)
    pt.location = (tx, ty, tz + 0.25)
    pt.rotation_euler = Euler((-rack_pitch, 0.0, 0.0), 'XYZ')
    pt.parent = rack_root
    bpy.context.scene.collection.objects.link(pt)

for sx in (-0.34, 0.34):
    add_box(bm_rack, sx, 0.25, 0.45, 0.07, 4.6, 0.08)
add_mesh_obj("rack_frame", bm_rack, mat_rack_olive, rack_root)
add_mesh_obj("rack_rails", bm_rails, mat_jet_metal, rack_root)

# =========================================================================
# 2b. Compact 4-Drone Inline Rack (for LUCAS / Lancet on Atlas & MSV)
# =========================================================================
compact_rack4_root = bpy.data.objects.new("Compact_Rack4", None)
bpy.context.scene.collection.objects.link(compact_rack4_root)

bm_cr4 = bmesh.new()
add_box(bm_cr4, -0.68, 0.05, 0.07, 0.12, 5.4, 0.12)
add_box(bm_cr4,  0.68, 0.05, 0.07, 0.12, 5.4, 0.12)
for cy in (-2.45, -0.80, 0.85, 2.50):
    add_box(bm_cr4, 0.0, cy, 0.07, 1.48, 0.14, 0.12)

cr4_pitch = math.radians(26.0)
cr4_ys = (2.10, 0.70, -0.70, -2.10)
bm_cr4_rails = bmesh.new()
for i, ty in enumerate(cr4_ys):
    tz = 0.72
    add_box(bm_cr4_rails, -0.22, ty, tz, 0.05, 1.55, 0.07, rx=-cr4_pitch)
    add_box(bm_cr4_rails,  0.22, ty, tz, 0.05, 1.55, 0.07, rx=-cr4_pitch)
    add_box(bm_cr4_rails,  0.0, ty - 0.55, tz + 0.27, 0.50, 0.08, 0.05, rx=-cr4_pitch)
    add_box(bm_cr4_rails,  0.0, ty + 0.55, tz - 0.27, 0.50, 0.08, 0.05, rx=-cr4_pitch)
    for sx in (-0.22, 0.22):
        add_box(bm_cr4, sx, ty - 0.48, 0.52, 0.06, 0.08, 0.88)
        add_box(bm_cr4, sx, ty + 0.44, 0.28, 0.06, 0.08, 0.40)
    add_box(bm_cr4, 0.0, ty - 0.48, 0.09, 1.42, 0.08, 0.08)
    add_box(bm_cr4, 0.0, ty + 0.44, 0.09, 1.42, 0.08, 0.08)
    pt = bpy.data.objects.new(f"pt_drone_{i}", None)
    pt.location = (0.0, ty, tz + 0.16)
    pt.rotation_euler = Euler((-cr4_pitch, 0.0, 0.0), 'XYZ')
    pt.parent = compact_rack4_root
    bpy.context.scene.collection.objects.link(pt)

add_mesh_obj("cr4_frame", bm_cr4, mat_rack_olive, compact_rack4_root)
add_mesh_obj("cr4_rails", bm_cr4_rails, mat_jet_metal, compact_rack4_root)

# =========================================================================
# 2c. Compact 2-Drone Pickup Rack (for LUCAS on LCV25 / LCV45)
# =========================================================================
compact_pick2_root = bpy.data.objects.new("Compact_Pickup2", None)
bpy.context.scene.collection.objects.link(compact_pick2_root)

bm_cp2 = bmesh.new()
add_box(bm_cp2, -0.48, 0.0, 0.06, 0.10, 1.88, 0.10)
add_box(bm_cp2,  0.48, 0.0, 0.06, 0.10, 1.88, 0.10)
for cy in (-0.88, 0.0, 0.88):
    add_box(bm_cp2, 0.0, cy, 0.06, 1.06, 0.10, 0.10)

cp2_pitch = math.radians(24.0)
cp2_ys = (0.44, -0.48)
bm_cp2_rails = bmesh.new()
for i, ty in enumerate(cp2_ys):
    tz = 0.54
    add_box(bm_cp2_rails, -0.20, ty, tz, 0.05, 1.15, 0.06, rx=-cp2_pitch)
    add_box(bm_cp2_rails,  0.20, ty, tz, 0.05, 1.15, 0.06, rx=-cp2_pitch)
    add_box(bm_cp2_rails,  0.0, ty + 0.38, tz - 0.17, 0.45, 0.07, 0.05, rx=-cp2_pitch)
    for sx in (-0.20, 0.20):
        add_box(bm_cp2, sx, ty - 0.34, 0.37, 0.06, 0.07, 0.62)
        add_box(bm_cp2, sx, ty + 0.30, 0.21, 0.06, 0.07, 0.30)
    pt = bpy.data.objects.new(f"pt_drone_{i}", None)
    pt.location = (0.0, ty, tz + 0.14)
    pt.rotation_euler = Euler((-cp2_pitch, 0.0, 0.0), 'XYZ')
    pt.parent = compact_pick2_root
    bpy.context.scene.collection.objects.link(pt)

add_mesh_obj("cp2_frame", bm_cp2, mat_rack_olive, compact_pick2_root)
add_mesh_obj("cp2_rails", bm_cp2_rails, mat_jet_metal, compact_pick2_root)

# =========================================================================
# 2d. Flat 12-Drone FPV Quad Deck (no rails, 0 deg pitch, Atlas & MSV)
# =========================================================================
fpv_pad6_root = bpy.data.objects.new("FPV_Pad12", None)
bpy.context.scene.collection.objects.link(fpv_pad6_root)

bm_fp6_frame = bmesh.new()
bm_fp6_pads = bmesh.new()
add_box(bm_fp6_frame, 0.0, 0.0, 0.07, 2.24, 4.90, 0.12)
for sx in (-0.72, 0.0, 0.72):
    for sy in (1.74, 0.58, -0.58, -1.74):
        add_box(bm_fp6_pads, sx, sy, 0.15, 0.60, 0.60, 0.04)
        idx = len([c for c in fpv_pad6_root.children if c.name.startswith("pt_drone_")])
        pt = bpy.data.objects.new(f"pt_drone_{idx}", None)
        pt.location = (sx, sy, 0.24)
        pt.rotation_euler = Euler((0.0, 0.0, 0.0), 'XYZ')
        pt.parent = fpv_pad6_root
        bpy.context.scene.collection.objects.link(pt)

add_mesh_obj("fp6_deck", bm_fp6_frame, mat_rack_olive, fpv_pad6_root)
add_mesh_obj("fp6_pads", bm_fp6_pads, mat_jet_metal, fpv_pad6_root)

# =========================================================================
# 2e. Flat 2-Drone FPV Quad Pickup Pad (no rails, 0 deg pitch, LCV25 / LCV45)
# =========================================================================
fpv_pad2_root = bpy.data.objects.new("FPV_Pad2", None)
bpy.context.scene.collection.objects.link(fpv_pad2_root)

bm_fp2_frame = bmesh.new()
bm_fp2_pads = bmesh.new()
add_box(bm_fp2_frame, 0.0, 0.0, 0.06, 1.16, 1.85, 0.10)
for i, sy in enumerate((0.45, -0.45)):
    add_box(bm_fp2_pads, 0.0, sy, 0.13, 0.68, 0.68, 0.04)
    pt = bpy.data.objects.new(f"pt_drone_{i}", None)
    pt.location = (0.0, sy, 0.22)
    pt.rotation_euler = Euler((0.0, 0.0, 0.0), 'XYZ')
    pt.parent = fpv_pad2_root
    bpy.context.scene.collection.objects.link(pt)

add_mesh_obj("fp2_deck", bm_fp2_frame, mat_rack_olive, fpv_pad2_root)
add_mesh_obj("fp2_pads", bm_fp2_pads, mat_jet_metal, fpv_pad2_root)

# =========================================================================
# 2f. 18-Tube Lancet Battery (3 rows x 6 cols, Atlas & MSV)
# =========================================================================
lancet_tube10_root = bpy.data.objects.new("Lancet_Tube18", None)
bpy.context.scene.collection.objects.link(lancet_tube10_root)

bm_lt10_frame = bmesh.new()
bm_lt10_tubes = bmesh.new()
add_box(bm_lt10_frame, -0.92, 0.0, 0.07, 0.12, 2.10, 0.12)
add_box(bm_lt10_frame,  0.92, 0.0, 0.07, 0.12, 2.10, 0.12)
for cy in (-0.90, 0.0, 0.90):
    add_box(bm_lt10_frame, 0.0, cy, 0.07, 1.96, 0.14, 0.12)
for sx in (-0.86, 0.86):
    add_box(bm_lt10_frame, sx, -0.42, 0.68, 0.08, 0.10, 1.18)
    add_box(bm_lt10_frame, sx,  0.42, 0.44, 0.08, 0.10, 0.70)

lt10_pitch = math.radians(26.0)
lt10_cols = (-0.825, -0.495, -0.165, 0.165, 0.495, 0.825)
lt10_rows = (0.48, 0.80, 1.12)
idx = 0
for tz in lt10_rows:
    add_box(bm_lt10_frame, 0.0, 0.0, tz, 1.94, 0.95, 0.06, rx=-lt10_pitch)
    for tx in lt10_cols:
        add_tube(bm_lt10_tubes, tx, 0.0, tz, 0.130, 0.110, 1.80, segs=16, rx=math.pi * 0.5 - lt10_pitch)
        pt = bpy.data.objects.new(f"pt_drone_{idx}", None)
        pt.location = (tx, 0.0, tz)
        pt.rotation_euler = Euler((-lt10_pitch, 0.0, 0.0), 'XYZ')
        pt.parent = lancet_tube10_root
        bpy.context.scene.collection.objects.link(pt)
        idx += 1

add_mesh_obj("lt10_frame", bm_lt10_frame, mat_rack_olive, lancet_tube10_root)
add_mesh_obj("lt10_tubes", bm_lt10_tubes, mat_jet_metal, lancet_tube10_root)

# =========================================================================
# 2g. 8-Tube Lancet Pickup Battery (2 rows x 4 cols, KAR LCV25 / LCV45)
# =========================================================================
lancet_tube4_root = bpy.data.objects.new("Lancet_Tube8", None)
bpy.context.scene.collection.objects.link(lancet_tube4_root)

bm_lt4_frame = bmesh.new()
bm_lt4_tubes = bmesh.new()
add_box(bm_lt4_frame, -0.60, 0.0, 0.06, 0.10, 1.66, 0.10)
add_box(bm_lt4_frame,  0.60, 0.0, 0.06, 0.10, 1.66, 0.10)
for cy in (-0.72, 0.0, 0.72):
    add_box(bm_lt4_frame, 0.0, cy, 0.06, 1.30, 0.10, 0.10)
for sx in (-0.56, 0.56):
    add_box(bm_lt4_frame, sx, -0.34, 0.46, 0.07, 0.08, 0.74)
    add_box(bm_lt4_frame, sx,  0.34, 0.29, 0.07, 0.08, 0.40)

lt4_pitch = math.radians(24.0)
idx = 0
for tz in (0.42, 0.74):
    add_box(bm_lt4_frame, 0.0, 0.0, tz, 1.26, 0.80, 0.05, rx=-lt4_pitch)
    for tx in (-0.48, -0.16, 0.16, 0.48):
        add_tube(bm_lt4_tubes, tx, 0.0, tz, 0.125, 0.108, 1.58, segs=16, rx=math.pi * 0.5 - lt4_pitch)
        pt = bpy.data.objects.new(f"pt_drone_{idx}", None)
        pt.location = (tx, 0.0, tz)
        pt.rotation_euler = Euler((-lt4_pitch, 0.0, 0.0), 'XYZ')
        pt.parent = lancet_tube4_root
        bpy.context.scene.collection.objects.link(pt)
        idx += 1

add_mesh_obj("lt4_frame", bm_lt4_frame, mat_rack_olive, lancet_tube4_root)
add_mesh_obj("lt4_tubes", bm_lt4_tubes, mat_jet_metal, lancet_tube4_root)

# =========================================================================
# 2h. Heavy 2-Drone Rack for Geran-5 (~5.6m Cruise Drone, Atlas & MSV)
# =========================================================================
g5_rack2_root = bpy.data.objects.new("Geran5_Rack2", None)
bpy.context.scene.collection.objects.link(g5_rack2_root)

bm_g5r_frame = bmesh.new()
bm_g5r_rails = bmesh.new()
add_box(bm_g5r_frame, -0.84, 0.0, 0.07, 0.14, 5.40, 0.14)
add_box(bm_g5r_frame,  0.84, 0.0, 0.07, 0.14, 5.40, 0.14)
for cy in (-2.40, -0.80, 0.80, 2.40):
    add_box(bm_g5r_frame, 0.0, cy, 0.07, 1.82, 0.16, 0.14)

g5_pitch = math.radians(22.0)
for i, ty in enumerate((1.15, -1.25)):
    tz = 1.05
    add_box(bm_g5r_rails, -0.36, ty, tz, 0.08, 3.10, 0.10, rx=-g5_pitch)
    add_box(bm_g5r_rails,  0.36, ty, tz, 0.08, 3.10, 0.10, rx=-g5_pitch)
    add_box(bm_g5r_rails,  0.0, ty - 1.0, tz + 0.40, 0.80, 0.12, 0.08, rx=-g5_pitch)
    add_box(bm_g5r_rails,  0.0, ty + 1.0, tz - 0.40, 0.80, 0.12, 0.08, rx=-g5_pitch)
    for sx in (-0.36, 0.36):
        add_box(bm_g5r_frame, sx, ty - 0.90, 0.78, 0.09, 0.11, 1.42)
        add_box(bm_g5r_frame, sx, ty + 0.80, 0.40, 0.09, 0.11, 0.66)
    pt = bpy.data.objects.new(f"pt_drone_{i}", None)
    pt.location = (0.0, ty, tz + 0.32)
    pt.rotation_euler = Euler((-g5_pitch, 0.0, 0.0), 'XYZ')
    pt.parent = g5_rack2_root
    bpy.context.scene.collection.objects.link(pt)

add_mesh_obj("g5r_frame", bm_g5r_frame, mat_rack_olive, g5_rack2_root)
add_mesh_obj("g5r_rails", bm_g5r_rails, mat_jet_metal, g5_rack2_root)

# =========================================================================
# 2i. Helicopter External Pylon Pods (2x Lancet Tube Pod & 2x FPV Cradle)
# =========================================================================
heli_lancet_root = bpy.data.objects.new("Heli_Lancet_Pod2", None)
bpy.context.scene.collection.objects.link(heli_lancet_root)
bm_hlp_frame = bmesh.new()
bm_hlp_tubes = bmesh.new()
add_box(bm_hlp_frame, 0.0, 0.0, -0.06, 0.42, 0.72, 0.10)
for i, tx in enumerate((-0.16, 0.16)):
    add_tube(bm_hlp_tubes, tx, 0.0, -0.22, 0.130, 0.110, 1.75, segs=16, rx=math.pi * 0.5)
    pt = bpy.data.objects.new(f"pt_drone_{i}", None)
    pt.location = (tx, 0.0, -0.22)
    pt.rotation_euler = Euler((0.0, 0.0, 0.0), 'XYZ')
    pt.parent = heli_lancet_root
    bpy.context.scene.collection.objects.link(pt)
add_mesh_obj("hlp_mount", bm_hlp_frame, mat_rack_olive, heli_lancet_root)
add_mesh_obj("hlp_tubes", bm_hlp_tubes, mat_jet_metal, heli_lancet_root)

heli_fpv_root = bpy.data.objects.new("Heli_FPV_Pod2", None)
bpy.context.scene.collection.objects.link(heli_fpv_root)
bm_hfp = bmesh.new()
add_box(bm_hfp, 0.0, 0.0, -0.06, 0.24, 1.32, 0.08)
for i, ty in enumerate((-0.46, 0.46)):
    add_box(bm_hfp, 0.0, ty, -0.14, 0.28, 0.28, 0.08)
    pt = bpy.data.objects.new(f"pt_drone_{i}", None)
    pt.location = (0.0, ty, -0.26)
    pt.rotation_euler = Euler((0.0, 0.0, 0.0), 'XYZ')
    pt.parent = heli_fpv_root
    bpy.context.scene.collection.objects.link(pt)
add_mesh_obj("hfp_rack", bm_hfp, mat_jet_metal, heli_fpv_root)

# =========================================================================
# 2j. Heavy Single-Rail Launcher for FP-5 Flamingo (~6.4m Cruise Missile)
# =========================================================================
fp5_rack1_root = bpy.data.objects.new("FP5_Rack1", None)
bpy.context.scene.collection.objects.link(fp5_rack1_root)
bm_fp5r_frame = bmesh.new()
bm_fp5r_rails = bmesh.new()
add_box(bm_fp5r_frame, -0.80, 0.0, 0.08, 0.14, 5.40, 0.14)
add_box(bm_fp5r_frame,  0.80, 0.0, 0.08, 0.14, 5.40, 0.14)
for cy in (-2.40, -0.80, 0.80, 2.40):
    add_box(bm_fp5r_frame, 0.0, cy, 0.08, 1.74, 0.16, 0.14)
fp5_pitch = math.radians(20.0)
add_box(bm_fp5r_rails, -0.40, 0.0, 1.10, 0.09, 4.40, 0.11, rx=-fp5_pitch)
add_box(bm_fp5r_rails,  0.40, 0.0, 1.10, 0.09, 4.40, 0.11, rx=-fp5_pitch)
add_box(bm_fp5r_rails,  0.0, -1.40, 1.58, 0.90, 0.14, 0.09, rx=-fp5_pitch)
add_box(bm_fp5r_rails,  0.0,  1.40, 0.62, 0.90, 0.14, 0.09, rx=-fp5_pitch)
for sx in (-0.40, 0.40):
    add_box(bm_fp5r_frame, sx, -1.30, 0.84, 0.10, 0.12, 1.54)
    add_box(bm_fp5r_frame, sx,  1.20, 0.36, 0.10, 0.12, 0.58)
pt_fp5 = bpy.data.objects.new("pt_drone_0", None)
pt_fp5.location = (0.0, 0.0, 1.48)
pt_fp5.rotation_euler = Euler((-fp5_pitch, 0.0, 0.0), 'XYZ')
pt_fp5.parent = fp5_rack1_root
bpy.context.scene.collection.objects.link(pt_fp5)
add_mesh_obj("fp5r_frame", bm_fp5r_frame, mat_rack_olive, fp5_rack1_root)
add_mesh_obj("fp5r_rails", bm_fp5r_rails, mat_jet_metal, fp5_rack1_root)

# =========================================================================
# 3. Gerbera UAV (from gerbera.fbx)
# =========================================================================
bpy.ops.object.select_all(action='DESELECT')
bpy.ops.import_scene.fbx(filepath=FBX_GERBERA)
gerb_objs = list(bpy.context.selected_objects)
for o in gerb_objs:
    if o.type == 'MESH':
        o.select_set(True); bpy.context.view_layer.objects.active = o
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

# Measure center & bounds (+Y was nose, -Y was tail/rotor)
g_pts = [v.co for o in gerb_objs if o.type == 'MESH' for v in o.data.vertices]
g_center = Vector((
    (min(p.x for p in g_pts) + max(p.x for p in g_pts)) * 0.5,
    (min(p.y for p in g_pts) + max(p.y for p in g_pts)) * 0.5,
    (min(p.z for p in g_pts) + max(p.z for p in g_pts)) * 0.5,
))
M_gerb = Matrix.Scale(0.58, 4) @ Matrix.Rotation(math.pi, 4, 'Z') @ Matrix.Translation(-g_center)

gerb_root = bpy.data.objects.new("Gerbera_Drone", None)
bpy.context.scene.collection.objects.link(gerb_root)

g_min_y, g_max_y = 1e9, -1e9
for o in gerb_objs:
    if o.type != 'MESH': continue
    o.data.transform(M_gerb); o.data.update()
    o.data.materials.clear(); o.data.materials.append(mat_gerbera)
    o.parent = gerb_root
    if "rotor" in o.name.lower():
        o.name = "prop_spin"
        center_origin_to_bbox(o)
    for v in o.data.vertices:
        g_min_y = min(g_min_y, v.co.y); g_max_y = max(g_max_y, v.co.y)

pe = bpy.data.objects.new("pt_exhaust", None)
pe.location = (0.0, g_max_y + 0.05, 0.0); pe.parent = gerb_root
bpy.context.scene.collection.objects.link(pe)
pc = bpy.data.objects.new("pt_cam_fpv", None)
pc.location = (0.0, g_min_y - 0.08, 0.0); pc.parent = gerb_root
bpy.context.scene.collection.objects.link(pc)

bm_gd = bmesh.new()
add_cyl(bm_gd, 0.0, g_min_y + 0.25, -0.06, 0.055, 0.045, 0.09, segs=10)
add_box(bm_gd, 0.0, g_max_y - 0.20, 0.08, 0.018, 0.24, 0.14)
add_mesh_obj("gerb_details", bm_gd, mat_jet_metal, gerb_root)

# =========================================================================
# 4. Strike FPV Drone (from _uav_inf_strike_drone_shop.obj)
# =========================================================================
bpy.ops.object.select_all(action='DESELECT')
bpy.ops.wm.obj_import(filepath=OBJ_FPV)
fpv_objs = list(bpy.context.selected_objects)
for o in fpv_objs:
    if o.type == 'MESH':
        o.select_set(True); bpy.context.view_layer.objects.active = o
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

f_pts = [v.co for o in fpv_objs if o.type == 'MESH' for v in o.data.vertices]
f_center = Vector((
    (min(p.x for p in f_pts) + max(p.x for p in f_pts)) * 0.5,
    (min(p.y for p in f_pts) + max(p.y for p in f_pts)) * 0.5,
    (min(p.z for p in f_pts) + max(p.z for p in f_pts)) * 0.5,
))
M_fpv = Matrix.Scale(1.35, 4) @ Matrix.Translation(-f_center)

fpv_root = bpy.data.objects.new("LUCAS_Drone", None)
bpy.context.scene.collection.objects.link(fpv_root)

f_min_y, f_max_y = 1e9, -1e9
for o in fpv_objs:
    if o.type != 'MESH': continue
    o.data.transform(M_fpv); o.data.update()
    o.data.materials.clear(); o.data.materials.append(mat_fpv)
    o.parent = fpv_root
    if "prop" in o.name.lower():
        o.name = "prop_spin"
        center_origin_to_bbox(o)
    for v in o.data.vertices:
        f_min_y = min(f_min_y, v.co.y); f_max_y = max(f_max_y, v.co.y)

pe = bpy.data.objects.new("pt_exhaust", None)
pe.location = (0.0, f_max_y + 0.05, 0.0); pe.parent = fpv_root
bpy.context.scene.collection.objects.link(pe)
pc = bpy.data.objects.new("pt_cam_fpv", None)
pc.location = (0.0, f_min_y - 0.06, 0.0); pc.parent = fpv_root
bpy.context.scene.collection.objects.link(pc)

bm_ld = bmesh.new()
add_cyl(bm_ld, 0.0, f_min_y + 0.35, -0.07, 0.065, 0.055, 0.10, segs=10)
add_box(bm_ld, -0.78, f_max_y - 0.30, 0.0, 0.015, 0.26, 0.16)
add_box(bm_ld,  0.78, f_max_y - 0.30, 0.0, 0.015, 0.26, 0.16)
add_mesh_obj("lucas_details", bm_ld, mat_jet_metal, fpv_root)

# =========================================================================
# 5. Lancet-3 ZALA 52 (Detailed cylindrical fuselage + tapered swept X-wings)
# =========================================================================
lancet_root = bpy.data.objects.new("Lancet_Drone", None)
bpy.context.scene.collection.objects.link(lancet_root)

bm_lbody = bmesh.new()
# Contoured multi-stage composite fuselage (along Y: -0.88 nose -> +0.82 tail)
add_cyl(bm_lbody, 0.0,  0.00, 0.0, 0.076, 0.076, 0.96, segs=20, rx=math.pi * 0.5)   # Mid-body
add_cyl(bm_lbody, 0.0, -0.62, 0.0, 0.076, 0.044, 0.30, segs=20, rx=math.pi * 0.5)   # Nose taper
add_cyl(bm_lbody, 0.0, -0.81, 0.0, 0.044, 0.018, 0.14, segs=16, rx=math.pi * 0.5)   # Ogive nose tip
add_cyl(bm_lbody, 0.0,  0.63, 0.0, 0.042, 0.076, 0.30, segs=20, rx=math.pi * 0.5)   # Tail taper
add_box(bm_lbody, 0.0, -0.10, 0.072, 0.044, 0.62, 0.028)                            # Dorsal avionics fairing
add_cyl(bm_lbody, 0.0, -0.18, 0.0, 0.081, 0.081, 0.035, segs=20, rx=math.pi * 0.5)  # Front wing collar
add_cyl(bm_lbody, 0.0,  0.42, 0.0, 0.080, 0.080, 0.030, segs=20, rx=math.pi * 0.5)  # Rear wing collar
ob_lbody = add_mesh_obj("lancet_body", bm_lbody, mat_lancet, lancet_root)
project_aircraft_uvs(ob_lbody.data)

# Optical nose dome + chin EO/IR gimbal ball
bm_lopt = bmesh.new()
add_cyl(bm_lopt, 0.0, -0.88, 0.0, 0.022, 0.008, 0.05, segs=14, rx=math.pi * 0.5)
add_cyl(bm_lopt, 0.0, -0.50, -0.078, 0.036, 0.028, 0.055, segs=14)
add_mesh_obj("lancet_optics", bm_lopt, mat_optics, lancet_root)

# Pusher propeller at tail (curved 2-blade + metallic spinner)
bm_lprop = bmesh.new()
add_box(bm_lprop, -0.095, 0.0, 0.0, 0.19, 0.026, 0.007, rx=math.radians(16.0))
add_box(bm_lprop,  0.095, 0.0, 0.0, 0.19, 0.026, 0.007, rx=-math.radians(16.0))
add_cyl(bm_lprop, 0.0, 0.02, 0.0, 0.028, 0.014, 0.07, segs=12, rx=-math.pi * 0.5)
lprop_ob = add_mesh_obj("prop_spin", bm_lprop, mat_jet_metal, lancet_root)
lprop_ob.location = (0.0, 0.81, 0.0)

# 8 Articulated Folding X-Wing Blades (tapered, swept diamond-airfoil)
def make_lancet_wing(name, y_pos, angle_deg, span, chord):
    b = bmesh.new()
    stations = 6
    rings = []
    for si in range(stations):
        t = si / float(stations - 1)
        x = t * span
        c = chord * (1.0 - 0.42 * t)
        sweep = 0.08 * span * t
        th = 0.009 * (1.0 - 0.65 * t)
        le_y = -c * 0.45 + sweep
        mid_y = c * 0.05 + sweep
        te_y = c * 0.55 + sweep
        v_le = b.verts.new((x, le_y, 0.0))
        v_top = b.verts.new((x, mid_y, th))
        v_te = b.verts.new((x, te_y, 0.0))
        v_bot = b.verts.new((x, mid_y, -th))
        rings.append((v_le, v_top, v_te, v_bot))
    for si in range(stations - 1):
        r0, r1 = rings[si], rings[si + 1]
        for k in range(4):
            kn = (k + 1) % 4
            b.faces.new((r0[k], r0[kn], r1[kn], r1[k]))
    b.faces.new(rings[0][::-1])
    b.faces.new(rings[-1])
    bmesh.ops.recalc_face_normals(b, faces=b.faces)
    me_w = bpy.data.meshes.new(name)
    b.to_mesh(me_w); b.free()
    me_w.materials.append(mat_lancet)
    project_aircraft_uvs(me_w)
    ob = bpy.data.objects.new(name, me_w)
    a = math.radians(angle_deg)
    ob.location = (math.cos(a) * 0.074, y_pos, math.sin(a) * 0.074)
    ob.rotation_euler = Euler((0.0, -a, 0.0), 'XYZ')
    ob.parent = lancet_root
    bpy.context.scene.collection.objects.link(ob)
    return ob

for wi, ang in enumerate((45.0, 135.0, 225.0, 315.0)):
    make_lancet_wing(f"wing_f_{wi}", -0.18, ang, 0.56, 0.16)
    make_lancet_wing(f"wing_r_{wi}",  0.42, ang, 0.42, 0.13)

pe = bpy.data.objects.new("pt_exhaust", None)
pe.location = (0.0, 0.85, 0.0); pe.parent = lancet_root
bpy.context.scene.collection.objects.link(pe)
pc = bpy.data.objects.new("pt_cam_fpv", None)
pc.location = (0.0, -0.92, 0.0); pc.parent = lancet_root
bpy.context.scene.collection.objects.link(pc)

# =========================================================================
# 6. New FPV Strike Drone (from assets/fpv_new/FPV Drone.obj)
# =========================================================================
bpy.ops.object.select_all(action='DESELECT')
bpy.ops.wm.obj_import(filepath=OBJ_FPVQUAD)
fq_objs = [o for o in bpy.context.selected_objects if o.type == 'MESH']
bpy.ops.object.select_all(action='DESELECT')
for o in fq_objs:
    o.select_set(True); bpy.context.view_layer.objects.active = o
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

for o in fq_objs:
    if len(o.data.vertices) > 2500:
        mod = o.modifiers.new("Decimate", 'DECIMATE')
        mod.ratio = 0.35
        bpy.context.view_layer.objects.active = o
        bpy.ops.object.modifier_apply(modifier=mod.name)

R_fq = Matrix.Identity(4)
q_pts = [R_fq @ v.co for o in fq_objs for v in o.data.vertices]
q_center = Vector((
    (min(p.x for p in q_pts) + max(p.x for p in q_pts)) * 0.5,
    (min(p.y for p in q_pts) + max(p.y for p in q_pts)) * 0.5,
    (min(p.z for p in q_pts) + max(p.z for p in q_pts)) * 0.5,
))
M_fq = Matrix.Scale(1.85, 4) @ Matrix.Translation(-q_center) @ R_fq
fq_root = bpy.data.objects.new("FPVQuad_Drone", None)
bpy.context.scene.collection.objects.link(fq_root)

q_min_y, q_max_y = 1e9, -1e9
eng_centers = []
prop_objs_fq = []
for o in fq_objs:
    o.data.transform(M_fq); o.data.update()
    o.data.materials.clear(); o.data.materials.append(mat_fpvquad)
    o.parent = fq_root
    if "engine" in o.name.lower():
        pts_e = [v.co for v in o.data.vertices]
        if pts_e:
            eng_centers.append(Vector((
                (min(p.x for p in pts_e) + max(p.x for p in pts_e)) * 0.5,
                (min(p.y for p in pts_e) + max(p.y for p in pts_e)) * 0.5,
                (min(p.z for p in pts_e) + max(p.z for p in pts_e)) * 0.5,
            )))
    if "prop" in o.name.lower():
        prop_objs_fq.append(o)
    for v in o.data.vertices:
        q_min_y = min(q_min_y, v.co.y); q_max_y = max(q_max_y, v.co.y)

for r_idx, o in enumerate(prop_objs_fq):
    o.name = f"quad_rotor_{r_idx}"
    pts_p = [v.co for v in o.data.vertices]
    if pts_p and eng_centers:
        p_mid = Vector((
            (min(p.x for p in pts_p) + max(p.x for p in pts_p)) * 0.5,
            (min(p.y for p in pts_p) + max(p.y for p in pts_p)) * 0.5,
            (min(p.z for p in pts_p) + max(p.z for p in pts_p)) * 0.5,
        ))
        best_e = min(eng_centers, key=lambda ec: (ec.x - p_mid.x) ** 2 + (ec.y - p_mid.y) ** 2)
        pivot = Vector((best_e.x, best_e.y, p_mid.z))
        o.data.transform(Matrix.Translation(-pivot))
        o.data.update()
        o.location = o.location + pivot
    else:
        center_origin_to_bbox(o)

bm_fqd = bmesh.new()
add_cyl(bm_fqd, 0.0, q_min_y + 0.04, 0.03, 0.025, 0.022, 0.05, segs=10, rx=math.pi * 0.5) # Custom FPV lens hood
add_cyl(bm_fqd, 0.04, q_max_y - 0.10, 0.14, 0.005, 0.003, 0.22, segs=6)                  # Custom VTX antenna
add_mesh_obj("fpv_custom_details", bm_fqd, mat_jet_metal, fq_root)

pe = bpy.data.objects.new("pt_exhaust", None)
pe.location = (0.0, q_max_y + 0.05, 0.0); pe.parent = fq_root
bpy.context.scene.collection.objects.link(pe)
pc = bpy.data.objects.new("pt_cam_fpv", None)
pc.location = (0.0, q_min_y - 0.06, 0.04); pc.parent = fq_root
bpy.context.scene.collection.objects.link(pc)

# =========================================================================
# 7. Geran-5 Turbojet Cruise Drone (from assets/geran5/geran5.obj)
# =========================================================================
bpy.ops.object.select_all(action='DESELECT')
bpy.ops.wm.obj_import(filepath=OBJ_GERAN5)
g5_objs = []
for o in list(bpy.context.selected_objects):
    if o.type != 'MESH':
        continue
    if "p2m_entity" in o.name.lower():
        bpy.data.objects.remove(o, do_unlink=True)
        continue
    g5_objs.append(o)

bpy.ops.object.select_all(action='DESELECT')
for o in g5_objs:
    o.select_set(True); bpy.context.view_layer.objects.active = o
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

g5_pts = [v.co for o in g5_objs for v in o.data.vertices]
g5_center = Vector((
    (min(p.x for p in g5_pts) + max(p.x for p in g5_pts)) * 0.5,
    (min(p.y for p in g5_pts) + max(p.y for p in g5_pts)) * 0.5,
    (min(p.z for p in g5_pts) + max(p.z for p in g5_pts)) * 0.5,
))
M_g5 = Matrix.Scale(0.62, 4) @ Matrix.Translation(-g5_center)
g5_root = bpy.data.objects.new("Geran5_Drone", None)
bpy.context.scene.collection.objects.link(g5_root)

g5_min_x, g5_max_x = 1e9, -1e9
g5_min_y, g5_max_y = 1e9, -1e9
g5_min_z, g5_max_z = 1e9, -1e9
for o in g5_objs:
    o.data.transform(M_g5); o.data.update()
    o.data.materials.clear(); o.data.materials.append(mat_geran5)
    o.parent = g5_root
    for v in o.data.vertices:
        g5_min_x = min(g5_min_x, v.co.x); g5_max_x = max(g5_max_x, v.co.x)
        g5_min_y = min(g5_min_y, v.co.y); g5_max_y = max(g5_max_y, v.co.y)
        g5_min_z = min(g5_min_z, v.co.z); g5_max_z = max(g5_max_z, v.co.z)
g5_bounds = (g5_min_x, g5_max_x, g5_min_y, g5_max_y, g5_min_z, g5_max_z)
for o in g5_objs:
    project_aircraft_uvs(o.data, g5_bounds)

bm_g5d = bmesh.new()
add_cyl(bm_g5d, 0.0, g5_min_y + 0.55, -0.26, 0.085, 0.070, 0.12, segs=14)              # Chin EO/IR turret
add_cyl(bm_g5d, 0.0, 0.15, 0.21, 0.10, 0.075, 0.06, segs=14)                            # Dorsal SATCOM dome
add_cyl(bm_g5d, 0.0, 2.73, -0.179, 0.145, 0.120, 0.08, segs=16, rx=math.pi * 0.5)       # Tailcone bulkhead cap
add_mesh_obj("geran5_details", bm_g5d, mat_jet_metal, g5_root)

bm_g5_opt = bmesh.new()
add_cyl(bm_g5_opt, 0.0, g5_min_y + 0.48, -0.27, 0.042, 0.025, 0.04, segs=12, rx=math.pi * 0.5)
add_mesh_obj("geran5_optics", bm_g5_opt, mat_optics, g5_root)

bm_g5_glow = bmesh.new()
add_cyl(bm_g5_glow, 0.0, 2.42, 0.36, 0.092, 0.080, 0.05, segs=16, rx=math.pi * 0.5)
add_mesh_obj("geran5_glow", bm_g5_glow, mat_jet_glow, g5_root)

pe = bpy.data.objects.new("pt_exhaust", None)
pe.location = (0.0, 2.50, 0.36); pe.parent = g5_root
bpy.context.scene.collection.objects.link(pe)
pc = bpy.data.objects.new("pt_cam_fpv", None)
pc.location = (0.0, g5_min_y - 0.08, 0.0); pc.parent = g5_root
bpy.context.scene.collection.objects.link(pc)

# =========================================================================
# 8. FP-1 Strike UAV (~3.6m, from assets/fp1/fp1.glb)
# =========================================================================
bpy.ops.object.select_all(action='DESELECT')
bpy.ops.import_scene.gltf(filepath=GLB_FP1)
fp1_objs = [o for o in bpy.context.selected_objects if o.type == 'MESH']
bpy.ops.object.select_all(action='DESELECT')
for o in fp1_objs:
    o.select_set(True); bpy.context.view_layer.objects.active = o
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

for o in fp1_objs:
    if len(o.data.vertices) > 16000:
        mod = o.modifiers.new("Decimate", 'DECIMATE')
        mod.ratio = 12000.0 / len(o.data.vertices)
        bpy.context.view_layer.objects.active = o
        bpy.ops.object.modifier_apply(modifier=mod.name)

# In fp1.glb: +Y is up, Z is wingspan, X is nose/tail -> rotate X+90 then Z-90 so nose points -Y
R_fp1 = Matrix.Rotation(-math.pi * 0.5, 4, 'Z') @ Matrix.Rotation(math.pi * 0.5, 4, 'X')
fp1_pts = [R_fp1 @ v.co for o in fp1_objs for v in o.data.vertices]
fp1_center = Vector((
    (min(p.x for p in fp1_pts) + max(p.x for p in fp1_pts)) * 0.5,
    (min(p.y for p in fp1_pts) + max(p.y for p in fp1_pts)) * 0.5,
    (min(p.z for p in fp1_pts) + max(p.z for p in fp1_pts)) * 0.5,
))
M_fp1 = Matrix.Scale(4.0, 4) @ Matrix.Translation(-fp1_center) @ R_fp1
fp1_root = bpy.data.objects.new("FP1_Drone", None)
bpy.context.scene.collection.objects.link(fp1_root)

fp1_min_x, fp1_max_x = 1e9, -1e9
fp1_min_y, fp1_max_y = 1e9, -1e9
fp1_min_z, fp1_max_z = 1e9, -1e9
for o in fp1_objs:
    o.data.transform(M_fp1); o.data.update()
    o.data.materials.clear()
    oname = o.name.lower()
    if "002" in oname or "005" in oname:
        o.data.materials.append(mat_jet_metal)
        o.name = "prop_spin"
        center_origin_to_bbox(o)
    elif "001" in oname or "004" in oname:
        o.data.materials.append(mat_jet_metal)
    else:
        o.data.materials.append(mat_fp1)
    o.parent = fp1_root
    for v in o.data.vertices:
        fp1_min_x = min(fp1_min_x, v.co.x); fp1_max_x = max(fp1_max_x, v.co.x)
        fp1_min_y = min(fp1_min_y, v.co.y); fp1_max_y = max(fp1_max_y, v.co.y)
        fp1_min_z = min(fp1_min_z, v.co.z); fp1_max_z = max(fp1_max_z, v.co.z)
fp1_bounds = (fp1_min_x, fp1_max_x, fp1_min_y, fp1_max_y, fp1_min_z, fp1_max_z)
for o in fp1_objs:
    if o.name != "prop_spin":
        project_aircraft_uvs(o.data, fp1_bounds)

pe = bpy.data.objects.new("pt_exhaust", None)
pe.location = (0.0, fp1_max_y + 0.08, 0.0); pe.parent = fp1_root
bpy.context.scene.collection.objects.link(pe)
pc = bpy.data.objects.new("pt_cam_fpv", None)
pc.location = (0.0, fp1_min_y - 0.08, 0.0); pc.parent = fp1_root
bpy.context.scene.collection.objects.link(pc)

# =========================================================================
# 9. FP-5 Flamingo Heavy Cruise Drone (~6.4m, from assets/fp5/fp5.glb)
# =========================================================================
bpy.ops.object.select_all(action='DESELECT')
bpy.ops.import_scene.gltf(filepath=GLB_FP5)
fp5_objs = [o for o in bpy.context.selected_objects if o.type == 'MESH']
bpy.ops.object.select_all(action='DESELECT')
for o in fp5_objs:
    o.select_set(True); bpy.context.view_layer.objects.active = o
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

for o in fp5_objs:
    if len(o.data.vertices) > 8000:
        mod = o.modifiers.new("Decimate", 'DECIMATE')
        mod.ratio = 6000.0 / len(o.data.vertices)
        bpy.context.view_layer.objects.active = o
        bpy.ops.object.modifier_apply(modifier=mod.name)

# In fp5.glb: +Z is up, Y is wingspan, X is nose/tail -> rotate Z -90 so nose points -Y
R_fp5 = Matrix.Rotation(-math.pi * 0.5, 4, 'Z')
fp5_pts = [R_fp5 @ v.co for o in fp5_objs for v in o.data.vertices]
fp5_center = Vector((
    (min(p.x for p in fp5_pts) + max(p.x for p in fp5_pts)) * 0.5,
    (min(p.y for p in fp5_pts) + max(p.y for p in fp5_pts)) * 0.5,
    (min(p.z for p in fp5_pts) + max(p.z for p in fp5_pts)) * 0.5,
))
M_fp5 = Matrix.Scale(7.0, 4) @ Matrix.Translation(-fp5_center) @ R_fp5
fp5_root = bpy.data.objects.new("FP5_Drone", None)
bpy.context.scene.collection.objects.link(fp5_root)

fp5_min_x, fp5_max_x = 1e9, -1e9
fp5_min_y, fp5_max_y = 1e9, -1e9
fp5_min_z, fp5_max_z = 1e9, -1e9
for o in fp5_objs:
    o.data.transform(M_fp5); o.data.update()
    o.data.materials.clear(); o.data.materials.append(mat_fp5)
    o.parent = fp5_root
    for v in o.data.vertices:
        fp5_min_x = min(fp5_min_x, v.co.x); fp5_max_x = max(fp5_max_x, v.co.x)
        fp5_min_y = min(fp5_min_y, v.co.y); fp5_max_y = max(fp5_max_y, v.co.y)
        fp5_min_z = min(fp5_min_z, v.co.z); fp5_max_z = max(fp5_max_z, v.co.z)
fp5_bounds = (fp5_min_x, fp5_max_x, fp5_min_y, fp5_max_y, fp5_min_z, fp5_max_z)
for o in fp5_objs:
    project_aircraft_uvs(o.data, fp5_bounds)

bm_fp5_glow = bmesh.new()
add_cyl(bm_fp5_glow, 0.0, fp5_max_y - 0.68, 0.27, 0.125, 0.105, 0.05, segs=14, rx=math.pi*0.5)
add_mesh_obj("fp5_glow", bm_fp5_glow, mat_jet_glow, fp5_root)

pe = bpy.data.objects.new("pt_exhaust", None)
pe.location = (0.0, fp5_max_y - 0.60, 0.27); pe.parent = fp5_root
bpy.context.scene.collection.objects.link(pe)
pc = bpy.data.objects.new("pt_cam_fpv", None)
pc.location = (0.0, fp5_min_y - 0.10, 0.0); pc.parent = fp5_root
bpy.context.scene.collection.objects.link(pc)

# =========================================================================
# 5. Textures & ATL2 Export
# =========================================================================
tex_cache_bytes = {}
def load_resized_png(path, max_dim=1024, tint=(1.0, 1.0, 1.0), contrast=1.08, grid_darken=0.0):
    img = bpy.data.images.load(path)
    w, h = img.size
    if w > max_dim or h > max_dim:
        scale = max_dim / float(max(w, h))
        img.scale(int(w * scale), int(h * scale))
    w, h = img.size
    px = list(img.pixels)
    tr, tg, tb = tint
    for y in range(h):
        for x in range(w):
            i = (y * w + x) * 4
            r = ((px[i] - 0.5) * contrast + 0.5) * tr
            g = ((px[i + 1] - 0.5) * contrast + 0.5) * tg
            b = ((px[i + 2] - 0.5) * contrast + 0.5) * tb
            grain = ((((x * 73856093) ^ (y * 19349663)) & 255) / 255.0 - 0.5) * 0.03
            px[i]     = min(1.0, max(0.0, r + grain))
            px[i + 1] = min(1.0, max(0.0, g + grain))
            px[i + 2] = min(1.0, max(0.0, b + grain))
    img.pixels = px
    tmp_p = os.path.join(WORK, "res", "_tmp_" + os.path.splitext(os.path.basename(path))[0] + ".png")
    img.filepath_raw = tmp_p
    img.file_format = 'PNG'
    img.save()
    with open(tmp_p, "rb") as f:
        data = f.read()
    os.remove(tmp_p)
    return data

def make_livery_png(name, base_rgb, camo_rgb, nose_rgb, stripe_rgb, stripe_v=0.80, camo_scale=44, size=512):
    img = bpy.data.images.new(name, width=size, height=size)
    px = [1.0] * (size * size * 4)
    br, bg, bb = base_rgb
    cr, cg, cb = camo_rgb
    nr, ng, nb = nose_rgb
    sr, sg, sb = stripe_rgb
    panel_vs = (0.14, 0.34, 0.56, 0.76)
    inv_s = 1.0 / float(size)
    for y in range(size):
        v = y * inv_s
        panel_v = any(abs(v - pv) < 0.0035 for pv in panel_vs)
        is_stripe = abs(v - stripe_v) < 0.022
        nose_w = max(0.0, min(1.0, (0.13 - v) / 0.025)) if v < 0.13 else 0.0
        for x in range(size):
            u = x * inv_s
            w1 = math.sin((u * 0.866 + v * 0.500) * camo_scale)
            w2 = math.cos((u * 0.500 - v * 0.866) * (camo_scale * 0.73))
            camo_t = 1.0 if (w1 + w2 * 0.8) > 0.25 else 0.0
            r = br + (cr - br) * camo_t
            g = bg + (cg - bg) * camo_t
            b = bb + (cb - bb) * camo_t
            if nose_w > 0.0:
                r = r + (nr - r) * nose_w
                g = g + (ng - g) * nose_w
                b = b + (nb - b) * nose_w
            if is_stripe:
                r, g, b = sr, sg, sb
            if panel_v or abs(u - 0.5) < 0.004:
                r *= 0.90; g *= 0.90; b *= 0.90
            grain = ((((x * 73856093) ^ (y * 19349663)) & 255) / 255.0 - 0.5) * 0.028
            i = (y * size + x) * 4
            px[i]     = min(1.0, max(0.0, r + grain))
            px[i + 1] = min(1.0, max(0.0, g + grain))
            px[i + 2] = min(1.0, max(0.0, b + grain))
            px[i + 3] = 1.0
    img.pixels = px
    tmp_p = os.path.join(WORK, "res", "_tmp_" + name + ".png")
    img.filepath_raw = tmp_p
    img.file_format = 'PNG'
    img.save()
    with open(tmp_p, "rb") as f:
        data = f.read()
    os.remove(tmp_p)
    bpy.data.images.remove(img)
    return data

tex_cache_bytes["shahed"] = load_resized_png(TEX_SHAHED, 768, tint=(0.44, 0.46, 0.50), contrast=1.18)
tex_cache_bytes["launch rail"] = load_resized_png(TEX_RAIL, 768, tint=(0.95, 0.96, 0.92), contrast=1.08)
tex_cache_bytes["Shahed136_Mat"] = load_resized_png(TEX_SHAHED, 768, tint=(0.98, 0.91, 0.76), contrast=1.12)
tex_cache_bytes["Gerbera_Mat"] = load_resized_png(TEX_GERBERA, 768, tint=(0.94, 0.96, 0.99), contrast=1.10)
tex_cache_bytes["LUCAS_Mat"] = load_resized_png(TEX_FPV, 768, tint=(0.74, 0.80, 0.68), contrast=1.14)
tex_cache_bytes["FPVQuad_Mat"] = load_resized_png(TEX_FPVQUAD, 768, tint=(0.82, 0.86, 0.78), contrast=1.16)
tex_cache_bytes["Geran5_Mat"] = make_livery_png("Geran5_Livery", base_rgb=(0.24, 0.27, 0.31), camo_rgb=(0.15, 0.17, 0.21), nose_rgb=(0.10, 0.11, 0.13), stripe_rgb=(0.72, 0.16, 0.12), stripe_v=0.82)
tex_cache_bytes["Lancet_Mat"] = make_livery_png("Lancet_Livery", base_rgb=(0.66, 0.69, 0.71), camo_rgb=(0.36, 0.40, 0.38), nose_rgb=(0.14, 0.15, 0.17), stripe_rgb=(0.82, 0.34, 0.10), stripe_v=0.22)
tex_cache_bytes["FP1_Mat"] = make_livery_png("FP1_Livery", base_rgb=(0.72, 0.76, 0.80), camo_rgb=(0.45, 0.52, 0.58), nose_rgb=(0.18, 0.20, 0.23), stripe_rgb=(0.86, 0.72, 0.16), stripe_v=0.84)
tex_cache_bytes["FP5_Mat"] = make_livery_png("FP5_Livery", base_rgb=(0.46, 0.24, 0.58), camo_rgb=(0.30, 0.15, 0.42), nose_rgb=(0.16, 0.12, 0.22), stripe_rgb=(0.88, 0.52, 0.18), stripe_v=0.78)

buf = bytearray()
def w_i(v): buf.extend(struct.pack("<i", v))
def w_f(*v): buf.extend(struct.pack("<%df" % len(v), *v))
def w_s(s): b = s.encode("utf8"); w_i(len(b)); buf.extend(b)

M3 = Matrix(((-1, 0, 0), (0, 0, 1), (0, -1, 0)))
M4 = M3.to_4x4(); M4i = M4.inverted()
def to_unity(mw_b): return M4 @ mw_b @ M4i
def trs(m):
    loc, rot, scl = m.decompose()
    return (loc.x, loc.y, loc.z), (rot.x, rot.y, rot.z, rot.w), (abs(scl.x), abs(scl.y), abs(scl.z))

mats = []; mat_index = {}
def mat_id(m):
    if m is None: m = mat_jet_metal
    if m.name in mat_index: return mat_index[m.name]
    col = (0.5, 0.5, 0.5, 1.0); metal = 0.0; rough = 0.6; emit = (0.0, 0.0, 0.0); flags = 0; png = b""
    if m.name in tex_cache_bytes:
        png = tex_cache_bytes[m.name]; flags |= 2; col = (1.0, 1.0, 1.0, 1.0); rough = 0.52
    elif m.node_tree:
        b = m.node_tree.nodes.get("Principled BSDF")
        if b:
            c = b.inputs["Base Color"].default_value
            col = (c[0], c[1], c[2], c[3])
            metal = b.inputs["Metallic"].default_value
            rough = b.inputs["Roughness"].default_value
            es = b.inputs["Emission Strength"].default_value
            ec = b.inputs["Emission Color"].default_value
            if es > 0 and (ec[0] + ec[1] + ec[2]) > 0.01:
                emit = (ec[0] * min(es, 3.0) * 0.6, ec[1] * min(es, 3.0) * 0.6, ec[2] * min(es, 3.0) * 0.6)
    mats.append((m.name, col, metal, 1.0 - rough, emit, flags, png))
    mat_index[m.name] = len(mats) - 1
    return mat_index[m.name]

DRONE_SMOOTH_ROOTS = (drone_root, sh136_root, gerb_root, fpv_root, lancet_root, fq_root, g5_root, fp1_root, fp5_root)
for r_obj in DRONE_SMOOTH_ROOTS:
    for ch in r_obj.children:
        if ch.type != 'MESH' or not ch.data or len(ch.data.polygons) == 0:
            continue
        bm_s = bmesh.new()
        bm_s.from_mesh(ch.data)
        sharp_edges = [e for e in bm_s.edges if len(e.link_faces) == 2 and e.calc_face_angle(0.0) > 0.75]
        if sharp_edges:
            bmesh.ops.split_edges(bm_s, edges=sharp_edges)
        bm_s.to_mesh(ch.data)
        bm_s.free()
        for poly in ch.data.polygons:
            poly.use_smooth = True
        ch.data.update()

meshes = []; mesh_cache = {}
dg = bpy.context.evaluated_depsgraph_get()
def mesh_id(o):
    key = o.data.name
    if key in mesh_cache: return mesh_cache[key]
    oe = o.evaluated_get(dg)
    me = oe.to_mesh(); me.calc_loop_triangles()
    uvl = me.uv_layers.active
    try:
        cn = me.corner_normals; cnorm = lambda li: cn[li].vector
    except Exception:
        me.calc_normals_split(); cnorm = lambda li: me.loops[li].normal
    verts = {}; pos = []; nrm = []; uv = []; subs = {}
    for tri in me.loop_triangles:
        mi = o.material_slots[tri.material_index].material if o.material_slots else None
        sid = mat_id(mi); idx = []
        for li in tri.loops:
            vi = me.loops[li].vertex_index; p = me.vertices[vi].co; n = cnorm(li)
            t = uvl.data[li].uv if uvl else (0.0, 0.0)
            k = (vi, round(n[0], 3), round(n[1], 3), round(n[2], 3), round(t[0], 4), round(t[1], 4))
            j = verts.get(k)
            if j is None:
                j = len(pos); verts[k] = j
                pos.append((-p[0], p[2], -p[1])); nrm.append((-n[0], n[2], -n[1])); uv.append((t[0], t[1]))
            idx.append(j)
        subs.setdefault(sid, []).extend((idx[0], idx[2], idx[1]))
    oe.to_mesh_clear()
    meshes.append((key, pos, nrm, uv, subs))
    mesh_cache[key] = len(meshes) - 1
    return mesh_cache[key]

groups = []
def build_group(gname, root):
    nodes = sorted(root.children, key=lambda x: x.name)
    recs = []
    for o in nodes:
        mw = to_unity(root.matrix_world.inverted() @ o.matrix_world)
        p, r, s = trs(mw)
        mid = mesh_id(o) if o.type == 'MESH' else -1
        clean_name = o.name.split(".")[0] if (o.name.startswith("pt_") or o.name.startswith("prop_") or o.name.startswith("quad_rotor_")) else o.name
        recs.append((clean_name, -1, p, r, s, mid, ""))
    groups.append((gname, recs, 0, []))
    print(f"Group {gname}: {len(recs)} nodes")

bpy.context.view_layer.update()
build_group("Shahed_Rail_Pickup", pickup_root)
build_group("Shahed_Rack3", rack_root)
build_group("Compact_Rack4", compact_rack4_root)
build_group("Compact_Pickup2", compact_pick2_root)
build_group("FPV_Pad12", fpv_pad6_root)
build_group("FPV_Pad2", fpv_pad2_root)
build_group("Lancet_Tube18", lancet_tube10_root)
build_group("Lancet_Tube8", lancet_tube4_root)
build_group("Geran5_Rack2", g5_rack2_root)
build_group("Heli_Lancet_Pod2", heli_lancet_root)
build_group("Heli_FPV_Pod2", heli_fpv_root)
build_group("FP5_Rack1", fp5_rack1_root)
build_group("Shahed_Drone", drone_root)
build_group("Shahed136_Drone", sh136_root)
build_group("Gerbera_Drone", gerb_root)
build_group("LUCAS_Drone", fpv_root)
build_group("Lancet_Drone", lancet_root)
build_group("FPVQuad_Drone", fq_root)
build_group("Geran5_Drone", g5_root)
build_group("FP1_Drone", fp1_root)
build_group("FP5_Drone", fp5_root)

buf.extend(b"ATL2"); w_i(1)
w_i(len(mats))
for (n, col, metal, smooth, emit, flags, png) in mats:
    w_s(n); w_f(*col); w_f(metal, smooth); w_f(*emit); w_i(flags); w_i(len(png)); buf.extend(png)
w_i(len(meshes))
for (n, pos, nrm, uv, subs) in meshes:
    w_s(n); w_i(len(pos))
    for p in pos: w_f(*p)
    for p in nrm: w_f(*p)
    for p in uv: w_f(*p)
    w_i(len(subs))
    for sid, idx in subs.items():
        w_i(sid); w_i(len(idx)); buf.extend(struct.pack("<%di" % len(idx), *idx))
w_i(len(groups))
for (gname, recs, ns, tracks) in groups:
    w_s(gname); w_i(len(recs))
    for (n, par, p, r, s, mid, props) in recs:
        w_s(n); w_i(par); w_f(*p); w_f(*r); w_f(*s); w_i(mid); w_s(props)
    w_i(ns); w_i(len(tracks))

raw = bytes(buf)
with gzip.open(OUT_PACK, "wb", 9) as f:
    f.write(raw)
print(f"Exported {OUT_PACK}: mats={len(mats)}, meshes={len(meshes)}, raw={len(raw)}, gz={os.path.getsize(OUT_PACK)}")

# ---- Showcase Render of FP1_Drone + FP5_Drone ----
for r_hide in (pickup_root, rack_root, compact_rack4_root, compact_pick2_root, fpv_pad6_root, fpv_pad2_root, lancet_tube10_root, lancet_tube4_root, g5_rack2_root, heli_lancet_root, heli_fpv_root, fp5_rack1_root, drone_root, sh136_root, gerb_root, fpv_root, lancet_root, fq_root, g5_root):
    r_hide.hide_render = True
    for o in r_hide.children:
        o.hide_render = True

fp1_root.location = (-2.6, 0, 0)
fp5_root.location = (2.6, 0, 0)

sc = bpy.context.scene
sc.render.engine = 'BLENDER_WORKBENCH'
sc.display.shading.light = 'STUDIO'
sc.display.shading.color_type = 'MATERIAL'
sc.render.resolution_x = 1280
sc.render.resolution_y = 720
sc.render.filepath = OUT_RENDER

cam_data = bpy.data.cameras.new("Cam")
cam_obj = bpy.data.objects.new("Cam", cam_data)
sc.collection.objects.link(cam_obj)
cam_obj.location = (0.0, -7.5, 3.2)
direction = Vector((0.0, 0.0, 0.0)) - cam_obj.location
cam_obj.rotation_euler = direction.to_track_quat('-Z', 'Y').to_euler()
sc.camera = cam_obj

bpy.ops.render.render(write_still=True)
print("Rendered:", OUT_RENDER)
