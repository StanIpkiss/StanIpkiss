import sys,math,random
from PIL import Image,ImageDraw,ImageFont
OUT=sys.argv[1]; S=sys.argv[2]; N=256; K=8; U=N*K/100
class C:
    def __init__(s,base): s.im=Image.new("RGB",(N*K,N*K),base); s.m=Image.new("L",(N*K,N*K),0); s.d=ImageDraw.Draw(s.im); s.a=ImageDraw.Draw(s.m)
    def p(s,pts,c): q=[(x*U,y*U) for x,y in pts]; s.d.polygon(q,fill=c); s.a.polygon(q,fill=255)
    def l(s,pts,c,w):
        q=[(x*U,y*U) for x,y in pts]; s.d.line(q,fill=c,width=int(w*U),joint="curve"); s.a.line(q,fill=255,width=int(w*U),joint="curve")
        for x,y in (q[0],q[-1]):
            r=w*U/2; b=(x-r,y-r,x+r,y+r); s.d.ellipse(b,fill=c); s.a.ellipse(b,fill=255)
    def e(s,x,y,rx,ry,c): b=((x-rx)*U,(y-ry)*U,(x+rx)*U,(y+ry)*U); s.d.ellipse(b,fill=c); s.a.ellipse(b,fill=255)
    def fin(s,nom):
        r=s.im.resize((N,N),Image.LANCZOS).convert("RGBA"); r.putalpha(s.m.resize((N,N),Image.LANCZOS)); r.save(f"{OUT}/{nom}.png"); return r
g=lambda v:(int(v*255),)*3
def deux(c,pts,a,b):
    c.p(pts,g(a)); c.p([(100-x,y) for x,y in pts],g(b))
W=.86
r=C(g(W))                                    # la robe : oreilles, nuque, joues
deux(r,[(30,27),(14,18),(3,22),(1,31),(11,41),(29,40)],1,.86); deux(r,[(27,32),(13,24),(6,28),(12,36),(26,37)],.62,.55)
deux(r,[(50,6),(38,9),(27,22),(25,44),(33,62),(50,62)],.96,.84)
f=C(g(W))                                    # la face
deux(f,[(50,9),(39,13),(31,25),(50,30)],1,.94); deux(f,[(31,25),(50,30),(50,48),(37,50),(29,40)],.95,.86)
deux(f,[(29,40),(37,50),(38,70),(32,60)],.82,.72); deux(f,[(50,48),(37,50),(38,72),(50,74)],1,.9)
m=C(g(W))                                    # le mufle
deux(m,[(50,68),(37,68),(30,77),(35,81),(50,80)],1,.92); deux(m,[(50,80),(35,81),(30,77),(33,88),(42,94),(50,95)],.86,.76)
t=C((30,22,20))                              # les yeux, les naseaux
for s in (0,1):
    X=lambda x:100-x if s else x
    t.p([(X(33.5),39),(X(38),37.5),(X(41.5),41),(X(39),44.5),(X(34.5),44)],(30,22,20)); t.e(X(37),39.8,1.1,1.1,(235,230,220))
    t.p([(X(38.5),76),(X(43),75),(X(44),79),(X(40),81)],(70,38,36))

H=[r.fin("Tete_Robe"),f.fin("Tete_Face"),m.fin("Tete_Mufle"),t.fin("Tete_Traits")]
random.seed(4)
def feuille(c,x,y,a,L,l,cl,fo):
    ux,uy=math.cos(a),math.sin(a); P=lambda u,v:(x+ux*u-uy*v,y+uy*u+ux*v)
    c.p([P(0,0),P(L*.45,-l),P(L,0)],cl); c.p([P(0,0),P(L*.45,l),P(L,0)],fo)
z=C((70,120,55))
for bx,by,h in ((24,24,-1),(50,9,0),(76,22,1),(38,40,-.5),(64,38,.5)):
    pied=(50+h*2,96); mi=((bx+50)/2+h*2,62)
    z.l([pied,mi,(bx,by+12)],(74,118,52),2.2)
    for k in (.25,.5,.75):
        x=mi[0]+(bx-mi[0])*k; y=mi[1]+(by+12-mi[1])*k
        feuille(z,x,y,math.radians(200),13,4,(120,170,72),(84,136,58)); feuille(z,x,y,math.radians(-20),13,4,(104,154,64),(70,118,50))
for a in (195,225,-15,-45): feuille(z,50,80,math.radians(a),24,6,(116,166,70),(80,130,56))
for bx,by in ((24,24),(50,9),(76,22),(38,40),(64,38)):
    for k in range(5):
        for s in (-1,1):
            y=by+14-k*4; w=6.5-k*.9; c=[(150,104,196),(176,134,216),(124,82,172)][(k+(s>0))%3]
            z.p([(bx,y+3),(bx+s*w,y),(bx+s*w*.8,y-5),(bx,y-3.5)],c)
    z.p([(bx-2.5,by-3),(bx,by-8),(bx+2.5,by-3)],(196,160,230))
LU=z.fin("Luzerne")
def trefle(c,x,y,R,rot):
    for k in range(3):
        a=math.radians(rot+k*120); ux,uy=math.cos(a),math.sin(a); P=lambda u,v:(x+(ux*u-uy*v)*R,y+(uy*u+ux*v)*R)
        g1=[P(0,0),P(.55,-.52),P(.95,-.5),P(1.1,-.22),P(1,0)]; g2=[P(0,0),P(.55,.52),P(.95,.5),P(1.1,.22),P(1,0)]
        c.p(g1,(128,186,72)); c.p(g2,(92,150,54)); c.p([P(.45,0),P(.66,-.3),P(.76,-.28),P(.62,0)],(182,216,130)); c.p([P(.45,0),P(.66,.3),P(.76,.28),P(.62,0)],(150,194,104))
q=C((96,150,60))
for (x,y) in ((28,50),(70,56),(47,74),(56,22)): q.l([(50,97),((x+50)/2,80),(x,y)],(84,132,52),2.2)
trefle(q,26,46,21,-90); trefle(q,74,56,20,-75); trefle(q,48,73,18,-95)
for k in range(12):
    a=math.radians(-200+k*20); q.p([(56,26),(56+math.cos(a-.16)*16,22+math.sin(a-.16)*14),(56+math.cos(a+.16)*16,22+math.sin(a+.16)*14)],[(250,246,236),(228,222,206)][k%2])
for k in range(8):
    a=math.radians(-190+k*28); q.p([(56,24),(56+math.cos(a-.2)*9,20+math.sin(a-.2)*8),(56+math.cos(a+.2)*9,20+math.sin(a+.2)*8)],[(255,252,244),(238,232,216)][k%2])
TR=q.fin("Trefle")
h=C((224,182,84))
for k in range(60):
    u=random.uniform(-1,1); v=u+random.uniform(-.2,.2); c=random.choice([(238,200,104),(220,176,76),(196,148,56),(248,216,130)])
    h.l([(50+v*24,96-abs(v)*4),(50+u*6,58),(50+u*36,8+abs(u)*16+random.uniform(0,12))],c,1.9)
h.p([(41,53),(59,53),(60,62),(40,62)],(122,80,44)); h.p([(41,53),(59,53),(59,56.5),(41,56.5)],(158,108,62))
FO=h.fin("Foin")
v=C((255,255,255)); A=[]
def pointille(c,plein=False):
    R=20;x0,y0,x1,y1=6,6,94,94; P=[]
    for cx,cy,a0 in ((x1-R,y0+R,-90),(x1-R,y1-R,0),(x0+R,y1-R,90),(x0+R,y0+R,180)):
        for k in range(19): a=math.radians(a0+k*5); P.append((cx+R*math.cos(a),cy+R*math.sin(a)))
    P.append(P[0]); D=[];
    for (ax,ay),(bx,by) in zip(P,P[1:]):
        n=max(1,int(math.hypot(bx-ax,by-ay)/.25)); D+=[(ax+(bx-ax)*k/n,ay+(by-ay)*k/n) for k in range(n)]
    if plein: c.l(D+D[:9],(255,255,255),3); return
    n=20; L=len(D)
    for k in range(n): c.l(D[int(L*k/n):int(L*(k+.55)/n)],(255,255,255),3)
pointille(v); PO=v.fin("Pointille")
w=C((255,255,255)); pointille(w,True); CA=w.fin("Cadre")
s=C((255,255,255))                           # melanger : deux fleches qui tournent...
for d in (0,180):
    Q=lambda a,r:(50+r*math.cos(math.radians(a+d)),50+r*math.sin(math.radians(a+d)))
    s.l([Q(a,42) for a in range(-160,-42,3)],(255,255,255),6.5); s.p([Q(-46,31),Q(-46,53),Q(-20,42)],(255,255,255))
FL=s.fin("Melanger_Fleches")
s=C((255,255,255))                           # ... autour d'une fourche
s.l([(50,50),(50,77)],(255,255,255),5.5); s.l([(37,25),(37,42),(41,49),(50,51),(59,49),(63,42),(63,25)],(255,255,255),4.5); s.l([(45.7,25),(45.7,50)],(255,255,255),4.5); s.l([(54.3,25),(54.3,50)],(255,255,255),4.5)
FK=s.fin("Melanger_Fourche")
o=Image.new("RGBA",(N,N),(255,255,255,0)); px=o.load()
for y in range(N):
    for x in range(N):
        d=math.hypot((x+.5)/N*2-1,(y+.5)/N*2-1); k=max(0,min(1,(1-d)/.85)); px[x,y]=(255,255,255,int(255*k*k*(3-2*k)))
o.save(f"{OUT}/Halo.png")
# ---- maquette a plat
E=.5; Z=lambda v:int(v*E); FP=OUT+"/../Polices/"; TI=FP+"Merriweather-Bold.ttf"; GR=FP+"SourceSans3-Bold.ttf"
CR=(250,243,228); OR=(246,205,120); DO=(214,204,186)
def teinte(i,c):
    b=i.split(); return Image.merge("RGBA",[b[k].point(lambda v,k=k:int(v*c[k])) for k in range(3)]+[b[3]])
def tete(corps,face,mu=(.93,.68,.6)):
    im=Image.new("RGBA",(N,N)); cl=lambda c:tuple(max(x,.27) for x in c)
    for i,c in zip(H,(cl(corps),cl(face),mu,(1,1,1))): im.alpha_composite(teinte(i,c))
    return im
HE=tete((.557,.29,.165),(.94,.886,.8)); AN=tete((.149,)*3,(.149,)*3,(.34,.32,.33)); GO=tete((.83,.643,.33),(.965,.925,.84)); GRI=tete((.36,)*3,(.46,)*3,(.4,)*3)
def im(f,i,x,y,s): j=i.resize((Z(s),Z(s)),Image.LANCZOS); f.paste(j,(Z(x),Z(y)),j)
def tx(f,s,x,y,t,p,c,an="lm"): ImageDraw.Draw(f).text((Z(x),Z(y)),s,font=ImageFont.truetype(p,Z(t)),fill=c,anchor=an)
pl=Image.new("RGB",(Z(2200),Z(560)*4))
for k,(ds,part,ne) in enumerate((((),0,0),(((LU,"Luzerne"),),0,0),(((LU,"Luzerne"),(TR,"Trèfle")),2/3,0),(((LU,"Luzerne"),(TR,"Trèfle")),1/3,1))):
    f=Image.new("RGB",(Z(2200),Z(550)),(96,140,60)); d=ImageDraw.Draw(f); d.rectangle((0,Z(125),Z(2200),Z(430)),fill=(44,34,24)); d.rectangle((0,Z(430),Z(2200),Z(550)),fill=(150,92,50))
    im(f,HE,660,0,120); tx(f,"Hereford",795,60,66,GR,CR); tx(f,"×",1100,60,70,GR,OR,"mm"); im(f,AN,1160,0,120); tx(f,"Angus",1295,60,66,GR,CR)
    for q in range(3):
        x=(680,1000,1320)[q]
        if q<2 and q>=len(ds): im(f,PO,x,135,200); tx(f,("1er aliment","2e aliment")[q],x+100,368,50,GR,DO,"mm"); continue
        if q==2 and part: d.rounded_rectangle((Z(x+12),Z(135+12+176*(1-part)),Z(x+188),Z(323)),Z(14),fill=(170,128,58))
        im(f,CA if q<2 or part else PO,x,135,200)
        if q<2: im(f,ds[q][0],x+25,160,150); tx(f,ds[q][1],x+100,368,50,GR,CR,"mm")
        else:
            im(f,GO if ne else GRI,x+20,155,160)
            if not ne: tx(f,"?",x+100,232,150,TI,OR,"mm")
            else: tx(f,"Golden Baldy",x+235,205,92,TI,CR); tx(f,"Plus lourde  |  Viande plus chère",x+235,290,44,GR,OR)
    tx(f,"+",940,235,100,GR,CR,"mm"); tx(f,"=",1260,235,100,GR,CR,"mm")
    pl.paste(f,(0,k*Z(560)))
f=Image.new("RGB",(Z(700),Z(420)),(44,34,24)); im(f,teinte(FL,(.965,.804,.47)),215,75,270); im(f,FK,215,75,270); pl.paste(f,(0,0))
pl.save(S+"/maquette.png")
