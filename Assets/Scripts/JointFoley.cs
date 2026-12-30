using UnityEngine;
using UnityEngine.Audio;

// Sample the solved pose in the same coordinate systems used to animate it.
// Travel, camera turns and teleports alone should never wind a motor.
internal sealed class JointFoley
{
    sealed class Drive
    {
        public Transform joint,basis;
        public AudioSource voice;
        Vector3 previous;
        Quaternion rotation;
        bool initialized;
        public float load;

        public void Stop()
        {
            initialized=false;
            load=0;
            if(!voice) return;
            voice.volume=0;
            if(voice.isPlaying) voice.Stop();
        }

        public void Sample(float dt,bool hand)
        {
            if(!joint || !basis || !joint.gameObject.activeInHierarchy || dt<=0 || dt>.12f)
            {
                Stop();
                return;
            }
            Vector3 point=basis.InverseTransformPoint(joint.position);
            Quaternion angle=Quaternion.Inverse(basis.rotation)*joint.rotation;
            Vector3 delta=point-previous;
            float turn=Quaternion.Angle(rotation,angle);
            previous=point;
            rotation=angle;
            if(!initialized || delta.sqrMagnitude>.36f || (hand && turn>110))
            {
                Stop();
                initialized=true;
                return;
            }

            // A wrist can roll in place. Weight both angular and linear
            // travel, ignoring idle finger motion and tiny tracking errors.
            var speed=delta/dt;
            float target;
            if(hand)
            {
                float twist=Mathf.InverseLerp(26,185,turn/dt);
                float reach=Mathf.InverseLerp(.14f,1.15f,speed.magnitude);
                target=.55f*twist+.45f*reach;
            }
            else
            {
                // A planted sole travels backwards in body space. Only
                // power the knee on lift and forward recovery.
                float swing=Mathf.Max(speed.z,speed.y);
                target=Mathf.InverseLerp(.85f,5f,swing);
            }
            float rate=target>load?48:36;
            load=Mathf.Lerp(load,target,1-Mathf.Exp(-rate*dt));
        }
    }

    const int Takes=4;
    readonly Drive[] drives=new Drive[4];
    readonly AudioClip[,] clips=new AudioClip[2,Takes];
    readonly int[] previous={-1,-1};
    readonly System.Random random;

    public JointFoley(Transform root,Transform view,AudioMixerGroup movement,System.Random random)
    {
        this.random=random;
        // The legacy full-body skin also has hands. Only the camera rig
        // contains the wrists driven by FirstPersonMotion.
        var arms=(view.parent?view.parent:view).GetComponentsInChildren<Transform>(true);
        var body=root.GetComponentsInChildren<Transform>(true);
        for(int i=0;i<4;i++)
        {
            bool hand=i<2;
            string side=i%2==0?"Left":"Right";
            var joint=hand?System.Array.Find(arms,t=>t.name.EndsWith(":"+side+"Hand")):
                System.Array.Find(body,t=>t.name==side+" boot" && t.parent && t.parent.name=="Unit 07 joints");
            if(!joint) continue;
            var voice=new GameObject(side+(hand?" arm drive":" leg drive")).AddComponent<AudioSource>();
            voice.transform.SetParent(joint,false);
            voice.playOnAwake=false;
            voice.loop=true;
            voice.volume=0;
            voice.spatialBlend=hand?.43f:.76f;
            voice.spread=52;
            voice.minDistance=1.95f;
            voice.maxDistance=9;
            voice.dopplerLevel=0;
            // The drives sit under the suit. Let floor contact carry the room.
            voice.reverbZoneMix=hand?.07f:.12f;
            voice.priority=170;
            voice.outputAudioMixerGroup=movement;
            drives[i]=new Drive{joint=joint,basis=hand?view:joint.parent,voice=voice};
        }
        for(int family=0;family<2;family++)
        for(int i=0;i<Takes;i++)
        {
            string path="ControlAudio/"+(family==0?"ArmDrive":"LegDrive")+i;
            clips[family,i]=Resources.Load<AudioClip>(path);
            if(!clips[family,i]) Debug.LogError("Missing actuator "+path);
        }
    }

    public void Follow(float dt)
    {
        // Play continuous drive material only while the corresponding
        // joint is moving. Each hand can brake or reverse independently.
        for(int i=0;i<drives.Length;i++)
        {
            var d=drives[i];
            if(d==null || !d.voice) continue;
            bool hand=i<2;
            d.Sample(dt,hand);
            var source=d.voice;
            if(d.load<.05f)
            {
                if(source.isPlaying) source.Stop();
                source.volume=0;
                continue;
            }
            // Let the sound recede at the ends of a swing even when the
            // wrist keeps moving a little as it rounds the corner.
            float weight=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.05f,.52f,d.load));
            source.volume=(hand?.047f:.023f)*d.load*weight;
            source.pitch=Mathf.Lerp(.88f,1.06f,d.load);
            if(source.isPlaying || d.load<.085f) continue;

            int family=i/2;
            int last=previous[family];
            int take=random.Next(last<0?Takes:Takes-1);
            if(last>=0 && take>=last) take++;
            previous[family]=take;
            source.clip=clips[family,take];
            if(source.clip) source.Play();
        }
    }

    public void Stop()
    {
        foreach(var d in drives) d?.Stop();
    }

    public void Dispose()
    {
        foreach(var d in drives)
            if(d!=null && d.voice) Object.Destroy(d.voice.gameObject);
    }
}
