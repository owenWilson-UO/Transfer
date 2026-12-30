using System.Collections.Generic;
using UnityEngine;
using Bus = TransferAudio.Bus;

// Scene-owned voices live with the contact pool. The control room and wake
// sequence have their own score and never construct this rig.
internal sealed class LabSoundscape
{
    readonly Transform ears;
    readonly AudioSource room,air,water,score,plant,carriage;
    readonly AudioLowPassFilter tone;
    readonly AudioClip bleed,index,rail,brake;
    readonly List<Transform> pumps=new(),cells=new(),vents=new();
    readonly List<PsylinkInteractableObject> shuttles=new();
    readonly System.Random random=new();
    PsylinkInteractableObject moving;
    float motion,nextProbe,nextPump,nextCell,nearPump,nearVent;
    readonly float entry;

    public LabSoundscape(Transform field,Transform listener,TransferAudio mix)
    {
        ears=listener;
        var scene=field.gameObject.scene;
        // Different entry points on the same musical grid. Leave the
        // opening sparse in induction and start Relay on the sequencer.
        entry=scene.name switch {
            "Level1"=>10, "Level2"=>30, "Level3"=>60, "Relay07"=>40, _=>0
        };
        AudioSource Voice(string name,Bus bus,bool spatial=false)
        {
            var source=new GameObject(name).AddComponent<AudioSource>();
            source.transform.SetParent(field,false);
            source.outputAudioMixerGroup=mix.Group(bus);
            source.playOnAwake=false;
            source.volume=0;
            source.priority=bus==Bus.Music?120:185;
            source.bypassReverbZones=!spatial;
            if(spatial)
            {
                source.spatialBlend=1;
                source.rolloffMode=AudioRolloffMode.Linear;
                source.dopplerLevel=0;
                source.spread=42;
                source.minDistance=3;
                source.maxDistance=17;
                source.reverbZoneMix=.24f;
            }
            else
            {
                source.clip=Clip(name);
                source.loop=true;
            }
            return source;
        }
        room=Voice("Facility",Bus.Ambience);
        air=Voice("Ventilation",Bus.Ambience);
        water=Voice("Circulation",Bus.Ambience);
        score=Voice("OpenCircuit",Bus.Music);
        tone=score.gameObject.AddComponent<AudioLowPassFilter>();
        plant=Voice("Lab equipment",Bus.EnvironmentalEffects,true);
        carriage=Voice("Shuttle mechanism",Bus.EnvironmentalEffects,true);
        bleed=Clip("PressureBleed");
        index=Clip("CellIndex");
        rail=Clip("Rail");
        brake=Clip("ShuttleBrake");

        // Cache the baked equipment once. Missing props simply leave the
        // room beds playing. Repeated grilles share one positional voice.
        var renderers=new List<MeshRenderer>();
        foreach(var root in scene.GetRootGameObjects())
        {
            root.GetComponentsInChildren(false,renderers);
            foreach(var r in renderers)
            {
                switch(r.name)
                {
                    case "Pump cabinet": case "Coolant": case "Nursery tray":
                        pumps.Add(r.transform); break;
                    case "Isolation chamber": case "Specimen tank": case "Test cell":
                    case "Shutter cassette": case "Lift coil":
                        cells.Add(r.transform); break;
                    case "Exhaust": case "Vent":
                        vents.Add(r.transform); break;
                }
            }
            shuttles.AddRange(root.GetComponentsInChildren<PsylinkInteractableObject>());
            foreach(var fan in root.GetComponentsInChildren<LabFan>()) vents.Add(fan.transform);
        }
        Resume();
    }

    static AudioClip Clip(string name)
    {
        var clip=Resources.Load<AudioClip>("ControlAudio/"+name);
        if(!clip) Debug.LogError("Missing lab sound "+name);
        return clip;
    }

    void Begin(AudioSource source)
    {
        if(!source.clip) return;
        source.time=source==score?entry:(float)random.NextDouble()*source.clip.length;
        source.volume=0;
        source.Play();
    }

    public void Resume()
    {
        Begin(room);
        Begin(air);
        Begin(water);
        Begin(score);
        nextCell=Time.time+6;
        nextPump=Time.time+3;
        nextProbe=motion=nearPump=nearVent=0;
    }

    public void Stop()
    {
        if(!room) return;
        room.Stop();
        air.Stop();
        water.Stop();
        score.Stop();
        plant.Stop();
        carriage.Stop();
        moving=null;
    }

    Transform Nearest(List<Transform> points,float radius)
    {
        Transform best=null;
        float limit=radius*radius;
        foreach(var p in points)
        {
            if(!p || !p.gameObject.activeInHierarchy) continue;
            float d=(p.position-ears.position).sqrMagnitude;
            if(d>=limit) continue;
            best=p;
            limit=d;
        }
        return best;
    }

    float Proximity(Transform point)=>point?
        Mathf.InverseLerp(14,3,Vector3.Distance(point.position,ears.position)):0;

    void PlayAt(AudioSource voice,Transform location,AudioClip clip,float volume)
    {
        voice.transform.position=location.position;
        voice.clip=clip;
        voice.pitch=.965f+.07f*(float)random.NextDouble();
        voice.volume=volume;
        voice.Play();
    }

    void Probe()
    {
        nextProbe=Time.time+.16f;
        var pump=Nearest(pumps,14);
        var vent=Nearest(vents,14);
        nearPump=Proximity(pump);
        nearVent=Proximity(vent);
        if(plant.isPlaying) return;
        if(pump && nearPump>.42f && Time.time>=nextPump)
        {
            PlayAt(plant,pump,bleed,.095f);
            nextPump=Time.time+random.Next(13,25);
            nextCell=Mathf.Max(nextCell,Time.time+2.5f);
        }
        else if(Time.time>=nextCell)
        {
            var cell=Nearest(cells,10);
            if(!cell) return;
            PlayAt(plant,cell,index,.14f);
            nextCell=Time.time+random.Next(8,17);
            nextPump=Mathf.Max(nextPump,Time.time+2.5f);
        }
    }

    void TrackShuttle()
    {
        if(moving)
        {
            carriage.transform.position=moving.transform.position;
            if(moving.isMoving && moving.isActiveAndEnabled) return;
            PlayAt(carriage,moving.transform,brake,.24f);
            moving=null;
        }
        foreach(var shuttle in shuttles)
        {
            if(!shuttle || !shuttle.isActiveAndEnabled || !shuttle.isMoving) continue;
            if((shuttle.transform.position-ears.position).sqrMagnitude>17*17) continue;
            moving=shuttle;
            PlayAt(carriage,shuttle.transform,rail,.13f);
            break;
        }
    }

    public void Mix(float size,float enclosure,Vector3 velocity)
    {
        if(!ears) return;
        bool paused=Time.timeScale==0;
        float dt=Time.captureFramerate>0 && !paused?Time.deltaTime:Time.unscaledDeltaTime;
        if(!paused)
        {
            if(Time.time>=nextProbe) Probe();
            TrackShuttle();
        }
        float speed=new Vector2(velocity.x,velocity.z).magnitude;
        float target=paused?0:Mathf.InverseLerp(2,10,speed);
        motion=Mathf.Lerp(motion,target,1-Mathf.Exp(-dt*(target>motion?1.1f:.46f)));
        float gain=paused?.36f:1;
        float blend=1-Mathf.Exp(-dt*1.85f);
        room.volume=Mathf.Lerp(room.volume,gain*(.078f+.064f*enclosure),blend);
        air.volume=Mathf.Lerp(air.volume,gain*(.05f+.052f*(1-size)+.06f*nearVent),blend);
        water.volume=Mathf.Lerp(water.volume,gain*(.044f+.12f*nearPump+.03f*size),blend);
        // Let the pulse brighten over sustained movement, never retrigger
        // the tune at a jump, landing or teleport.
        float cutoff=paused?1450:Mathf.Lerp(3200,12500,motion);
        tone.cutoffFrequency=Mathf.Lerp(tone.cutoffFrequency,cutoff,1-Mathf.Exp(-dt*5));
        score.volume=Mathf.Lerp(score.volume,gain*(.16f+.058f*motion),1-Mathf.Exp(-dt*.86f));
    }
}
