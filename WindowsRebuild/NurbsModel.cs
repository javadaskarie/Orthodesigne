using System;
using System.Collections.Generic;
using System.Windows.Media.Media3D;
namespace OrthoDesign;

// Generated patches are polynomial bicubics with unit weights. Each display
// tile has 16 samples in U-major order. Topology, not proximity, links seams.
internal sealed record NurbsModel(List<NurbsSurface> Tiles,List<int[]> Faces,bool Reconciled){
 internal Point3D Control(int id)=>Tiles[id/16].GetControlPoint(id%16/4,id%4);
 internal MeshGeometry3D Display(){
  var m=new MeshGeometry3D();
  foreach(var patch in Tiles){
   var tile=patch.Tessellate(3,3);
   int start=m.Positions.Count;
   foreach(var p in tile.Positions)m.Positions.Add(p);
   foreach(int i in tile.TriangleIndices)m.TriangleIndices.Add(start+i);
  }
  m.Freeze();return m;
 }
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
  updated[f]=Tiles[f].WithControlPoint(u,v,target);
  for(int e=0;e<4;e++)for(int k=0;k<4;k++){
   if(PatchContinuity.Index(e,k,0)!=(u,v))continue;
   int a=Faces[f][e],b=Faces[f][(e+1)%4];
   for(int g=0;g<Faces.Count;g++){
    if(g==f)continue;
    for(int h=0;h<4;h++){
     int c=Faces[g][h],d=Faces[g][(h+1)%4];
     int s=k==0&&a==c?0:k==3&&b==c?0:a==c&&b==d?k:a==d&&b==c?3-k:-1;
     if(s<0)continue;
     var (i,j)=PatchContinuity.Index(h,s,0);
     updated[g]=updated[g].WithControlPoint(i,j,target);
    }
   }
  }
  return this with {Tiles=updated,Reconciled=false};
 }
}
