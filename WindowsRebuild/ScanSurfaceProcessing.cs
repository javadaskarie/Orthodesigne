using System;
using System.Collections.Generic;
using System.Windows.Media.Media3D;
namespace OrthoDesign;

// First reconstruction stage: pair adjacent triangles into convex quads,
// then perform one Catmull-Clark step (including boundary rules).
internal static class ScanSurfaceProcessing {
 internal sealed class Cage {
  internal readonly List<Point3D> Points=new();
  internal readonly List<int[]> Faces=new();
 }
 static (int,int) Key(int a,int b)=>a<b?(a,b):(b,a);
 static Point3D Average(IEnumerable<Point3D> values){
  double x=0,y=0,z=0;int n=0;
  foreach(var p in values){x+=p.X;y+=p.Y;z+=p.Z;n++;}
  if(n==0)throw new InvalidOperationException("Empty neighborhood");
  return new Point3D(x/n,y/n,z/n);
 }
 // Create an editable indexed mesh without imposing a reconstruction budget.
 // Exact welds and duplicate/zero-area removal preserve the input's valid geometry.
 internal static MeshGeometry3D PrepareEditableMesh(MeshGeometry3D source){
  if(source.TriangleIndices.Count%3!=0)throw new InvalidOperationException("Invalid triangle indices.");
  var result=new MeshGeometry3D();var lookup=new Dictionary<Point3D,int>();var seen=new HashSet<(int,int,int)>();
  int Id(Point3D p){if(!lookup.TryGetValue(p,out int id)){id=result.Positions.Count;lookup.Add(p,id);result.Positions.Add(p);}return id;}
  bool Finite(Point3D p)=>double.IsFinite(p.X)&&double.IsFinite(p.Y)&&double.IsFinite(p.Z);
  var t=source.TriangleIndices;var points=source.Positions;
  for(int i=0;i<t.Count;i+=3){
   int a=t[i],b=t[i+1],c=t[i+2];if((uint)a>=(uint)points.Count||(uint)b>=(uint)points.Count||(uint)c>=(uint)points.Count)throw new InvalidOperationException("Triangle index out of range.");
   var x=points[a];var y=points[b];var z=points[c];if(!Finite(x)||!Finite(y)||!Finite(z))throw new InvalidOperationException("Invalid scan coordinate.");
   if(Vector3D.CrossProduct(y-x,z-x).LengthSquared<1e-20)continue;
   a=Id(x);b=Id(y);c=Id(z);int lo=Math.Min(a,Math.Min(b,c)),hi=Math.Max(a,Math.Max(b,c));
   if(!seen.Add((lo,a+b+c-lo-hi,hi)))continue;
   result.TriangleIndices.Add(a);result.TriangleIndices.Add(b);result.TriangleIndices.Add(c);
  }
  if(result.TriangleIndices.Count==0)throw new InvalidOperationException("No valid scan triangles.");
  var ps=new Point3D[result.Positions.Count];result.Positions.CopyTo(ps,0);var ts=new int[result.TriangleIndices.Count];result.TriangleIndices.CopyTo(ts,0);
  foreach(var n in NurbsConnectivity.Normals(ps,ts))result.Normals.Add(n);result.Freeze();return result;
 }
 // Work only on a private copy; preserve the original scan and its boundaries.
 internal static MeshGeometry3D WorkingMesh(MeshGeometry3D mesh,int target=50000,Action<int>? progress=null)
  =>TopologyDecimator.Reduce(mesh,target,progress);
 // Bidirectional point-to-triangle sampling. Unlike vertex proximity,
 // this does not reject a planar surface merely because its vertices are sparse.
 // This is a sampled deviation measurement, not a certified Hausdorff bound.
 internal static double CheckFidelity(MeshGeometry3D source,MeshGeometry3D result){
  var b=source.Bounds;double tolerance=Math.Min(1.0,Math.Max(b.SizeX,Math.Max(b.SizeY,b.SizeZ))*0.01);
  if(tolerance<=0)throw new InvalidOperationException("Invalid source dimensions");
  double maximum=0;double limit=tolerance*tolerance;
  void Check(MeshGeometry3D from,MeshGeometry3D to){
   var index=new SurfaceTriangleIndex(to);
   void Sample(Point3D p){
    double d=(p-index.Closest(p)).LengthSquared;
    if(!double.IsFinite(d)||d>limit)
     throw new FidelityException($"Surface deviation exceeds {tolerance:F3} mm. Original scan preserved.");
    maximum=Math.Max(maximum,d);
   }
   int step=Math.Max(1,from.Positions.Count/100000);
   for(int i=0;i<from.Positions.Count;i+=step)Sample(from.Positions[i]);
   int faces=from.TriangleIndices.Count/3;step=Math.Max(1,faces/20000);
   for(int i=0;i<faces;i+=step){
    var a=from.Positions[from.TriangleIndices[3*i]];var c=from.Positions[from.TriangleIndices[3*i+1]];var d=from.Positions[from.TriangleIndices[3*i+2]];
    Sample(a+((c-a)+(d-a))/3);
   }
  }
  Check(source,result);Check(result,source);return Math.Sqrt(maximum);
 }
 internal sealed class FidelityException:InvalidOperationException{
  internal FidelityException(string message):base(message){}
 }
 internal static Cage BuildCage(MeshGeometry3D mesh){
  var c=new Cage();var ids=new Dictionary<Point3D,int>();var remap=new int[mesh.Positions.Count];
  for(int i=0;i<remap.Length;i++){var p=mesh.Positions[i];if(!double.IsFinite(p.X)||!double.IsFinite(p.Y)||!double.IsFinite(p.Z))throw new InvalidOperationException("Invalid scan coordinate");if(!ids.TryGetValue(p,out int id)){id=c.Points.Count;ids.Add(p,id);c.Points.Add(p);}remap[i]=id;}
  var tris=new List<int[]>();var edges=new Dictionary<(int,int),List<int>>();
  var t=mesh.TriangleIndices;
  if(t.Count%3!=0)throw new InvalidOperationException("Invalid triangles");
  for(int i=0;i<t.Count;i+=3){int a=remap[t[i]],b=remap[t[i+1]],d=remap[t[i+2]];if(a==b||b==d||d==a)continue;
   if(Vector3D.CrossProduct(c.Points[b]-c.Points[a],c.Points[d]-c.Points[a]).LengthSquared<1e-20)continue;
   int f=tris.Count;var tri=new[]{a,b,d};tris.Add(tri);
   for(int j=0;j<3;j++){var k=Key(tri[j],tri[(j+1)%3]);if(!edges.TryGetValue(k,out var list))edges[k]=list=new List<int>();list.Add(f);}
  }
  foreach(var e in edges.Values)if(e.Count>2)throw new InvalidOperationException("Non-manifold scan: repair before reconstruction");
  var used=new bool[tris.Count];
  for(int i=0;i<tris.Count;i++){if(used[i])continue;var f=tris[i];int[] best=null;int partner=-1;double score=0;
   for(int j=0;j<3;j++){int a=f[j],b=f[(j+1)%3],d=f[(j+2)%3];var adj=edges[Key(a,b)];if(adj.Count!=2)continue;int other=adj[0]==i?adj[1]:adj[0];if(used[other])continue;var g=tris[other];
    for(int k=0;k<3;k++){if(g[k]!=b||g[(k+1)%3]!=a)continue;int e=g[(k+2)%3];if(e==d)continue;var q=new[]{d,a,e,b};var normal=Vector3D.CrossProduct(c.Points[a]-c.Points[d],c.Points[b]-c.Points[d]);normal.Normalize();double quality=1;
     for(int l=0;l<4;l++){var u=c.Points[q[(l+1)%4]]-c.Points[q[l]];var v=c.Points[q[(l+2)%4]]-c.Points[q[(l+1)%4]];double den=u.Length*v.Length;if(den<=0){quality=0;break;}quality=Math.Min(quality,Vector3D.DotProduct(Vector3D.CrossProduct(u,v),normal)/den);}
     if(quality>score){score=quality;best=q;partner=other;}
    }
   }
   used[i]=true;if(partner>=0){used[partner]=true;c.Faces.Add(best);}else c.Faces.Add(f);
  }
  if(c.Faces.Count==0)throw new InvalidOperationException("No valid faces");return c;
 }
 internal static Cage Subdivide(Cage c){
  var output=new Cage();var centers=new List<Point3D>();var edges=new Dictionary<(int,int),List<int>>();
  var incident=new List<int>[c.Points.Count];var neighbors=new HashSet<int>[c.Points.Count];var boundary=new List<int>[c.Points.Count];
  for(int i=0;i<c.Points.Count;i++){incident[i]=new List<int>();neighbors[i]=new HashSet<int>();boundary[i]=new List<int>();}
  for(int f=0;f<c.Faces.Count;f++){var face=c.Faces[f];var ps=new List<Point3D>();foreach(int a in face){ps.Add(c.Points[a]);incident[a].Add(f);}centers.Add(Average(ps));
   for(int j=0;j<face.Length;j++){int a=face[j],b=face[(j+1)%face.Length];neighbors[a].Add(b);neighbors[b].Add(a);var key=Key(a,b);if(!edges.TryGetValue(key,out var list))edges[key]=list=new List<int>();list.Add(f);}
  }
  foreach(var e in edges){if(e.Value.Count>2)throw new InvalidOperationException("Non-manifold cage");if(e.Value.Count==1){boundary[e.Key.Item1].Add(e.Key.Item2);boundary[e.Key.Item2].Add(e.Key.Item1);}}
  for(int i=0;i<c.Points.Count;i++){var p=c.Points[i];if(boundary[i].Count==2){var a=c.Points[boundary[i][0]];var b=c.Points[boundary[i][1]];output.Points.Add(p+((a-p)+(b-p))/8);continue;}
   int n=neighbors[i].Count;if(boundary[i].Count!=0||n<3||incident[i].Count!=n){output.Points.Add(p);continue;}
   var fs=new List<Point3D>();foreach(int f in incident[i])fs.Add(centers[f]);var rs=new List<Point3D>();foreach(int j in neighbors[i])rs.Add(p+(c.Points[j]-p)*0.5);
   output.Points.Add(p+((Average(fs)-p)+2*(Average(rs)-p))/n);
  }
  var edgeIds=new Dictionary<(int,int),int>();
  foreach(var e in edges){var a=c.Points[e.Key.Item1];var b=c.Points[e.Key.Item2];var ps=new List<Point3D>{a,b};if(e.Value.Count==2){ps.Add(centers[e.Value[0]]);ps.Add(centers[e.Value[1]]);}edgeIds[e.Key]=output.Points.Count;output.Points.Add(Average(ps));}
  for(int f=0;f<c.Faces.Count;f++){int center=output.Points.Count;output.Points.Add(centers[f]);var face=c.Faces[f];for(int j=0;j<face.Length;j++){int a=face[j];output.Faces.Add(new[]{a,edgeIds[Key(a,face[(j+1)%face.Length])],center,edgeIds[Key(face[(j+face.Length-1)%face.Length],a)]});}}
  return output;
 }
}

