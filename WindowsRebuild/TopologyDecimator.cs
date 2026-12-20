using System;
using System.Collections.Generic;
using System.Windows.Media.Media3D;
namespace OrthoDesign;

// Adaptive quadric-error edge collapses, on a private indexed working mesh.
// A sweep accepts only disjoint one-rings, so adjacency stays valid until
// the next sweep. Boundary vertices and axis extrema are never removed.
internal static class TopologyDecimator {
 internal readonly record struct Tri(int A,int B,int C) {
  internal bool Has(int x)=>A==x||B==x||C==x;
  internal int Other(int a,int b)=>A!=a&&A!=b?A:B!=a&&B!=b?B:C;
 }
 struct Quadric {
  double xx,xy,xz,xw,yy,yz,yw,zz,zw,ww;
  internal void Plane(Vector3D n,double d){
   double a=n.X,b=n.Y,c=n.Z;
   xx+=a*a;xy+=a*b;xz+=a*c;xw+=a*d;yy+=b*b;yz+=b*c;yw+=b*d;zz+=c*c;zw+=c*d;ww+=d*d;
  }
  internal void Add(Quadric q){xx+=q.xx;xy+=q.xy;xz+=q.xz;xw+=q.xw;yy+=q.yy;yz+=q.yz;yw+=q.yw;zz+=q.zz;zw+=q.zw;ww+=q.ww;}
  internal double Cost(Point3D p){
   double x=p.X,y=p.Y,z=p.Z;
   return Math.Max(0,xx*x*x+yy*y*y+zz*z*z+ww+2*(xy*x*y+xz*x*z+xw*x+yz*y*z+yw*y+zw*z));
  }
 }
 readonly record struct Candidate(int Keep,int Remove,double Cost);
 static (int,int) Key(int a,int b)=>a<b?(a,b):(b,a);
 static Vector3D Normal(Tri t,Point3D[] p)=>Vector3D.CrossProduct(p[t.B]-p[t.A],p[t.C]-p[t.A]);
 internal static MeshGeometry3D Reduce(MeshGeometry3D mesh,int target,Action<int>? progress=null){
  if(target<4)throw new ArgumentOutOfRangeException(nameof(target));
  if(mesh.TriangleIndices.Count/3<=target)return mesh;
  if(mesh.TriangleIndices.Count%3!=0)throw new InvalidOperationException("Invalid triangle indices");
  // STL commonly duplicates positions; weld identical positions, never nearby ones.
  var map=new int[mesh.Positions.Count];var ids=new Dictionary<Point3D,int>();
  var vertices=new List<Point3D>();
  for(int i=0;i<map.Length;i++){
   var p=mesh.Positions[i];
   if(!double.IsFinite(p.X)||!double.IsFinite(p.Y)||!double.IsFinite(p.Z))throw new InvalidOperationException("Invalid scan coordinate");
   if(!ids.TryGetValue(p,out int v)){v=vertices.Count;ids.Add(p,v);vertices.Add(p);}map[i]=v;
  }
  var points=vertices.ToArray();int n=points.Length;
  var quadrics=new Quadric[n];var locked=new bool[n];
  var faces=new List<Tri>(mesh.TriangleIndices.Count/3);
  var counts=new Dictionary<(int,int),int>();
  var seen=new HashSet<(int,int,int)>();
  void Edge(int a,int b){var k=Key(a,b);counts.TryGetValue(k,out int c);counts[k]=c+1;}
  for(int i=0;i<mesh.TriangleIndices.Count;i+=3){
   int a=map[mesh.TriangleIndices[i]],b=map[mesh.TriangleIndices[i+1]],c=map[mesh.TriangleIndices[i+2]];
   if(a==b||b==c||c==a)continue;
   var t=new Tri(a,b,c);var normal=Normal(t,points);
   if(normal.LengthSquared<1e-20)continue;
   int lo=Math.Min(a,Math.Min(b,c)),hi=Math.Max(a,Math.Max(b,c));
   if(!seen.Add((lo,a+b+c-lo-hi,hi)))continue;
   faces.Add(t);Edge(a,b);Edge(b,c);Edge(c,a);
   normal.Normalize();double d=-Vector3D.DotProduct(normal,(Vector3D)points[a]);
   quadrics[a].Plane(normal,d);quadrics[b].Plane(normal,d);quadrics[c].Plane(normal,d);
  }
  if(faces.Count==0)throw new InvalidOperationException("No valid scan triangles");
  foreach(var e in counts){
   if(e.Value>2)throw new InvalidOperationException("Non-manifold scan edge: repair before reconstruction");
   if(e.Value==1){locked[e.Key.Item1]=true;locked[e.Key.Item2]=true;}
  }
  // Use referenced extrema only, so unreferenced input points cannot affect topology.
  var extrema=new int[]{-1,-1,-1,-1,-1,-1};
  void Extrema(int a){
   var p=points[a];
   for(int k=0;k<6;k++){
    double V(Point3D q)=>k/2==0?q.X:k/2==1?q.Y:q.Z;
    int old=extrema[k];if(old<0||(k%2==0?V(p)<V(points[old]):V(p)>V(points[old])))extrema[k]=a;
   }
  }
  foreach(var f in faces){Extrema(f.A);Extrema(f.B);Extrema(f.C);}
  foreach(int a in extrema)if(a>=0)locked[a]=true;
  // Release large temporary tables before the repeated adjacency sweeps.
  counts.Clear();counts.TrimExcess();seen.Clear();seen.TrimExcess();ids.Clear();ids.TrimExcess();
  var degree=new int[n];var start=new int[n+1];var cursor=new int[n];
  var blocked=new bool[n];var replacement=new int[n];var marks=new int[n];var common=new int[n];
  int stamp=0;
  for(int pass=0;faces.Count>target&&pass<100;pass++){
   Array.Clear(degree);Array.Clear(blocked);
   foreach(var t in faces){degree[t.A]++;degree[t.B]++;degree[t.C]++;}
   start[0]=0;for(int i=0;i<n;i++){start[i+1]=start[i]+degree[i];cursor[i]=start[i];replacement[i]=i;}
   var incident=new int[start[n]];
   for(int i=0;i<faces.Count;i++){var t=faces[i];incident[cursor[t.A]++]=i;incident[cursor[t.B]++]=i;incident[cursor[t.C]++]=i;}
   var candidates=new List<Candidate>(faces.Count*3/2);
   void Offer(int a,int b){
    // Consistently oriented interior edges occur once in each orientation.
    // An inconsistent edge may be skipped; it will never be collapsed unsafely.
    if(a>=b||locked[a]||locked[b]||degree[a]>48||degree[b]>48)return;
    var q=quadrics[a];q.Add(quadrics[b]);
    double ca=q.Cost(points[a]),cb=q.Cost(points[b]);
    double priority=Math.Min(ca,cb)+1e-4*(points[a]-points[b]).LengthSquared;
    candidates.Add(ca<=cb?new(a,b,priority):new(b,a,priority));
   }
   foreach(var t in faces){Offer(t.A,t.B);Offer(t.B,t.C);Offer(t.C,t.A);}
   candidates.Sort(static (a,b)=>a.Cost.CompareTo(b.Cost));
   bool Valid(int a,int b){
    // Strict link condition: an interior edge must have exactly its two
    // opposite vertices in the intersection of the endpoint one-rings.
    int s=++stamp,edgeCount=0,opposite1=-1,opposite2=-1;
    for(int i=start[a];i<start[a+1];i++){
     var t=faces[incident[i]];
     marks[t.A]=marks[t.B]=marks[t.C]=s;
     if(t.Has(b)){if(edgeCount==0)opposite1=t.Other(a,b);else opposite2=t.Other(a,b);edgeCount++;}
    }
    if(edgeCount!=2||opposite1==opposite2)return false;
    int shared=0;
    bool Neighbor(int v){
     if(v==a||v==b||marks[v]!=s||common[v]==s)return true;
     common[v]=s;shared++;return v==opposite1||v==opposite2;
    }
    for(int i=start[b];i<start[b+1];i++){
     var t=faces[incident[i]];
     if(!Neighbor(t.A)||!Neighbor(t.B)||!Neighbor(t.C))return false;
    }
    if(shared!=2)return false;
    // The tetrahedron case also has a common link edge: collapsing it
    // would create duplicate triangles. Reject that case explicitly.
    bool HasOppositePair(int v){
     for(int i=start[v];i<start[v+1];i++){var t=faces[incident[i]];if(t.Has(opposite1)&&t.Has(opposite2))return true;}
     return false;
    }
    if(HasOppositePair(a)&&HasOppositePair(b))return false;
    // Keep all surviving triangles nondegenerate and reject normal flips.
    for(int i=start[b];i<start[b+1];i++){
     var t=faces[incident[i]];if(t.Has(a))continue;
     var next=new Tri(t.A==b?a:t.A,t.B==b?a:t.B,t.C==b?a:t.C);
     var oldN=Normal(t,points);var newN=Normal(next,points);
     double oldLen=oldN.LengthSquared,newLen=newN.LengthSquared;
     if(newLen<Math.Max(1e-20,oldLen*1e-6))return false;
     if(Vector3D.DotProduct(oldN,newN)<0.5*Math.Sqrt(oldLen*newLen))return false;
    }
    return true;
   }
   int removed=0;
   foreach(var e in candidates){
    if(faces.Count-removed<=target)break;
    int a=e.Keep,b=e.Remove;if(blocked[a]||blocked[b])continue;
    if(!Valid(a,b)){if(Valid(b,a))(a,b)=(b,a);else continue;}
    replacement[b]=a;quadrics[a].Add(quadrics[b]);removed+=2;
    void Block(int v){for(int i=start[v];i<start[v+1];i++){var t=faces[incident[i]];blocked[t.A]=blocked[t.B]=blocked[t.C]=true;}}
    Block(a);Block(b);
   }
   if(removed==0)break;
   int write=0;
   for(int i=0;i<faces.Count;i++){
    var t=faces[i];int a=replacement[t.A],b=replacement[t.B],c=replacement[t.C];
    if(a==b||b==c||c==a)continue;
    faces[write++]=new Tri(a,b,c);
   }
   faces.RemoveRange(write,faces.Count-write);progress?.Invoke(faces.Count);
  }
  // A protected boundary, disconnected islands, or fine features may prevent
  // the exact budget. Never force an unsafe collapse or return an empty mesh.
  var result=new MeshGeometry3D();Array.Fill(replacement,-1);
  int Index(int a){if(replacement[a]<0){replacement[a]=result.Positions.Count;result.Positions.Add(points[a]);}return replacement[a];}
  foreach(var t in faces){result.TriangleIndices.Add(Index(t.A));result.TriangleIndices.Add(Index(t.B));result.TriangleIndices.Add(Index(t.C));}
  result.Freeze();return result;
 }
}
