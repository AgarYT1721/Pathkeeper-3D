using UnityEngine;

/// <summary>Teaser-inspired URP surfaces and lightweight physical hazard visuals.</summary>
public sealed class TeaserHazardVisuals : MonoBehaviour
{
    static Material surface, metal, arcMaterial, mistMaterial, arrowMaterial;
    static Mesh spikeMesh;
    Renderer target; Material original; GameObject effects;
    LineRenderer[] arcs; Vector3[][] arcPoints; float nextArc, revealTime;
    TileProperty.TileType current;
    public void Apply(TileProperty.TileType type, int tier)
    {
        if (!target) { target=GetComponent<Renderer>(); if(target) original=target.sharedMaterial; }
        if (effects) { effects.SetActive(false); Destroy(effects); }
        arcs=null; current=type; revealTime=Time.time;
        if(!target) return;
        TileBlock block=GetComponent<TileBlock>();
        bool wall = block && block.isImmutable;
        if(!surface) {var shader=Resources.Load<Shader>("TeaserTileSurface"); if(!shader) return;surface=new Material(shader);}
        target.sharedMaterial=surface;
        Transform arrow=transform.Find("Arrow");if(!arrow) arrow=transform.Find("Triangle");
        if(arrow){var marker=arrow.GetComponent<Renderer>();if(marker){
            if(!arrowMaterial){arrowMaterial=new Material(Shader.Find("Universal Render Pipeline/Unlit"));arrowMaterial.SetColor("_BaseColor",new Color(.7f,.75f,.8f));}
            marker.sharedMaterial=arrowMaterial;
        }}
        var props=new MaterialPropertyBlock();target.GetPropertyBlock(props);
        props.SetFloat("_Mode",wall ? 0 : (int)type);props.SetFloat("_Wall",wall ? 1 : 0);props.SetFloat("_Seed",Mathf.Abs(transform.position.x*13.7f+transform.position.z*9.3f)%100);
        props.SetFloat("_Glow",1.1f+tier*.2f);props.SetColor("_HazardColor",Glow(type));target.SetPropertyBlock(props);
        if(wall || type==TileProperty.TileType.Normal) return;
        effects=new GameObject("Teaser hazard effects");effects.transform.SetParent(transform,false);
        if(type==TileProperty.TileType.Spike) BuildSpikes();
        if(type==TileProperty.TileType.Static) BuildArcs();
        if(type==TileProperty.TileType.Poison || type==TileProperty.TileType.Curse) BuildMist(Glow(type));
    }
    static Color Glow(TileProperty.TileType t)
    {
        switch(t){case TileProperty.TileType.Burn:return new Color(1,.28f,.035f);
        case TileProperty.TileType.Freeze:return new Color(.28f,.75f,1);
        case TileProperty.TileType.Poison:return new Color(.28f,.85f,.06f);
        case TileProperty.TileType.Static:return new Color(.48f,.72f,1);
        case TileProperty.TileType.Curse:return new Color(.55f,.12f,.85f);
        case TileProperty.TileType.Bleed:return new Color(.8f,.05f,.07f);
        default:return new Color(.3f,.85f,.55f);}
    }
    static Material LitMetal()
    {
        if(!metal){metal=new Material(Shader.Find("Universal Render Pipeline/Lit"));metal.SetColor("_BaseColor",new Color(.43f,.5f,.58f));metal.SetFloat("_Metallic",.85f);metal.SetFloat("_Smoothness",.65f);}return metal;
    }
    void BuildSpikes()
    {
        var plate=GameObject.CreatePrimitive(PrimitiveType.Cube);plate.name="Machined steel base plate";plate.transform.SetParent(effects.transform,false);
        plate.transform.localPosition=new Vector3(0,.52f,0);plate.transform.localScale=new Vector3(.86f,.045f,.86f);
        var collider=plate.GetComponent<Collider>();collider.enabled=false;Destroy(collider);plate.GetComponent<Renderer>().sharedMaterial=LitMetal();
        if(!spikeMesh){spikeMesh=new Mesh();var vertices=new Vector3[25];var triangles=new int[24];
            for(int j=0;j<8;j++){float a=j*Mathf.PI/4,b=(j+1)*Mathf.PI/4;vertices[j*3]=new Vector3(Mathf.Cos(a)*.06f,0,Mathf.Sin(a)*.06f);vertices[j*3+1]=Vector3.up*.9f;vertices[j*3+2]=new Vector3(Mathf.Cos(b)*.06f,0,Mathf.Sin(b)*.06f);triangles[j*3]=j*3;triangles[j*3+1]=j*3+1;triangles[j*3+2]=j*3+2;}spikeMesh.vertices=vertices;spikeMesh.triangles=triangles;spikeMesh.RecalculateNormals();}
        for(int x=-1;x<=1;x++)for(int z=-1;z<=1;z++){var spike=new GameObject("Rising steel spike");spike.transform.SetParent(effects.transform,false);spike.transform.localPosition=new Vector3(x*.26f,.55f,z*.26f);spike.AddComponent<MeshFilter>().sharedMesh=spikeMesh;spike.AddComponent<MeshRenderer>().sharedMaterial=LitMetal();}
    }
    void BuildArcs()
    {
        if(!arcMaterial){arcMaterial=new Material(Shader.Find("Universal Render Pipeline/Unlit"));arcMaterial.SetColor("_BaseColor",new Color(2,3,5));}
        arcs=new LineRenderer[3];arcPoints=new Vector3[3][];
        for(int i=0;i<3;i++){var go=new GameObject("Branching electric arc");go.transform.SetParent(effects.transform,false);var line=go.AddComponent<LineRenderer>();line.useWorldSpace=false;line.positionCount=9;line.widthMultiplier=.007f;line.sharedMaterial=arcMaterial;arcs[i]=line;arcPoints[i]=new Vector3[9];}
    }
    void BuildMist(Color tint)
    {
        if(!mistMaterial){var texture=new Texture2D(64,64,TextureFormat.RGBA32,false);var pixels=new Color[4096];
            for(int y=0;y<64;y++)for(int x=0;x<64;x++){float r=new Vector2((x-31.5f)/31.5f,(y-31.5f)/31.5f).magnitude;float alpha=Mathf.Pow(Mathf.Clamp01(1-r),2)*Mathf.Lerp(.5f,1,Mathf.PerlinNoise(x*.09f,y*.09f));pixels[y*64+x]=new Color(1,1,1,alpha);}texture.SetPixels(pixels);texture.Apply();
            mistMaterial=new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));mistMaterial.SetTexture("_BaseMap",texture);mistMaterial.SetFloat("_Surface",1);mistMaterial.SetFloat("_Blend",0);mistMaterial.SetFloat("_SrcBlend",5);mistMaterial.SetFloat("_DstBlend",10);mistMaterial.SetFloat("_ZWrite",0);mistMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");mistMaterial.renderQueue=3000;}
        var go=new GameObject("Slow poison mist");go.transform.SetParent(effects.transform,false);go.transform.localPosition=new Vector3(0,.54f,0);
        var ps=go.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);var main=ps.main;main.startLifetime=2.8f;main.startSpeed=.12f;main.startSize=.5f;main.startColor=new Color(tint.r,tint.g,tint.b,.22f);main.maxParticles=24;main.simulationSpace=ParticleSystemSimulationSpace.Local;var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(.7f,.02f,.7f);var emission=ps.emission;emission.rateOverTime=6;
        var fade=ps.colorOverLifetime;fade.enabled=true;var gradient=new Gradient();gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(1,.2f),new GradientAlphaKey(0,1)});fade.color=gradient;
        ps.GetComponent<ParticleSystemRenderer>().sharedMaterial=mistMaterial;ps.Play();
    }
    void Update()
    {
        if(current==TileProperty.TileType.Spike && effects){float t=Mathf.Clamp01((Time.time-revealTime)/.65f);float rise=t*t*(3-2*t);foreach(Transform child in effects.transform)if(child.name=="Rising steel spike")child.localScale=new Vector3(1,Mathf.Max(.001f,rise),1);}
        if(arcs==null || Time.time<nextArc)return;nextArc=Time.time+.09f;
        for(int i=0;i<arcs.Length;i++){var points=arcPoints[i];for(int j=0;j<points.Length;j++)points[j]=new Vector3(-.4f+j*.1f,.535f,Mathf.Sin(j*.7f+i)*.18f+Random.Range(-.08f,.08f));arcs[i].SetPositions(points);arcs[i].enabled=Random.value>.2f;}
    }
}
