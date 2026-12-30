"""Rebuild Psylink's hand and launch events using Transfer's verified source cuts."""
import shutil
import produce

recipes = {
    # A spring pawl releases, followed by two staggered hinge stops.
    "PsyUnlock": dict(profile="key", peak=-8, rms=-23, layers=[
        ["Keys", 4.063, 4.23, .78, 0, -4],
        ["Blade", 8.55, 8.86, 1.6, .008, -10, "lowpass=f=5100"],
        ["Pressure", 3.99, 4.41, -2.3, 0, -9, "lowpass=f=3500"],
        ["Keys", .984, 1.114, 1.41, .108, -9],
        ["Keys", 1.991, 2.14, 1.31, .137, -11],
    ]),
    # Short air pulse and the bright transient as the disc clears the recess.
    "PsyLift": dict(profile="body", peak=-7, rms=-21, layers=[
        ["Shear", .152, .42, 1.56, 0, -9, "highpass=f=520"],
        ["Rift", .84, 1.28, 1.21, .004, -8, "lowpass=f=480"],
        ["Coil", 5.53, 5.99, -1.58, .013, -9, "highpass=f=650,aecho=0.8:0.78:52|88:.27|.18"],
        ["Blade", 3.29, 3.68, 1.33, .042, -10, "highpass=f=1300"],
    ]),
    "PsySeal": dict(profile="key", peak=-11, rms=-25, layers=[
        ["Blade", .431, .646, -1.79, 0, -11],
        ["Keys", 6.98, 7.18, .68, .05, -7, "lowpass=f=3800"],
        ["Piston", .025, .5, 1.96, .072, -7, "lowpass=f=960"],
        ["Keys", 4.98, 5.16, 1.24, .074, -8],
    ]),
    # Magnetic draw, with a pair of soft ratchet contacts as the disc opens.
    "PsyAlign": dict(profile="body", peak=-10, rms=-24, layers=[
        ["Pressure", 3.96, 4.46, -1.82, 0, -10, "lowpass=f=1900"],
        ["Blade", 3.31, 3.66, -.77, 0, -11, "bandpass=f=1510:w=1100"],
        ["Keys", 2.89, 3.03, 1.12, .064, -7],
        ["Keys", 6.044, 6.17, .79, .115, -9],
    ]),
    # The field contracts then vents. Leave space for contact around 250 ms.
    "PsyCast": dict(profile="body", peak=-6, rms=-21, layers=[
        ["Shear", .158, .422, -.91, 0, -9, "lowpass=f=6800"],
        ["Rift", .50, .98, 1.61, 0, -6, "lowpass=f=2200"],
        ["Coil", 7.31, 7.85, .83, .038, -9, "asetrate=39100,aresample=48000,lowpass=f=4500"],
        ["Blade", .4, .68, 1.18, .062, -14],
    ]),
    # Three jaws strike in sequence, followed by the weight of the platform.
    "PsySeat": dict(profile="body", peak=-6, rms=-21, layers=[
        ["Keys", 4.931, 5.16, .78, 0, -8],
        ["Blade", 5.875, 6.16, .6, .028, -7],
        ["Piston", .025, 1.35, 1.49, .062, -5, "lowpass=f=790"],
        ["Pressure", 2.68, 3.65, 1.07, .069, -13, "lowpass=f=1780"],
        ["Coil", 5.59, 6.28, .68, .084, -15, "aecho=.88:.76:74|119:.28|.17"],
    ]),
}

if __name__ == "__main__":
    produce.rights = produce.read("Licenses/sources.json")
    produce.profiles = produce.read("Profiles/master.json")
    target = produce.out.parent / "PsylinkAudio"
    target.mkdir(exist_ok=True)
    for name, recipe in recipes.items():
        print(name, produce.render(name, recipe))
        shutil.copyfile(produce.lab / "Candidates" / (name+".wav"), target / (name+".wav"))
