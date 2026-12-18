using System;
using System.Collections.Generic;
using System.Windows.Media.Media3D;
namespace OrthoDesign;
// Local curvature indicator from adjacent face normals; lengths are in model mm.
// This is a sizing-field foundation, not a quad remesher or a fitted surface.
internal static class AdaptiveSurfaceAnalysis {
 internal static double[] TargetLengths(MeshGeometry3D mesh,double tolerance,double minLength,double maxLength) {
  if(!double.IsFinite(tolerance)||!double.IsFinite(minLength)||!double.IsFinite(maxLength)||tolerance<=0||minLength<=0||maxLength<minLength)throw new ArgumentException("Invalid reconstruction sizing parameters.");
  var p=mesh.Positions;var t=mesh.TriangleIndices;
  if(t.Count%3!=0)throw new ArgumentException("Invalid triangle list.");
  var edges=new Dictionary<(int,int),(Vector3D normal,Point3D center,int count)>();
  var curvature=new double[p.Count];
  foreach(var v in p)if(!double.IsFinite(v.X)||!double.IsFinite(v.Y)||!double.IsFinite(v.Z))throw new ArgumentException("Non-finite coordinates.");
  void Edge(int a,int b,Vector3D n,Point3D center) {
   var key=(Math.Min(a,b),Math.Max(a,b));
   if(!edges.TryGetValue(key,out var prev)){edges.Add(key,(n,center,1));return;}
   if(prev.count!=1)throw new ArgumentException("Non-manifold edge.");
   double d=(center-prev.center).Length;
   if(d<=1e-12)throw new ArgumentException("Coincident face centers.");
   double angle=Math.Acos(Math.Clamp(Vector3D.DotProduct(n,prev.normal),-1,1));
   double k=angle/d;
   curvature[a]=Math.Max(curvature[a],k);curvature[b]=Math.Max(curvature[b],k);
   edges[key]=(prev.normal,prev.center,2);
  }
  for(int i=0;i<t.Count;i+=3){
   int a=t[i],b=t[i+1],c=t[i+2];
   if((uint)a>=(uint)p.Count||(uint)b>=(uint)p.Count||(uint)c>=(uint)p.Count)throw new ArgumentException("Invalid vertex index.");
   var n=Vector3D.CrossProduct(p[b]-p[a],p[c]-p[a]);
   if(n.LengthSquared<=1e-24)throw new ArgumentException("Degenerate triangle.");
   n.Normalize();var center=p[a]+((p[b]-p[a])+(p[c]-p[a]))/3;
   Edge(a,b,n,center);Edge(b,c,n,center);Edge(c,a,n,center);
  }
  var h=new double[p.Count];
  for(int i=0;i<h.Length;i++)h[i]=curvature[i]<=1e-12?maxLength:Math.Clamp(Math.Sqrt(8*tolerance/curvature[i]),minLength,maxLength);
  // Limit adjacent target-length ratios by propagating smaller sizes.
  var neighbors=new List<int>[p.Count];for(int i=0;i<p.Count;i++)neighbors[i]=new List<int>();
  foreach(var e in edges.Keys){neighbors[e.Item1].Add(e.Item2);neighbors[e.Item2].Add(e.Item1);}
  var queue=new PriorityQueue<int,double>();for(int i=0;i<h.Length;i++)queue.Enqueue(i,h[i]);
  while(queue.TryDequeue(out int a,out double value)){
   if(value>h[a])continue;
   foreach(int b in neighbors[a])if(h[b]>h[a]*1.5){h[b]=h[a]*1.5;queue.Enqueue(b,h[b]);}
  }
  return h;
 }
}
