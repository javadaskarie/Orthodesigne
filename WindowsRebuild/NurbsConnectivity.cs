using System;
using System.Collections.Generic;
using System.Windows.Media.Media3D;
namespace OrthoDesign;

// A patch has a 4x4 display grid. Keep display indices stable for picking,
// while sharing the corner/edge samples through the authoritative face IDs.
// Never weld nearby points: two separate surfaces can be arbitrarily close.
internal sealed class NurbsConnectivity {
 internal readonly Point3D[] Points;
 internal readonly int[] DisplayToNode,Triangles;
 readonly int[][] corners;
 readonly List<int[]> faces;
 internal readonly record struct Key(int A,int B,int K);
 internal static Key? BoundaryKey(int[] f,int u,int v){
  int a,b,k;
  if(v==0){a=f[0];b=f[1];k=u;}
  else if(u==3){a=f[1];b=f[2];k=v;}
  else if(v==3){a=f[2];b=f[3];k=3-u;}
  else if(u==0){a=f[3];b=f[0];k=3-v;}
  else return null;
  if(k==0||a==b){b=a;k=0;}else if(k==3){a=b;k=0;}
  else if(a>b){(a,b)=(b,a);k=3-k;}
  return new Key(a,b,k);
 }
 internal NurbsConnectivity(NurbsModel model,MeshGeometry3D? display=null){
  faces=model.Faces;
  if(faces.Count!=model.Tiles.Count||display!=null&&display.Positions.Count!=16*faces.Count)
   throw new InvalidOperationException("NURBS display and control topology differ.");
  var p=new List<Point3D>();var edges=new Dictionary<Key,int>();
  DisplayToNode=new int[16*faces.Count];corners=new int[faces.Count][];
  var t=new List<int>(54*faces.Count);
  int Shared(Key key,Point3D position){
   if(!edges.TryGetValue(key,out int id)){id=p.Count;p.Add(position);edges.Add(key,id);}
   else if((p[id]-position).Length>1e-4)throw new InvalidOperationException("NURBS seam has a geometric gap; undo the last control edit.");
   return id;
  }
  for(int f=0;f<faces.Count;f++){
   var face=faces[f];if(face.Length!=4)throw new InvalidOperationException("Invalid patch topology.");
   int start=f*16;
   for(int u=0;u<4;u++)for(int v=0;v<4;v++){
    int i=start+4*u+v;
    var point=display!=null?display.Positions[i]:model.Tiles[f].Evaluate(u/3.0,v/3.0);
    int id;
    var key=BoundaryKey(face,u,v);
    if(key.HasValue)id=Shared(key.Value,point);
    else{id=p.Count;p.Add(point);}
    DisplayToNode[i]=id;
   }
   corners[f]=new[]{DisplayToNode[start],DisplayToNode[start+12],DisplayToNode[start+15],DisplayToNode[start+3]};
   void Tri(int a,int b,int c){
    a=DisplayToNode[start+a];b=DisplayToNode[start+b];c=DisplayToNode[start+c];
    if(a==b||b==c||c==a)return;
    if(Vector3D.CrossProduct(p[b]-p[a],p[c]-p[a]).LengthSquared<1e-20)return;
    t.Add(a);t.Add(b);t.Add(c);
   }
   for(int u=0;u<3;u++)for(int v=0;v<3;v++){
    int a=4*u+v,b=a+4;Tri(a,b,a+1);Tri(a+1,b,b+1);
   }
  }
  Points=p.ToArray();Triangles=t.ToArray();
 }
 internal MeshGeometry3D ConnectedMesh(){
  var mesh=MakeMesh(Points,Triangles);mesh.Freeze();return mesh;
 }
 internal static MeshGeometry3D MakeMesh(Point3D[] p,int[] t){
  var mesh=new MeshGeometry3D();foreach(var v in p)mesh.Positions.Add(v);foreach(int i in t)mesh.TriangleIndices.Add(i);return mesh;
 }
 internal static Vector3D[] Normals(Point3D[] points,int[] triangles){
  var normals=new Vector3D[points.Length];
  for(int j=0;j<triangles.Length;j+=3){int a=triangles[j],b=triangles[j+1],c=triangles[j+2];var n=Vector3D.CrossProduct(points[b]-points[a],points[c]-points[a]);normals[a]+=n;normals[b]+=n;normals[c]+=n;}
  for(int i=0;i<normals.Length;i++)if(normals[i].LengthSquared>1e-20)normals[i].Normalize();
  return normals;
 }
 internal MeshGeometry3D DisplayMesh(){
  // Share render normals across real seams, without altering per-tile hit indices.
  var normals=Normals(Points,Triangles);var mesh=new MeshGeometry3D();
  foreach(int i in DisplayToNode){mesh.Positions.Add(Points[i]);mesh.Normals.Add(normals[i]);}
  for(int f=0;f<faces.Count;f++)for(int u=0;u<3;u++)for(int v=0;v<3;v++){
   int a=16*f+4*u+v,b=a+4;
   foreach(int i in new[]{a,b,a+1,a+1,b,b+1})mesh.TriangleIndices.Add(i);
  }
  mesh.Freeze();return mesh;
 }
 internal (Point3D[] points,int[] triangles,int[] original,int[][] faceCorners) Coarse(){
  var lookup=new Dictionary<int,int>();var coarse=new List<Point3D>();var original=new List<int>();var tris=new List<int>();var fc=new int[corners.Length][];
  int Get(int id){if(!lookup.TryGetValue(id,out int a)){a=coarse.Count;lookup.Add(id,a);coarse.Add(Points[id]);original.Add(id);}return a;}
  void Tri(int a,int b,int c){if(a==b||a==c||b==c)return;if(Vector3D.CrossProduct(coarse[b]-coarse[a],coarse[c]-coarse[a]).LengthSquared<1e-20)return;tris.Add(a);tris.Add(b);tris.Add(c);}
  for(int i=0;i<corners.Length;i++){
   var f=corners[i];int a=Get(f[0]),b=Get(f[1]),c=Get(f[2]),d=Get(f[3]);
   fc[i]=new[]{a,b,c,d};Tri(a,b,c);Tri(a,c,d);
  }
  return (coarse.ToArray(),tris.ToArray(),original.ToArray(),fc);
 }
 internal NurbsModel ApplyDisplacements(NurbsModel model,Point3D[] updated,bool refit=false){
  // Invert cubic Bernstein at t=0, 1/3, 2/3, 1. Fit displacements
  // (not absolute coordinates), retaining the original control net when unchanged.
  static void Invert(Vector3D a,Vector3D b,Vector3D c,Vector3D d,out Vector3D x,out Vector3D y){
   x=3*b-1.5*c-5.0/6*a+d/3;y=3*c-1.5*b+a/3-5.0/6*d;
  }
  var tiles=new List<NurbsSurface>(model.Tiles.Count);
  var temp=new Vector3D[4,4];var delta=new Vector3D[4,4];var net=new Point3D[4,4];var w=new double[4,4];
  for(int u=0;u<4;u++)for(int v=0;v<4;v++)w[u,v]=1;
  for(int f=0;f<model.Tiles.Count;f++){
   for(int u=0;u<4;u++)for(int v=0;v<4;v++){int i=DisplayToNode[16*f+4*u+v];delta[u,v]=refit?(Vector3D)updated[i]:updated[i]-Points[i];}
   for(int v=0;v<4;v++){temp[0,v]=delta[0,v];temp[3,v]=delta[3,v];Invert(delta[0,v],delta[1,v],delta[2,v],delta[3,v],out temp[1,v],out temp[2,v]);}
   for(int u=0;u<4;u++){delta[u,0]=temp[u,0];delta[u,3]=temp[u,3];Invert(temp[u,0],temp[u,1],temp[u,2],temp[u,3],out delta[u,1],out delta[u,2]);}
   for(int u=0;u<4;u++)for(int v=0;v<4;v++)net[u,v]=refit?(Point3D)delta[u,v]:model.Tiles[f].GetControlPoint(u,v)+delta[u,v];
   tiles.Add(new NurbsSurface(net,w));
  }
  return new NurbsModel(tiles,model.Faces,false);
 }
}
