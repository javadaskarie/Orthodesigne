using System;
using System.Windows.Media.Media3D;
namespace OrthoDesign;

internal static class QuadSurfaceFit {
 // Match the exact diagonal and winding used by Tessellate(1).
 static Vector3D Normal(QuadSubdivision surface,int[] face,int corner){
  var p=surface.Points;
  return Vector3D.CrossProduct(p[face[corner]]-p[face[0]],p[face[corner+1]]-p[face[0]]);
 }

 internal static (QuadSubdivision cage,double rms,double maximum) Fit(
  QuadSubdivision seed,MeshGeometry3D reference,int iterations){
  if(iterations<0||iterations>30||reference.TriangleIndices.Count==0||seed.Faces.Length==0)
   throw new ArgumentException("Invalid fitting input.");
  var index=new SurfaceTriangleIndex(reference);
  var current=seed;
  var refined=current.Refine();
  var initial=new Vector3D[checked(2*refined.Faces.Length)];
  for(int i=0;i<refined.Faces.Length;i++){
   var f=refined.Faces[i];
   var a=Normal(refined,f,1);
   var b=Normal(refined,f,2);
   if(!(Vector3D.DotProduct(a,b)>0)||!double.IsFinite(a.LengthSquared+b.LengthSquared))
    throw new InvalidOperationException("Folded or degenerate initial subdivision.");
   initial[2*i]=a;initial[2*i+1]=b;
  }

  bool PreservesOrientation(QuadSubdivision trial){
   for(int i=0;i<trial.Faces.Length;i++){
    var f=trial.Faces[i];
    var a=Normal(trial,f,1);
    var b=Normal(trial,f,2);
    if(!(Vector3D.DotProduct(a,b)>0)||
       !(Vector3D.DotProduct(a,initial[2*i])>0)||
       !(Vector3D.DotProduct(b,initial[2*i+1])>0))return false;
   }
   return true;
  }

  // One-way distances at rendered vertices and triangle centroids.
  (double rms,double max) Error(QuadSubdivision surface){
   double sum=0,max=0;
   long samples=0;
   void Sample(Point3D q){
    double squared=(index.Closest(q)-q).LengthSquared;
    sum+=squared;max=Math.Max(max,squared);samples++;
   }
   var p=surface.Points;
   foreach(var point in p)Sample(point);
   foreach(var f in surface.Faces){
    var a=p[f[0]];var diagonal=p[f[2]]-a;
    Sample(a+((p[f[1]]-a)+diagonal)/3);
    Sample(a+((p[f[3]]-a)+diagonal)/3);
   }
   if(!double.IsFinite(sum))throw new InvalidOperationException("Non-finite fit error.");
   return (Math.Sqrt(sum/samples),Math.Sqrt(max));
  }

  var error=Error(refined);
  for(int i=0;i<iterations;i++){
   var delta=new Vector3D[current.Points.Length];
   for(int j=0;j<delta.Length;j++){
    var q=refined.Points[j];
    delta[j]=index.Closest(q)-q;
   }
   bool accepted=false;
   for(double step=.5;step>=.03125;step*=.5){
    var p=(Point3D[])current.Points.Clone();
    for(int j=0;j<p.Length;j++)p[j]+=delta[j]*step;
    var candidate=new QuadSubdivision(p,current.Faces);
    var trial=candidate.Refine();
    if(!PreservesOrientation(trial))continue;
    var e=Error(trial);
    if(e.rms<error.rms&&e.max<=error.max){
     current=candidate;refined=trial;error=e;accepted=true;break;
    }
   }
   if(!accepted)break;
  }
  return (current,error.rms,error.max);
 }
}
