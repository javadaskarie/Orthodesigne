using System;
using System.Collections.Generic;
using System.Windows.Media.Media3D;
namespace OrthoDesign;
internal sealed class SurfaceTriangleIndex {
 readonly Point3D[] points;
 readonly int[] triangles,ids;
 readonly Point3D[] centers;
 sealed class Node {internal Rect3D Box;internal Node? Left,Right;internal int Start,Count;}
 readonly Node root;
 internal SurfaceTriangleIndex(MeshGeometry3D mesh){
  points=new Point3D[mesh.Positions.Count];mesh.Positions.CopyTo(points,0);
  triangles=new int[mesh.TriangleIndices.Count];mesh.TriangleIndices.CopyTo(triangles,0);
  ids=new int[triangles.Length/3];
  if(ids.Length==0)throw new ArgumentException("Empty reference");
  centers=new Point3D[ids.Length];
  for(int i=0;i<ids.Length;i++){ids[i]=i;var a=P(i,0);var b=P(i,1);var c=P(i,2);centers[i]=a+((b-a)+(c-a))/3;}
  root=Build(0,ids.Length);
 }
 Point3D P(int f,int j)=>points[triangles[3*f+j]];
 double Center(int f,int axis){var p=centers[f];return axis==0?p.X:axis==1?p.Y:p.Z;}
 // Median partition in linear expected time, rather than sorting each subtree.
 void Partition(int lo,int hi,int middle,int axis){
  while(lo<hi){
   double pivot=Center(ids[lo+(hi-lo)/2],axis);int i=lo,j=hi;
   while(i<=j){
    while(i<=hi&&Center(ids[i],axis)<pivot)i++;
    while(j>=lo&&Center(ids[j],axis)>pivot)j--;
    if(i<=j){(ids[i],ids[j])=(ids[j],ids[i]);i++;j--;}
   }
   if(middle<=j)hi=j;else if(middle>=i)lo=i;else return;
  }
 }
 Node Build(int start,int count){
  var box=Rect3D.Empty;
  for(int i=start;i<start+count;i++)for(int j=0;j<3;j++)box.Union(P(ids[i],j));
  var n=new Node{Box=box,Start=start,Count=count};if(count<=12)return n;
  int axis=box.SizeX>=box.SizeY&&box.SizeX>=box.SizeZ?0:box.SizeY>=box.SizeZ?1:2;
  int half=count/2;Partition(start,start+count-1,start+half,axis);
  n.Left=Build(start,half);n.Right=Build(start+half,count-half);return n;
 }
 static double Lower(Rect3D b,Point3D q){double x=Math.Max(0,Math.Max(b.X-q.X,q.X-b.X-b.SizeX)),y=Math.Max(0,Math.Max(b.Y-q.Y,q.Y-b.Y-b.SizeY)),z=Math.Max(0,Math.Max(b.Z-q.Z,q.Z-b.Z-b.SizeZ));return x*x+y*y+z*z;}
 static Point3D Edge(Point3D q,Point3D a,Point3D b){var v=b-a;double l=v.LengthSquared;return a+v*(l>0?Math.Clamp(Vector3D.DotProduct(q-a,v)/l,0,1):0);}
 static void Test(Point3D q,Point3D p,ref double best,ref Point3D result){double d=(p-q).LengthSquared;if(d<best){best=d;result=p;}}
 void Visit(Node n,Point3D q,ref double best,ref Point3D result){
  if(Lower(n.Box,q)>=best)return;
  if(n.Left!=null&&n.Right!=null){
   var a=n.Left;var b=n.Right;if(Lower(a.Box,q)>Lower(b.Box,q))(a,b)=(b,a);
   Visit(a,q,ref best,ref result);Visit(b,q,ref best,ref result);return;
  }
  for(int i=n.Start;i<n.Start+n.Count;i++){
   int f=ids[i];var a=P(f,0);var b=P(f,1);var c=P(f,2);
   // Project onto the triangle interior first. Fall back to its segments.
   var normal=Vector3D.CrossProduct(b-a,c-a);double nn=normal.LengthSquared;
   if(nn>1e-24){
    var p=q-normal*(Vector3D.DotProduct(q-a,normal)/nn);
    if(Vector3D.DotProduct(Vector3D.CrossProduct(b-a,p-a),normal)>=0&&Vector3D.DotProduct(Vector3D.CrossProduct(c-b,p-b),normal)>=0&&Vector3D.DotProduct(Vector3D.CrossProduct(a-c,p-c),normal)>=0){Test(q,p,ref best,ref result);continue;}
   }
   Test(q,Edge(q,a,b),ref best,ref result);Test(q,Edge(q,b,c),ref best,ref result);Test(q,Edge(q,c,a),ref best,ref result);
  }
 }
 internal Point3D Closest(Point3D q){double best=double.PositiveInfinity;Point3D result=q;Visit(root,q,ref best,ref result);return result;}
}
