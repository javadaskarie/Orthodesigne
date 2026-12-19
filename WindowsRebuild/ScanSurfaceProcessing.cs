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
 // Reduce only a working copy; keep disconnected or sharply differing normal groups separate.
 internal static MeshGeometry3D WorkingMesh(MeshGeometry3D mesh,int target=12000){
  if(mesh.TriangleIndices.Count/3<=target)return mesh;
  var bounds=mesh.Bounds;double extent=Math.Max(bounds.SizeX,Math.Max(bounds.SizeY,bounds.SizeZ));
  if(extent<=0)throw new InvalidOperationException("Empty scan bounds");
  var normals=new Vector3D[mesh.Positions.Count];var t=mesh.TriangleIndices;
  for(int i=0;i<t.Count;i+=3){int a=t[i],b=t[i+1],c=t[i+2];var n=Vector3D.CrossProduct(mesh.Positions[b]-mesh.Positions[a],mesh.Positions[c]-mesh.Positions[a]);normals[a]+=n;normals[b]+=n;normals[c]+=n;}
  for(int i=0;i<normals.Length;i++)if(normals[i].LengthSquared>1e-20)normals[i].Normalize();
  double step=extent/Math.Sqrt(target);
  for(int attempt=0;attempt<12;attempt++,step*=1.45){
   var ids=new Dictionary<(long,long,long,int,int,int),int>();var sums=new List<Vector3D>();var counts=new List<int>();var map=new int[normals.Length];
   for(int i=0;i<map.Length;i++){var p=mesh.Positions[i];var n=normals[i];var key=((long)Math.Floor((p.X-bounds.X)/step),(long)Math.Floor((p.Y-bounds.Y)/step),(long)Math.Floor((p.Z-bounds.Z)/step),(int)Math.Round(n.X*2),(int)Math.Round(n.Y*2),(int)Math.Round(n.Z*2));if(!ids.TryGetValue(key,out int id)){id=sums.Count;ids.Add(key,id);sums.Add(new Vector3D());counts.Add(0);}map[i]=id;sums[id]+=new Vector3D(p.X,p.Y,p.Z);counts[id]++;}
   var result=new MeshGeometry3D();for(int i=0;i<sums.Count;i++){var p=sums[i]/counts[i];result.Positions.Add(new Point3D(p.X,p.Y,p.Z));}
   var seen=new HashSet<(int,int,int)>();var edgeCounts=new Dictionary<(int,int),int>();bool valid=true;
   for(int i=0;i<t.Count;i+=3){int a=map[t[i]],b=map[t[i+1]],c=map[t[i+2]];if(a==b||b==c||c==a)continue;int lo=Math.Min(a,Math.Min(b,c)),hi=Math.Max(a,Math.Max(b,c));if(!seen.Add((lo,a+b+c-lo-hi,hi)))continue;
    foreach(var k in new[]{Key(a,b),Key(b,c),Key(c,a)}){edgeCounts.TryGetValue(k,out int count);edgeCounts[k]=count+1;if(count>=2)valid=false;}
    result.TriangleIndices.Add(a);result.TriangleIndices.Add(b);result.TriangleIndices.Add(c);}
   if(valid&&result.TriangleIndices.Count>0&&result.TriangleIndices.Count/3<=target){result.Freeze();return result;}
  }
  throw new InvalidOperationException("Could not simplify scan safely to the surface budget; repair or reduce the scan first.");
 }
 // Conservative bidirectional vertex proximity screen, not a certified Hausdorff bound.
 internal static void CheckFidelity(MeshGeometry3D source,MeshGeometry3D result){
  var b=source.Bounds;double tolerance=Math.Max(b.SizeX,Math.Max(b.SizeY,b.SizeZ))*0.01;
  if(tolerance<=0)throw new InvalidOperationException("Invalid source dimensions");
  (long,long,long) Cell(Point3D p)=>((long)Math.Floor((p.X-b.X)/tolerance),(long)Math.Floor((p.Y-b.Y)/tolerance),(long)Math.Floor((p.Z-b.Z)/tolerance));
  void Check(MeshGeometry3D from,MeshGeometry3D to){
   var grid=new Dictionary<(long,long,long),List<Point3D>>();
   foreach(var p in to.Positions){var k=Cell(p);if(!grid.TryGetValue(k,out var list))grid[k]=list=new List<Point3D>();list.Add(p);}
   double limit=tolerance*tolerance;
   foreach(var p in from.Positions){var k=Cell(p);bool found=false;
    for(int x=-1;x<=1&&!found;x++)for(int y=-1;y<=1&&!found;y++)for(int z=-1;z<=1&&!found;z++){
     if(!grid.TryGetValue((k.Item1+x,k.Item2+y,k.Item3+z),out var list))continue;
     foreach(var q in list)if((p-q).LengthSquared<=limit){found=true;break;}
    }
    if(!found)throw new InvalidOperationException("Surface fidelity check failed: vertex deviation exceeds 1% of scan extent. Original scan preserved.");
   }
  }
  Check(source,result);Check(result,source);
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
