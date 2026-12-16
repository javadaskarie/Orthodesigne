using System;
using System.Collections.Generic;
using System.Windows.Media.Media3D;
namespace OrthoDesign;
internal sealed class MeshSurfacePaths {
 readonly MeshGeometry3D mesh;
 readonly HashSet<int>[] neighbors;
 readonly Dictionary<(int,int),List<int>> faces=new();
 static (int,int) Edge(int a,int b)=>(Math.Min(a,b),Math.Max(a,b));
 internal MeshSurfacePaths(MeshGeometry3D source){
 mesh=source;neighbors=new HashSet<int>[mesh.Positions.Count];
 for(int i=0;i<neighbors.Length;i++)neighbors[i]=new HashSet<int>();
 var t=mesh.TriangleIndices;
 for(int i=0;i<t.Count;i+=3){Add(t[i],t[i+1],i/3);Add(t[i+1],t[i+2],i/3);Add(t[i+2],t[i],i/3);}
 }
 void Add(int a,int b,int f){neighbors[a].Add(b);neighbors[b].Add(a);var k=Edge(a,b);if(!faces.TryGetValue(k,out var list))faces[k]=list=new List<int>();list.Add(f);}
 internal List<int> Path(int start,int end){
 var d=new double[neighbors.Length];Array.Fill(d,double.PositiveInfinity);var prev=new int[d.Length];Array.Fill(prev,-1);
 var queue=new PriorityQueue<int,double>();d[start]=0;queue.Enqueue(start,0);
 while(queue.TryDequeue(out int a,out double cost)){if(cost>d[a])continue;if(a==end)break;foreach(int b in neighbors[a]){double v=cost+(mesh.Positions[a]-mesh.Positions[b]).Length;if(v>=d[b])continue;d[b]=v;prev[b]=a;queue.Enqueue(b,v);}}
 if(double.IsPositiveInfinity(d[end]))throw new InvalidOperationException("Disconnected surface.");
 var path=new List<int>();for(int p=end;p!=-1;p=prev[p])path.Add(p);path.Reverse();
 // Remove intermediate corners only when the replacement is an existing mesh edge.
 // The user-selected endpoints remain fixed.
 for(int i=1;i<path.Count-1;){
 if(neighbors[path[i-1]].Contains(path[i+1])){path.RemoveAt(i);if(i>1)i--;}
 else i++;
 }
 return path;
 }
 // The selected seed face determines which side of the closed edge path is extracted.
 internal MeshGeometry3D Extract(IReadOnlyList<int> loop,int seedFace){
 if(loop.Count<3)throw new ArgumentException("Closed path required.");
 var barrier=new HashSet<(int,int)>();var vertices=new HashSet<int>();int count=loop.Count;
 if(loop[0]==loop[count-1])count--;
 for(int i=0;i<count;i++){int a=loop[i],b=loop[(i+1)%count];var k=Edge(a,b);if(!vertices.Add(a)||!faces.ContainsKey(k)||!barrier.Add(k))throw new ArgumentException("Path must be a simple mesh edge loop.");}
 var t=mesh.TriangleIndices;if(seedFace<0||seedFace>=t.Count/3)throw new ArgumentOutOfRangeException(nameof(seedFace));
 var visited=new HashSet<int>{seedFace};var queue=new Queue<int>();queue.Enqueue(seedFace);
 while(queue.Count>0){int f=queue.Dequeue();for(int j=0;j<3;j++){var k=Edge(t[3*f+j],t[3*f+(j+1)%3]);if(barrier.Contains(k))continue;foreach(int other in faces[k])if(visited.Add(other))queue.Enqueue(other);}}
 foreach(var k in barrier){int inside=0;foreach(int f in faces[k])if(visited.Contains(f))inside++;if(inside!=1)throw new InvalidOperationException("Loop does not separate a valid patch.");}
 var result=new MeshGeometry3D();var map=new Dictionary<int,int>();
 foreach(int f in visited)for(int j=0;j<3;j++){int a=t[3*f+j];if(!map.TryGetValue(a,out int b)){b=result.Positions.Count;map[a]=b;result.Positions.Add(mesh.Positions[a]);}result.TriangleIndices.Add(b);}
 return result;
 }
}
