using UnityEditor;
using UnityEngine;
using System.Collections.Generic;

// Separate overlapping faces on imported crane members without moving joints,
// changing UVs or generating extra materials for the headset.
sealed class PortCraneSurfaceClearance : AssetPostprocessor
{
    public override uint GetVersion() => 5;
    // Mesh names grouped by the clearance required at shared planes.
    static readonly Dictionary<string, int> Steps = new Dictionary<string, int>
    {
        { "STS/Tower X brace.003", 1 },
        { "STS/Portal overhead extension.002", 1 },
        { "STS/Portal overhead extension.003", 1 },
        { "STS/Waterside boom walkway", 1 },
        { "STS/Waterside boom walkway.001", 1 },
        { "STS/Waterside boom upright 00", 1 },
        { "STS/Waterside boom upright 00.001", 1 },
        { "STS/Tower X brace.001", 1 },
        { "STS/Main connector post.012", 1 },
        { "STS/Main connector post.015", 1 },
        { "STS/Portal overhead extension.001", 1 },
        { "STS/Portal overhead extension", 1 },
        { "STS/Stair baluster.065", 1 },
        { "STS/Stair baluster.025", 1 },
        { "STS/Stair baluster.020", 1 },
        { "STS/Stair baluster.040", 1 },
        { "STS/Stair baluster.045", 1 },
        { "STS/Stair baluster.060", 1 },
        { "STS/Main connector post.006", 1 },
        { "STS/Main connector post.003", 1 },
        { "STS/Stair baluster.010", 1 },
        { "STS/Stair baluster.055", 1 },
        { "STS/Stair baluster.070", 1 },
        { "STS/Stair baluster.050", 1 },
        { "STS/Stair baluster.015", 1 },
        { "STS/Stair baluster.075", 1 },
        { "STS/Stair baluster.030", 1 },
        { "STS/Stair baluster.035", 1 },
        { "STS/Backreach walkway", 1 },
        { "STS/Backreach walkway.001", 1 },
        { "STS/COMPACT_ACCESS top threshold", 1 },
        { "STS/Cab corner mullion", 1 },
        { "STS/Operator seat cushion", 1 },
        { "STS/Cab corner mullion.002", 1 },
        { "STS/ERGONOMIC_R_control_pod", 1 },
        { "STS/Sea_Starboard wheel 04", 1 },
        { "STS/Sea_Starboard wheel 01", 1 },
        { "STS/Sea_Port wheel 01", 1 },
        { "STS/Sea_Port wheel 03", 1 },
        { "STS/Sea_Starboard wheel 02", 2 },
        { "STS/Sea_Port wheel 04", 2 },
        { "STS/DOOR_FRAME hinge jamb", 1 },
        { "STS/DOOR_FRAME latch jamb", 1 },
        { "STS/Land_Port wheel 01", 1 },
        { "STS/Land_Port wheel 04", 1 },
        { "STS/Land_Starboard wheel 04", 1 },
        { "STS/Land_Port wheel 02", 2 },
        { "STS/Land_Starboard wheel 01", 1 },
        { "STS/Land_Starboard wheel 02", 2 },
        { "STS/Main connector handrail.004", 1 },
        { "STS/Main connector support.004", 1 },
        { "STS/Main connector handrail.001", 1 },
        { "STS/Main connector support.001", 1 },
        { "STS/Floor viewing aperture edge.002", 1 },
        { "STS/Floor viewing aperture edge.003", 1 },
        { "STS/Waterside boom diagonal 04.001", 1 },
        { "STS/Waterside boom diagonal 02.001", 1 },
        { "STS/Waterside boom diagonal 10.001", 1 },
        { "STS/Backreach diagonal 01.001", 1 },
        { "STS/Backreach diagonal 03.001", 1 },
        { "STS/Waterside boom diagonal 08.001", 1 },
        { "STS/Waterside boom diagonal 06.001", 1 },
        { "STS/Waterside boom diagonal 00.001", 1 },
        { "STS/Backreach diagonal 05.001", 2 },
        { "STS/Cab rear seat deck", 1 },
        { "STS/Waterside boom diagonal 10", 1 },
        { "STS/Waterside boom diagonal 01", 1 },
        { "STS/Backreach diagonal 05", 1 },
        { "STS/Waterside boom diagonal 08", 1 },
        { "STS/Waterside boom diagonal 06", 1 },
        { "STS/Backreach diagonal 03", 1 },
        { "STS/Backreach diagonal 01", 1 },
        { "STS/Waterside boom diagonal 04", 1 },
        { "STS/Waterside boom diagonal 02", 2 },
        { "STS/Stair handrail.007", 1 },
        { "STS/Stair handrail.013", 1 },
        { "STS/Stair handrail.009", 2 },
        { "STS/Stair handrail.003", 1 },
        { "STS/Stair stringer.011", 1 },
        { "STS/Stair stringer.007", 1 },
        { "STS/Stair stringer.003", 1 },
        { "STS/Stair stringer.013", 2 },
        { "STS/Stair handrail.002", 1 },
        { "STS/Stair handrail.012", 1 },
        { "STS/Stair handrail.006", 1 },
        { "STS/Stair handrail.008", 2 },
        { "STS/Stair stringer.006", 1 },
        { "STS/Stair stringer.010", 1 },
        { "STS/Stair stringer.012", 2 },
        { "STS/Stair stringer.002", 1 },
        { "STS/Waterside boom safety rail post 00", 1 },
        { "STS/Waterside boom safety rail post 00.001", 1 },
        { "STS/DOOR_FRAME threshold", 2 },
        { "STS/COMPACT_ACCESS middle guard rail", 1 },
        { "STS/COMPACT_ACCESS middle guard rail.001", 1 },
        { "STS/COMPACT_ACCESS middle guard rail.002", 1 },
        { "STS/COMPACT_ACCESS top guard rail", 1 },
        { "STS/COMPACT_ACCESS top guard rail.001", 1 },
        { "STS/COMPACT_ACCESS top guard rail.002", 1 },
        { "STS/COMPACT_ACCESS front edge rail.002", 1 },
        { "STS/COMPACT_ACCESS back edge rail.002", 1 },
        { "STS/COMPACT_ACCESS front edge rail.001", 1 },
        { "STS/COMPACT_ACCESS back edge rail.001", 1 },
        { "STS/COMPACT_ACCESS back edge rail", 1 },
        { "STS/COMPACT_ACCESS front edge rail", 1 },
        { "STS/COMPACT_ACCESS outer rail", 2 },
        { "STS/COMPACT_ACCESS outer rail.001", 2 },
        { "STS/COMPACT_ACCESS outer rail.002", 2 },
        { "STS/COMPACT_ACCESS outer post.002", 3 },
        { "STS/COMPACT_ACCESS front edge post", 3 },
        { "STS/Machinery deck railing top.001", 1 },
        { "STS/Boarding station fixed rail.002", 2 },
        { "STS/Backreach safety rail top.001", 2 },
        { "STS/Backreach safety rail top", 2 },
        { "STS/Boarding station fixed rail.003", 1 },
        { "STS/Waterside boom safety rail top.001", 2 },
        { "RTG/Landing outer guard post", 1 },
        { "RTG/Operator seat cushion", 1 },
        { "RTG/Cab side control support deck", 1 },
        { "RTG/Boarding side guard post", 2 },
        { "RTG/Stair post.040", 1 },
        { "RTG/Stair post.050", 1 },
        { "RTG/Stair post.010", 1 },
        { "RTG/Stair post.020", 1 },
        { "RTG/Stair post.030", 1 },
        { "RTG/Stair post.035", 1 },
        { "RTG/Stair post.055", 1 },
        { "RTG/Stair post.015", 1 },
        { "RTG/Stair post.045", 1 },
        { "RTG/Stair post.025", 1 },
        { "RTG/Boarding side guard rail.002", 1 },
        { "RTG/Landing outer guard rail.002", 1 },
        { "RTG/RTG_ESTOP_mount", 1 },
        { "RTG/Cab side control support deck.001", 1 },
        { "RTG/DOOR_FRAME hinge jamb", 1 },
        { "RTG/Cab rear seat support deck", 1 },
        { "RTG/Stair handrail.008", 1 },
        { "RTG/Stair handrail.006", 2 },
        { "RTG/Stair handrail.002", 1 },
        { "RTG/Stair stringer.002", 1 },
        { "RTG/Stair stringer.006", 1 },
        { "RTG/Stair stringer.008", 2 },
        { "RTG/Stair handrail.007", 1 },
        { "RTG/Stair handrail.003", 1 },
        { "RTG/Stair handrail.009", 2 },
        { "RTG/Stair stringer.003", 1 },
        { "RTG/Stair stringer.007", 1 },
        { "RTG/Stair stringer.009", 2 },
        { "RTG/Fixed boarding approach rail.002", 1 },
        { "RTG/Floor window yellow edge.003", 1 },
        { "RTG/Floor window yellow edge.002", 1 },
        { "RTG/DOOR_FRAME latch jamb", 1 },
        { "RTG/DOOR_FRAME threshold", 2 },
        { "RTG/Access stair handrail", 1 },
        { "RTG/Access stair handrail.001", 1 },
    };

    // Some port assets combine multiple panels in one mesh. Test for actual
    // triangle overlap, ignoring shared edges and opposite-facing backfaces.
    static bool Overlap(Vector3[] v, int[] t, int a, int b, Vector3 normal)
    {
        for (int pass=0; pass<2; pass++)
        {
            int i = pass==0 ? a : b, j = pass==0 ? b : a;
            for (int k=0; k<3; k++)
            {
                Vector3 p = v[t[i+k]];
                Vector3 axis = Vector3.Cross(normal, v[t[i+(k+1)%3]]-p).normalized;
                if (Vector3.Dot(axis,v[t[j]]-p) <= .00001f &&
                    Vector3.Dot(axis,v[t[j+1]]-p) <= .00001f &&
                    Vector3.Dot(axis,v[t[j+2]]-p) <= .00001f) return false;
            }
        }
        return true;
    }

    static void SeparatePanels(MeshFilter part)
    {
        var mesh = part.sharedMesh;
        var local = mesh.vertices;
        // Evaluate tolerances in model metres, including nested FBX scale.
        var v = new Vector3[local.Length];
        for (int i=0;i<v.Length;i++) v[i]=part.transform.TransformVector(local[i]);
        var t = mesh.triangles;
        var groups = new Dictionary<(int,int,int,int), List<int>>();
        var delta = new Vector3[v.Length];
        bool changed = false;
        for (int i=0; i<t.Length; i+=3)
        {
            var p = v[t[i]];
            var n = Vector3.Cross(v[t[i+1]]-p, v[t[i+2]]-p);
            if (n.sqrMagnitude < 1e-15f) continue;
            n /= n.magnitude;
            // FBX export can leave small axis errors on flat vehicle panels.
            for (int axis=0;axis<3;axis++)
            {
                if (Mathf.Abs(n[axis]) < .9999995f) continue;
                var aligned = Vector3.zero;
                aligned[axis] = Mathf.Sign(n[axis]);
                n = aligned;
                break;
            }
            var key = (Mathf.RoundToInt(n.x*10000),Mathf.RoundToInt(n.y*10000),
                Mathf.RoundToInt(n.z*10000),Mathf.RoundToInt(Vector3.Dot(n,p)*2500));
            if (!groups.TryGetValue(key,out var plane)) groups[key]=plane=new List<int>();
            foreach (int other in plane)
            {
                if (!Overlap(v,t,i,other,n)) continue;
                // Lift just the overlapping face, preserving UVs, seams and material slots.
                const float step = .0008f;
                float level = 0;
                for(int j=0;j<3;j++) level=Mathf.Max(level,Vector3.Dot(n,delta[t[other+j]]));
                for(int j=0;j<3;j++){
                    int index=t[i+j];
                    delta[index]+=n*Mathf.Max(0,Mathf.Min(3*step,level+step)-Vector3.Dot(n,delta[index]));
                }
                changed=true;
            }
            plane.Add(i);
        }
        if (!changed) return;
        for (int i=0;i<v.Length;i++) local[i]+=part.transform.InverseTransformVector(delta[i]);
        mesh.vertices=local;
        mesh.RecalculateBounds();
    }

    void OnPostprocessModel(GameObject root)
    {
        string crane;
        if (assetPath == "Assets/PortOps/Models/STS_Crane_Simulation/STS_Crane_Simulation.fbx") crane = "STS/";
        else if (assetPath == "Assets/PortOps/Models/RTG_Crane_Simulation/RTG_Crane_Simulation.fbx") crane = "RTG/";
        else
        {
            if (!assetPath.StartsWith("Assets/PortOps/Models/")) return;
            switch(System.IO.Path.GetFileNameWithoutExtension(assetPath)){
                case "TruckWithoutContainer":
                case "Building_Power_Main_01":
                case "Prop_BouyLarge_01":
                case "Prop_BouyLarge_02":
                case "Prop_Power_Pole_Large":
                case "Vehicle_ContainerShip_01":
                case "Vehicle_ContainerShip_02":
                    var unique = new HashSet<Mesh>();
                    foreach(var part in root.GetComponentsInChildren<MeshFilter>(true))
                        if(part.sharedMesh && unique.Add(part.sharedMesh)) SeparatePanels(part);
                    break;
            }
            return;
        }

        var processed = new HashSet<Mesh>();
        foreach (var part in root.GetComponentsInChildren<MeshFilter>(true))
        {
            var mesh = part.sharedMesh;
            if (!mesh || !Steps.TryGetValue(crane + mesh.name, out int step) || !processed.Add(mesh)) continue;
            var bounds = mesh.bounds;
            var size = bounds.extents;
            var factor = Vector3.one;
            for (int axis = 0; axis < 3; axis++)
            {
                float extent = size[axis] * Mathf.Abs(part.transform.lossyScale[axis]);
                if (extent > 0.00001f)
                    factor[axis] += step * Mathf.Min(0.018f, 0.0015f / extent);
            }
            var points = mesh.vertices;
            for (int i = 0; i < points.Length; i++)
                points[i] = bounds.center + Vector3.Scale(points[i] - bounds.center, factor);
            mesh.vertices = points;
            mesh.RecalculateBounds();
        }
    }
}

