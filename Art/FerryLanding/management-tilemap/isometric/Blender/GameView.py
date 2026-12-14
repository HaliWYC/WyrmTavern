"""Ferry portrait. Each atlas row is the same rig rotated about world Z."""

# Existing row order shared with FerryIsometricLook and the hall preview.
ANGLES=(-45,-135,135,45,0,-90,180,90)


def install_game_view(rig,face):
    """Start facing the camera. Only the blink, never yaw, hides the sclera."""
    rig.rotation_euler.z=0
    for obj in face.objects:
        if obj.name.split('.')[0]!='White':continue
        mask=obj.modifiers.new('Closed lid','MASK')
        mask.vertex_group='Blink'
        mask.invert_vertex_group=True
        for path in ('show_viewport','show_render'):
            driver=mask.driver_add(path).driver
            var=driver.variables.new()
            var.name='lid'
            var.type='SINGLE_PROP'
            var.targets[0].id=rig
            var.targets[0].data_path='pose.bones["Blink"].scale[1]'
            driver.expression='lid<.25'
