using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using System.Linq;
using System.Collections.Generic;

// Only change Android build copies. Keep authored geometry and physics in source scenes.
public sealed class PortMobileBake : IProcessSceneWithReport
{
    public int callbackOrder => 5;
    const string Root = "Assets/PortOps/";
    public void OnProcessScene(Scene scene, BuildReport report)
    {
        if (report != null && report.summary.platform == BuildTarget.Android) Bake(scene);
    }

    static MeshFilter[] Visible(Scene s) => s.GetRootGameObjects()
        .SelectMany(o=>o.GetComponentsInChildren<MeshFilter>())
        .Where(x=>x.sharedMesh && x.TryGetComponent<MeshRenderer>(out var r) && r.enabled).ToArray();

    static void Stats(Scene s,string pass)
    {
        var list=Visible(s);
        var tris=list.Sum(x=>Enumerable.Range(0,x.sharedMesh.subMeshCount).Sum(i=>(long)x.sharedMesh.GetIndexCount(i)/3));
        Debug.Log($"PORT {s.name} {pass}: {list.Length} renderers, {tris} triangles");
    }

    public static void Bake(Scene s)
    {
        if(!s.path.StartsWith(Root+"Scenes/")) return;
        Stats(s,"before");
        var list=Visible(s);
        foreach(var root in s.GetRootGameObjects())
            foreach(var c in root.GetComponentsInChildren<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(true))
                c.renderPostProcessing=false;
        var boxes=new List<MeshFilter>();
        foreach(var x in list)
        {
            // Backdrop cab fittings are far below a pixel from the operator position.
            if(x.transform.root.name=="Environment" && x.GetComponent<Renderer>().bounds.size.sqrMagnitude < .16f)
            {
                var t=x.transform;
                while(t && t.name!="OperatorCab_Assembly") t=t.parent;
                if(t){ x.GetComponent<MeshRenderer>().enabled=false; continue; }
            }
            var m=x.sharedMesh;
            var path=AssetDatabase.GetAssetPath(m);
            if(path.Contains("/TruckWithoutContainer/") && m.vertexCount>15000)
            {
                var truck=AssetDatabase.LoadAssetAtPath<Mesh>(Root+"Mobile/"+m.name+".asset");
                if(!truck || truck.subMeshCount!=m.subMeshCount) throw new BuildFailedException("Missing truck "+m.name);
                x.sharedMesh=truck;
            }
            if(x.name!="LOD0" || !x.gameObject.isStatic || (m.name!="Container40F" && m.name!="Corrugated ISO 40")) continue;
            var r=x.GetComponent<MeshRenderer>();
            string col=r.sharedMaterial.name.Replace("M_SC_","").Replace("Freight ","");
            var paint=AssetDatabase.LoadAssetAtPath<Material>(Root+"Freight/"+col+".mat");
            if(!paint) paint=AssetDatabase.LoadAssetAtPath<Material>(Root+"Freight/"+new[]{"Red","Blue","Grey","Orange","Green","Teal","Beige","Maroon"}[boxes.Count%8]+".mat");
            r.sharedMaterial=paint;
            boxes.Add(x);
        }
        if(boxes.Count>0)
        {
            var iso=AssetDatabase.LoadAssetAtPath<Mesh>(Root+"Freight/ISO40.asset");
            var proxy=Proxy();
            foreach(var tile in boxes.GroupBy(x=>(x.transform.root,Mathf.FloorToInt(x.transform.position.x/30),Mathf.FloorToInt(x.transform.position.z/36))))
            {
                var cell=new GameObject("Freight sector");
                cell.transform.SetParent(tile.Key.root,false);
                var lod=cell.AddComponent<LODGroup>();
                var near=new List<Renderer>();var far=new List<Renderer>();
                foreach(var paint in tile.GroupBy(x=>x.GetComponent<MeshRenderer>().sharedMaterial))
                {
                    var pieces=paint.ToArray();
                    foreach(var x in pieces)
                    {
                        if(x.sharedMesh.name=="Container40F")
                        {
                            var size=x.sharedMesh.bounds.size;
                            var target=iso.bounds.size;
                            x.transform.localScale=Vector3.Scale(x.transform.localScale,new Vector3(size.x/target.x,size.y/target.y,size.z/target.z));
                        }
                        x.sharedMesh=iso;
                    }
                    near.Add(Merge(cell.transform,pieces,paint.Key,"Ribbed"));
                    foreach(var x in pieces) x.sharedMesh=proxy;
                    far.Add(Merge(cell.transform,pieces,paint.Key,"Painted"));
                    foreach(var x in pieces) x.GetComponent<MeshRenderer>().enabled=false;
                }
                lod.SetLODs(new[]{new LOD(.65f,near.ToArray()),new LOD(0,far.ToArray())});
                lod.RecalculateBounds();
            }
        }
        // Decorative cranes only, never the spawned player rig.
        foreach(var group in list.Where(x=>x.GetComponent<MeshRenderer>().enabled && x.transform.root.name=="Environment" &&
            AssetDatabase.GetAssetPath(x.sharedMesh).Contains("_Crane_Simulation/") &&
            x.sharedMesh.subMeshCount==1 && x.GetComponent<MeshRenderer>().sharedMaterials.Length==1)
            .GroupBy(x=>(x.transform.root,x.GetComponent<MeshRenderer>().sharedMaterial)))
        {
            if(group.Count()<3 || !group.Key.sharedMaterial || group.Key.sharedMaterial.renderQueue>2500)continue;
            Merge(group.Key.root,group.ToArray(),group.Key.sharedMaterial,"Distant structure");
            foreach(var x in group)x.GetComponent<MeshRenderer>().enabled=false;
        }
        Stats(s,"after (both LODs)");
    }

    public static MeshRenderer Merge(Transform parent,MeshFilter[] parts,Material paint,string label)
    {
        var mesh=new Mesh{name=label,indexFormat=IndexFormat.UInt32};
        var inv=parent.worldToLocalMatrix;
        mesh.CombineMeshes(parts.Select(x=>new CombineInstance{mesh=x.sharedMesh,transform=inv*x.transform.localToWorldMatrix}).ToArray(),true,true,false);
        if(mesh.vertexCount==0)throw new BuildFailedException("Empty "+label);
        var o=new GameObject(label);o.transform.SetParent(parent,false);
        o.layer=parts[0].gameObject.layer;
        o.AddComponent<MeshFilter>().sharedMesh=mesh;
        var r=o.AddComponent<MeshRenderer>();r.sharedMaterial=paint;
        r.shadowCastingMode=ShadowCastingMode.Off;
        return r;
    }

    // Freight atlas: side graphics above the roof strip, doors in lower left.
    static Mesh Proxy()
    {
        var v=new List<Vector3>();var uv=new List<Vector2>();var t=new List<int>();
        void Face(Vector3 center,Vector3 a,Vector3 b,float u,float y,float w,float h)
        {
            int i=v.Count;center+=Vector3.up*1.295f;
            v.AddRange(new[]{center-a-b,center+a-b,center+a+b,center-a+b});
            uv.AddRange(new[]{new Vector2(u,y),new Vector2(u+w,y),new Vector2(u+w,y+h),new Vector2(u,y+h)});
            t.AddRange(new[]{i,i+1,i+2,i,i+2,i+3});
        }
        var x=Vector3.right*1.22f;var z=Vector3.forward*6.09f;var up=Vector3.up*1.295f;
        foreach(int sign in new[]{-1,1})
        {
            Face(x*sign,-z*sign,up,.002f,.701f,.996f,.296f);
            Face(z*sign,x*sign,up,.002f,.052f,.195f,.292f);
            Face(up*sign,z*sign,x,.002f,.372f,.996f,.293f);
        }
        var m=new Mesh{name="Freight silhouette"};m.SetVertices(v);m.SetUVs(0,uv);m.SetTriangles(t,0);m.RecalculateNormals();m.RecalculateTangents();return m;
    }
}
