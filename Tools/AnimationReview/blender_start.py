import sys, pathlib, traceback, bpy
lab=pathlib.Path(__file__).resolve().parents[2]/"Logs"/"AnimationLab"
sys.path.insert(0,str(lab/'ahujasid'))
try:
    bpy.app.driver_namespace["transfer_scratch"]=str(lab)
    import addon
    addon._transfer_bridge=addon.BlenderMCPServer(host='127.0.0.1',port=19876)
    addon._transfer_bridge.start()
    (lab/'blender_status.txt').write_text(str((bpy.app.version,addon._transfer_bridge.running)))
except Exception:
    (lab/'blender_status.txt').write_text(traceback.format_exc())
