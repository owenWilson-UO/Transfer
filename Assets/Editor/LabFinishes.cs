using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

public static partial class RelayBuilder
{
    static Material ceramic,window,cleanroom;
    static Mesh icicles;
    static Material Variant(Material template,string name)
    {
        var copy=Finish(name);
        if(!copy)
        {
            copy=new Material(template);
            AssetDatabase.CreateAsset(copy,"Assets/Lab/"+name+".mat");
        }
        copy.CopyPropertiesFromMaterial(template);
        EditorUtility.SetDirty(copy);
        return copy;
    }

    static Material Water(string scene,Material original)
    {
        bool cold=scene=="Level2";
        var liquid=Variant(original,cold?"Coolant":"Reservoir");
        liquid.SetColor("Color_7D9A58EC",cold?new(.036f,.225f,.29f,.98f):new(.018f,.137f,.103f,.98f));
        liquid.SetColor("Color_F01C36BF",cold?new(.31f,.55f,.63f,0):new(.105f,.298f,.228f,0));
        liquid.SetFloat("_WaveFrequency",1.92f);
        liquid.SetFloat("_WaveScale",.024f);
        liquid.SetFloat("_WaveSpeed",.58f);
        return liquid;
    }

    // Generate albedo and relief once. URP handles mip selection and normal decoding.
    static Texture2D Sheet(string name,bool normal,System.Func<float,float,Color> paint)
    {
        const int n=512;
        var tex=new Texture2D(n,n,TextureFormat.RGB24,false);
        var pixels=new Color32[n*n];
        for(int y=0;y<n;y++)
        for(int x=0;x<n;x++) pixels[y*n+x]=paint((x+.5f)/n,(y+.5f)/n);
        tex.SetPixels32(pixels);
        tex.Apply();
        var path="Assets/Lab/"+name+(normal?" relief":"")+".png";
        File.WriteAllBytes(path,tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
        var importer=(TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;
        importer.convertToNormalmap=normal;
        importer.heightmapScale=name=="Ceramic"?.049f:.15f;
        importer.anisoLevel=6;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static float Field(float u,float v,float f)
    {
        float x=u*f+15,y=v*f+4;
        return Lerp(Lerp(PerlinNoise(x,y),PerlinNoise(x-f,y),u),
                    Lerp(PerlinNoise(x,y-f),PerlinNoise(x-f,y-f),u),v);
    }
    static Color Paint(string type,float u,float v,bool relief)
    {
        float grain=Field(u,v,138);
        if(type=="Ceramic")
        {
            float x=Min(u,1-u),y=Min(v,1-v);
            float gap=Min(x,y);
            float dot=new Vector2(Repeat(u*32,1)-.5f,Repeat(v*32,1)-.5f).magnitude;
            float h=gap<.004f?.35f:gap<.008f?.83f:gap>.035f && dot<.15f?.79f:1;
            if(new Vector2(x-.018f,y-.018f).magnitude<.005f) h=.47f;
            return Color.white*(h-.038f*grain);
        }
        if(type=="Blade")
        {
            float x=Abs(2*u-1);
            float rib=Pow(Abs(Cos((v-x*.193f-x*x*.096f)*PI*21)),18);
            float vein=Exp(-x*55)+.23f*rib;
            if(relief) return Color.white*(.32f+.51f*vein+.11f*grain);
            float tint=.65f+.23f*v+.12f*grain-.18f*x+.13f*Field(u,v,9);
            return new Color(.77f,.88f,.65f)*tint+new Color(.38f,.38f,.21f)*vein;
        }
        float masses=Field(u,v,5);
        float ridges=Field(u,Repeat(v+.032f*Sin(PI*6*u),1),22);
        float seam=Pow(Clamp01(1-Abs(masses+.084f*ridges-.533f)*58),2);
        float fleck=grain>.69f?.11f:0;
        float ripple=Field(u,Repeat(v,1),47);
        if(relief) return Color.white*(.54f*masses+.18f*ridges+.19f*ripple-.16f*seam+.08f*grain);
        return Color.Lerp(new(.39f,.62f,.68f),Color.white,
            Clamp01(.53f*masses+.27f*ridges+.19f*ripple+.28f*seam+fleck+.07f*grain));
    }
    static void Detail(string type,Material[] set)
    {
        var tex=Sheet(type,false,(x,y)=>Paint(type,x,y,false));
        var relief=Sheet(type,true,(x,y)=>Paint(type,x,y,true));
        foreach(var mat in set)
        {
            mat.SetTexture("_BaseMap",tex);
            mat.SetTexture("_BumpMap",relief);
            mat.EnableKeyword("_NORMALMAP");
            if(type=="Blade") mat.SetFloat("_Cull",0);
            EditorUtility.SetDirty(mat);
        }
    }

    static void Glazing()
    {
        window=Surface("Safety glass","93D7DC",.05f,.93f);
        window.SetFloat("_Surface",1);
        window.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);
        window.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
        window.SetFloat("_ZWrite",0);
        window.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        window.SetOverrideTag("RenderType","Transparent");
        window.renderQueue=(int)RenderQueue.Transparent;
        window.SetShaderPassEnabled("ShadowCaster",false);
        window.SetColor("_BaseColor",new(.54f,.81f,.84f,.19f));
        ceramic=Surface("Glazed enamel","FFFEFA",.046f,.39f);
        Detail("Ceramic",new[]{ceramic});
        var source=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Barking_Dog/3D Free Modular Kit/_Meshes/Materials/Diffuse_01.mat");
        cleanroom=Variant(source,"Clean room");
        cleanroom.SetFloat("_Smoothness",.71f);
        cleanroom.SetColor("_BaseColor",new(1.31f,1.24f,1.17f,1));
    }

    // Slender laminated glass between posts. Only installed on the equipment
    // side of a gallery, leaving the full playable wall-run surface clear.
    static void Glaze(float x,float bottom,float z,float length,float height)
    {
        Part("Laminated pane",x,bottom+height/2,z,.03f,height,length,window);
        Part("Polished edge",x,bottom+height,z,.05f,.031f,length,satin);
        for(int side=-1;side<=1;side+=2)
        {
            Part("Stanchion",x,bottom+height/2,z+side*length/2,.057f,height,.046f,rail);
            Part("Socket",x,bottom+.095f,z+side*length*.42f,.09f,.19f,.17f,satin);
        }
    }
    static void Bay(float x,float y,float z,float side,Material edge)
    {
        // Wall is aligned to Z. Keep all recesses behind a slim face reveal.
        for(int j=0;j<3;j++)
        for(int k=0;k<2;k++)
            Part("Acoustic tile",x,y+.75f+j*1.5f,z-.75f+k*1.5f,.079f,1.5f,1.5f,ceramic);
        Part("Light well",x+side*.046f,y+3.14f,z,.053f,.33f,2.96f,rail);
        Part("Transom",x+side*.078f,y+3.18f,z,.039f,.092f,2.81f,lamp);
        Part("Drain strip",x+side*.04f,y+.27f,z,.094f,.35f,2.98f,rail);
        Part("Seal light",x+side*.09f,y+.37f,z,.032f,.04f,2.79f,edge);
    }
}
