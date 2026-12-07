using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

public static class CaveBattleBackdropBuilder
{
    private const string Art = "Assets/Art/Environment/CaveInterior";
    private const string MeshPath = Art + "/CaveBattleChamber.asset";
    public const string PrefabPath = Art + "/CaveBattleBackdrop.prefab";
    private static readonly Vector3 Stretch = new Vector3(3.4f, 1.2f, 2.5f);

    private static CaveTunnelGeometry.Point P(float x, float z, float radius, float height)
        => new CaveTunnelGeometry.Point { x = x, z = z, radius = radius, height = height };

    [MenuItem("Tools/Cave Interior/Rebuild Cave Battle Backdrop")]
    public static void Build()
    {
        // The broad middle wraps the combat cameras. At both ends a shoulder hides the tunnel cap.
        var route = new CaveTunnelGeometry.Route { name = "Encounter chamber", points = new[]{
            P(-4.5f,-12,1.5f,3.7f), P(-2.4f,-10,1.6f,3.8f), P(.65f,-8,1.65f,3.8f),
            P(.9f,-6,2.1f,4.1f), P(-.25f,-4,3.55f,5.45f), P(-.45f,-1.7f,4.05f,6.2f),
            P(.25f,1,4.0f,6.35f), P(.1f,3.1f,3.3f,5.1f), P(.95f,4.9f,2.2f,4.1f),
            P(1.95f,6.6f,1.55f,3.65f), P(3.55f,8,1.55f,3.8f), P(6.25f,8.8f,1.6f,3.6f)
        }};
        var cave = new CaveTunnelGeometry(new CaveTunnelGeometry.Layout {routes = new[]{route}});
        var vertices = new List<Vector3>();
        var normals = new List<Vector3>();
        var faces = new List<int>();
        var inv = new Vector3(1/Stretch.x,1/Stretch.y,1/Stretch.z);
        for (int x=0; x<4; x++)
        for (int z=0; z<5; z++)
        {
            var chunk = cave.Chunk(x,z);
            if (!chunk) continue;
            int offset = vertices.Count;
            foreach (var v in chunk.vertices) vertices.Add(Vector3.Scale(v,Stretch));
            foreach (var n in chunk.normals) normals.Add(Vector3.Scale(n,inv).normalized);
            foreach (int index in chunk.triangles) faces.Add(index+offset);
            Object.DestroyImmediate(chunk);
        }
        // Small clustered roof teeth and wall-foot shelves leave the central formation clear.
        AddFormations(cave,vertices,normals,faces);
        var mesh = new Mesh {name="CaveBattleChamber", indexFormat=IndexFormat.UInt32};
        mesh.SetVertices(vertices); mesh.SetNormals(normals); mesh.SetTriangles(faces,0);
        Shade(mesh);
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);
        if (existing) {
            EditorUtility.CopySerialized(mesh,existing);
            Object.DestroyImmediate(mesh);
            mesh=existing; EditorUtility.SetDirty(mesh);
        }
        else AssetDatabase.CreateAsset(mesh,MeshPath);

        var root = new GameObject("CaveBattleBackdrop");
        try
        {
            root.layer = LayerMask.NameToLayer("Environment");
            root.AddComponent<MeshFilter>().sharedMesh=mesh;
            var surface=root.AddComponent<MeshRenderer>();
            surface.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(Art+"/Cave_Stone.mat");
            // Interior scenery shouldn't block the existing battle key light on the party.
            surface.shadowCastingMode=ShadowCastingMode.Off;
            LightPocket(root,"Far bend",new Vector3(7.4f,1.9f,15.5f),new Color(1,.69f,.46f),2.6f,10);
            LightPocket(root,"Entry bend",new Vector3(-.3f,2.3f,-17.7f),new Color(.92f,.74f,.52f),2.15f,10);
            LightPocket(root,"Sidewall bounce",new Vector3(-8.5f,3.4f,-.3f),new Color(.63f,.75f,.70f),1.65f,11);
            PrefabUtility.SaveAsPrefabAsset(root,PrefabPath,out bool saved);
            if (!saved) throw new System.InvalidOperationException("Could not save " + PrefabPath);
            AssetDatabase.SaveAssetIfDirty(mesh);
        }
        finally { Object.DestroyImmediate(root); }
    }

    private static void AddFormations(CaveTunnelGeometry cave,List<Vector3> verts,List<Vector3> normals,List<int> faces)
    {
        // x/z, base radius, signed height (negative hangs from the arch).
        var clusters = new[]{
            new Vector4(1.7f,11.2f,.57f,-1.1f), new Vector4(2.5f,11.6f,.30f,-.56f),
            new Vector4(8.4f,9.6f,.68f,-1.4f), new Vector4(7.6f,10.1f,.35f,-.64f),
            new Vector4(-6,-12.6f,.7f,-1.2f), new Vector4(-5.1f,-12.5f,.34f,-.62f),
            new Vector4(4.7f,-15,.42f,-.74f),new Vector4(-8.1f,5.5f,1.35f,.64f),
            new Vector4(-7.7f,6.8f,.72f,.37f),new Vector4(9.2f,4.8f,1.14f,.7f),
            new Vector4(8.3f,-8.3f,1.1f,.45f),new Vector4(-7.2f,-11.2f,1.26f,.61f)
        };
        var v = new List<Vector3>();
        var f = new List<int>();
        foreach(var rock in clusters)
        {
            float baseY=-.12f;
            if(rock.w<0)
            {
                var p=new Vector3(rock.x/Stretch.x,1.5f,rock.y/Stretch.z);
                if(cave.Air(p)<=0) continue;
                while(p.y<7.5f && cave.Air(p)>0) p.y+=.05f;
                baseY=p.y*Stretch.y+.15f;
            }
            int start=v.Count;
            const int sides=7;
            for(int j=0;j<3;j++)
            for(int k=0;k<sides;k++)
            {
                float a=k*2*Mathf.PI/sides+rock.x;
                float r=rock.z*(j==0?1.15f:j==1?.62f:.23f)*(.85f+.24f*Mathf.PerlinNoise(k*1.7f,rock.y+25));
                v.Add(new Vector3(rock.x+1.12f*r*Mathf.Cos(a)+j*.065f,
                    baseY+rock.w*(j==0?0:j==1?.48f:.82f),rock.y+.77f*r*Mathf.Sin(a)));
            }
            int tip=v.Count;
            v.Add(new Vector3(rock.x+.17f,baseY+rock.w,rock.y-.05f));
            void Tri(int a,int b,int c){f.Add(a);f.Add(rock.w>0?c:b);f.Add(rock.w>0?b:c);}
            for(int k=0;k<sides;k++)
            {
                int next=(k+1)%sides;
                for(int j=0;j<2;j++)
                {
                    int a=start+j*sides+k,b=start+j*sides+next;
                    Tri(a,b,b+sides);Tri(a,b+sides,a+sides);
                }
                Tri(start+2*sides+k,start+2*sides+next,tip);
            }
        }
        var details=new Mesh();
        details.SetVertices(v);details.SetTriangles(f,0);details.RecalculateNormals();
        int offset=verts.Count;
        verts.AddRange(v);normals.AddRange(details.normals);
        foreach(int index in f)faces.Add(offset+index);
        Object.DestroyImmediate(details);
    }

    private static void Shade(Mesh mesh)
    {
        var v = mesh.vertices;
        var n = mesh.normals;
        var colors = new Color[v.Length];
        var tangents = new Vector4[v.Length];
        for(int i=0;i<v.Length;i++)
        {
            var p=v[i];
            float depth=Mathf.InverseLerp(11,25,Mathf.Abs(p.z+1.5f));
            float roof=Mathf.InverseLerp(1.7f,6.8f,p.y);
            float tone=(.88f+.12f*Mathf.PerlinNoise(p.x*.38f+p.y,p.z*.4f))*(1-.63f*depth)*(1-.23f*roof);
            colors[i]=new Color(tone,tone,tone,Mathf.Lerp(.83f,.62f,depth));
            Vector3 t=Vector3.Cross(Mathf.Abs(n[i].y)>.95f?Vector3.forward:Vector3.up,n[i]).normalized;
            tangents[i]=new Vector4(t.x,t.y,t.z,1);
        }
        mesh.colors=colors; mesh.tangents=tangents;
    }

    private static void LightPocket(GameObject root,string name,Vector3 position,Color color,float intensity,float range)
    {
        var go=new GameObject(name);
        go.transform.SetParent(root.transform,false); go.transform.localPosition=position;
        var light=go.AddComponent<Light>();
        light.type=LightType.Point; light.color=color; light.range=range; light.intensity=intensity;
    }
}
