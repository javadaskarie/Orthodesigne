using System;
using System.Collections.Generic;
using System.Windows.Media.Media3D;
namespace OrthoDesign;

// Generated patches are polynomial bicubics with unit weights. Each display
// tile has 16 samples in U-major order. Topology, not proximity, links seams.
internal sealed record NurbsModel(List<NurbsSurface> Tiles,List<int[]> Faces,bool Reconciled){
 internal Point3D Control(int id)=>Tiles[id/16].GetControlPoint(id%16/4,id%4);
 internal MeshGeometry3D Display()=>new NurbsConnectivity(this).DisplayMesh();
 internal NurbsModel Map(Func<Point3D,Point3D> transform){
  var tiles=new List<NurbsSurface>(Tiles.Count);
  var p=new Point3D[4,4];var w=new double[4,4];
  foreach(var tile in Tiles){
   for(int i=0;i<4;i++)for(int j=0;j<4;j++){
    p[i,j]=transform(tile.GetControlPoint(i,j));w[i,j]=1;
   }
   tiles.Add(new NurbsSurface(p,w));
  }
  return this with {Tiles=tiles};
 }
 internal NurbsModel FitBounds(Rect3D target){
  // Measure the same grid as Display without building a second triangle mesh.
  var b=Rect3D.Empty;
  foreach(var patch in Tiles)
   for(int i=0;i<=3;i++)for(int j=0;j<=3;j++)b.Union(patch.Evaluate(i/3.0,j/3.0));
  static double Scale(double from,double to){
   if(from<=1e-10 && to<=1e-10)return 1;
   if(from<=1e-10 || to<=1e-10)throw new InvalidOperationException("Surface dimension collapsed");
   return to/from;
  }
  double x=Scale(b.SizeX,target.SizeX),y=Scale(b.SizeY,target.SizeY),z=Scale(b.SizeZ,target.SizeZ);
  return Map(p=>new Point3D(target.X+(p.X-b.X)*x,target.Y+(p.Y-b.Y)*y,target.Z+(p.Z-b.Z)*z));
 }
 internal static string DimensionChange(Rect3D a,Rect3D b)=>
  $"ΔXYZ (mm) {b.SizeX-a.SizeX:F4}, {b.SizeY-a.SizeY:F4}, {b.SizeZ-a.SizeZ:F4}";
 internal NurbsModel Move(int id,Vector3D delta){
  var updated=new List<NurbsSurface>(Tiles);
  int f=id/16,u=id%16/4,v=id%4;
  var target=Control(id)+delta;
  var key=NurbsConnectivity.BoundaryKey(Faces[f],u,v);
  if(!key.HasValue){updated[f]=Tiles[f].WithControlPoint(u,v,target);return this with {Tiles=updated,Reconciled=false};}
  for(int g=0;g<Faces.Count;g++){
   var tile=updated[g];
   for(int a=0;a<4;a++)for(int b=0;b<4;b++)
    if(NurbsConnectivity.BoundaryKey(Faces[g],a,b)==key)tile=tile.WithControlPoint(a,b,target);
   updated[g]=tile;
  }
  return this with {Tiles=updated,Reconciled=false};
 }
}
