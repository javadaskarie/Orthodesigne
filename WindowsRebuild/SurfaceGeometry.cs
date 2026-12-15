using System;
using System.Collections.Generic;
using System.Windows.Media.Media3D;
namespace OrthoDesign;
internal static class SurfaceGeometry {
 // Boundary edges must form disjoint, consistently oriented loops.
 internal static List<List<int>> Boundaries(MeshGeometry3D mesh) {
 var edges=new Dictionary<(int,int),(int count,int a,int b)>();
 void Add(int a,int b){var k=(Math.Min(a,b),Math.Max(a,b));if(edges.TryGetValue(k,out var e)){if(e.count>=2||e.a==a)throw new InvalidOperationException("Non-manifold or inconsistent mesh.");edges[k]=(e.count+1,e.a,e.b);}else edges[k]=(1,a,b);}
 var t=mesh.TriangleIndices;
 for(int i=0;i<t.Count;i+=3){Add(t[i],t[i+1]);Add(t[i+1],t[i+2]);Add(t[i+2],t[i]);}
 var next=new Dictionary<int,int>();var incoming=new HashSet<int>();
 foreach(var e in edges.Values)if(e.count==1){if(next.ContainsKey(e.a)||!incoming.Add(e.b))throw new InvalidOperationException("Branching boundary.");next.Add(e.a,e.b);}
 var loops=new List<List<int>>();
 while(next.Count>0){int start=-1;foreach(var k in next.Keys){start=k;break;}var loop=new List<int>();int p=start;do{loop.Add(p);if(!next.TryGetValue(p,out int q))throw new InvalidOperationException("Open boundary chain.");next.Remove(p);p=q;}while(p!=start);if(loop.Count<3)throw new InvalidOperationException("Degenerate boundary.");loops.Add(loop);}
 return loops;
 }
 // Area-weighted vertex normals; orientation follows the source mesh.
 internal static Vector3D[] Normals(MeshGeometry3D mesh){
 var n=new Vector3D[mesh.Positions.Count];var t=mesh.TriangleIndices;
 for(int i=0;i<t.Count;i+=3){int a=t[i],b=t[i+1],c=t[i+2];var v=Vector3D.CrossProduct(mesh.Positions[b]-mesh.Positions[a],mesh.Positions[c]-mesh.Positions[a]);n[a]+=v;n[b]+=v;n[c]+=v;}
 for(int i=0;i<n.Length;i++)if(n[i].LengthSquared>1e-20)n[i].Normalize();
 return n;
 }
 internal static MeshGeometry3D Offset(MeshGeometry3D mesh,double mm,Func<Point3D,double>? weight=null){
 if(double.IsNaN(mm)||double.IsInfinity(mm))throw new ArgumentException("Invalid offset.");
 var n=Normals(mesh);var result=new MeshGeometry3D();
 for(int i=0;i<n.Length;i++){var p=mesh.Positions[i];result.Positions.Add(p+n[i]*mm*(weight==null?1:Math.Clamp(weight(p),0,1)));}
 foreach(int i in mesh.TriangleIndices)result.TriangleIndices.Add(i);
 return result;
 }
 // Shell construction with boundary sidewalls; caller must validate intersections.
 internal static MeshGeometry3D Thicken(MeshGeometry3D mesh,double mm){
 if(!(mm>0)||double.IsInfinity(mm))throw new ArgumentException("Thickness must be positive.");
 var loops=Boundaries(mesh);var outer=Offset(mesh,mm);var result=new MeshGeometry3D();int count=mesh.Positions.Count;
 foreach(var p in mesh.Positions)result.Positions.Add(p);foreach(var p in outer.Positions)result.Positions.Add(p);
 void Tri(int a,int b,int c){result.TriangleIndices.Add(a);result.TriangleIndices.Add(b);result.TriangleIndices.Add(c);}
 var t=mesh.TriangleIndices;for(int i=0;i<t.Count;i+=3){Tri(t[i+2],t[i+1],t[i]);Tri(t[i]+count,t[i+1]+count,t[i+2]+count);}
 foreach(var loop in loops)for(int i=0;i<loop.Count;i++){int a=loop[i],b=loop[(i+1)%loop.Count];Tri(a,b,b+count);Tri(a,b+count,a+count);}
 return result;
 }
 internal static double Falloff(double distance,double radius,double transition){
 if(distance<=radius)return 1;if(transition<=0)return 0;double t=Math.Clamp((distance-radius)/transition,0,1);return 1-t*t*(3-2*t);
 }
}
