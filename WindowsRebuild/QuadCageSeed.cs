using System;
using System.Collections.Generic;
using System.Windows.Media.Media3D;
namespace OrthoDesign;
// Initial conforming cage. Pairing is greedy, not global field-aligned remeshing.
internal static class QuadCageSeed {
 internal static QuadSubdivision Build(MeshGeometry3D mesh,double tolerance,double minLength,double maxLength){
 var h=AdaptiveSurfaceAnalysis.TargetLengths(mesh,tolerance,minLength,maxLength);
 var p=new List<Point3D>();foreach(var v in mesh.Positions)p.Add(v);
 var t=mesh.TriangleIndices;int n=t.Count/3;
 var edges=new Dictionary<(int,int),List<(int face,int a,int b,int c)>>();
 (int,int) Key(int a,int b)=>(Math.Min(a,b),Math.Max(a,b));
 void Add(int f,int a,int b,int c){var k=Key(a,b);if(!edges.TryGetValue(k,out var l))edges[k]=l=new();l.Add((f,a,b,c));}
 for(int i=0;i<n;i++){int a=t[3*i],b=t[3*i+1],c=t[3*i+2];Add(i,a,b,c);Add(i,b,c,a);Add(i,c,a,b);}
 var candidates=new List<(double score,int f,int g,int[] quad)>();
 foreach(var e in edges.Values){
 if(e.Count!=2)continue;var a=e[0];var b=e[1];if(a.a!=b.b||a.b!=b.a||a.c==b.c)continue;
 int[] q={a.a,b.c,a.b,a.c};double score=0;bool valid=true;
 var normal=Vector3D.CrossProduct(p[a.b]-p[a.a],p[a.c]-p[a.a]);normal.Normalize();
 for(int j=0;j<4;j++){int u=q[j],v=q[(j+1)%4],w=q[(j+2)%4];var x=p[v]-p[u];var y=p[w]-p[v];if(x.Length<=1e-12||y.Length<=1e-12||Vector3D.DotProduct(Vector3D.CrossProduct(x,y),normal)<=0){valid=false;break;}double ratio=x.Length/Math.Sqrt(h[u]*h[v]);score+=Math.Abs(Math.Log(ratio))+Math.Abs(Vector3D.DotProduct(x,y)/(x.Length*y.Length));}
 if(valid)candidates.Add((score,a.face,b.face,q));
 }
 candidates.Sort((a,b)=>a.score.CompareTo(b.score));var used=new bool[n];var polygons=new List<int[]>();
 foreach(var c in candidates){if(used[c.f]||used[c.g])continue;used[c.f]=used[c.g]=true;polygons.Add(c.quad);}
 for(int i=0;i<n;i++)if(!used[i])polygons.Add(new[]{t[3*i],t[3*i+1],t[3*i+2]});
 // Split every polygon consistently so unmatched triangles never create T-junctions.
 var mids=new Dictionary<(int,int),int>();int Mid(int a,int b){var k=Key(a,b);if(mids.TryGetValue(k,out int id))return id;id=p.Count;p.Add(p[a]+(p[b]-p[a])*.5);mids[k]=id;return id;}
 var faces=new List<int[]>();foreach(var f in polygons){Vector3D center=new();foreach(int v in f)center+=(Vector3D)p[v]/f.Length;int c=p.Count;p.Add((Point3D)center);for(int j=0;j<f.Length;j++)faces.Add(new[]{f[j],Mid(f[j],f[(j+1)%f.Length]),c,Mid(f[(j+f.Length-1)%f.Length],f[j])});}
 return new QuadSubdivision(p.ToArray(),faces.ToArray());
 }
}
