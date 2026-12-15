# Bygger foilar och brador till Foil Force. Kors fran kommandoraden: blender -b -P bygg_utrustning.py -- <utmapp>  (skriver Utrustning.blend och fbx/)
# 1 enhet = 1 meter. Fram = -Y, upp = +Z. Varje del har sin nollpunkt i sitt faste, sa delar kan bytas fritt.
import bpy, sys, os, json
from math import sin, cos, pi, sqrt
import numpy as np
UT = sys.argv[-1] if len(sys.argv) > 1 and os.path.isdir(sys.argv[-1]) else os.path.dirname(os.path.abspath(__file__))

def farg(h): return ((h >> 16 & 255) / 255, (h >> 8 & 255) / 255, (h & 255) / 255, 1)
KOL, KOL2, SVART, TITAN, VIT = farg(0x23262D), farg(0x343943), farg(0x15171B), farg(0xA9ADB3), farg(0xF2F2F0)

# ------------------------------------------------------------------ verktyg
class Nat:
    """Samlar ytor med en farg per yta."""
    def __init__(s): s.v, s.f, s.c = [], [], []
    def ringar(s, rr, c, lock=(True, True), sluten=True):
        n = len(rr[0]); b = len(s.v)
        for r in rr: s.v += [tuple(p) for p in r]
        for i in range(len(rr) - 1):
            for j in range(n if sluten else n - 1):
                k = (j + 1) % n
                s.f.append((b + i*n + j, b + i*n + k, b + (i+1)*n + k, b + (i+1)*n + j)); s.c.append(c(i, j) if callable(c) else c)
        for i, l in ((0, lock[0]), (len(rr) - 1, lock[1])):
            if l: s.f.append(tuple(b + i*n + j for j in (range(n) if i else reversed(range(n))))); s.c.append(c(min(i, len(rr) - 2), 3) if callable(c) else c)
    def objekt(s, namn, samling, foralder=None, plats=(0, 0, 0)):
        m = bpy.data.meshes.new(namn); m.from_pydata(s.v, [], s.f)
        import bmesh
        a = m.color_attributes.new('Col', 'BYTE_COLOR', 'CORNER')
        for p, c in zip(m.polygons, s.c):
            for l in p.loop_indices: a.data[l].color_srgb = c
        bm = bmesh.new(); bm.from_mesh(m); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-6); bmesh.ops.dissolve_degenerate(bm, dist=1e-6, edges=bm.edges)
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        bm.to_mesh(m); bm.free(); m.materials.append(MAT)
        o = bpy.data.objects.new(namn, m); samling.objects.link(o); o.parent = foralder; o.location = plats
        return o

def tom(namn, samling, foralder, plats):
    o = bpy.data.objects.new(namn, None); o.empty_display_size = .04; samling.objects.link(o); o.parent = foralder; o.location = plats; return o

# Vingprofil: (x fran framkant 0..1, hojd i andel av tjockleken). Droppform, 30 % tjockast
XP = [0, .015, .07, .18, .34, .55, .78, 1]
def tj(x): return 5*(.2969*sqrt(x) - .126*x - .3516*x*x + .2843*x**3 - .1036*x**4)
def profil(t, valv):
    """valv = valvning (andel av kordan). Returnerar slinga framkant > ovansida > bakkant > undersida."""
    up = [(x, valv*4*x*(1 - x) + t*tj(x)) for x in XP]; ner = [(x, valv*4*x*(1 - x) - t*tj(x)) for x in XP[1:-1]]
    up[-1] = (1, 0); return up + ner[::-1]

def vinge(namn, sam, spann, yta, form, svep, svk, ned, nk, t0, t1, valv, tipp, farger, rot=0, vrid=0, steg=13, foralder=None, plats=(0,0,0)):
    """Kordan skalas sa att den projicerade ytan blir exakt 'yta' (cm2). Nollpunkt: mitt pa rotkordan."""
    s = np.sin(np.linspace(-pi/2, pi/2, 2*steg + 1)); a = np.abs(s)
    k = tipp + (1 - tipp)*(1 - a**form[0])**form[1]
    y = s*spann/2; kord = k*(yta/1e4)/np.sum((k[1:] + k[:-1])/2*np.diff(y)); rr = []
    for i in range(len(s)):
        c = kord[i]; q = a[i]; b = max(0, 1 - q*spann/2/.05)**2                       # 'b': rundning ut mot fuselaget
        t = t0 + (t1 - t0)*q + rot*b; mitt = svep*q**svk; tw = vrid*q**2*pi/180
        r = []
        for x, h in profil(t, valv*(1 - .5*q*q)):
            d = (x - .45)*c; h *= c; r.append((y[i], mitt + d*cos(tw) + h*sin(tw), -ned*q**nk + h*cos(tw) - d*sin(tw)))
        rr.append(r)
    n = Nat(); nu = len(XP) - 1
    n.ringar(rr, lambda i, j: farger[1] if abs(s[i] + s[min(i+1, len(s)-1)])/2 > .86 else farger[2] if j in (0, len(XP)*2 - 3) else farger[0])
    o = n.objekt(namn, sam, foralder, plats); o['rotkorda_mm'] = round(float(kord[steg])*1000, 1); return o

def mast(namn, sam, L, kordor, tj_mm, farger, fot=.032):
    """kordor = [(djup 0..1, korda m)], nollpunkt: dar masten moter bradans undersida. Framkanten rak nertill."""
    n = Nat(); zz = [0, .012, .03, .1, .25, .45, .65, .82, .93, .97, .99, 1]; rr = []
    for z in zz:
        c = np.interp(z, *zip(*kordor)); t = np.interp(z, [0, 1], tj_mm)/1000; g = max(0, (z - .93)/.07)**2; e = max(0, 1 - z/.03)**2
        c += .035*g + .012*e; t += (fot*.9 - t)*g + .006*e
        rr.append([((h*t), (x - .42)*c, -L*z) for x, h in profil(1, 0)])
    rr.append([(x*.75, y*.97, -L - fot*.45) for x, y, z in rr[-1]]); zz.append(1.01)
    n.ringar(rr, lambda i, j: farger[1] if zz[i] >= .1 and zz[i] < .25 else farger[0]); o = n.objekt(namn, sam)
    h = Nat(); h.ringar([[(sx*w/2, sy*d/2 - .004, z) for sx, sy in ((-1,-.8),(-.6,-1),(.6,-1),(1,-.8),(1,.8),(.6,1),(-.6,1),(-1,.8))] for z, w, d in ((0, .026, .150), (.035, .025, .146), (.062, .024, .142))], farger[2])
    h.objekt(namn + '_tuttle', sam, o); return o

def fuselage(namn, sam, L, fram, b, h, fargf, skruv, bakh=0):
    """Nollpunkt: ovansidan dar masten sitter. fram = avstand till nosen. Faste_fram och Faste_bak = vingarnas platser."""
    n = Nat(); P = [(0,.10),(.015,.42),(.05,.74),(.12,.95),(.22,1),(.42,1),(.6,.86),(.78,.68),(.92,.56),(.98,.42),(1,.12)]; rr = []
    for u, k in P:
        rr.append([(cos(v)*b/2*k, -fram + u*L, -h/2 + sin(v)*h/2*k) for v in np.linspace(0, 2*pi, 12, endpoint=False) + pi/12])
    n.ringar(rr, lambda i, j: fargf[1] if i < 2 else fargf[0])
    o = n.objekt(namn, sam)
    if skruv:
        m = Nat()
        for y in skruv:
            m.ringar([[(cos(v)*.0045, y + sin(v)*.0045, z) for v in np.linspace(0, 2*pi, 6, endpoint=False)] for z in (-h*.8, -h - .0012)], TITAN)
        m.objekt(namn + '_skruvar', sam, o)
    return o

# ------------------------------------------------------------------ bradorna
def pch(xs, ys, x):
    """Mjuk kurva genom punkterna utan att skjuta over."""
    xs, ys = np.array(xs, float), np.array(ys, float); h = np.diff(xs); d = np.diff(ys)/h; m = np.zeros(len(xs)); m[0], m[-1] = d[0], d[-1]
    for i in range(1, len(d)): m[i] = 0 if d[i-1]*d[i] <= 0 else 2*d[i-1]*d[i]/(d[i-1] + d[i])
    i = min(max(int(np.searchsorted(xs, x)) - 1, 0), len(d) - 1); t = (x - xs[i])/h[i]
    return float((2*t**3 - 3*t*t + 1)*ys[i] + (t**3 - 2*t*t + t)*h[i]*m[i] + (3*t*t - 2*t**3)*ys[i+1] + (t**3 - t*t)*h[i]*m[i+1])

def brada(namn, sam, L, B, T, mast_fran_akter, plan, tjock, nosl, akterl, fas, skala, vaxel, farger, pads, straps, platta=False, skal=0.0):
    """plan/tjock = [(andel fran nosen, andel av full bredd/tjocklek)]. fas = (bottenbredd, hojd pa kanten, inre fasens bredd).
    skala = hur mycket dacket sanks i mitten (m). Nollpunkt: undersidan vid masten."""
    y0 = mast_fran_akter - L; U = [0,.004,.013,.03,.055,.09,.14,.22,.32,.44,.56,.68,.79,.88,.945,.985,1]
    def lyft(u): return nosl*max(0, (.34 - u)/.34)**2 + akterl*max(0, (u - .86)/.14)**2
    def snitt(u):
        w = B/2*pch(*zip(*plan), u); t = T*pch(*zip(*tjock), u); z = lyft(u); y = y0 + u*L; bb, hk, inre = fas; d = skala*min(1, 4*u, 4*(1 - u))
        hel = z + t*hk
        return [(0, z + t - d), (w*.45, z + t - d*.85), (w*.80, z + t), (w*.955, z + t*(hk + (1 - hk)*.72)), (w, hel + t*.06), (w*.985, hel - t*.05), (w*inre, z + t*.13), (w*bb, z), (0, z - skal*0)], y
    n = Nat(); rr = []
    for u in U:
        p, y = snitt(u); rr.append([(x, y, z) for x, z in p] + [(-x, y, z) for x, z in p[-2:0:-1]])
    M = len(rr[0])
    def c(i, j):
        j = min(j, M - 1 - j)                                                         # spegla: 0,1 dack, 2 kant, 3-4 sida, 5-6 fas, 7 botten
        u = (U[i] + U[i+1])/2
        return farger['dack'] if j < 2 else farger['kant'] if j in (2, 3) else farger['sida'] if j == 4 else farger['fas'] if j in (5, 6) else farger['botten']
    n.ringar(rr, c); o = n.objekt(namn, sam)
    def dackz(x, u):
        p, _ = snitt(u); return float(np.interp(abs(x), [q[0] for q in p[:5]], [q[1] for q in p[:5]]))
    pn = Nat()
    for ua, ub, bred in pads:                                                          # halkskydd som foljer dacket
        us = np.linspace(ua, ub, 7); xs = np.linspace(-1, 1, 7); top = []
        for i, u in enumerate(us):
            w = B/2*pch(*zip(*plan), u)*bred*(.9 if i in (0, 6) else 1); top.append([(x*w, y0 + u*L, dackz(x*w, u) + .0045) for x in xs])
        pn.ringar([[(p[0], p[1], p[2] - .006) for p in r][::-1] + r for r in top], lambda i, j: farger['pad'] if 7 <= j < 13 and (i + j) % 2 else farger['pad2'])
    if pads: pn.objekt(namn + '_pads', sam, o)
    sn = Nat()
    for x, u, vr in straps:
        hb = .070 if x else .080                                                            # fotstroppar: bage med vaddering
        y = y0 + u*L; ca, sa = cos(vr*pi/180), sin(vr*pi/180); rr = []
        for a in np.linspace(0, pi, 9):
            px, pz = -cos(a)*hb, sin(a)**.8*.066; br = .030 + .010*sin(a); ut = .0065; nx, nz = -cos(a), sin(a)
            r = []
            for dy, dn in ((-br, 0), (-br*.8, ut), (br*.8, ut), (br, 0), (br*.8, -ut*.6), (-br*.8, -ut*.6)):
                lx, lz = px + nx*dn, pz + nz*dn; gx, gy = x + lx*ca - dy*sa, y + lx*sa + dy*ca
                r.append((gx, gy, dackz(gx, min(1, max(0, (gy - y0)/L))) + lz - .002))
            rr.append(r)
        sn.ringar(rr, lambda i, j: farger['strap'] if 1 <= i <= 6 else SVART)
    if straps: sn.objekt(namn + '_stroppar', sam, o)
    if platta:                                                                         # skenor och plattfaste
        k = Nat()
        for sx in (-1, 1): k.ringar([[(sx*.045 + a*.008, y, z) for a, z in ((-1, .004), (1, .004), (1, -.0015), (-1, -.0015))] for y in (-.165, .165)], SVART)
        k.ringar([[(a*.058, y, z) for a, z in ((-1, .001), (1, .001), (.9, -.007), (-.9, -.007))] for y in (-.11, .11)], KOL2); k.objekt(namn + '_platta', sam, o)
    tom(namn + '_mastfaste', sam, o, (0, 0, -.007 if platta else 0))
    for i, f in enumerate(('fram', 'bak')):
        ss = [s for s in straps if (s[1] < .5) == (i == 0)]; u = ss[0][1] if ss else (.36 if i == 0 else .80); x = 0
        tom(f'{namn}_fot_{f}', sam, o, (x, y0 + u*L, dackz(0, u) + .0045))
    return o

# ------------------------------------------------------------------ scenen
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene; sc.unit_settings.system = 'METRIC'; sc.unit_settings.length_unit = 'MILLIMETERS'
MAT = bpy.data.materials.new('Lagpoly'); MAT.use_nodes = True; nt = MAT.node_tree; bs = next(x for x in nt.nodes if x.type == 'BSDF_PRINCIPLED'); bs.inputs['Roughness'].default_value = .55
vc = nt.nodes.new('ShaderNodeVertexColor'); vc.layer_name = 'Col'; nt.links.new(vc.outputs[0], bs.inputs['Base Color'])
def samling(n): c = bpy.data.collections.new(n); sc.collection.children.link(c); return c

FOILAR = {
 # Glidaren: lang och smal. Matt: R6 (mast 1127 mm, fram 804 mm / 479 cm2, bak 439 mm / 172 cm2). Fuselage 575 mm ar fran R5 (R6 saknas).
 'Glidaren': dict(mast=1.127, kord=[(0,.135),(.12,.130),(.7,.114),(1,.112)], tj=(15, 13), fus=(.575, .225, .027, .029), skruv=[-.168,-.138,-.012,.012],
   fram=dict(spann=.804, yta=479, form=(2.3,.80), svep=.055, svk=2.4, ned=.030, nk=2.6, t0=.125, t1=.095, valv=.022, tipp=.16, vrid=-1.5),
   bak=dict(spann=.439, yta=172, form=(2.4,.75), svep=.022, svk=2.2, ned=-.010, nk=3, t0=.09, t1=.08, valv=-.008, tipp=.25), acc=0x18B7A6, f=-.150, b=.318),
 # Pilen: gjuten glider. Matt: V4 + V5-mast (1089 mm, fram 712 mm / 530 cm2, bak 382 mm). Fuselage 591 mm fran V3. Bakvingens yta 165 cm2 ar antagen.
 'Pilen': dict(mast=1.089, kord=[(0,.138),(.12,.130),(.7,.112),(1,.108)], tj=(15.5, 13), fus=(.591, .232, .0282, .0297), skruv=None,
   fram=dict(spann=.712, yta=530, form=(2.0,.62), svep=.040, svk=2.0, ned=.048, nk=2.0, t0=.12, t1=.10, valv=.018, tipp=.14, rot=.07, vrid=-1),
   bak=dict(spann=.382, yta=165, form=(2.2,.65), svep=.026, svk=2.0, ned=.012, nk=2, t0=.09, t1=.08, valv=-.006, tipp=.22, rot=.05), acc=0xE4572E, f=-.152, b=.325),
 # Klassikern: kortare och bredare vinge. Matt: Bullet 3 / 3L (mast 1038 mm, fram 640 mm / 556 cm2, bak 387 mm, fuselage 557 mm). Bakvingens yta 190 cm2 ar antagen.
 'Klassikern': dict(mast=1.038, kord=[(0,.146),(.096,.1402),(.77,.1156),(1,.1131)], tj=(14.3, 11.9), fus=(.557, .215, .0298, .0329), skruv=None,
   fram=dict(spann=.640, yta=556, form=(2.0,.55), svep=.068, svk=1.8, ned=.040, nk=2.4, t0=.125, t1=.10, valv=.020, tipp=.18, rot=.07, vrid=-1),
   bak=dict(spann=.387, yta=190, form=(2.0,.55), svep=.040, svk=1.8, ned=.0, nk=2, t0=.09, t1=.08, valv=-.006, tipp=.22, rot=.05), acc=0xF2B705, f=-.140, b=.302)}

resultat = {}; export = {}
def projicerad(o):
    m = o.data; return sum(abs(p.normal.z)*p.area for p in m.polygons)/2*1e4
for i, (namn, d) in enumerate(FOILAR.items()):
    s = samling('Foil ' + namn); A = farg(d['acc']); x0 = i*1.1
    m = mast(namn + '_mast', s, d['mast'], d['kord'], d['tj'], (KOL, A, KOL2), d['fus'][2]); m.location = (x0, 0, d['mast'])
    L, fr, b, h = d['fus']; f = fuselage(namn + '_fuselage', s, L, fr, b, h, (KOL2 if d['skruv'] else KOL, A), d['skruv']); f.parent = m; f.location = (0, 0, -d['mast'])
    tom(namn + '_faste_fram', s, f, (0, d['f'], -h/2)); tom(namn + '_faste_bak', s, f, (0, d['b'], -h/2))
    tom(namn + '_fuselagefaste', s, m, (0, 0, -d['mast']))
    vf = vinge(namn + '_framvinge', s, farger=(KOL, A, KOL2), foralder=f, plats=(0, d['f'], -h/2), **d['fram'])
    vb = vinge(namn + '_bakvinge', s, farger=(KOL, A, KOL2), steg=8, foralder=f, plats=(0, d['b'], -h/2), **d['bak'])
    export['Foil_' + namn] = [m, f, vf, vb]; resultat[namn] = dict(mal=(d['fram']['spann']*1000, d['fram']['yta'], d['bak']['spann']*1000, d['bak']['yta']), yta_fram=round(projicerad(vf), 1), yta_bak=round(projicerad(vb), 1), rot=(vf['rotkorda_mm'], vb['rotkorda_mm']))

def F(d, k, s, f, b, st): return dict(dack=farg(d), kant=farg(k), sida=farg(s), fas=farg(f), botten=farg(b), pad=farg(0x2A2D33), pad2=farg(0x202226), strap=farg(st))
RP = [(0,.16),(.004,.30),(.013,.46),(.03,.62),(.07,.79),(.14,.90),(.28,.985),(.42,1),(.62,.97),(.8,.86),(.93,.72),(1,.64)]
RT = [(0,.34),(.05,.50),(.18,.80),(.36,1),(.7,1),(.9,.86),(1,.74)]
BRADOR = {
 # Race136: matt fran Groove Radical V5 (136 x 40 cm). Tjockleken 90 mm ar antagen.
 'Race136': dict(L=1.36, B=.40, T=.090, mast_fran_akter=.245, plan=RP, tjock=RT, nosl=.050, akterl=.012, fas=(.50,.62,.80), skala=.010, vaxel=0, farger=F(0xF2F2F0,0x14676B,0x14676B,0x0F4C50,0x23262D,0x2FA3C4),
   pads=[(.30,.50,.80),(.70,.93,.82)], straps=[(-.076,.40,-30),(.076,.40,30),(0,.80,0)]),
 # Race128: matt fran Raze 6 (128 x 41,3 x 9,5 cm, 32 liter)
 'Race128': dict(L=1.28, B=.413, T=.095, mast_fran_akter=.235, plan=[(0,.20),(.004,.37),(.013,.55),(.03,.72),(.07,.87),(.14,.95),(.28,1),(.45,1),(.66,.985),(.82,.92),(.94,.82),(1,.76)], tjock=[(0,.30),(.05,.44),(.16,.68),(.36,.96),(.46,1),(.7,.94),(.9,.74),(1,.60)], nosl=.042, akterl=.010, fas=(.48,.60,.79), skala=.011, vaxel=0, farger=F(0x2B2F36,0xF26A1B,0xF26A1B,0x23262D,0x23262D,0xF39A3D),
   pads=[(.30,.52,.82),(.69,.93,.84)], straps=[(-.079,.40,-30),(.079,.40,30),(0,.80,0)]),
 # Skate120: matt fran Groove Skate M (120 x 48 x 3 cm)
 'Skate120': dict(L=1.20, B=.48, T=.030, mast_fran_akter=.300, plan=[(0,.12),(.004,.24),(.013,.39),(.03,.54),(.07,.71),(.15,.87),(.3,.975),(.45,1),(.65,.97),(.82,.86),(.94,.70),(1,.56)], tjock=[(0,.6),(.1,.9),(.25,1),(.8,1),(1,.65)], nosl=.055, akterl=.010, fas=(.80,.55,.93), skala=.002, vaxel=0, farger=F(0xF2F2F0,0xC9E534,0xC9E534,0x1C6E7A,0x1C6E7A,0xC9E534),
   pads=[(.16,.90,.84)], straps=[(0,.34,0)], platta=True),
 # Ficka90: matt fran Sabfoils minsta kitebrada (89,9 x 38,8 x 3 cm, 8 liter)
 'Ficka90': dict(L=.899, B=.388, T=.030, mast_fran_akter=.300, plan=[(0,.18),(.004,.32),(.013,.49),(.03,.65),(.08,.83),(.2,.95),(.4,1),(.6,1),(.8,.94),(.93,.80),(1,.64)], tjock=[(0,.6),(.1,.9),(.25,1),(.8,1),(1,.7)], nosl=.030, akterl=.008, fas=(.80,.55,.93), skala=.002, vaxel=0, farger=F(0xE7C48F,0x8E3FA0,0x8E3FA0,0x5B2470,0x5B2470,0xA65AB6),
   pads=[(.10,.92,.84)], straps=[], platta=True)}
import bmesh
for i, (namn, d) in enumerate(BRADOR.items()):
    s = samling('Brada ' + namn); o = brada(namn, s, **d); o.location = (i*.75 - .05, -2.0, .4); export['Brada_' + namn] = [o]
    bm = bmesh.new(); bm.from_mesh(o.data); v = bm.calc_volume()*1000; bm.free(); resultat[namn] = dict(liter=round(v, 1))
bpy.context.view_layer.update()
for k, l in export.items():
    for o in l: resultat.setdefault('matt', {})[o.name] = [round(x*1000, 1) for x in o.dimensions] + [sum(len(p.vertices) - 2 for p in o.data.polygons)]

# ------------------------------------------------------------------ export: en FBX per foil och per brada, delarna som egna objekt med nollpunkten i fastet
os.makedirs(os.path.join(UT, 'fbx'), exist_ok=True)
for k, l in export.items():
    rot = l[0]; spar = rot.location.copy(); rot.location = (0, 0, 0); bpy.context.view_layer.update(); bpy.ops.object.select_all(action='DESELECT')
    def valj(o):
        o.select_set(True)
        for c in o.children: valj(c)
    valj(rot); bpy.context.view_layer.objects.active = rot; valda = list(bpy.context.selected_objects); foraldrar = []
    lagen = {o: o.matrix_world.copy() for o in valda}
    for o in valda: foraldrar.append((o, o.parent, o.matrix_parent_inverse.copy(), o.matrix_basis.copy()))
    for o in valda: o.parent = None
    for o in valda: o.matrix_world = lagen[o]
    bpy.context.view_layer.update()
    bpy.ops.export_scene.fbx(filepath=os.path.join(UT, 'fbx', k + '.fbx'), use_selection=True, object_types={'MESH', 'EMPTY'}, apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL', bake_space_transform=True, axis_forward='-Z', axis_up='Y', mesh_smooth_type='FACE', colors_type='SRGB', add_leaf_bones=False, bake_anim=False)
    for o, p, inv, bas in foraldrar: o.parent = p; o.matrix_parent_inverse = inv; o.matrix_basis = bas
    rot.location = spar
bpy.context.view_layer.update(); bpy.ops.object.select_all(action='DESELECT')
for sk in bpy.data.screens:
    for a in sk.areas:
        for sp in a.spaces:
            if sp.type == 'VIEW_3D': sp.shading.type = 'SOLID'; sp.shading.color_type = 'VERTEX'
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(UT, 'Utrustning.blend'), compress=True)
print(json.dumps(resultat, indent=0))
