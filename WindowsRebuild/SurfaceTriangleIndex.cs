using System;
using System.Collections.Generic;
using System.Windows.Media.Media3D;
namespace OrthoDesign;
internal sealed class SurfaceTriangleIndex {
 readonly MeshGeometry3D mesh;
 readonly int[] ids;
 sealed class Node {internal Rect3D Box;internal Node? Left,Right;internal int Start,Count;}
 readonly Node root;
 internal SurfaceTriangleIndex(MeshGeometry3D mesh){this.mesh=mesh;ids=new int[mesh.TriangleIndices.Count/3];if(ids.Length==0)throw new ArgumentException("Empty reference");for(int i=0;i<ids.Length;i++)ids[i]=i;root=Build(0,ids.Length);}
 Point3D P(int f,int j)=>mesh.Positions[mesh.TriangleIndices[3*f+j]];
 double Center(int f,int axis){double V(Point3D p)=>axis==0?p.X:axis==1?p.Y:p.Z;return (V(P(f,0))+V(P(f,1))+V(P(f,2)))/3;}
 Node Build(int start,int count){var box=Rect3D.Empty;for(int i=start;i<start+count;i++)for(int j=0;j<3;j++)box.Union(P(ids[i],j));var n=new Node{Box=box,Start=start,Count=count};if(count<=12)return n;int axis=box.SizeX>=box.SizeY&&box.SizeX>=box.SizeZ?0:box.SizeY>=box.SizeZ?1:2;Array.Sort(ids,start,count,Comparer<int>.Create((a,b)=>Center(a,axis).CompareTo(Center(b,axis))));int half=count/2;n.Left=Build(start,half);n.Right=Build(start+half,count-half);return n;}
 static double Lower(Rect3D b,Point3D q){double x=Math.Max(0,Math.Max(b.X-q.X,q.X-b.X-b.SizeX)),y=Math.Max(0,Math.Max(b.Y-q.Y,q.Y-b.Y-b.SizeY)),z=Math.Max(0,Math.Max(b.Z-q.Z,q.Z-b.Z-b.SizeZ));return x*x+y*y+z*z;}
 internal Point3D Closest(Point3D q){double best=double.PositiveInfinity;Point3D result=q;
 void Test(Point3D p){double d=(p-q).LengthSquared;if(d<best){best=d;result=p;}}
 void Edge(Point3D a,Point3D b){var v=b-a;double l=v.LengthSquared;Test(a+v*(l>0?Math.Clamp(Vector3D.DotProduct(q-a,v)/l,0,1):0));}
 void Visit(Node n){if(Lower(n.Box,q)>=best)return;if(n.Left!=null&&n.Right!=null){var a=n.Left;var b=n.Right;if(Lower(a.Box,q)>Lower(b.Box,q))(a,b)=(b,a);Visit(a);Visit(b);return;}
 for(int i=n.Start;i<n.Start+n.Count;i++){int f=ids[i];var a=P(f,0);var b=P(f,1);var c=P(f,2);Edge(a,b);Edge(b,c);Edge(c,a);var normal=Vector3D.CrossProduct(b-a,c-a);double nn=normal.LengthSquared;if(nn<=1e-24)continue;var p=q-normal*(Vector3D.DotProduct(q-a,normal)/nn);if(Vector3D.DotProduct(Vector3D.CrossProduct(b-a,p-a),normal)>=0&&Vector3D.DotProduct(Vector3D.CrossProduct(c-b,p-b),normal)>=0&&Vector3D.DotProduct(Vector3D.CrossProduct(a-c,p-c),normal)>=0)Test(p);}}
 Visit(root);return result;}
}
