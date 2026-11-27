using System;
using System.Collections.Generic;
using UnityEngine;

internal sealed class ElectricChannelMesh
{
    readonly System.Random rng = new System.Random(91243);
    readonly List<Vector3> vertices = new List<Vector3>();
    readonly List<Vector3> tangents = new List<Vector3>();
    readonly List<Vector2> strips = new List<Vector2>();
    readonly List<Vector2> channels = new List<Vector2>();
    readonly List<int> sky = new List<int>();
    readonly List<int> contact = new List<int>();
    float Range(float a,float b) => Mathf.Lerp(a,b,(float)rng.NextDouble());
    static Vector3 Flat(float angle,float r) => new Vector3(Mathf.Cos(angle)*r,0,Mathf.Sin(angle)*r);

    internal void Bake(Mesh mesh)
    {
        var sources = new[] { new Vector3(-.09f,1,.07f), new Vector3(-.94f,.89f,-.34f),
            new Vector3(.78f,.94f,.61f), new Vector3(.26f,.82f,-1.06f) };
        for(int id=0;id<sources.Length;id++) Bolt(sources[id],id);
        for(int i=0;i<7;i++) SurfaceArc(i);
        Flash();
        mesh.Clear(false);
        mesh.SetVertices(vertices);
        mesh.SetNormals(tangents);
        mesh.SetUVs(0,strips);
        mesh.SetUVs(1,channels);
        mesh.subMeshCount=2;
        mesh.SetTriangles(sky,0);
        mesh.SetTriangles(contact,1);
        mesh.UploadMeshData(false);
    }

    void Bolt(Vector3 source,int id)
    {
        var path=new List<Vector3> {source};
        Vector3 previous=source;
        // Major corners remain fixed. Minor corners interpolate between them at uneven intervals.
        for(int section=1;section<=6;section++)
        {
            float f=section==6?1:(section+Range(-.28f,.28f))/6;
            Vector3 corner=source*(1-f)+Flat(Range(0,6.28f),Range(.09f,.22f)*Mathf.Sin(Mathf.PI*f));
            if(section==6) corner=Vector3.zero;
            int divisions=rng.Next(2,5);
            for(int n=1;n<divisions;n++)
            {
                float u=(n+Range(-.26f,.26f))/divisions;
                var p=Vector3.Lerp(previous,corner,u);
                p+=Flat(Range(0,6.28f),Range(.028f,.09f)*Mathf.Sin(Mathf.PI*p.y/source.y));
                path.Add(p);
            }
            path.Add(corner);
            previous=corner;
        }
        // Reserve the last centimetres for the taper so the trunk stays legible down to contact.
        path.Insert(path.Count-1,path[path.Count-2]*.035f);
        float width=id==0?1: .53f-.04f*id;
        Ribbon(path,sky,id,width,0,1,false);
        var distance=Distances(path);
        for(int n=0;n<(id==0?3:2);n++)
        {
            int at=Mathf.Clamp(Mathf.RoundToInt((.20f+.25f*n+Range(-.05f,.05f))*(path.Count-1)),1,path.Count-2);
            Vector3 origin=path[at];
            float angle=Range(0,6.28f);
            var fork=new List<Vector3> {origin};
            int count=rng.Next(4,7);
            for(int j=1;j<=count;j++)
            {
                float u=(float)j/count;
                fork.Add(origin+Flat(angle,.34f*u)+Flat(angle+1.57f,Range(-.07f,.07f)*u)
                    +Vector3.down*(.12f*u));
            }
            float start=distance[at]/distance[distance.Length-1];
            Ribbon(fork,sky,id,width*.43f,start,Mathf.Min(.96f,start+.16f),true);
        }
    }

    void SurfaceArc(int index)
    {
        float angle=index*2.39996f+Range(-.19f,.19f);
        float length=index==0?1:Range(.37f,.96f);
        var points=new List<Vector3> {Vector3.zero};
        for(int j=1;j<=10;j++)
        {
            float u=(j+Range(-.24f,.24f))/10;
            if(j==10) u=1;
            Vector3 p=Flat(angle,length*u)+Flat(angle+1.57f,Range(-.11f,.11f)*length*Mathf.Sin(Mathf.PI*u));
            p.y=.012f+.014f*Mathf.Abs(Mathf.Sin(j*1.7f));
            points.Add(p);
        }
        Ribbon(points,contact,4,Range(.35f,.48f),0,length,true);
    }

    static float[] Distances(List<Vector3> path)
    {
        var lengths=new float[path.Count];
        for(int i=1;i<path.Count;i++)
            lengths[i]=lengths[i-1]+Vector3.Distance(path[i-1],path[i]);
        return lengths;
    }

    void Ribbon(List<Vector3> path,List<int> tris,int id,float width,float start,float end,bool taper)
    {
        var lengths=Distances(path);
        int first=vertices.Count;
        for(int i=0;i<path.Count;i++)
        {
            float u=lengths[i]/lengths[lengths.Length-1];
            Vector3 tangent=(path[Mathf.Min(i+1,path.Count-1)]-path[Mathf.Max(0,i-1)]).normalized;
            float fraction=Mathf.Lerp(start,end,u);
            for(int side=-1;side<=1;side+=2)
                Add(path[i],tangent,new Vector2(side,fraction),new Vector2(width*(taper?1-.98f*u:1),id));
            if(i==0) continue;
            int v=first+2*i;
            tris.Add(v-2); tris.Add(v); tris.Add(v-1);
            tris.Add(v-1); tris.Add(v); tris.Add(v+1);
        }
    }

    void Flash()
    {
        int first=vertices.Count;
        Add(Vector3.up*.047f,Vector3.up,Vector2.zero,new Vector2(1,5));
        for(int i=0;i<=24;i++)
        {
            Add(Flat(i*Mathf.PI/12,.125f)+Vector3.up*.007f,Vector3.up,Vector2.right,new Vector2(1,5));
            if(i==0) continue;
            contact.Add(first); contact.Add(first+i); contact.Add(first+i+1);
        }
    }

    void Add(Vector3 point,Vector3 tangent,Vector2 strip,Vector2 channel)
    {
        vertices.Add(point);
        tangents.Add(tangent);
        strips.Add(strip);
        channels.Add(channel);
    }
}
