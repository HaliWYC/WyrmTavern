"""Inspect baked walk and run poses. Run with blender -b Arthur.blend --python-exit-code 1 -P CheckArthur.py."""
import math
import runpy
from pathlib import Path
import bpy


def angle(bone):
    # Project into the sagittal plane. Down = 0°, forward (local -Y) = +90°.
    v = bone.tail - bone.head
    return math.degrees(math.atan2(-v.y, -v.z))


def vertices(graph, to_local, parts):
    # Sample the deformed vertices, including any modifiers and the bare toes.
    points = []
    for part in parts:
        obj = part.evaluated_get(graph)
        matrix = to_local @ obj.matrix_world
        points.extend((matrix @ v.co) * 100 for v in obj.data.vertices)
    return points


def slide(a, b, advance):
    # Compare the same point of material through a heel/toe roll. Comparing the
    # lowest vertex of each frame separately would jump from heel to toe.
    start, end = min(zip(a, b, strict=True), key=lambda pair: pair[0].z + pair[1].z)
    return math.hypot(end.x - start.x, end.y - start.y - advance)


def sample(graph, rig, side, soles, feet):
    bones = rig.pose.bones
    thigh, shin, foot, upper, fore = (
        bones[name + side] for name in ('Thigh', 'Shin', 'Foot', 'UpperArm', 'Forearm')
    )
    to_local = rig.matrix_world.inverted()
    sole = vertices(graph, to_local, soles)
    bare = vertices(graph, to_local, feet)
    return dict(
        ankle=-100 * foot.head.y,
        boot=min(v.z for v in sole), bare=min(v.z for v in bare),
        sole_points=sole, bare_points=bare,
        thigh=angle(thigh),
        knee=angle(thigh) - angle(shin),
        arm=angle(upper),
        fore=angle(fore),
        elbow=angle(fore) - angle(upper),
        wrist=-100 * fore.tail.y,
        toe=-100 * (foot.tail.y - foot.head.y),
    )


def inspect_cycle(name, frames, expected_stride, expected_ms, support_frames):
    scene = bpy.context.scene
    running = name == 'Run'
    half = len(frames) // 2
    stride_key = 'RunStrideCM' if running else 'StrideCM'
    stride = scene.get(stride_key)
    if stride is None or not math.isclose(stride, expected_stride):
        raise ValueError(f'{stride_key}={stride}, expected {expected_stride} cm to match the hall.')
    duration = scene.get(name + 'CycleMs')
    if duration != expected_ms:
        raise ValueError(f'{name} cycle is {duration} ms, expected {expected_ms} ms to match the hall.')
    advance = stride / len(frames)
    errors = []

    def check(ok, message):
        if not ok:
            errors.append(message)

    character = scene.get('Character','Arthur')
    print(f'{character} {name} | local forward = -Y | stride {stride:g} cm in {duration} ms | {advance:g} cm/frame')
    print('frame side  ankle  bootZ  bareZ  thigh   knee    arm   fore  elbow  wrist')
    rows = {}
    for side in ('.L', '.R'):
        soles = [bpy.data.objects['Sole' + side]]
        feet = [bpy.data.objects['Bare foot' + side]]
        feet.extend(o for o in bpy.data.collections['09 Base'].objects
                    if o.name.startswith('Toe tip' + side))
        poses = []
        for frame in frames:
            scene.frame_set(frame)
            graph = bpy.context.evaluated_depsgraph_get()
            rig = bpy.data.objects['Arthur'].evaluated_get(graph)
            p = sample(graph, rig, side, soles, feet)
            poses.append(p)
            print(f'{frame:5} {side:>4}', ' '.join(f'{p[k]:6.2f}' for k in
                  ('ankle', 'boot', 'bare', 'thigh', 'knee', 'arm', 'fore', 'elbow', 'wrist')))
        rows[side] = poses

        # Align each foot to its own initial contact. A walk includes the
        # opposite foot's landing. A run leaves the floor before that landing.
        if side == '.R':
            poses = poses[half:] + poses[:half]
        stance = poses[:support_frames]
        if running:
            # A lifted heel alone can fake extension. Measure the femur
            # against the vertical through its own hip, not the tilted chest.
            thighs = [p['thigh'] for p in poses]
            trailing = [i for i, a in enumerate(thighs) if a < 0]
            print(f'{side} thigh {min(thighs):.2f} .. {max(thighs):.2f} | behind hip {trailing}')
            check(-32 <= min(thighs) <= -15 and 30 <= max(thighs) <= 48,
                  f'{side} insufficient hip extension or excessive knee lift')
            check(all(thighs[i] < -3 for i in range(support_frames-1, half+2)),
                  f'{side} thigh must trail from push-off through opposite landing')
            check(thighs.index(min(thighs)) in range(support_frames,half+1),
                  f'{side} thigh recovers before the flight phase')
            check(max(abs(a-b) for a,b in zip(thighs,thighs[1:]+thighs[:1])) < 20,
                  f'{side} abrupt change during leg recovery')
        travel = [p['ankle'] for p in stance]
        check(travel[0] > 0 > travel[-1], f'{side} heel strike must lead and toe-off trail')
        check(all(a >= b - .2 for a, b in zip(travel, travel[1:])),
              f'{side} planted ankle reverses along the ground')
        check(min(p['toe'] for p in poses) > 0, f'{side} foot points away from -Y')
        for kind, gap in (('boot', .12), ('bare', .75)):
            check(min(p[kind] for p in poses) >= -.12, f'{side} {kind} penetrates the floor')
            check(max(p[kind] for p in stance) <= gap, f'{side} {kind} lifts during support')
            swing = [p[kind] for p in poses[support_frames:]]
            check(max(swing) >= 1, f'{side} {kind} drags during swing')
            if running:
                check(min(swing) > .12, f'{side} {kind} touches down during run recovery')
            points = 'sole_points' if kind == 'boot' else 'bare_points'
            drift = max(slide(a[points], b[points], advance) for a, b in zip(stance, stance[1:]))
            print(f'{side} {kind} peak ground slip {drift:.3f} cm/frame')
            check(drift < .25, f'{side} {kind} slides along the ground')
        # Check the elbow relative to the upper arm: a single stiff arm
        # can swing through a large arc yet fail this articulation check.
        for key, span, lower, upper in (('knee', 15, -2, 135 if running else 100),
                                        ('elbow', 8, -4, 130 if running else 95),
                                        ('arm', 15, -80, 80)):
            values = [p[key] for p in poses]
            lo, hi = min(values), max(values)
            print(f'{side} {key} {lo:.2f} .. {hi:.2f} (range {hi-lo:.2f})')
            check(lower <= lo and hi <= upper, f'{side} {key} bends outside the {name} limits')
            check(hi - lo >= span, f'{side} {key} barely moves')

    left, right = rows['.L'], rows['.R']
    # Only the running cycle should have flight. Check both feet together
    # so a swinging foot cannot mask a missing stance or a dragged toe.
    airborne = [frame for frame, l, r in zip(frames, left, right) if min(l['boot'], r['boot']) > .12]
    expected = [frame for i, frame in enumerate(frames) if i % half >= support_frames]
    check(airborne == expected, f'expected flight at {expected}, observed {airborne}')
    print('Airborne frames:', airborne)
    for key in ('ankle', 'thigh', 'knee', 'arm', 'elbow'):
        error = max(abs(a[key] - b[key]) for a, b in zip(left, right[half:] + right[:half]))
        check(error < (1 if key == 'ankle' else 5), f'{key} half-cycle mismatch {error:.2f}')
    # Compare left/right differences to remove any common torso drift.
    opposition = sum((l['wrist'] - r['wrist']) * (l['ankle'] - r['ankle'])
                     for l, r in zip(left, right))
    check(opposition < 0, 'wrists must counter-swing against the legs')
    if errors:
        raise RuntimeError(f'{name} check failed\n' + '\n'.join(errors))
    print(f'PASS | {name} | {len(frames)} frames, both sides, boots and bare feet')


def check_head():
    # Undo only the nose and sockets. The entire rest mesh must then fit
    # one sphere, including the rear hemisphere, temples and chin.
    surface=runpy.run_path(str(Path(__file__).with_name('FaceSurface.py')))
    head=bpy.data.objects['Cheeks']
    if head.data.shape_keys:
        raise ValueError('Unexpected silhouette override on the spherical head')
    transform=head.matrix_local.copy()
    low=high=0.
    if not head.data.vertices:
        raise ValueError('Missing head geometry')
    for v in head.data.vertices:
        x,y,z=(transform @ v.co)*100
        relief=surface['relief'](x,z) if y<0 else 0.
        low,high=min(low,relief),max(high,relief)
        radius=math.hypot(x,y+relief,z-surface['HEAD_Z'])
        if abs(radius-surface['RADIUS'])>.0002:
            raise ValueError(f'Head radius mismatch at vertex {v.index}')
    if not low<0<high:
        raise ValueError(f'Check socket and nose depth: {low}, {high}')
    print(f'PASS | Sphere | {len(head.data.vertices)} vertices, eye {low:.3f} cm, nose +{high:.3f} cm')


def check_game_view():
    # Compare the geometry in rig space before projection. Foreshortening
    # and occlusion are properties of the camera, not new poses.
    from array import array
    angles=runpy.run_path(str(Path(__file__).with_name('GameView.py')))['ANGLES']
    scene=bpy.context.scene
    rig=bpy.data.objects['Arthur']
    parts=list(bpy.data.collections['02 Face'].objects)
    names=[o.name.split('.')[0] for o in parts]
    if len(angles)!=8 or len({n%360 for n in angles})!=8 or any(n%45 for n in angles):
        raise ValueError('Expected eight distinct octants')
    if 'Cheek' in names or any(names.count(key)!=2 for key in ('White','Eye','Pupil','Eyebrow')):
        raise ValueError('Check the eye pairs and cheek paint')
    original=rig.rotation_euler.copy(),scene.frame_current
    try:
        for frame in range(1,41):
            reference={}
            for angle in (0,*[a for a in angles if a]):
                rig.rotation_euler.z=math.radians(angle)
                scene.frame_set(frame)
                graph=bpy.context.evaluated_depsgraph_get()
                for obj in parts:
                    live=obj.evaluated_get(graph)
                    points=live.data.vertices
                    if obj.name.split('.')[0]=='White':
                        if bool(points)!=(frame!=19) or live.modifiers['Closed lid'].show_render!=(frame==19):
                            raise ValueError(f'Sclera visibility at {angle}° frame {frame}')
                    xyz=array('f',[0.0])*(len(points)*3)
                    points.foreach_get('co',xyz)
                    state=(xyz,tuple(live.matrix_basis.copy()),live.hide_render)
                    if not angle:reference[obj.name]=state
                    else:
                        coords,transform,hidden=reference[obj.name]
                        # Skinning includes the world transform and its inverse.
                        # Allow at most 0.0001 of one output pixel in roundoff.
                        if (len(coords)!=len(xyz) or transform!=state[1] or hidden!=live.hide_render
                                or any(abs(a-b)>1e-6 for a,b in zip(coords,xyz))):
                            raise ValueError(f'{obj.name} changes when turning to {angle}° frame {frame}')
    finally:
        rig.rotation_euler=original[0]
        scene.frame_set(original[1])
    print('PASS | One portrait | 8 root rotations, face geometry, blink and visibility')


if not bpy.app.background:
    raise RuntimeError('Run in background mode.')
check_head()
check_game_view()
for name in ('07 Boots', '09 Base'):
    bpy.data.collections[name].hide_viewport = False
# The current playback preview may be set to either clip. Check the full
# exported ranges independently, skipping the idle/blink columns in between.
inspect_cycle('Walk', range(2, 18), expected_stride=48, expected_ms=704, support_frames=9)
inspect_cycle('Run', range(25, 41), expected_stride=72, expected_ms=512, support_frames=6)
