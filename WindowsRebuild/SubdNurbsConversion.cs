using System;
using System.Collections.Generic;
using System.Windows.Media.Media3D;
namespace OrthoDesign;

// Approximate SubD-to-NURBS conversion. Shared cubic edge curves guarantee
// positional continuity; tangent continuity across extraordinary vertices is not guaranteed.
internal static class SubdNurbsConversion {
 internal static List<NurbsSurface> Convert(ScanSurfaceProcessing.Cage cage)=>Build(cage).Tiles;
 internal static NurbsModel Build(ScanSurfaceProcessing.Cage cage){
  // Large cages already contain curvature-dependent triangle pairing. Avoid
  // multiplying every face by 3 or 4. A triangular remainder is represented
  // by a bicubic patch with one collapsed edge; regular C2 is not claimed.
  bool direct=cage.Faces.Count>2000;
  var refined=direct?new ScanSurfaceProcessing.Cage():ScanSurfaceProcessing.Subdivide(cage);
  if(direct){
   refined.Points.AddRange(cage.Points);
   foreach(var face in cage.Faces)
    refined.Faces.Add(face.Length==3?new[]{face[0],face[1],face[2],face[2]}:face);
  }
  var normals=new Vector3D[refined.Points.Count];
  foreach(var f in refined.Faces){
   var p=refined.Points[f[0]];
   var n=Vector3D.CrossProduct(refined.Points[f[1]]-p,refined.Points[f[2]]-p)
       +Vector3D.CrossProduct(refined.Points[f[2]]-p,refined.Points[f[3]]-p);
   for(int j=0;j<f.Length;j++)if(j==0||f[j]!=f[j-1])normals[f[j]]+=n;
  }
  for(int i=0;i<normals.Length;i++)if(normals[i].LengthSquared>1e-20)normals[i].Normalize();
  Point3D Handle(int a,int b){
   var p=refined.Points[a];var d=refined.Points[b]-p;var n=normals[a];
   var tangent=d-n*Vector3D.DotProduct(d,n);
   // Limit tangent displacement on strongly curved edges, consistently at
   // both incident patches because handles depend only on endpoint IDs.
   if(direct && normals[a].LengthSquared>0 && normals[b].LengthSquared>0){
    double alignment=Math.Clamp(Vector3D.DotProduct(normals[a],normals[b]),0,1);
    tangent*=0.5+0.5*alignment;
   }
   return p+tangent/3;
  }
  var result=new List<NurbsSurface>(refined.Faces.Count);
  foreach(var f in refined.Faces){
   int a=f[0],b=f[1],c=f[2],d=f[3];
   var p=new Point3D[4,4];var w=new double[4,4];
   p[0,0]=refined.Points[a];p[3,0]=refined.Points[b];p[3,3]=refined.Points[c];p[0,3]=refined.Points[d];
   p[1,0]=Handle(a,b);p[2,0]=Handle(b,a);
   p[3,1]=Handle(b,c);p[3,2]=Handle(c,b);
   p[2,3]=Handle(c,d);p[1,3]=Handle(d,c);
   p[0,2]=Handle(d,a);p[0,1]=Handle(a,d);
   // Bicubic Coons control net: blend opposite edge curves and subtract bilinear corners.
   Vector3D V(Point3D x)=>new Vector3D(x.X,x.Y,x.Z);
   for(int i=1;i<3;i++)for(int j=1;j<3;j++){
    double u=i/3.0,v=j/3.0;
    var x=(1-v)*V(p[i,0])+v*V(p[i,3])+(1-u)*V(p[0,j])+u*V(p[3,j])
      -((1-u)*(1-v)*V(p[0,0])+u*(1-v)*V(p[3,0])+u*v*V(p[3,3])+(1-u)*v*V(p[0,3]));
    p[i,j]=new Point3D(x.X,x.Y,x.Z);
   }
   for(int i=0;i<4;i++)for(int j=0;j<4;j++)w[i,j]=1;
   result.Add(new NurbsSurface(p,w,3,3));
  }
  // Shared edge handles give positional continuity without global C2 sweeps.
  if(direct)return new(result,refined.Faces,false);
  try { return new(PatchContinuity.Reconcile(result,refined.Faces,40,1e-7),refined.Faces,true); }
  catch(PatchContinuity.ConvergenceException){ return new(result,refined.Faces,false); }
 }
}
