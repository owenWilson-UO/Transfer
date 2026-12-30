def portrait():
    def aim(obj,point):obj.rotation_euler=(Vector(point)-obj.location).to_track_quat('-Z','Y').to_euler()
    floor=material('StudioFloor',(.17,.215,.25),.07,.6)
    wall=material('Background',(.115,.142,.163),.11,.59)
    block(0,0,-.061,14,14,.12,floor,.002)
    block(0,1.98,2,14,.06,5,wall,.004)
    for j in [-2,-1,0,1,2]:
        block(j*.81,1.91,1.64,.804,.05,3.25,wall,.008)
    for loc,power,size,color in [((-2.5,-3.7,3.7),265,2.4,(1,.915,.86)),((2.3,-1,2.4),90,2,(.79,.91,1)),
                                ((-.3,1,3),230,1.7,(.83,.94,1))]:
        bpy.ops.object.light_add(type='AREA',location=loc)
        l=bpy.context.object
        l.data.energy,l.data.size,l.data.color=power,size,color
        aim(l,(0,0,1.1))
    bpy.ops.object.camera_add(location=(0,-5,1.26))
    scene.camera=c=bpy.context.object
    c.data.type='ORTHO'
    scene.world=bpy.data.worlds.new('Studio')
    scene.world.color=(.33,.38,.41)
    scene.render.engine='CYCLES'
    scene.cycles.samples=20
    scene.cycles.use_denoising=True
    scene.render.resolution_percentage=100
    scene.view_settings.view_transform='Standard'
    scene.view_settings.exposure=-.84
    other=robot.copy()
    bpy.context.collection.objects.link(other)
    robot.location.x=-.48
    robot.rotation_euler.z=radians(23)
    other.location.x=.48
    other.rotation_euler.z=radians(-146)
    aim(c,(0,0,.925))
    c.data.ortho_scale=2.09
    scene.render.resolution_x=1680
    scene.render.resolution_y=1660
    scene.render.filepath=str(root/'Logs'/'Calibration.png')
    bpy.ops.render.render(write_still=True)
    other.hide_render=True
    robot.location.x=0
    robot.rotation_euler.z=radians(-28)
    c.location=(0,-4,1.66)
    aim(c,(0,0,1.518))
    c.data.ortho_scale=1.05
    scene.render.resolution_x=1840
    scene.render.resolution_y=1370
    scene.render.filepath=str(root/'Logs'/'UnitClose.png')
    bpy.ops.render.render(write_still=True)
