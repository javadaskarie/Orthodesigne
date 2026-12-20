using System;
using System.Collections.Generic;
using System.Windows.Media.Media3D;
namespace OrthoDesign;

// Two-resolution normal fairing, using true shared topology. Boundary nodes
// and XYZ extrema remain fixed; displacement is bounded in model millimeters.
internal static class SurfaceFairing {
 sealed class Graph {
  internal readonly Point3D[] Original;
  internal readonly int[] Triangles,Start,Neighbors;
  internal readonly bool[] Locked;
  readonly Rect3D box;
  internal Graph(Point3D[] points,int[] triangles){
   Original=points;Triangles=triangles;int n=points.Length;
   Locked=new bool[n];var edges=new Dictionary<(int,int),int>();var degree=new int[n];
   void Edge(int a,int b){
    if(a==b)return;
    var k=(Math.Min(a,b),Math.Max(a,b));
    if(edges.TryGetValue(k,out int count))edges[k]=count+1;
    else{edges.Add(k,1);degree[a]++;degree[b]++;}
   }
   for(int i=0;i<triangles.Length;i+=3){int a=triangles[i],b=triangles[i+1],c=triangles[i+2];Edge(a,b);Edge(b,c);Edge(c,a);}
   Start=new int[n+1];for(int i=0;i<n;i++)Start[i+1]=Start[i]+degree[i];
   var cursor=(int[])Start.Clone();Neighbors=new int[Start[n]];
   foreach(var e in edges){int a=e.Key.Item1,b=e.Key.Item2;Neighbors[cursor[a]++]=b;Neighbors[cursor[b]++]=a;if(e.Value!=2)Locked[a]=Locked[b]=true;}
   box=Rect3D.Empty;
   for(int i=0;i<n;i++)if(degree[i]>0)box.Union(points[i]);else Locked[i]=true;
   // Lock only the extrema that establish dimensions, not every coplanar vertex.
   var extrema=new[]{-1,-1,-1,-1,-1,-1};
   for(int i=0;i<n;i++)if(degree[i]>0){
    var p=points[i];
    for(int k=0;k<6;k++){
     double Value(Point3D q)=>k/2==0?q.X:k/2==1?q.Y:q.Z;
     int old=extrema[k];if(old<0||(k%2==0?Value(p)<Value(points[old]):Value(p)>Value(points[old])))extrema[k]=i;
    }
   }
   foreach(int i in extrema)if(i>=0)Locked[i]=true;
  }
  internal double[] Influence(IEnumerable<int>? seeds,double radius){
   var weight=new double[Original.Length];
   if(seeds==null){Array.Fill(weight,1);return weight;}
   if(!double.IsFinite(radius)||radius<=0)throw new ArgumentException("Enter a positive brush radius.");
   var distance=new double[weight.Length];Array.Fill(distance,double.PositiveInfinity);
   var queue=new PriorityQueue<int,double>();
   foreach(int i in seeds)if((uint)i<(uint)weight.Length&&distance[i]>0){distance[i]=0;queue.Enqueue(i,0);}
   while(queue.TryDequeue(out int a,out double d)){
    if(d>distance[a])continue;
    double u=1-d/radius;weight[a]=u*u*(3-2*u);
    for(int k=Start[a];k<Start[a+1];k++){int b=Neighbors[k];double next=d+(Original[b]-Original[a]).Length;
     if(next>=radius||next>=distance[b])continue;distance[b]=next;queue.Enqueue(b,next);}
   }
   return weight;
  }
  Point3D Bound(int i,Point3D p,double maximum){
   var v=p-Original[i];if(v.LengthSquared>maximum*maximum)p=Original[i]+v*(maximum/v.Length);
   return new Point3D(Math.Clamp(p.X,box.X,box.X+box.SizeX),Math.Clamp(p.Y,box.Y,box.Y+box.SizeY),Math.Clamp(p.Z,box.Z,box.Z+box.SizeZ));
  }
  // Reject individual dangerous displacements instead of weakening the
  // entire scan for one skinny triangle. Every accepted step preserves winding.
  internal Point3D[] Safe(Point3D[] previous,Point3D[] proposal,double maximum,double[] weight){
   for(int i=0;i<proposal.Length;i++)proposal[i]=Locked[i]||weight[i]<=0?Original[i]:Bound(i,proposal[i],maximum*weight[i]);
   var bad=new bool[proposal.Length];
   for(int pass=0;pass<6;pass++){
    Array.Clear(bad);bool any=false;
    for(int j=0;j<Triangles.Length;j+=3){
     int a=Triangles[j],b=Triangles[j+1],c=Triangles[j+2];
     var n=Vector3D.CrossProduct(previous[b]-previous[a],previous[c]-previous[a]);
     if(n.LengthSquared<1e-20)continue;
     var q=Vector3D.CrossProduct(proposal[b]-proposal[a],proposal[c]-proposal[a]);
     if(q.LengthSquared<n.LengthSquared*1e-6||Vector3D.DotProduct(n,q)<.15*Math.Sqrt(n.LengthSquared*q.LengthSquared)){bad[a]=bad[b]=bad[c]=true;any=true;}
    }
    if(!any)return proposal;
    for(int i=0;i<proposal.Length;i++)if(bad[i])proposal[i]=pass<3?previous[i]+(proposal[i]-previous[i])*.3:previous[i];
   }
   return previous;
  }
  internal Point3D[] Smooth(Point3D[] initial,double[] weight,int passes,double maximum,bool raisedOnly){
   var p=initial;
   // Use original normals to distinguish raised wrinkles from depressions.
   var referenceNormals=NurbsConnectivity.Normals(Original,Triangles);
   for(int pass=0;pass<passes;pass++){
    var normals=NurbsConnectivity.Normals(p,Triangles);var next=(Point3D[])p.Clone();
    double factor=pass%3==2?-.18:.58;
    for(int i=0;i<p.Length;i++){
     if(Locked[i]||weight[i]<=0||normals[i].LengthSquared<.5)continue;
     Vector3D delta=new();double sum=0;
     for(int k=Start[i];k<Start[i+1];k++){
      int j=Neighbors[k];var v=p[j]-p[i];
      // Inverse distance and a normal similarity floor keep fine features
      // connected without averaging across unrelated sharp folds.
      double alignment=Math.Clamp(Vector3D.DotProduct(normals[i],normals[j]),.05,1);
      double w=alignment/Math.Max((Original[j]-Original[i]).Length,1e-6);
      delta+=v*w;sum+=w;
     }
     if(sum<=0)continue;
     double d=Vector3D.DotProduct(delta/sum,normals[i]);
     if(raisedOnly&&Vector3D.DotProduct(normals[i]*d,referenceNormals[i])>=0)continue;
     next[i]=p[i]+normals[i]*(d*factor*weight[i]);
    }
    p=Safe(p,next,maximum,weight);
   }
   return p;
  }
 }
 internal static (NurbsModel model,MeshGeometry3D mesh) Nurbs(NurbsModel model,MeshGeometry3D display,double strength,double maximum,bool raisedOnly=false,IEnumerable<int>? displaySeeds=null,double radius=0){
  if(!double.IsFinite(strength)||strength<=0||strength>100||!double.IsFinite(maximum)||maximum<=0)throw new ArgumentException("Invalid smoothing strength or correction limit.");
  var connection=new NurbsConnectivity(model,display);
  var fine=new Graph(connection.Points,connection.Triangles);
  List<int>? seedNodes=null;
  if(displaySeeds!=null){seedNodes=new List<int>();foreach(int i in displaySeeds)if((uint)i<(uint)connection.DisplayToNode.Length)seedNodes.Add(connection.DisplayToNode[i]);}
  var influence=fine.Influence(seedNodes,radius);
  var coarse=connection.Coarse();var coarseGraph=new Graph(coarse.points,coarse.triangles);
  var coarseWeight=new double[coarse.points.Length];
  for(int i=0;i<coarseWeight.Length;i++)coarseWeight[i]=influence[coarse.original[i]];
  int passes=Math.Max(1,(int)Math.Ceiling(strength*.36));
  var coarseSmoothed=coarseGraph.Smooth(coarse.points,coarseWeight,passes,maximum,raisedOnly);
  // Transfer the broader-scale corner corrections continuously to edge/interior
  // samples, then fair the connected fine grid to remove local ripples.
  var proposal=(Point3D[])connection.Points.Clone();
  for(int f=0;f<coarse.faceCorners.Length;f++){
   var c=coarse.faceCorners[f];var a=coarseSmoothed[c[0]]-coarse.points[c[0]];var b=coarseSmoothed[c[1]]-coarse.points[c[1]];
   var d=coarseSmoothed[c[2]]-coarse.points[c[2]];var e=coarseSmoothed[c[3]]-coarse.points[c[3]];
   for(int u=0;u<4;u++)for(int v=0;v<4;v++){
    int i=connection.DisplayToNode[16*f+4*u+v];double x=u/3.0,y=v/3.0;
    proposal[i]=connection.Points[i]+((1-x)*(1-y)*a+x*(1-y)*b+x*y*d+(1-x)*y*e);
   }
  }
  var initial=fine.Safe(connection.Points,proposal,maximum,influence);
  var smoothed=fine.Smooth(initial,influence,Math.Max(1,(int)Math.Ceiling(strength*.14)),maximum,raisedOnly);
  var updated=connection.ApplyDisplacements(model,smoothed);
  return (updated,updated.Display());
 }
 // Signed relief in millimeters, propagated geodesically over stitched patch samples.
 // Unlike smoothing, relief intentionally changes local dimensions. Seams share displacements.
 internal static (NurbsModel model,MeshGeometry3D mesh) Displace(NurbsModel model,MeshGeometry3D display,IEnumerable<int> displaySeeds,double radius,double millimeters){
  if(!double.IsFinite(millimeters)||Math.Abs(millimeters)<1e-10)throw new ArgumentException("Enter a nonzero signed displacement.");
  var connection=new NurbsConnectivity(model,display);var graph=new Graph(connection.Points,connection.Triangles);
  var seeds=new List<int>();foreach(int i in displaySeeds)if((uint)i<(uint)connection.DisplayToNode.Length)seeds.Add(connection.DisplayToNode[i]);
  var weight=graph.Influence(seeds,radius);var normals=NurbsConnectivity.Normals(connection.Points,connection.Triangles);
  var moved=(Point3D[])connection.Points.Clone();for(int i=0;i<moved.Length;i++)moved[i]+=normals[i]*(millimeters*weight[i]);
  var output=connection.ApplyDisplacements(model,moved);return (output,output.Display());
 }
 // Mesh-only legacy surface: topology is already indexed; keep vertex IDs.
 internal static MeshGeometry3D Mesh(MeshGeometry3D mesh,double strength,double maximum,bool raisedOnly=false,IEnumerable<int>? seeds=null,double radius=0){
  var p=new Point3D[mesh.Positions.Count];mesh.Positions.CopyTo(p,0);var t=new int[mesh.TriangleIndices.Count];mesh.TriangleIndices.CopyTo(t,0);
  var graph=new Graph(p,t);var weight=graph.Influence(seeds,radius);
  var output=graph.Smooth(p,weight,Math.Max(1,(int)Math.Ceiling(strength*.5)),maximum,raisedOnly);
  var result=NurbsConnectivity.MakeMesh(output,t);foreach(var uv in mesh.TextureCoordinates)result.TextureCoordinates.Add(uv);
  result.Freeze();return result;
 }
}
