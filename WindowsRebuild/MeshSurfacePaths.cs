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
 // Bend-aware routing on directed mesh edges. Endpoints stay fixed.
 internal List<int> SmoothPath(int start,int end,double strength){
 if(strength<=0||start==end)return Path(start,end);
 strength=Math.Clamp(strength,0,1);
 var initial=(-1,start);
 var costs=new Dictionary<(int,int),double>{{initial,0}};
 var previous=new Dictionary<(int,int),(int,int)>();
 var queue=new PriorityQueue<(int,int),double>();queue.Enqueue(initial,0);
 while(queue.TryDequeue(out var state,out double cost)){
 if(cost>costs[state])continue;
 int a=state.Item1,b=state.Item2;
 if(b==end){var result=new List<int>();var cursor=state;while(true){result.Add(cursor.Item2);if(cursor==initial)break;cursor=previous[cursor];}result.Reverse();return FairEdges(result,strength);}
 foreach(int c in neighbors[b]){
 if(c==a||c==b)continue;
 var outgoing=mesh.Positions[c]-mesh.Positions[b];double length=outgoing.Length;if(length<1e-12)continue;
 double penalty=0;
 if(a>=0){var incoming=mesh.Positions[b]-mesh.Positions[a];double l=incoming.Length;if(l>1e-12){double cosine=Math.Clamp(Vector3D.DotProduct(incoming,outgoing)/(l*length),-1,1);penalty=12*strength*strength*Math.Min(l,length)*(1-cosine);}}
 var next=(b,c);double value=cost+length+penalty;
 if(costs.TryGetValue(next,out double old)&&old<=value)continue;
 costs[next]=value;previous[next]=state;queue.Enqueue(next,value);
 }
 }
 throw new InvalidOperationException("Disconnected surface.");
 }
 // Local topology-preserving fairing: only replace a corner by an existing mesh edge or a shared neighbor.
 List<int> FairEdges(List<int> path,double strength){
 var used=new HashSet<int>(path);
 double Energy(int a,int b,int c){var u=mesh.Positions[b]-mesh.Positions[a];var v=mesh.Positions[c]-mesh.Positions[b];double l=u.Length,m=v.Length;if(l<1e-12||m<1e-12)return double.PositiveInfinity;return l+m+12*strength*strength*Math.Min(l,m)*(1-Math.Clamp(Vector3D.DotProduct(u,v)/(l*m),-1,1));}
 for(int pass=0;pass<Math.Max(1,(int)(strength*8));pass++){bool changed=false;for(int i=1;i<path.Count-1;i++){int a=path[i-1],b=path[i],c=path[i+1];double best=Energy(a,b,c);int chosen=b;foreach(int q in neighbors[a]){if(used.Contains(q)||!neighbors[c].Contains(q))continue;double score=Energy(a,q,c);if(i>1)score+=Energy(path[i-2],a,q)-Energy(path[i-2],a,b);if(i+2<path.Count)score+=Energy(q,c,path[i+2])-Energy(b,c,path[i+2]);if(score<best-1e-9){best=score;chosen=q;}}if(chosen!=b){used.Remove(b);used.Add(chosen);path[i]=chosen;changed=true;}}if(!changed)break;}
 return path;
 }
 // The selected seed face determines which side of the closed edge path is extracted.
 // Locate the selected side on the refined curve mesh, not the original scan indices.
 internal MeshGeometry3D ExtractAt(IReadOnlyList<int> loop,Point3D point){
 var t=mesh.TriangleIndices;int seed=-1;double best=double.PositiveInfinity;
 for(int i=0;i<t.Count;i+=3){
 var a=mesh.Positions[t[i]];var u=mesh.Positions[t[i+1]]-a;var v=mesh.Positions[t[i+2]]-a;var w=point-a;
 double uu=u.LengthSquared,vv=v.LengthSquared,uv=Vector3D.DotProduct(u,v),wu=Vector3D.DotProduct(w,u),wv=Vector3D.DotProduct(w,v),den=uu*vv-uv*uv;
 if(den<=1e-20)continue;
 double y=(vv*wu-uv*wv)/den,z=(uu*wv-uv*wu)/den;
 if(y< -1e-8||z< -1e-8||y+z>1+1e-8)continue;
 double distance=(w-y*u-z*v).LengthSquared;
 if(distance<best){best=distance;seed=i/3;}
 }
 if(seed<0||best>1e-10)throw new InvalidOperationException("Select a point on the curve reference surface.");
 return Extract(loop,seed);
 }
 // Resolve the selected patch on the original mesh first, then transfer its
 // exact topology to an automatically fair reference surface.
 internal MeshGeometry3D ExtractSmoothAt(IReadOnlyList<int> loop,Point3D point){
 var raw=ExtractAt(loop,point);
 // Fair the full reference before trimming, so the curve boundary is not
 // locked to small scan artifacts. Preserve vertex IDs and connectivity.
 var reference=SurfaceSmoothing.Smooth(mesh,100,true);
 var index=new Dictionary<Point3D,int>();
 for(int i=0;i<mesh.Positions.Count;i++){
 if(!index.ContainsKey(mesh.Positions[i]))index.Add(mesh.Positions[i],i);
 }
 var result=new MeshGeometry3D();
 foreach(var p in raw.Positions)result.Positions.Add(reference.Positions[index[p]]);
 foreach(int i in raw.TriangleIndices)result.TriangleIndices.Add(i);
 for(int i=0;i<result.TriangleIndices.Count;i+=3){
 int a=result.TriangleIndices[i],b=result.TriangleIndices[i+1],c=result.TriangleIndices[i+2];
 var before=Vector3D.CrossProduct(raw.Positions[b]-raw.Positions[a],raw.Positions[c]-raw.Positions[a]);
 var after=Vector3D.CrossProduct(result.Positions[b]-result.Positions[a],result.Positions[c]-result.Positions[a]);
 if(after.LengthSquared<1e-20||Vector3D.DotProduct(before,after)<=0)
 throw new InvalidOperationException("Automatic fairing would invert or collapse a surface triangle.");
 }
 return result;
 }
 internal MeshGeometry3D Extract(IReadOnlyList<int> loop,int seedFace){
 if(loop.Count<4||loop[0]!=loop[loop.Count-1])throw new ArgumentException("Explicitly closed path required.");
 var barrier=new HashSet<(int,int)>();var vertices=new HashSet<int>();int count=loop.Count;
 if(loop[0]==loop[count-1])count--;
 for(int i=0;i<count;i++){int a=loop[i],b=loop[(i+1)%count];var k=Edge(a,b);if(!vertices.Add(a)||!faces.ContainsKey(k)||!barrier.Add(k))throw new ArgumentException("Path must be a simple mesh edge loop.");}
 var t=mesh.TriangleIndices;if(seedFace<0||seedFace>=t.Count/3)throw new ArgumentOutOfRangeException(nameof(seedFace));
 var visited=new HashSet<int>{seedFace};var queue=new Queue<int>();queue.Enqueue(seedFace);
 while(queue.Count>0){int f=queue.Dequeue();for(int j=0;j<3;j++){var k=Edge(t[3*f+j],t[3*f+(j+1)%3]);if(barrier.Contains(k))continue;foreach(int other in faces[k])if(visited.Add(other))queue.Enqueue(other);}}
 foreach(var k in barrier){int inside=0;foreach(int f in faces[k])if(visited.Contains(f))inside++;if(inside!=1)throw new InvalidOperationException("Loop does not separate a valid patch.");}
 if(visited.Count==0||visited.Count==t.Count/3)throw new InvalidOperationException("Curve must separate a surface patch.");
 var result=new MeshGeometry3D();var map=new Dictionary<int,int>();
 foreach(int f in visited)for(int j=0;j<3;j++){int a=t[3*f+j];if(!map.TryGetValue(a,out int b)){b=result.Positions.Count;map[a]=b;result.Positions.Add(mesh.Positions[a]);}result.TriangleIndices.Add(b);}
 return result;
 }
}
