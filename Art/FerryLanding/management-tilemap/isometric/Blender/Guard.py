"""Ferry veteran. Costume callbacks run in ArthurModel's shared rig and palette."""


def palette(pal):
    pal.update({
        'Skin':'994d44 ce7859 eb996a f8ba85 ffcd9a',
        'Blush':'b96252 df805e f29269',
        'Brow':'49394b 655362 948577',
        'Hair':'40384a 625968 85848b b4b7b4 d8dbce',
        'Fringe':'4b4350 706a78 99979b c6c7bc eeecd8',
        'Undercoat':'3a3344 564d61 777582',
        'Linen.Steel':'302c43 42435c 606783 8996a9 c6d3d1',
        'Linen.Edge':'443e54 62637a 949fb2 d6e0db',
        'Breeches.Mail':'242236 333247 484c62 586179',
        'Breeches.Padded':'2b263a 403c54 55556b 686d85',
        'Gold.Bronze':'592c30 874132 b9623b da8549 ffc778',
        'Russet.Glove':'3a2431 523233 694134 8a583a a87148',
        'Wine.Sash':'442032 652b34 8d3a39 b44e3f ce664a',
    })


def dress():
    global group,bone

    # Keep the original eyes, eyelids, ear cartilage, fingers and boot geometry.
    for obj in list(groups[3].objects):
        bpy.data.objects.remove(obj,do_unlink=True)
    for obj in list(groups[2].objects):
        if obj.name.startswith(('Eyebrow','Nose','Mouth')):
            bpy.data.objects.remove(obj,do_unlink=True)
    for obj in list(groups[4].objects):
        if not obj.name.startswith(('Belt','Welt','Buckle','Opening','Prong','Purse','Flap')):
            bpy.data.objects.remove(obj,do_unlink=True)

    group,bone=2,'Head'
    feature('Nose',0,88.65,2.1,1.29,.22,'Blush')
    for s in (-1,1):
        pencil('Eyebrow',[(s*4.8,100.6,.7),(s*7,101.54,2.2),(s*11.7,102.7,2.24),
                           (s*15.6,103.4,1.68),(s*18.3,103.45,.21)],'Brow')

    pencil('Mouth',[(-3.8,84.15,.38),(-2,84.15,.82),(1.8,84.15,.82),(3.8,84.15,.38)],'Lip')

    # The receding hairline wraps around the ears, leaving the crown exposed.
    group=3
    bands=[]
    for i in range(51):
        a=-.53+(pi+1.06)*i/50
        low=-.27-.62*sin(a)
        high=.37+.25*sin(a)
        ring=[]
        for j in range(24):
            t=2*pi*j/24
            v=low+(high-low)*(.5+.5*sp(cos(t),.56))
            r=27.2+sp(sin(t),.73)*2.55
            ring.append((r*cos(v)*cos(a),r*cos(v)*sin(a),HEAD_Z+r*sin(v)))
        bands.append(ring)
    shell('Horseshoe fringe',bands,'Hair')
    for s in (-1,1):
        sweep('Swept silver hair',[(s*22,-14,99,1,1),(s*25,-9,102,4.5,3.5),
            (s*27,1,104,5.4,3.7),(s*26,11,104,5,3.5),(s*22,20,101,.2,.2)],
            'Fringe',(0,0,1),20)
        sweep('Temple',[(s*23,-12,92,.3,.2),(s*25,-9,95,3,2.8),
            (s*27,0,99,3,2.8),(s*29,9,97,.25,.3)],'Hair',(0,0,1),20)
        sweep('Nape',[(s*25,4,93,.4,.3),(s*22,15,93,4.9,3.7),
            (s*14,23,91,5.6,3.7),(s*4,29,88,.35,.3)],'Hair',(0,0,1),20)

    # Beard follows the jaw. A small shadow between the lips and moustache
    # leaves the mouth readable even from the raised camera.
    group=10
    rings('Beard',[(65,3,2,0,-10),(66.2,9,7,0,-10),(69,15,12,0,-9.5),
        (74,19.5,15,0,-8.5),(79,21,16,0,-7.8),(83,20,14,0,-8.2),
        (86.5,16,10,0,-9)],'Hair',.85)
    # A short return under the moustache covers the natural lip on any
    # face. The lower mouth line belongs to this beard and comes off with it.
    oval('Beard bridge',(0,-24.42,82.69),(8.67,2.39,2.5),'Hair',.87,n=32)
    sweep('Mouth',[(-4.8,-24.64,80.58,.23,.16),(-2.5,-25.86,80.65,.85,.94),
        (2.5,-25.86,80.65,.85,.94),(4.8,-24.64,80.58,.23,.16)],'Lip',(0,0,1))
    for s in (-1,1):
        sweep('Whiskers',[(s*24,-9,93,.3,.4),(s*22,-9.7,87,3.65,3.15),
            (s*18,-11.5,81,5.2,3.65),(s*11,-16,75,6.6,4),(s*6,-18,69,.2,.2)],
            'Hair',(0,0,1),20)
        sweep('Moustache',[(0,-27.35,84.85,1.92,1.93),(s*3,-26.96,84.71,2.81,2.87),
            (s*7,-26,83.56,2.78,2.75),(s*11.7,-23,82.4,2.6,2.15),
            (s*15.7,-21.7,78.8,.24,.2)],'Fringe',(0,0,1),20)

        sweep('Chin curl',[(s*11,-20,79,.45,.2),(s*9,-21.2,76,3.8,1.53),
            (s*6,-20.7,72,4.9,2.3),(s*2,-17,67,1.4,.76)],'Hair',(1,0,0),20)

    group,bone=4,'Chest'
    steel,edge,mail='Linen.Steel','Linen.Edge','Breeches.Mail'
    sash='Wine.Sash'
    rings('Quilted coat',[(25.7,18.9,14.9),(28.3,19,14.6),(33,16.5,12.72),
        (39,16.2,13),(47,17.2,13.8),(59,18.6,13),(64,15,10),(67,8.6,7)],mail,.89)
    rings('Steel chest',[(39,16.4,13.6),(44,17.6,14.3),(52,18.6,14.4),
        (58,18.2,13.4),(63,15,10),(65,10.4,8)],steel,.85)
    rings('Gorget',[(57,14,13.9),(58.4,14.5,14.2),(63,12.5,12),
        (67,9.5,9.5)],mail,.86)
    rings('Collar',[(61,13,13.5),(64,13,12.7),(66,11.5,11.7),(68,9.8,9.8)],sash,.84)
    piping('Placket',[(0,-14,40),(0,-14.65,50),(0,-13.7,58)],.88,mail)
    for s in (-1,1):
        piping('Breastplate trim',[(s*16,-7,48),(s*12,-11.96,47),
            (s*5,-14.24,45.5),(0,-14.7,45.1)],.64,edge)
        piping('Gold cross',[(-7.7-s*2.4,-13.7+s*.53,55),(-7.7+s*2.4,-13.9-s*.53,50)],.94,'Gold')
    sweep('Back strap',[(13,7.5,62,2.2,.8),(9,12.18,58,2.65,1.3),
        (2,14.67,51,2.65,1.3),(-6,14.25,44,2.65,1.3),(-12,10.5,37,2.5,.8)],'Russet',(1,0,-1))
    oval('Strap catch',(2,15.93,51),(2.25,.8,2.25),'Gold',.4,(0,45,0))
    rings('Waist sash',[(29.8,17.75,13.93),(31.25,17.85,14.2),(37.5,17.1,13.8),
        (39.9,17.2,14.45),(41.3,17,14.1)],sash,.87)
    sweep('Sash end',[(-7.8,-12.6,33,3,.8),(-8.5,-14,29,3.5,1.2),
        (-10,-14.25,24,3.7,.8),(-11,-14.5,22,3.2,.55)],sash)

    # Follow the upper arm and elbow separately. The single copper shoulder
    # identifies the veteran from both sides and does not mirror when turning.
    for s,k in [(-1,'.R'),(1,'.L')]:
        def sleeve(name,rows,material):
            rings(name+k,[(z,w,d,s*x,y) for z,w,d,x,y in rows],material,.86,36)
        bone='UpperArm'+k
        sleeve('Padded sleeve',[(46.9,5.8,6,21,0),(51,7.2,7.35,20.5,0),
            (58,7.7,7.9,18.5,0),(63,6.7,7.2,16.5,0),(66,3,5,16,0)],'Breeches.Padded')
        metal='Gold.Bronze' if s>0 else steel
        sleeve('Shoulder plate',[(55.8,9.1,9,19,0),(57.5,9.6,9.65,19,0),
            (62,9.1,8.95,17.9,0),(65.6,7.2,7,16.65,0),(68,3.7,4.1,16,0),
            (68.6,1.4,1.5,16,0)],metal)
        sleeve('Shoulder rim',[(55.5,9.55,9.38,19,0),(56,9.86,9.75,19,0),
            (57.25,9.88,9.95,19,0)],'Gold' if s>0 else edge)
        oval('Shoulder rivet'+k,(s*19,-9.25,60.2),(1.23,1,1.22),'Gold')
        bone='Forearm'+k
        sleeve('Gauntlet',[(38,5.55,5.76,23,-1.8),(40,5.72,5.84,23,-1.6),
            (49,6.72,6.8,21,0),(51.5,6.15,6.3,21,.2),(53,4.2,4.3,20.7,0)],steel)
        sleeve('Cuff',[(39,5.85,6.15,23,-1.71),(40,6.19,6.39,23,-1.62),
            (41.28,6.15,6.3,22.8,-1.46)],edge)
    # A glove and the underlying hand use the same animated geometry.
    # Switch them together with the coat so bare arms never end in gloves.
    for obj in list(groups[5].objects):
        hand=obj.copy()
        hand.name='Bare '+obj.name
        groups[9].objects.link(hand)
        groups[5].objects.unlink(obj)
        groups[4].objects.link(obj)
        obj.material_slots[0].link='OBJECT'
        obj.material_slots[0].material=mats['Sole' if 'crease' in obj.name else 'Russet.Glove']
