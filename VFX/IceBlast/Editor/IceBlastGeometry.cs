using System;
using System.Collections.Generic;
using UnityEngine;

// Coordinates of each piece are relative to its foot. UV0 carries the anchor and animation group.
internal sealed class IceBlastGeometry
{
    internal readonly List<Vector3> vertices = new List<Vector3>();
    internal readonly List<Color32> colors = new List<Color32>();
    internal readonly List<Vector4> pieces = new List<Vector4>();
    internal readonly List<int> indices = new List<int>();
    readonly List<Vector2> spineOffsets = new List<Vector2>();
    readonly System.Random random = new System.Random(617);
    Vector4 piece;
    static readonly Color32 White = new Color32(242, 254, 255, 255);
    static readonly Color32 Clear = new Color32(168, 224, 244, 0);

    float Range(float lo, float hi) => lo + (float)random.NextDouble() * (hi - lo);
    static Vector3 Polar(float angle, float radius, float y = 0) =>
        new Vector3((float)Math.Cos(angle) * radius, y, (float)Math.Sin(angle) * radius);

    int Vertex(Vector3 p, Color32 color, Vector3 spine = default)
    {
        vertices.Add(p);
        colors.Add(color);
        pieces.Add(piece);
        spineOffsets.Add(new Vector2(spine.x, spine.z));
        return vertices.Count - 1;
    }

    void Tri(int a, int b, int c)
    {
        indices.Add(a);
        indices.Add(b);
        indices.Add(c);
    }

    internal void BuildSolids()
    {
        BuildCore();
        // Angle, anchor distance, tip reach, height, half-width and half-thickness.
        // Metres at radius 2, with reach measured from the impact to the tip's projection.
        Blade(103, .22f, .21f, 1.83f, .32f, .24f);
        Blade(224, .24f, .53f, 1.49f, .34f, .23f);
        Blade( 39, .47f, .81f, 1.38f, .39f, .25f);
        Blade(152, .58f, 1.20f, 1.12f, .36f, .21f);
        Blade(273, .45f, .96f, 1.22f, .32f, .23f);
        Blade(  7, .74f, 1.58f, .94f, .36f, .22f);
        Blade(201, .76f, 1.47f, .79f, .43f, .24f);
        Blade( 76, .61f, 1.39f, .91f, .34f, .19f);
        Blade(328, .91f, 1.98f, .32f, .42f, .17f);
        Blade(126, .92f, 1.73f, .42f, .33f, .18f);
        Blade(245, .82f, 1.54f, .36f, .37f, .16f);
        for (int i = 0; i < 24; i++)
        {
            Vector3 landing = Polar(i*2.39996f + Range(-.2f,.2f), Range(.42f,1.06f));
            piece = new Vector4(landing.x,landing.z,1,i);
            Spike(Range(.065f,.16f), Range(.023f,.045f), Range(0,6.28f), 4);
        }
    }

    void BuildCore()
    {
        piece = new Vector4(0,0,-1,0);
        const int sides = 9;
        var bottom = new Vector3[sides];
        var rim = new Vector3[sides];
        var crown = new Vector3[sides];
        Vector3 summit = new Vector3(-.14f,.55f,.09f);
        for (int i = 0; i < sides; i++)
        {
            float angle = i*2*Mathf.PI/sides + Range(-.1f,.1f);
            bottom[i] = Polar(angle, Range(.76f,.91f), -.018f);
            rim[i] = Polar(angle+.07f, Range(.71f,.87f), Range(.19f,.32f));
            crown[i] = Polar(angle-.09f, Range(.34f,.48f), Range(.37f,.52f)) + Vector3.right*.06f;
        }
        for (int i = 0; i < sides; i++)
        {
            int j = (i+1)%sides;
            Face(Vector3.down*.018f,bottom[i],bottom[j]);
            Face(bottom[i],rim[i],bottom[j]);
            Face(bottom[j],rim[i],rim[j]);
            Face(rim[i],crown[i],rim[j]);
            Face(rim[j],crown[i],crown[j]);
            Face(crown[i],summit,crown[j]);
        }
    }

    void Face(Vector3 a, Vector3 b, Vector3 c)
    {
        var normal = Vector3.Cross(b-a,c-a).normalized;
        float light = Mathf.Clamp01(.42f + Vector3.Dot(normal,new Vector3(-.38f,.76f,-.52f))*.55f);
        Color32 shade = Color32.Lerp(new Color32(13,56,105,255), new Color32(129,209,232,255),light);
        Tri(Vertex(a,shade),Vertex(b,shade),Vertex(c,shade));
    }

    void Blade(float degrees, float anchorFraction, float reach, float height, float width, float thickness)
    {
        float angle = degrees * Mathf.Deg2Rad;
        Vector3 radial = Polar(angle,1);
        Vector3 side = Polar(angle+Mathf.PI*.5f,1);
        Vector3 anchor = Polar(angle+Range(-.39f,.39f),anchorFraction);
        piece = new Vector4(anchor.x,anchor.z,0,Range(0,1));

        // Subtract the default foot displacement to place the tip at the authored reach.
        Vector3 tip = radial*reach - anchor*.28f + Vector3.up*height;
        Vector3 depth = Vector3.Cross(side,tip.normalized).normalized;
        Vector3 shoulder = tip*.57f + side*Range(-.08f,.08f);
        Vector3 bevel = tip*.80f - side*width*.15f;
        var bases = new Vector3[6];
        var shoulders = new Vector3[6];
        var bevels = new Vector3[6];
        float twist = Range(-.42f,.42f);
        for (int i = 0; i < 6; i++)
        {
            float phi = twist + i*Mathf.PI/3 + Range(-.15f,.15f);
            float w = Mathf.Cos(phi)*width*Range(.82f,1.14f);
            float d = Mathf.Sin(phi)*thickness*Range(.85f,1.12f);
            bases[i] = side*w*1.19f + radial*d*1.13f + Vector3.up*.055f;
            shoulders[i] = shoulder + side*w + depth*d;
            bevels[i] = bevel + side*w*.59f + depth*d*.67f + tip*Range(-.045f,.045f);
        }
        for (int i = 0; i < 6; i++)
        {
            int j = (i+1)%6;
            Vector3 normal = Vector3.Cross(shoulders[i]-bases[i],bases[j]-bases[i]).normalized;
            float light = Mathf.Clamp01(.5f+.52f*Vector3.Dot(normal,new Vector3(-.46f,.7f,-.54f)));
            Color32 body = Color32.Lerp(new Color32(38,112,170,255),new Color32(173,231,247,255),light);
            Color32 bevelColor = Color32.Lerp(body,White, .14f+.36f*light);
            Color32 edge = i==1 || i==4 ? White : bevelColor;
            Color32 foot = new Color32(25,82,133,255);
            int l=Vertex(bases[i],foot), r=Vertex(bases[j],foot);
            int u=Vertex(shoulders[i],body,shoulder), v=Vertex(shoulders[j],body,shoulder);
            int e=Vertex(bevels[i],edge,bevel), f=Vertex(bevels[j],bevelColor,bevel);
            int peak=Vertex(tip,White,tip);
            Tri(l,u,r); Tri(r,u,v); Tri(u,e,v); Tri(v,e,f); Tri(e,peak,f);
        }
    }

    void Spike(float h, float width, float yaw, int sides)
    {
        Vector3 lean = Polar(yaw, Range(.16f,.51f)*h);
        Vector3 tip = lean + Vector3.up*h;
        for (int i=0; i<sides; i++)
        {
            float angle = yaw+i*6.2831853f/sides;
            Vector3 a = Polar(angle,width);
            Vector3 b = Polar(angle+6.2831853f/sides,width);
            Vector3 shoulder = a*.77f + lean*.61f + Vector3.up*(h*.63f);
            Vector3 next = b*.77f + lean*.61f + Vector3.up*(h*.63f);
            byte shade = (byte)Range(88,207);
            Color32 body = new Color32(shade,(byte)(177+shade/4),249,255);
            Color32 foot = new Color32(17,(byte)(54+shade/5),129,255);
            int l=Vertex(a,foot), r=Vertex(b,foot), u=Vertex(shoulder,body), v=Vertex(next,body);
            int peak=Vertex(tip,White);
            // Narrow bevel strip against the darker side, visible without post effects.
            colors[u]=White;
            int inset=Vertex(shoulder+(next-shoulder)*.085f,body);
            Tri(l,u,inset); Tri(l,inset,r); Tri(r,inset,v);
            Tri(u,peak,inset); Tri(inset,peak,v);
        }
    }

    internal void BuildFrost()
    {
        piece = new Vector4(0,0,2,0);
        for (int i=0; i<=72; i++)
        {
            float a=i*6.2831853f/72;
            float r=1+.006f*(float)Math.Sin(a*13);
            int p=Vertex(Polar(a,r-.058f,.015f),Clear);
            Vertex(Polar(a,r-.009f,.016f),new Color32(165,240,255,199));
            Vertex(Polar(a,r,.016f),White);
            Vertex(Polar(a,r+.004f,.015f),Clear);
            if(i>0) for(int j=0;j<3;j++) { Tri(p+j-4,p+j,p+j-3); Tri(p+j-3,p+j,p+j+1); }
        }
        piece = new Vector4(0,0,3,0);
        for(int i=0;i<8;i++)
        {
            float a=i*.785f+Range(-.25f,.25f);
            Vector3 point=Polar(a,Range(.06f,.26f),.012f);
            for(int j=0;j<4;j++)
            {
                Vector3 end=point+Polar(a+Range(-.45f,.45f),Range(.095f,.155f));
                Ribbon(point,end,.008f-j*.0013f);
                if(j==2) Ribbon(point,point+Polar(a+.77f,.13f),.004f);
                point=end;
            }
        }
        piece = new Vector4(0,0,4,0);
        int center=Vertex(new Vector3(0,.038f,0),White);
        for(int i=0;i<=16;i++)
        {
            int p=Vertex(Polar(i*.3926991f,i%2==0 ? (i%4==0?.21f:.125f) : .032f,.027f),Clear);
            if(i>0) Tri(center,p-1,p);
        }
        for(int i=0;i<7;i++)
        {
            float a=i*2.39996f;
            Vector3 anchor=Polar(a,Range(.25f,.79f));
            piece=new Vector4(anchor.x,anchor.z,5,Range(0,1));
            int hub=Vertex(Vector3.up*.075f,new Color32(216,244,255,67));
            for(int j=0;j<=16;j++)
            {
                float b=j*.3926991f;
                float scallop=1+.15f*(float)Math.Sin(3*b+i);
                Vector3 rim=Polar(a,(float)Math.Cos(b)*.32f*scallop)
                    +Polar(a+1.5708f,(float)Math.Sin(b)*.16f*scallop);
                int p=Vertex(rim,Clear);
                if(j>0) Tri(hub,p-1,p);
            }
        }
    }

    void Ribbon(Vector3 start, Vector3 end, float width)
    {
        Vector3 d=end-start;
        Vector3 side=new Vector3(-d.z,0,d.x).normalized*width;
        var blue=new Color32(132,218,252,168);
        int a=Vertex(start-side,blue), b=Vertex(start+side,White);
        int c=Vertex(end-side*.5f,blue), e=Vertex(end+side*.5f,White);
        Tri(a,b,c); Tri(c,b,e);
    }

    internal void WriteTo(Mesh mesh)
    {
        mesh.Clear(false);
        mesh.SetVertices(vertices);
        mesh.SetColors(colors);
        mesh.SetUVs(0,pieces);
        if (pieces[0].z < 0) mesh.SetUVs(1,spineOffsets);
        mesh.SetTriangles(indices,0);
        mesh.UploadMeshData(false);
    }
}
