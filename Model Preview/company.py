"""Build four editable, single-skin characters. Blender -b -t 6 -P company.py"""
import bpy, sys, math
from math import sin, cos, pi, exp, sqrt, tau
from mathutils import Vector as V
from pathlib import Path
here = Path(__file__).resolve().parent
sys.path[:0] = [str(here), str(here/'Archer Generated')]
import archer_generator_v3 as base
from ranger_skeleton import bind

out = here.parent/'Unity/Assets/KnightVsArcher/Resources/Characters'
studio = here/'Company'
studio.mkdir(exist_ok=True)
gold, hide, dark, eye = 'Mat_Brass','Mat_LeatherTan','Mat_LeatherDark','Mat_EyeDark'
steel, iron, bone = 'Mat_WornSteel','Mat_DarkIron','Mat_BoneHorn'
red, blue, amber, moss = 'Madder','Woad','Weld','Mat_RangerGreen'
palette = {'ForestHose':0x506043,'IndigoHose':0x445471,'Pitch':0x29262b,'Russet':0x794128,'Sea':0x265455,'Seam':0x17383b,red:0x982f33, blue:0x294668, amber:0xc28a31, 'Linen':0xd1b991,
           'Fur':0x674332,'Tip':0x99704c,'Ash':0x473128,'Copper':0x813c21,'Flax':0xb9602a,
           'Skin':0xbf8262,'Warm':0x945442,'Lip':0x803f38,'Iris':0x427064,
           'Ink':0x17232b,steel:0x95a5b2,iron:0x394955,'Piping':0xe6b860}

def loft(rows,m,closed=True,cap=True):
    b.add_loft([[V(v) for v in ring] for ring in rows],m,closed,cap,cap)

def shell(m,profile,n=40,fold=0,flutes=12):
    rows=[]
    for z,x,y,*offset in profile:
        row=[]
        for i in range(n):
            a=tau*i/n
            r=1+fold*cos(flutes*a)
            row.append((x*sin(a)*r,(offset or [0])[0]-y*cos(a)*r,z))
        rows.append(row)
    loft(rows,m)
    return rows

def loop(m,points,r=.002,n=6):
    # Parallel transport keeps curved piping from twisting at the crown.
    pts=[V(p) for p in points]
    rows=[]
    for i,p in enumerate(pts):
        t=(pts[min(i+1,len(pts)-1)]-pts[max(0,i-1)]).normalized()
        u=t.orthogonal().normalized() if not i else (u-u.dot(t)*t).normalized()
        v=t.cross(u)
        radius=r[i] if isinstance(r,list) else r
        rows.append([p+radius*(u*cos(tau*j/n)+v*sin(tau*j/n)) for j in range(n)])
    loft(rows,m)

def oval(m,p,x,y,z,n=12):
    rows=[]
    for h in (-.995,-.82,-.46,0,.46,.82,.995):
        k=sqrt(1-h*h)
        rows.append([(p[0]+x*k*sin(tau*i/n),p[1]-y*k*cos(tau*i/n),p[2]+h*z) for i in range(n)])
    loft(rows,m)

def band(m,z,x,y,h=.008,off=0):
    shell(m,[(z,x-.003,y-.003,off),(z+.002,x,y,off),(z+h,x,y,off),(z+h+.002,x-.003,y-.003,off)])

def face():
    # Continuous facial surface, with recessed orbits, cheekbones, temples and chin.
    profile=[(1.559,.024,.058,-.027),(1.57,.044,.074,-.017),(1.59,.063,.084,-.01),
             (1.62,.073,.093,-.006),(1.65,.081,.096,-.004),(1.68,.084,.097,-.001),
             (1.715,.083,.103,0),(1.75,.077,.094,.004),(1.78,.055,.067,.005),(1.797,.011,.016,0)]
    def point(a,z):
        for (l,w,d,o),(h,W,D,O) in zip(profile,profile[1:]):
            if z<=h+1e-6:break
        t=(z-l)/(h-l)
        x=sin(a)*(w+(W-w)*t)
        y=o+(O-o)*t-cos(a)*(d+(D-d)*t)
        if cos(a)>0:
            def bump(c,k,rx,rz):return exp(-((abs(x)-c)/rx)**2-((z-k)/rz)**2)
            y+=.008*bump(.034,1.68,.024,.013)-.008*bump(.034,1.7,.029,.012)
            y-=.006*bump(.045,1.654,.023,.015)+.006*bump(0,1.61,.034,.014)+.007*bump(0,1.579,.029,.012)
        return x,y,z
    def skin(x,z,depth=0):
        lo,hi=-1.55,1.55
        for _ in range(14):
            a=(lo+hi)/2
            if point(a,z)[0]<x:lo=a
            else:hi=a
        return x,point(a,z)[1]-depth,z
    loft([[point(tau*i/72,1.559+.238*j/58) for i in range(72)] for j in range(59)],'Skin')
    shell('Skin',[(1.631,.006,.005,-.105),(1.637,.014,.013,-.111),(1.644,.012,.015,-.111),
                  (1.655,.01,.013,-.105),(1.684,.008,.011,-.098),(1.705,.013,.009,-.095)],20)
    hair='Copper' if axe else 'Ash'
    for s in [-1,1]:
        oval('Skin',(s*.011,-.108,1.639),.008,.009,.006)
        oval('Warm',(s*.009,-.115,1.635),.004,.0025,.0018)
        oval('Warm',(s*.08,.002,1.65),.012,.019,.031)
        oval('Skin',(s*.082,-.003,1.65),.01,.015,.025)
        # Almond eye, limbal ring, coloured iris, pupils and specular glint.
        top=[];low=[];brow=[]
        for i in range(21):
            t=i/20
            x=s*(.016+t*.035)
            z=1.678+.003*t
            top.append(skin(x,z+.006*sin(pi*t)**.7,.003))
            low.append(skin(x,z-.004*sin(pi*t)**.75,.003))
            brow.append(skin(s*(.011+t*.049),1.691+.007*t+.005*sin(pi*t),.003))
        b.add_loft([[V(p) for p in row] for row in [low,top]],'Mat_EyeWhite',False,thickness=.001)
        loop('Skin',[(x,y+.001,z+.0025) for x,y,z in top],.003)
        loop(hair,top,.00135)
        loop('Skin',[(x,y,z-.002) for x,y,z in low],.0026)
        loop('Warm',low,.0007)
        loop(hair,brow,[.001+.003*sin(pi*(i+2)/23)**.6 for i in range(21)])
        p=V(skin(s*.034,1.68,.005))
        for m,k,r in [(eye,0,.0068),('Iris',.0008,.0059),(eye,.0016,.0036)]:
            oval(m,p+V((0,-k,0)),r,.0016,r,16)
        oval('Mat_EyeWhite',p+V((.0017,-.0032,.0018)),.0011,.0007,.0011,8)
        loop('Warm',[skin(s*(.019+i*.003),1.671-.002*sin(pi*i/12),.0006) for i in range(13)],.0003)
        for i in range(5):
            x=.067+i*.002
            loop(hair,[(s*x,-.032+i*.01,1.743),(s*(x+.005),-.049+i*.01,1.693),
                       (s*(x+.002),-.042+i*.008,1.622+i*.004)],[.012,.009,.001])
    for m,h,r in [('Lip',.001,.0022),('Warm',-.002,.0024),('Ash',0,.00065)]:
        loop(m,[skin(i*.002,1.608+h+.00065*sin(abs(i)*.45)-.0001*abs(i),.0035 if h else .006) for i in range(-12,13)],
             [r*(1-.8*(i/12)**2) for i in range(-12,13)])
    if ranger:
        for i in range(6):
            loop('Warm',[skin(.038+i*.002+j*.00035,1.643+.001*j+.003*sin(7*i),.0014) for j in range(2)],.00052)

def beard():
    shell('Copper',[(1.49,.028,.03,-.089),(1.55,.061,.056,-.066),(1.598,.076,.061,-.046),(1.605,.072,.056,-.041)])
    for s in (-1,1):
        for i in range(15):
            t=i/14
            x=.007+.065*t
            y=-.116+.065*t*t
            loop(['Copper','Flax','Copper','Ash'][i%4],[(s*x,y,1.601+.045*t*t),
                 (s*x*1.04,y-.014,1.572),(s*x*.91,y-.018,1.527+.018*t),
                 (s*x*.52,y-.013,1.46+.057*t+.014*sin(i*14))],[.006,.011,.009,.0006])
        for i in range(4):
            loop('Flax' if i==1 else 'Copper',[(s*.002,-.107,1.619+i*.002),(s*.023,-.117,1.616+i*.002),
                 (s*.043,-.111,1.601+i*.002),(s*.06,-.104,1.564+i*.004)],[.004,.007,.008,.001])
        for i in range(3):
            loop(['Copper','Flax','Ash'][i],[(s*(.038+.006*cos(j*.75+i*tau/3)),-.13+.006*sin(j*.75+i*tau/3),1.57-.004*j) for j in range(27)],.005)
        oval(gold,(s*.038,-.13,1.47),.011,.011,.009)
        oval('Copper',(s*.038,-.13,1.448),.01,.012,.022)

def helm():
    if axe:
        shell(iron,[(1.681,.101,.12),(1.736,.1,.116),(1.79,.078,.09),(1.84,.038,.05),(1.88,.006,.01)],48,.023,8)
        for i in range(8):
            a=i*pi/4
            loop(steel,[(x*sin(a),-y*cos(a),z) for z,x,y in [(1.71,.102,.121),(1.79,.08,.092),(1.84,.039,.05),(1.88,.004,.005)]],[.007,.006,.005,.003])
        # Riveted steel brow band over the rim.
        shell(steel,[(1.729,.103,.123),(1.732,.106,.126),(1.742,.105,.124),(1.746,.101,.120)],48)
        for i in range(16):
            a=i*tau/16
            oval(gold,(.105*sin(a),-.124*cos(a),1.737),.0046,.004,.0046,7)
        for m,w,y in [(iron,.014,-.137),(gold,.004,-.141)]:
            loop(m,[(0,y,1.638),(0,y+.001,1.66),(0,-.124-(.007 if m==gold else 0),1.714)],[w*.8,w,w*1.15],8)
    else:
        shell(iron,[(1.693,.092,.116),(1.743,.096,.113),(1.79,.079,.095),(1.821,.044,.061),(1.828,.01,.013)])
        shell(steel,[(1.667,.177,.187),(1.678,.178,.189),(1.716,.106,.128),(1.719,.082,.1)],64)
        band(gold,1.666,.18,.19,.006)
        loop(steel,[(0,-.114,1.72),(0,-.093,1.791),(0,0,1.835),(0,.093,1.791),(0,.114,1.72)],.008)
    z=1.698 if not cross else 1.718
    band(dark if cross else iron,z,.112,.138,.025)
    for h in (z,z+.022):band(gold,h,.114,.14,.004)
    for i in range(24):
        a=i*tau/24
        oval(gold,(.112*sin(a),-.138*cos(a),z+.014),.004,.004,.004,7)

def scarf():
    m=moss if ranger else red if cross or sword else 'Ink'
    for j in range(5):
        rows=[]
        for t in (0,.28,.72,1):
            row=[]
            for i in range(48):
                a=i*tau/48
                r=(.15 if ranger else .126)-.008*j+.009*sin(t*pi)+.004*sin(a*5+j)
                z=(1.489 if ranger else 1.46)+(.018 if ranger else .024)*j+.034*t-.026*cos(a)+.012*sin(2*a+j*.75)
                row.append((r*sin(a),-r*1.09*cos(a),z))
            rows.append(row)
        loft(rows,m if j%2==0 or cross else 'Mat_MaskCloth')
        if j in (0,4):loop('Piping' if cross else hide,rows[-2]+rows[-2][:1],.0018)

def ranger_trim():
    rim=base.hood(b)[0]
    loop(hide,rim,.005)
    loop('Piping',[p+V((0,-.004,0)) for p in rim],.00135)
    for p,q in zip(rim,rim[1:]):
        for k in (.22,.66):
            loop('Linen',[p.lerp(q,k)+V((-.002,-.004,0)),p.lerp(q,k+.1)+V((.002,-.004,0))],.00085)
    base.mantle(b)
    # Brooch with a chased outer rim and a spray of three leaves.
    for m,y,r in [(dark,-.157,.034),(gold,-.166,.029),(moss,-.172,.023)]:
        oval(m,(0,y,1.416),r,.009,r,24)
    for s in (-1,0,1):
        loop('Piping',[(0,-.181,1.4),(s*.01,-.184,1.417),(s*.015,-.181,1.435-.014*abs(s))],[.001,.004,.0006])

def doublet():
    # Quilted teal jack with contrasting binding and laced centre opening.
    profile=[(1.023,.156,.12),(1.12,.168,.128),(1.27,.194,.144),
             (1.36,.207,.147),(1.415,.188,.135),(1.472,.113,.103)]
    shell('Sea',profile,80,.021,20)
    for i in range(20):
        a=tau*(i+.5)/20
        loop('Seam',[(x*.98*sin(a),-y*.98*cos(a),z) for z,x,y in profile],.0019)
    for s in (-1,1):
        loop(dark,[(.018*s,-y-.003,z) for z,x,y in profile],.012)
        for j in range(7):
            z=1.074+j*.043
            y=.132+.027*sin(j*.26)
            oval(gold,(s*.019,-y,z),.005,.004,.005)
            loop('Linen',[(.019*s,-y-.002,z),(-.019*s,-y-.006,z+.032)],.0019)
    # Leather baldric with inset stitch lines, buckle and three studs.
    path=[(-.144,-.085,1.43),(-.118,-.132,1.364),(-.061,-.166,1.29),
          (.016,-.168,1.2),(.088,-.126,1.116),(.14,-.087,1.037)]
    def strip(offset):
        return [(x+offset,y,z+offset*.66) for x,y,z in path]
    b.add_loft([[V(v) for v in strip(d)] for d in (-.023,.023)],dark,False,thickness=.009)
    for d in (-.017,.017):
        loop(hide,[(x,y-.006,z) for x,y,z in strip(d)],.002)
    for x,y,z in path[1:4]:oval(gold,(x,y-.008,z),.006,.005,.006)
    # Short asymmetric shoulder cloak with scalloped hem and gold braid.
    rows=[]
    for j in range(14):
        t=j/13
        row=[]
        for i in range(51):
            a=.89+4.25*i/50
            r=.115+.132*sin(t*pi*.76)+.009*t*cos(14*a)
            row.append((r*sin(a),-r*cos(a)*.82+.043*t,1.493-t*(.25-.193*cos(a))+.009*t*cos(14*a)))
        rows.append(row)
    b.add_loft([[V(p) for p in row] for row in rows],red,False,thickness=.006)
    loop('Piping',rows[-1],.003)
    for i in (0,-1):loop('Piping',[row[i] for row in rows],.003)

def swept_hair():
    shell('Ash',[(1.617,.084,.079,.035),(1.68,.092,.098,.022),
                 (1.726,.095,.112,.006),(1.777,.082,.097,.011),(1.805,.042,.061,.016),(1.81,.012,.017)],36,.026,12)
    for i in range(32):
        a=i*tau/32
        c=cos(a)
        low=1.638+.081*c+.012*sin(i*4.3)
        if c>.63:low+=.021
        loop('Fur' if i%4==0 else 'Ash',[
            (.043*sin(a+.5),-.057*cos(a+.5),1.798),
            (.069*sin(a+.32),-.084*cos(a+.32),1.789+.006*sin(i*9)),
            (.086*sin(a+.22),-.098*cos(a+.22),1.762+.005*sin(i*9)),
            (.087*sin(a),-.105*c,(low+1.76)*.5),
            (.091*sin(a-.16),-.109*cos(a-.16),low)],[.016,.019,.017,.014,.001],9)
    for j in range(7):
        loop('Fur' if j%3==0 else 'Ash',[(.066,-.064,1.778-j*.003),(.018,-.103,1.778-j*.005),
            (-.032,-.106,1.764-j*.006),(-.073+j*.004,-.078-j*.004,1.73-j*.005)],[.012,.016,.013,.0008])
    for s in (-1,1):
        loop('Ash',[(.07*s,-.047,1.709),(.077*s,-.038,1.662),(.063*s,-.052,1.606),(.034*s,-.082,1.569),(0,-.093,1.56)],
             [.012,.009,.012,.015,.017])
    for j in range(9):
        x=(j-4)*.006
        loop('Ash',[(x,-.094,1.587),(x,-.102,1.568),(x*.7,-.094,1.546+.003*sin(j*6))],[.002,.008,.0008])

def glove(b,wr,u,v,w):
    # Local grip axis v runs from little finger to thumb. The palm centre
    # is 75 mm along the forearm from the wrist, matching BipedSkin.
    global glove_range
    start=len(b.bm.verts)
    def at(x,y,z):
        if not sword:return wr+x*u+y*v+z*w
        # Seat the fingers diagonally around the grip. Keep the wrist ring
        # perpendicular to the sleeve and blend into the angled knuckles.
        tilt=math.radians(35)*max(0,min(1,(z-.005)/.046))
        return wr+x*u+(y*cos(tilt)-(z-.075)*sin(tilt))*v+(.075+y*sin(tilt)+(z-.075)*cos(tilt))*w
    # The back of the glove follows the same slanted knuckle line as the fingers.
    def palm_ring(x,z,rx,ry):
        span=(at(x,1,z)-at(x,0,z)).normalized() if sword else v
        return base.ring_in_frame(at(x,0,z),u,span,rx,ry,16)
    loft([palm_ring(x,z,rx,ry) for x,z,rx,ry in [
        (0,-.029,.043,.04),(0,.004,.042,.038),(.016,.036,.034,.047),(.033,.074,.019,.051 if sword else .048),(.029,.092,.014,.046 if sword else .042)]],dark)
    for i in range(4):
        y=.034-i*.022
        loop(hide,[at(x,y,z) for x,z in [(.034,.067),(.032,.092),(.019,.107),(-.01,.113),(-.032,.096),(-.034,.071),(-.027,.058)]],
             [.014,.014,.013,.012,.012,.011,.007],10)
        oval(dark,at(.04,y,.087),.009,.01,.012)
    if sword:
        loop(hide,[at(0,.028,.012),at(-.019,.042,.034),at(-.036,.038,.061),
                   at(-.042,.026,.078),at(-.042,.014,.087),at(-.039,.009,.09)],
             [.022,.02,.016,.014,.011,.004],12)
    else:
        loop(hide,[at(0,.028,.012),at(-.019,.042,.034),at(-.038,.037,.065),at(-.046,.02,.084)],[.022,.019,.016,.012],10)
    if sword:
        oval(dark,wr,.043,.043,.043,20)
        for d,radius,mat in [(-.017,.045,dark),(-.008,.046,hide)]:
            loft([base.ring_in_frame(wr+w*(d+k),u,v,radius*r,radius*r,20)
                  for k,r in [(-.005,.94),(-.003,1),(.003,1),(.005,.94)]],mat)
    glove_range=(start,len(b.bm.verts))

def garment():
    cloth=blue if axe else amber if sword else 'Linen'
    pattern=[(.713,.206,.15),(.802,.192,.141),(.97,.157,.117),(1.08,.154,.116),
        (1.24,.189,.136),(1.365,.212,.147),(1.426,.194,.127),(1.485,.112,.094)]
    shell(cloth,pattern[:4] if sword else pattern,64,.023,16)
    for z in (.714,.735):
        band('Piping' if sword else red if cross else hide,z,.211,.155,.009)
    for i in range(16):
        a=i*tau/16
        loop(dark if sword else cloth,[(x*sin(a),-y*cos(a),z) for z,x,y in [(.742,.21,.154),(.8,.198,.146),(.97,.161,.12)]],.003)
    if sword:
        doublet()
    elif axe:
        for j in range(7):
            z=1.058+j*.052
            x=.167+j*.01
            y=.128+j*.006
            for i in range(24):
                a=(i+.5*(j%2))*tau/24
                rows=[]
                for h,w,r in [(0,.026,1.04),(.012,.112,1.045),(.058,.124,1),(.073,.105,.99)]:
                    rows.append([(x*r*sin(a+k*w),-y*r*cos(a+k*w),z+h) for k in (-1,-.5,0,.5,1)])
                b.add_loft([[V(v) for v in row] for row in rows],iron if j%3 else steel,False,thickness=.004)
                oval(gold,(x*1.043*sin(a),-y*1.043*cos(a),z+.021),.0038,.0038,.0038,6)
        for j in range(3):
            for i in range(44):
                a=(i+j*.4)*tau/44
                z=1.474+j*.024
                x=.267-j*.031
                y=.175-j*.021
                loop(['Fur','Ash','Tip','Fur','Ash'][i%5],[(u*sin(a),-v*cos(a),h) for u,v,h in [
                    (.102,.107,z),(x*.87,y*.85,z+.007),(x+.006*sin(i*34),y,z-.038),
                    (x+.018,y+.017,z-.081-.037*sin(i*19)-.05*cos(a)**2)]],[.021,.033,.024,.001],7)
    else:
        for direction in (-1,1):
            for i in range(20):
                points=[]
                for k in range(17):
                    z=1.04+k*.024
                    a=i*tau/20+direction*k*.127
                    x=.158+.0043*min(k,13)-.008*max(0,k-13)
                    y=.12+.0026*min(k,13)-.007*max(0,k-13)
                    points.append((x*sin(a),-y*cos(a),z))
                loop('Mat_TunicCloth',points,.0018)
                if direction==1:
                    for p in points[2:14:5]:oval(gold,p,.004,.004,.004,6)
        for s in (-1,1):
            path=[(s*x,-y,z) for x,y,z in [(.154,.09,1.45),(.12,.138,1.37),(.067,.152,1.25),(.008,.137,1.07)]]
            loop(dark,path,.021,8)
            loop(hide,[(x,y-.019,z) for x,y,z in path],.004)
            oval(gold,(s*.095,-.166,1.313),.017,.008,.019)
    band(dark,.97,.177,.142,.073)
    for z in (.978,1.032):band(hide,z,.179,.144,.005)
    for i in range(20):
        a=tau*i/20
        oval(gold,(.177*sin(a),-.144*cos(a),1.008),.005,.005,.005,7)
    loop(gold,[(-.041,-.149,.982),(.041,-.149,.982),(.041,-.149,1.031),(-.041,-.149,1.031),(-.041,-.149,.982)],.006)
    loop(gold,[(0,-.155,1.005),(.046,-.155,1.005)],.004)
    if axe:
        # Belt pouch on the right hip and a sheathed seax at the left front.
        oval(dark,(-.157,-.086,.944),.046,.03,.058,18)
        oval(hide,(-.160,-.094,.970),.048,.026,.032,18)
        oval(gold,(-.162,-.117,.952),.008,.006,.008,8)
        for x,y in [(-.192,-.094),(-.132,-.104)]:oval(gold,(x,y,.992),.005,.005,.005,7)
        spine=[(.158,-.094,1.008),(.156,-.093,.972),(.148,-.083,.934),(.154,-.086,.898),(.160,-.088,.874)]
        loop(dark,spine,[.027,.027,.025,.021,.012],12)
        loop(hide,spine[1:4],[.029,.027,.023],10)
        loop(gold,[(.159,-.089,.894),(.163,-.089,.878),(.165,-.087,.866)],[.013,.012,.004],10)
        loop(dark,[(.154,-.092,1.03),(.146,-.086,1.055),(.140,-.082,1.075)],[.016,.015,.014],10)
        oval(gold,(.138,-.080,1.086),.021,.017,.012,12)
        oval(hide,(.150,-.089,1.046),.019,.018,.008,10)
    # Diamond braid woven between the two borders of the skirt.
    for i in range(32):
        a=tau*i/32
        loop('Piping' if not cross else red,[(.214*sin(a+d),-.158*cos(a+d),h) for d,h in [(-.09,.728),(0,.72),(.09,.728),(0,.739),(-.09,.728)]],.0017)
    global shoulder_start
    shoulder_start=len(b.bm.verts)
    if sword:
        for side in (-1,1):
            oval('Sea',(side*.2,.01,1.397),.078,.079,.074,24)
        return
    for s in (-1,1):
        for j in range(3 if not cross else 2):
            c=V((s*(.204+.022*j),.006,1.4-j*.047))
            axis=V((s*.43,0,-.9)).normalized()
            u=V((.9,0,s*.43)).normalized()
            rings=[]
            for h,r in [(-.07,.035),(-.04,.079),(0,.098),(.018,.098),(.023,.094)]:
                rings.append([c+h*axis+(r-j*.006)*(u*sin(i*tau/24)+V((0,-1,0))*cos(i*tau/24)) for i in range(24)])
            loft(rings,steel if sword else blue if axe else dark)
            loop(gold if sword else hide,rings[-2]+rings[-2][:1],.004)
            for p in rings[-3][::4]:oval(gold,p,.005,.005,.005,6)

def fieldwear(s):
    def ring(z,r,f=0):
        t=min(1,max(0,(z-.102)/.398));u=max(0,(z-.50)/.405)
        x=s*(.122-.012*t-.015*u);y=.015-.029*t+.019*u
        return [(x+r*sin(a)*(1+f*cos(9*a)),y-(r+.002)*cos(a)*(1+f*cos(9*a)),z+f*.06*sin(3*a)) for a in [i*tau/32 for i in range(32)]]
    def band(z,r,m,h):
        loft([ring(z+dz,k*r) for dz,k in [(0,.97),(.003,1),(h-.003,1),(h,.97)]],m)
    if ranger:
        pants=[(.29,.056),(.38,.071),(.438,.065),(.469,.071),(.48,.065),(.506,.07),(.534,.066),(.555,.074),(.57,.071),(.65,.081),(.764,.082),(.90,.078)]
        shaft=[(.064,.054),(.113,.057),(.147,.052),(.173,.058),(.234,.064),(.303,.074),(.321,.076)]
        band(.288,.079,dark,.048)
        band(.318,.081,hide,.009)
        for d in [-1,1]:
            pts=[(s*(.121-.001*i)+d*(-1)**i*.025,-.043-.0054*i,.132+i*.025) for i in range(7)]
            loop('Tip',pts,.0035)
            for p in pts:oval(dark,p,.006,.005,.006,8)
        band(.103,.061,dark,.027)
        band(.454,.074,hide,.014)
    else:
        pants=[(.353,.071),(.438,.071),(.453,.081),(.478,.087),(.491,.081),(.51,.084),(.526,.075),(.555,.091),(.57,.084),(.585,.09),(.655,.096),(.742,.085),(.90,.078)]
        shaft=[(.065,.061),(.113,.062),(.152,.056),(.18,.061),(.26,.069),(.34,.078),(.412,.079),(.436,.077)]
        for z,r in [(.105,.066),(.181,.065),(.349,.083),(.403,.084)]:
            band(z,r,hide,.024)
            oval(gold,ring(z+.012,r)[s*4],.010,.009,.009)
        band(.428,.086,dark,.018)
    loft([ring(z,r,.035 if ranger else .066) for z,r in pants],'ForestHose' if ranger else 'IndigoHose')
    loft([ring(z,r) for z,r in shaft],'Russet' if ranger else 'Pitch')

def finishing():
    for s in (-1,1):
        # Rounded instep, toe and stitched sole in the same frame as the foot.
        a=s*pi/20
        def boot(u,v,h):
            return V((s*.122+u*cos(a)+v*sin(a),.015+u*sin(a)-v*cos(a),h))
        sole=[];upper=[]
        for v,w,h in [(-.066,.033,.06),(-.037,.051,.091),(.015,.055,.109),(.067,.054,.081),(.122,.055,.054),(.176,.047,.042),(.214,.032,.031),(.23,.013,.021)]:
            if cross:w*=1.19;h*=1.16;v*=.963
            sole.append([boot(w*x,v,z) for x,z in [(-.95,.001),(-1.05,.005),(-1.05,.014),(-.96,.019),(.96,.019),(1.05,.014),(1.05,.005),(.95,.001)]])
            upper.append([boot(w*cos(pi*i/12),v,.014+(h-.014)*sin(pi*i/12)) for i in range(13)])
        loft(sole,'Ink')
        loft(upper,'Pitch' if cross else 'Russet' if ranger else dark)
        for j in (2,5):
            loop(hide if not sword else iron,[row[j] for row in sole],.0024)
        for j in (3,4,5):
            loop(iron if axe or cross else dark if ranger else hide,upper[j],.006)
        for j in range(0 if ranger or cross else 3):
            for d in (-1,1):
                v=.024+j*.017
                loop('Linen' if cross else hide,[boot(d*.023,v,.101-j*.009),boot(0,v+.008,.11-j*.009),boot(-d*.023,v+.016,.094-j*.009)],.002)
        if cross or ranger:fieldwear(s)
        else:
            # Reinforced ankle gusset overlaps the foot even during toe-off.
            def cuff(z,rx,ry,m,h):
                x=s*(.122-.012*(z-.102)/.398)
                y=.015-.029*(z-.102)/.398
                rows=[]
                for inc,k in [(0,.94),(.003,1),(h-.003,1),(h,.94)]:
                    rows.append([(x+k*rx*sin(tau*i/24),y-k*ry*cos(tau*i/24),z+inc) for i in range(24)])
                loft(rows,m)
            oval(dark,(.122*s,.012,.102),.052,.059,.068,20)
            cuff(.086,.057,.064,hide,.044)
            cuff(.121,.058,.065,dark,.015)
            cuff(.206,.062,.066,hide,.029)
            cuff(.259,.069,.071,dark,.023)
            cuff(.38,.084,.089,hide,.019)
            for z in (.112,.219,.272,.39):
                oval(gold,(s*(.158 if z<.25 else .163),-.036 if z<.25 else -.056,z),.008,.006,.008)
            # Strapped knee cops and raised central ridge.
            m=iron if axe else dark
            oval(m,(.11*s,-.066,.5),.069,.043,.069)
            loop(gold if sword or axe else hide,[(s*.11,-.086,.443),(s*.11,-.111,.5),(s*.11,-.086,.557)],[.003,.006,.003])
            if axe:
                rows=[]
                for z,r in [(.157,.057),(.232,.069),(.362,.087),(.424,.079),(.455,.066)]:
                    rows.append([(.116*s+r*sin(a),.005-r*cos(a)-.012*exp(-a*a*22),z) for a in [i*.13 for i in range(-10,11)]])
                b.add_loft([[V(v) for v in row] for row in rows],m,False,thickness=.005)
                for row in (rows[0],rows[-1]):loop(gold,row,.003)
        sh=V((.2*s,.01,1.4))
        el=V((.322*s,-.005 if s>0 else -.025,1.135))
        wr=V((.405,-.08,.915)) if s>0 else V((-.412,-.1,.905))
        for start,end,t,r,mat in [(sh,el,.54,.059,hide),(sh,el,.62,.057,dark),(el,wr,.5,.054,hide),(el,wr,.82,.049,dark),(el,wr,.93,.047,gold)]:
            u,v,w=base.limb_frame_sym(start,end,s)
            rows=[base.ring_in_frame(start.lerp(end,t)+w*h,u,v,r*k,r*k,20) for h,k in [(-.011,.95),(-.009,1),(.009,1),(.011,.95)]]
            loft(rows,mat)
            oval(gold,start.lerp(end,t)+r*v,.005,.005,.005)
        if axe:
            # Leather vambrace with iron splints, brass edging and studs, and brass arm rings.
            u,v,w=base.limb_frame_sym(el,wr,s)
            def cuff(t,h,r,k=1):
                return base.ring_in_frame(el.lerp(wr,t)+w*h,u,v,r*k,r*k,24)
            loft([cuff(.20,-.004,.062,.93),cuff(.215,0,.066),cuff(.33,0,.064),cuff(.72,0,.057),cuff(.86,0,.054),cuff(.875,-.004,.050,.93)],dark)
            for t,r in [(.224,.067),(.858,.055)]:
                loop(gold,[el.lerp(wr,t)+(u*cos(a)+v*sin(a))*r for a in [i*tau/32 for i in range(33)]],.0034,7)
            for a in (-.95,0,.95):
                d=u*cos(a)+v*sin(a)
                loop(steel,[el.lerp(wr,t)+d*(.061+.005*(1-t)) for t in (.26,.35,.45,.56,.67,.78)],[.0055,.0062,.0062,.0058,.0052,.0038],8)
            for t in (.33,.47,.61,.73):
                oval(gold,el.lerp(wr,t)+u*(.062+.005*(1-t)),.0052,.0052,.0052,8)
            uu,vv,ww=base.limb_frame_sym(sh,el,s)
            for t,r in ((.82,.061),(.875,.058)):
                loop(gold,[sh.lerp(el,t)+(uu*cos(a)+vv*sin(a))*r for a in [i*tau/28 for i in range(29)]],.0052,8)
    if ranger:
        # Hairline and overlapping locks break up the flat forehead inside the hood.
        shell('Ash',[(1.708,.089,.091,.016),(1.74,.092,.108),(1.774,.075,.092),(1.799,.034,.053)],32)
        for i in range(15):
            t=i/14
            x=-.062+.124*t+.003*sin(i*7)
            end=x-.026 if t<.68 else x+.014
            loop('Ash' if i%4 else 'Fur',[(x*.6+.012,-.056,1.776),(x,-.101+.036*abs(2*t-1)**2,1.748),
                (end,-.109+.043*abs(end/.087)**2,1.719+.012*sin(t*5+.8))],[.011,.016,.0007],10)
        for s in [-1,1]:
            for j in range(6):
                loop('Ash' if j%3 else 'Fur',[(s*.065,-.05,1.747),(s*(.065+j*.004),-.077+.006*j,1.691),
                    (s*(.061+j*.005),-.073+.005*j,1.607+j*.008)],[.013,.009,.0008])

def build(name):
    global b,axe,sword,cross,ranger
    axe,sword,cross,ranger=[name==k for k in ('Axeman','Swordsman','Crossbowman','Archer')]
    bpy.ops.wm.read_factory_settings(use_empty=True)
    mats=base.build_materials()
    for key,hexcode in palette.items():
        mat=bpy.data.materials.new(key)
        mat.diffuse_color=tuple((((hexcode>>k)&255)/255)**2.2 for k in (16,8,0))+(1,)
        mat.metallic=.72 if key in (steel,iron) else 0
        mats[key]=mat
    b=base.MeshBuilder(name+'_Body',mats)
    base.underlayer(b)
    if ranger:
        base.jerkin(b)
        base.tails(b)
        base.belt(b)
        ranger_trim()
    else:
        garment()
    clothing_end=len(b.bm.verts)
    base.limbs(b,glove if sword or axe else None,build_legs=not (cross or ranger))
    b.bm.verts.ensure_lookup_table()
    # Taper the upper legs under the skirt while retaining the full knee width.
    for i in range(clothing_end,len(b.bm.verts)):
        p=b.bm.verts[i].co
        if .66<p.z<.94 and abs(p.x)<.21:
            t=min(1,(p.z-.66)/.13)
            p.x*=1-.215*t
            p.y*=1-.17*t
    finishing()
    scarf()
    first=len(b.bm.verts)
    face()
    if axe:beard()
    if cross:
        for s in (-1,1):
            for i in range(5):
                loop('Ash' if i!=3 else 'Fur',[(s*.001,-.108,1.619+i*.001),(s*.019,-.111,1.615+i*.0015),
                     (s*.031,-.104,1.607+i*.0013),(s*.042,-.095,1.596+i*.0015)],[.003,.004,.004,.0006])
        loop('Ash',[(0,-.095,1.592),(0,-.102,1.573),(0,-.098,1.542)],[.01,.021,.003])
    if sword:swept_hair()
    elif not ranger:
        start=len(b.bm.verts)
        helm()
        b.bm.verts.ensure_lookup_table()
        for i in range(start,len(b.bm.verts)):
            b.bm.verts[i].co.z+=.042 if cross else .016 if axe else 0
    body=b.finalize(bpy.context.scene.collection)
    def override(v):
        x,y,z=v.co
        if (sword or axe) and glove_range[0]<=v.index<glove_range[1]:return {'Hand_R':1}
        if (sword or axe) and v.index>=clothing_end and v.index<first and x<-.23 and z>.86:
            blend=max(0,min(1,(z-1.098)/.078))
            return {'UpperArm_R':blend,'Forearm_R':1-blend}
        if v.index>=first or z>1.585:return {'Head':1}
        if not ranger and shoulder_start<=v.index<clothing_end:
            return {'UpperArm_L' if x>0 else 'UpperArm_R':1}
        if v.index<clothing_end and not ranger:
            if z<1.05:
                blend=min(.91,max(0,(.97-z)*5.1)) if sword else min(.7,max(0,(.96-z)*2.7))
                side=min(1,max(0,.5+x*(9 if sword else 7)))
                return {'Pelvis':1-blend,'Thigh_L':blend*side,'Thigh_R':blend*(1-side)}
            if z>1.32:return {'Chest':1}
            if abs(x)<.228:
                a=min(1,max(0,(z-1.05)*9))
                c=min(1,max(0,(z-1.19)*6))
                return {'Pelvis':1-a,'Spine':a-c,'Chest':c}
        if z<.15:
            t=min(1,max(0,(z-.079)*15))
            suffix='_L' if x>0 else '_R'
            return {'Foot'+suffix:1-t,'Shin'+suffix:t}
        if 1.04<z<1.46 and abs(x)<.17 and abs(y)>.112:
            t=min(1,max(0,(z-1.18)*6))
            return {'Chest':t,'Spine':1-t}
    arm=bind(body,override)
    arm.name=name+'_Rig'
    bpy.context.preferences.filepaths.save_version=0
    bpy.ops.wm.save_as_mainfile(filepath=str(studio/(name+'.blend')))
    bpy.ops.object.select_all(action='DESELECT')
    body.select_set(True)
    arm.select_set(True)
    bpy.ops.export_scene.fbx(filepath=str(out/(name+'_Company.fbx')),use_selection=True,
        object_types={'ARMATURE','MESH'},axis_forward='-Z',axis_up='Y',bake_anim=False,
        add_leaf_bones=False,mesh_smooth_type='FACE',use_armature_deform_only=False)
    print(name,len(body.data.loop_triangles),'triangles')

targets=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
for name in ['Archer','Axeman','Swordsman','Crossbowman']:
    if targets and name not in targets:continue
    build(name)

