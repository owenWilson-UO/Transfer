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
        public Vector3 previous,velocity;
        public Quaternion rotation;
        public bool initialized,loaded;
        public float ready;

        public float Sample(float dt,bool hand)
        {
            if(!joint || !basis || !joint.gameObject.activeInHierarchy || dt>.12f)
            {
                initialized=false;
                return 0;
            }
            Vector3 point=basis.InverseTransformPoint(joint.position);
            Quaternion angle=Quaternion.Inverse(basis.rotation)*joint.rotation;
            Vector3 delta=point-previous;
            float turn=Quaternion.Angle(rotation,angle);
            previous=point;
            rotation=angle;
            if(!initialized || delta.sqrMagnitude>.36f || turn>110)
            {
                initialized=true;
                loaded=false;
                velocity=Vector3.zero;
                return 0;
            }
            var speed=delta/dt;
            bool reverse=Vector3.Dot(velocity,speed)<0;
            velocity=Vector3.Lerp(velocity,speed,1-Mathf.Exp(-dt*34));
            // Include wrist rotation when the hand flips in place.
            float effort=velocity.magnitude+(hand?.0011f*turn/dt:0);
            float threshold=hand?.34f:1.15f;
            if(reverse || effort<threshold*.57f) loaded=false;
            if(loaded || effort<threshold || Time.time<ready) return 0;
            loaded=true;
            ready=Time.time+(hand?.21f:.26f);
            return effort;
        }
    }

    const int Takes=4;
    readonly Drive[] drives=new Drive[4];
    readonly AudioClip[,] clips=new AudioClip[2,Takes];
    readonly int[] previous={-1,-1};
    readonly float[] ready=new float[2];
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
            voice.spatialBlend=hand?.43f:.76f;
            voice.spread=52;
            voice.minDistance=1.95f;
            voice.maxDistance=9;
            voice.dopplerLevel=0;
            voice.reverbZoneMix=hand?.26f:.45f;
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
        // Opposing limbs usually accelerate together. Only voice the stronger
        // onset of the pair, with a slight bias toward the advancing limb.
        for(int family=0;family<2;family++)
        {
            bool hand=family==0;
            float best=0;
            Drive pick=null;
            for(int i=family*2;i<family*2+2;i++)
            {
                var d=drives[i];
                if(d==null) continue;
                float effort=d.Sample(dt,hand);
                if(d.velocity.z>0) effort*=1.12f;
                if(effort>best){best=effort;pick=d;}
            }
            if(pick==null || Time.time<ready[family] || pick.voice.isPlaying) continue;
            ready[family]=Time.time+(hand?.18f:.22f);
            int last=previous[family];
            int take=random.Next(last<0?Takes:Takes-1);
            if(last>=0 && take>=last) take++;
            previous[family]=take;
            var source=pick.voice;
            source.clip=clips[family,take];
            float load=hand?Mathf.InverseLerp(.32f,1.8f,best):Mathf.InverseLerp(1,4,best);
            source.pitch=.92f+.19f*load+(pick.velocity.z>0?.04f:-.04f);
            source.volume=hand?.16f+.19f*load:.16f+.18f*load;
            if(source.clip) source.Play();
        }
    }

    public void Stop()
    {
        foreach(var d in drives)
            if(d!=null && d.voice){d.initialized=false;d.voice.Stop();}
    }

    public void Dispose()
    {
        foreach(var d in drives)
            if(d!=null && d.voice) Object.Destroy(d.voice.gameObject);
    }
}
