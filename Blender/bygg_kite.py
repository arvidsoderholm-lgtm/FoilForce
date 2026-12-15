# Race11: foilkite i 13 sektioner med 5 celler var (65 celler). Grundform, fullt fylld.
# Kors: blender -b -P bygg_kite.py -- <utmapp>   Skriver Kite_Race11.blend och fbx/Kite_Race11.fbx
# Matt (R1 V5 11 m ur Referenser): spannvidd 8920 mm, rotkorda 1600 mm, platt AR 7,0, projicerad yta 9,8 m2, projicerat AR 5,3. Form, profil och farger ar egna.
# Varje horn bar sin adress i UV: u = station (0..130), v = profilpunkt (0..14). Spelet laser formen darifran, sa hornen far flyttas men inte raderas.
import bpy, sys, os, json
import numpy as np
from math import pi, sin, cos
UT = sys.argv[-1] if os.path.isdir(sys.argv[-1]) else os.getcwd()
SPANN, ROT, AR, PYTA, PAR = 8.92, 1.60, 7.0, 9.8, 5.3
CELL, NS = 65, 131
def farg(h): return ((h >> 16 & 255)/255, (h >> 8 & 255)/255, (h & 255)/255, 1)
VIT, TURK, MORK, ORANGE, INTAG = farg(0xF2F4F5), farg(0x2FA3C4), farg(0x1B5C73), farg(0xF39A3D), farg(0x14181D)

s = np.linspace(-1, 1, NS); a = abs(s); ds = SPANN/2*(s[1] - s[0]); snitt = lambda f: (f[1:] + f[:-1])/2
platt = SPANN**2/AR
def korda(b): return ROT*(.17 + .83*np.maximum(0, 1 - a**2.15)**b)
lo, hi = .2, 1.5
for _ in range(60):                                                    # planformen: exakt platt yta
    b = (lo + hi)/2; lo, hi = (b, hi) if (snitt(korda(b)).sum()*ds > platt) else (lo, b)
C = korda(b)
def bage(t1, p): return t1*np.sign(s)*a**p
bast = None; pspann = (PYTA*PAR)**.5
for p in np.linspace(.6, 3.0, 241):                                    # bagen: ratt projicerad spannvidd, och sa nara projicerad yta det gar
    lo, hi = .1, 2.6
    for _ in range(50):
        m = (lo + hi)/2; lo, hi = (m, hi) if (snitt(np.cos(bage(m, p))).sum()*ds > pspann) else (lo, m)
    y = (snitt(C*np.cos(bage(m, p)))).sum()*ds
    if bast is None or abs(y - PYTA) < abs(bast[0] - PYTA): bast = (y, m, p)
T = bage(bast[1], bast[2]); Tm = snitt(T)
X = np.concatenate([[0], np.cumsum(np.cos(Tm)*ds)]); Y = np.concatenate([[0], np.cumsum(-np.sin(Tm)*ds)]); X -= X[65]; Y -= Y[65]
# profil: ovansida framifran och bak (0..8), undersida bakifran och fram (9..14). (andel av kordan, hojd i andel av kordan)
PR = [(0,.0),(.018,.034),(.06,.064),(.15,.094),(.28,.106),(.46,.095),(.66,.064),(.85,.027),(1,.0),(.80,-.004),(.55,-.016),(.32,-.030),(.15,-.034),(.055,-.028),(.014,-.014)]
P = np.zeros((NS, len(PR), 3))
for i in range(NS):
    cell = i % 2; c = C[i]; tj = (1 - .25*a[i]**2)*(1.10 if cell else .97); fram = .30*ROT - .42*a[i]**2.4       # cellens mitt buktar, spryglarna haller emot
    ux, uy = sin(T[i]), cos(T[i])
    for j, (x, h) in enumerate(PR):
        z = fram - (x - .30)*c - (.30*ROT - .30*c)*0; P[i, j] = (X[i] + ux*h*c*tj, Y[i] + uy*h*c*tj, z)
def kula(v): return (-v[0], -v[2], v[1])                               # spelets axlar -> Blenders
n = len(PR); V = [kula(v) for r in P for v in r]; F = []; K = []; A = []; SEK = lambda i: int(min(12, (i)//10))
for i in range(NS - 1):
    cell = i//2; sek = SEK(i); d = abs(sek - 6); kropp = {0: VIT, 1: VIT, 2: TURK, 3: VIT, 4: VIT, 5: TURK, 6: MORK}[d]
    for j in range(n):
        k = (j + 1) % n; F.append((i*n + j, i*n + k, (i+1)*n + k, (i+1)*n + j)); A.append(((i, j), (i, k), (i+1, k), (i+1, j)))
        c = ORANGE if j in (0, 1) else kropp
        if j >= 8 and d not in (2, 5, 6): c = tuple(q*.93 for q in kropp[:3]) + (1,)
        if j == 13 and d <= 3 and cell % 2 == 0: c = INTAG                # luftintag, varannan cell i de sju mittsektionerna
        g = 1 if i % 2 else .95; K.append(tuple(q*g for q in c[:3]) + (1,))
for i in (0, NS - 1): F.append(tuple(i*n + j for j in range(n))); A.append(tuple((i, j) for j in range(n))); K.append(MORK)

bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene; sc.unit_settings.system = 'METRIC'
MAT = bpy.data.materials.new('Lagpoly'); MAT.use_nodes = True; nt = MAT.node_tree; bs = next(x for x in nt.nodes if x.type == 'BSDF_PRINCIPLED'); bs.inputs['Roughness'].default_value = .7
vc = nt.nodes.new('ShaderNodeVertexColor'); vc.layer_name = 'Col'; nt.links.new(vc.outputs[0], bs.inputs['Base Color'])
def nat(namn, punkter, sam):
    m = bpy.data.meshes.new(namn); m.from_pydata(punkter, [], F); ca = m.color_attributes.new('Col', 'BYTE_COLOR', 'CORNER'); uv = m.uv_layers.new(name='Adress')
    for p, c, ad in zip(m.polygons, K, A):
        for l, (i, j) in zip(p.loop_indices, ad): ca.data[l].color_srgb = c; uv.data[l].uv = ((i + .5)/256, (j + .5)/256)
    import bmesh
    bm = bmesh.new(); bm.from_mesh(m); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(m); bm.free()
    m.materials.append(MAT); o = bpy.data.objects.new(namn, m); sam.objects.link(o)
    for q in range(13):                                                # en punktgrupp per sektion
        g = o.vertex_groups.new(name=f'Sektion_{q+1:02d}'); g.add([i*n + j for i in range(NS) if SEK(min(i, NS-2)) == q for j in range(n)], 1, 'REPLACE')
    return o
sam = bpy.data.collections.new('Kite Race11'); sc.collection.children.link(sam); kite = nat('Kite_Race11', V, sam)
res = dict(platt_yta=round(snitt(C).sum()*ds, 3), proj_spann=round(X[-1] - X[0], 3), proj_yta=round(snitt(C*np.cos(T)).sum()*ds, 3), tippvinkel=round(bast[1]*180/pi, 1), tippkorda=round(C[0], 3), bagdjup=round(float(-Y[0]), 2), tri=sum(len(f) - 2 for f in F))
print('RES', json.dumps(res))
np.savetxt(os.path.join(UT, 'race11.txt'), P.reshape(-1, 3), fmt='%.6f')
os.makedirs(os.path.join(UT, 'fbx'), exist_ok=True); kite.select_set(True); bpy.context.view_layer.objects.active = kite
bpy.ops.export_scene.fbx(filepath=os.path.join(UT, 'fbx', 'Kite_Race11.fbx'), use_selection=True, object_types={'MESH'}, apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL', bake_space_transform=True, axis_forward='-Z', axis_up='Y', mesh_smooth_type='FACE', colors_type='SRGB', bake_anim=False)
# exempel pa lagen, raknade med spelets kod (lagen/*.txt), om de finns
lm = os.path.join(UT, 'lagen')
if os.path.isdir(lm):
    ex = bpy.data.collections.new('Exempel (raknade i spelet)'); sc.collection.children.link(ex)
    for q, f in enumerate(sorted(os.listdir(lm))):
        pk = np.loadtxt(os.path.join(lm, f)); o = nat(f[:-4], [kula(v) for v in pk], ex); o.location = ((q % 3)*10 - 10, 6 + (q//3)*9, 0)
for sk in bpy.data.screens:
    for ar in sk.areas:
        for sp in ar.spaces:
            if sp.type == 'VIEW_3D': sp.shading.type = 'SOLID'; sp.shading.color_type = 'VERTEX'
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(UT, 'Kite_Race11.blend'), compress=True)
