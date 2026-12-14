"""Hunter costume for ArthurModel.py. The common head, eyes, hands and gait stay bound."""


def palette(pal):
    # Chestnut topknot and sun-darkened cheeks. The raised folds of the
    # mantle stay olive even under a warm tavern key light.
    pal.update({
        'Skin':'914c45 c77555 e79a68 f6bd89 ffce94',
        'Blush':'be6650 dd805d f49569',
        'Hair':'321e28 50252b 76322c 984733 b8623e',
        'Fringe':'3e202c 5e2a2c 89402f ab5639 d07847',
        'Brow':'371f25 592627',
        'Wine':'3c2230 653331 854532 a7613d c28250',
        'Linen':'3d242e 5a302c 804036 9e5535 ba7843',
        'Folds':'351f29 59302b 73352a 894834',
        'Breeches':'31232b 4e3b33 695136 856a48',
        'Wine.Pine':'1d2426 2d392b 43502d 657337 869748',
        'Wine.Fern':'24302b 3a4a30 576934 798d40 a1ad55',
        'Hem.Reed':'51592e 818c44 a6b658 c3c574',
        'Russet.Band':'4f2929 6d3630 974a34 bb6e42 dc965b',
        'Linen.Flax':'935438 cb925d e7bc7b f8e1a0 fff3ca',
    })


def dress():
    global group,bone
    for obj in list(groups[3].objects):
        if not obj.name.startswith('Chestnut'):
            bpy.data.objects.remove(obj,do_unlink=True)
    for obj in list(groups[2].objects):
        if obj.name.startswith(('Eyebrow','Mouth')):
            bpy.data.objects.remove(obj,do_unlink=True)
    for obj in list(groups[4].objects):
        if obj.name.startswith(('Shirt','Piping','Lapel','Copper button','Back yoke',
                                'Stitch','Collar stitch','Standing collar','Stud','Rolled cuff','Sleeve','Cuff lining')):
            bpy.data.objects.remove(obj,do_unlink=True)

    group,bone=2,'Head'
    for s in (-1,1):
        pencil('Eyebrow',[(s*5.2,100.5,.45),(s*7.8,101.3,1.38),
               (s*11.4,102.42,1.52),(s*14.4,102.38,1.05),(s*16,101.72,.24)],'Brow')
        oval('Ear stud',(s*29.1,-4,85.1),(1.5,1.28,1.5),'Gold')
        group=10
        sweep('Jawline',[(s*21.5,-12.96,87,.96,.88),(s*18.3,-11.5,79.8,1.59,1.37),
               (s*13,-12,75.8,1.95,1.9),(s*7.75,-12.7,73.6,1.99,1.65),
               (0,-12.2,72.4,2.53,2.34)],'Undercoat',(0,0,1))
        group=2
    pencil('Mouth',[(-3.65,84.86,.44),(-2,84.4,.82),(1.8,84.2,.93),(3.8,84.2,.37)],'Lip')
    group=10
    sweep('Pointed beard',[(0,-17.86,77.8,1.1,1),(0,-16.6,76.2,4.5,2.43),
          (0,-13.9,73.4,5.98,3.76),(0,-12.3,69,3.7,3.11),(0,-11.1,65,.2,.2)],'Hair')

    # The hair sweeps away from a raised widow's peak. Side pieces converge
    # on a short tied tail, which keeps the nape readable from both sides.
    group=3
    for s in (-1,1):
        lock('Sideburn',[(s*18,-9,116,7,5),(s*22,-11,110,7,5),
             (s*23.1,-13.3,98.2,5,4),(s*22.7,-13.2,91,2.55,1.83),
             (s*20.8,-12.1,85,.34,.4)],'Undercoat',(0,1,0))
        lock('Temple sweep',[(s*14,-16,106,3.2,3.8),(s*22,-13,110,6.8,5.2),
             (s*27,-6,105,7.7,5.2),(s*28,5,103,6.2,4.9),
             (s*26,12,102,4.8,3.6),(s*30,18,106,.2,.2)],'Hair',(0,0,1))
        lock('Ear crest',[(s*21,-12,99,2.7,3.6),(s*25.6,-7.3,102,5.1,4.5),
             (s*27,2,99.6,4.9,4.7),(s*29,12,96.7,.28,.24)],'Hair',(0,0,1))
        lock('Gathered temple',[(s*26,3,102,5,4),(s*25,10,97,6.5,5),
             (s*20,17,91,7.2,4.7),(s*13,23,87,6.2,4),(0,26,84,4.5,2.5)],
             'Undercoat',(0,0,1))
        lock('Combed crown',[(s*6,-12,119,8,6),(s*15,-4,120,8.5,6),
             (s*20,6,114,8.8,6.2),(s*22,13,108,7.5,5.5),
             (s*16,21,100,8.5,4.9),(s*4,26,87,3.8,3)],'Hair',(1,0,0))
        lock('Brow curl',[(s*8,-19.3,109,3,3),(s*13,-18,113.9,5.8,5),
             (s*18,-15,114.2,6,4.5),(s*25,-8,112.2,4,3.2),
             (s*32,2,113.1,.24,.24)],'Fringe',(0,0,1))
    lock('Gathered crown',[(0,-4,118,7,6),(0,1,123,10.9,5.3),(0,14,119,11.6,5.9),
         (0,22,112,10.8,5.6),(0,27,101,9.4,5.1),(0,25.6,85,6.8,3.3)])
    lock('High forelock',[(0,-21,105.1,1.2,.4),(-.5,-21,112,7.6,5.3),
         (-1,-17,119.5,10.5,5.6),(-2,-9.2,125,10.3,5.9),
         (-1,-1.4,126.7,8.2,5.4),(3,11,126.6,.31,.24)],'Fringe')
    lock('Swept fringe',[(-1,-21,105.7,.32,.25),(-6,-20.4,112.8,5.8,4.7),
         (-12,-15.2,118,7.1,5.5),(-19,-9.5,119.6,6.6,4.7),
         (-26,2.2,118,.25,.2)],'Fringe',(0,0,1))
    lock('Quiff',[(3,-21,108,1,1),(8,-18,114,5.3,4.5),(10,-11,121,7.1,5.5),
         (10,-4,124,6.4,4.1),(14,7,127,.24,.21)])
    lock('Tail',[(0,24,87,4,4),(0,29,83,5.7,4.6),(1,32,79,6.9,5.2),
         (3,34,73,6.2,4.5),(4,34,68,4.7,3),(8,34,62,.3,.3)],'Hair')
    lock('Tail tip',[(0,30,81,3,3),(-3,33,76,3.7,3.5),(-4,34,68,.21,.23)])
    oval('Tie',(0,29,84.3),(7.2,3.9,4.9),'Binding',.86,(38,0,0))
    oval('Tie band',(0,29.5,84.4),(7.43,3.97,3.17),'Gold',.86,(38,0,0))

    group,bone=4,'Chest'
    for s,k in [(-1,'.R'),(1,'.L')]:
        # Close-fitting sleeves under the cloak, with room for the elbow
        # to drive back as the opposite thigh reaches forward.
        bone='UpperArm'+k
        rings('Undersleeve'+k,[(48.5,4.3,4.3,21*s,0),(51,5.44,5.64,21*s,0),
              (54,4.6,4.6,19.7*s,0),(59,3.4,3.6,18*s,0),
              (62,2.4,2.4,16*s,0)],'Linen')
        bone='Forearm'+k
        rings('Glove cuff'+k,[(39,4.7,4.9,23*s,-1.8),(41,5.2,5.8,22.9*s,-1.6),
              (46.1,6.07,6.46,21.55*s,-.45),(49.72,6.4,6.5,21*s,-.1),
              (51.1,5.1,5.5,21*s,0)],'Linen')
        rings('Sleeve band'+k,[(43,5.84,6.03,22.2*s,-.91),(44.8,6,6.46,22.1*s,-.6),
              (46.1,6.38,6.62,21.57*s,-.4)],'Binding')
    bone='Chest'
    sweep('Cross belt',[(-12.4,-9,35,2,1),(-8.7,-12.76,38.28,3.5,1.24),
          (0,-13.68,46,3.62,1.2),(8,-12.86,53,3.49,1.3),
          (14,-9.2,62,2,1)],'Russet.Band',(1,0,-1))
    piping('Welt on cross belt',[(-10.4,-10.56,37.36),(-7,-13.47,41.85),
           (-1.7,-14.59,46.33),(8,-13,56.5)],.58,'Binding')
    mantle()
    oval('Cape boss',(0,-16.91,56.8),(5.1,2.18,5.12),'Binding',.84,(0,45,0))
    oval('Bronze clasp',(0,-18.31,56.8),(4.16,2,4.16),'Gold',.63,(0,45,0))
    oval('Clasp centre',(0,-20.03,56.7),(1.78,.92,1.9),'Linen.Flax')
    back_detail()


def mantle():
    # Loft the shell from a high front clasp to a low, pointed rear hem.
    # Closed inner return keeps the underside solid as the arms part.
    n=96
    def ring(t,depth):
        pts=[]
        for j in range(n):
            a=2*pi*j/n
            x,y=sin(a),-cos(a)
            r=1+.04*t*sin(7*a+.3)
            spread=sin((t**.73)*pi*.52)
            w=(14.2+16.9*spread+depth)*r
            d=(12.7+(6.2+2.1*y)*spread+depth)*r
            hem=46-11*y-5*max(0,y)**8+3.2*cos(a*3+.2)
            z=68.4+(hem-68.4)*t
            pts.append((sp(x,.87)*w,sp(y,.87)*d,z))
        return pts
    rows=[1,.95,.81,.66,.5,.34,.18,0]
    def drape(obj):
        for s,side in [(-1,'.R'),(1,'.L')]:
            arm=obj.vertex_groups.new(name='UpperArm'+side)
            for v in obj.data.vertices:
                x,y,z=(obj.location+v.co)*100
                weight=.72*max(0,min(1,(s*x-15)/12))*max(0,min(1,(66-z)/14))
                if weight:
                    arm.add([v.index],weight,'REPLACE')
                    obj.vertex_groups['Chest'].add([v.index],1-weight,'REPLACE')
    drape(shell('Pine mantle',[ring(t,-1.18) for t in reversed(rows)] +
                                [ring(t,0) for t in rows],'Wine.Pine'))
    drape(shell('Mantle piping',[ring(t,-.4) for t in [.90,.98]]+
                                [ring(t,.13) for t in [.98,.90]],'Hem.Reed'))
    rings('Hood folds',[(54,10,11,0,6),(57,17,15,0,4.6),(60,22,17.6,0,2.5),
          (63,23.6,18.3,0,1.6),(67,20.35,16.8,0,1),(69,14.6,14.6,0,1),
          (68,11.8,11.3,0,1)],'Wine.Fern')


def back_detail():
    # Leather silhouette and light feather accents retain the source portrait's
    # diagonal across the back. The entire costume follows the upper torso.
    path=[(3.7,23.2,34,.64,.61),(2.4,23.28,36,4.8,4.41),
          (-.57,23.38,41,6.34,5.93),(-23,21.4,67,6.49,6.2),(-26,20,70,6.9,6.7)]
    sweep('Hunter pack',path,'Russet.Band',(1,0,1),24)
    for i,(x,y,z) in enumerate([(-2.3,23.2,43),(-18,21.9,61),(-24.8,20.98,68.9)]):
        def stripe(t):
            return x-t*.68,y-t*.1,z+t*.73,6.93,6.68
        sweep('Pack binding',[stripe(-1.62),stripe(1.62)],'Binding',(1,0,1),24)
        sweep('Pack trim',[(*stripe(t)[:3],7.03,6.84) for t in [-.62,.62]],'Gold',(1,0,1),24)
    for j in [-1,0,1]:
        x,z=-26+2.39*j,70+2.33*j
        y=20.5+(1.66 if not j else -.55)
        tip=(x-11+.27*j,y-1.4,z+12+j*.93)
        piping('Pack accent',[(x+3,y,z-3),tip],1.35,'Binding')
        sweep('Feather',[(x-3,y-.2,z+4,1.16,1.04),
              (x-7+j,y-.7,z+8+j,1.94,1.65),(*tip,1.73,1.4)],
              'Linen.Flax',(1,0,1))
