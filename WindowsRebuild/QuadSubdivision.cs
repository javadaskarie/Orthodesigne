using System;
using System.Collections.Generic;
using System.Windows.Media.Media3D;
namespace OrthoDesign;
// Independent editable quad control cage; tessellation is derived, not authoritative.
internal sealed class QuadSubdivision {
 internal readonly Point3D[] Points;
 internal readonly int[][] Faces;
 internal QuadSubdivision(Point3D[] points,int[][] faces){
 Points=(Point3D[])points.Clone();Faces=new int[faces.Length][];
 for(int i=0;i<faces.Length;i++){var f=faces[i];if(f.Length!=4||new HashSet<int>(f).Count!=4)throw new ArgumentException("Expected distinct quad corners.");foreach(int v in f)if(v<0||v>=Points.Length)throw new ArgumentException("Invalid control index.");Faces[i]=(int[])f.Clone();}
 }
 internal QuadSubdivision WithControl(int index,Point3D position){var p=(Point3D[])Points.Clone();p[index]=position;return new QuadSubdivision(p,Faces);}
 static (int,int) Key(int a,int b)=>(Math.Min(a,b),Math.Max(a,b));
 internal QuadSubdivision Refine(){
 var edges=new Dictionary<(int,int),List<int>>();
 var incident=new List<int>[Points.Length];var adjacent=new HashSet<int>[Points.Length];var boundary=new List<int>[Points.Length];
 for(int i=0;i<Points.Length;i++){incident[i]=new List<int>();adjacent[i]=new HashSet<int>();boundary[i]=new List<int>();}
 var centers=new Vector3D[Faces.Length];
 for(int i=0;i<Faces.Length;i++){var f=Faces[i];foreach(int v in f){incident[v].Add(i);centers[i]+=(Vector3D)Points[v]/4;}
 for(int j=0;j<4;j++){int a=f[j],b=f[(j+1)%4];var k=Key(a,b);if(!edges.TryGetValue(k,out var list))edges[k]=list=new List<int>();list.Add(i);if(list.Count>2)throw new InvalidOperationException("Non-manifold cage edge.");adjacent[a].Add(b);adjacent[b].Add(a);}}
 foreach(var e in edges)if(e.Value.Count==1){boundary[e.Key.Item1].Add(e.Key.Item2);boundary[e.Key.Item2].Add(e.Key.Item1);}
 var output=new List<Point3D>();
 for(int i=0;i<Points.Length;i++){
 var p=(Vector3D)Points[i];int n=incident[i].Count;
 if(n==0){output.Add(Points[i]);continue;}
 if(boundary[i].Count!=0){if(boundary[i].Count!=2)throw new InvalidOperationException("Invalid cage boundary.");output.Add((Point3D)((6*p+(Vector3D)Points[boundary[i][0]]+(Vector3D)Points[boundary[i][1]])/8));continue;}
 if(adjacent[i].Count!=n)throw new InvalidOperationException("Invalid interior cage vertex.");
 Vector3D f=new(),r=new();foreach(int j in incident[i])f+=centers[j]/n;foreach(int j in adjacent[i])r+=(p+(Vector3D)Points[j])/(2*n);
 output.Add((Point3D)((f+2*r+(n-3)*p)/n));
 }
 var edgeIds=new Dictionary<(int,int),int>();
 foreach(var e in edges){var p=(Vector3D)Points[e.Key.Item1]+(Vector3D)Points[e.Key.Item2];if(e.Value.Count==2)p=(p+centers[e.Value[0]]+centers[e.Value[1]])/4;else p/=2;edgeIds[e.Key]=output.Count;output.Add((Point3D)p);}
 int start=output.Count;foreach(var f in centers)output.Add((Point3D)f);
 var quads=new List<int[]>();for(int i=0;i<Faces.Length;i++){var f=Faces[i];for(int j=0;j<4;j++)quads.Add(new[]{f[j],edgeIds[Key(f[j],f[(j+1)%4])],start+i,edgeIds[Key(f[(j+3)%4],f[j])]});}
 return new QuadSubdivision(output.ToArray(),quads.ToArray());
 }
 internal MeshGeometry3D Tessellate(int levels){if(levels<0||levels>5)throw new ArgumentOutOfRangeException(nameof(levels));var cage=this;for(int i=0;i<levels;i++)cage=cage.Refine();var mesh=new MeshGeometry3D();foreach(var p in cage.Points)mesh.Positions.Add(p);foreach(var f in cage.Faces){foreach(int j in new[]{0,1,2,0,2,3})mesh.TriangleIndices.Add(f[j]);}mesh.Freeze();return mesh;}
}
