using System;
using System.Collections.Generic;
using System.Windows.Media.Media3D;
namespace OrthoDesign;

internal sealed class SeamAudit {
 internal int Seams,Failed,Singular;
 internal double Gap,Angle,Curvature;
 internal bool Passed=>Seams>0&&Failed==0;
 public override string ToString()=>Seams==0?"No shared edges":
  $"G2 sampled: {Seams-Failed}/{Seams} seams pass, {Singular} singular samples | gap {Gap:G3} mm, angle {Angle:G3}°, Δk {Curvature:G3}/mm";
 record struct Frame(Point3D P,Vector3D Normal,Vector3D II,bool Regular);
 // Compare second fundamental forms in an orthonormal frame based on
 // the aligned seam tangent. The second side's inward direction is reversed.
 static Frame At(NurbsSurface tile,int edge,double t,bool reverse,int side){
  Vector3D C(int k,int depth){
   var (u,v)=PatchContinuity.Index(edge,reverse?3-k:k,depth);
   return (Vector3D)tile.GetControlPoint(u,v);
  }
  double s=1-t;
  Vector3D Row(int d)=>s*s*s*C(0,d)+3*s*s*t*C(1,d)+3*s*t*t*C(2,d)+t*t*t*C(3,d);
  Vector3D Tangent(int d)=>3*(s*s*(C(1,d)-C(0,d))+2*s*t*(C(2,d)-C(1,d))+t*t*(C(3,d)-C(2,d)));
  var p=Row(0);var a=Tangent(0);var b=side*3*(Row(1)-p);
  var aa=6*(s*(C(2,0)-2*C(1,0)+C(0,0))+t*(C(3,0)-2*C(2,0)+C(1,0)));
  var ab=side*3*(Tangent(1)-a);var bb=6*(Row(2)-2*Row(1)+p);
  var n=Vector3D.CrossProduct(a,b);
  if(!(a.Length>1e-10&&b.Length>1e-10&&n.Length>1e-9*a.Length*b.Length))
   return new((Point3D)p,default,default,false);
  double q=Vector3D.DotProduct(a,b)/a.LengthSquared,h=n.Length/a.Length;
  n.Normalize();
  double Dot(Vector3D v)=>Vector3D.DotProduct(n,v);
  var form=new Vector3D(Dot(aa)/a.LengthSquared,Dot(ab-q*aa)/(a.Length*h),Dot(bb-2*q*ab+q*q*aa)/(h*h));
  return new((Point3D)p,n,form,double.IsFinite(form.Length));
 }
 internal static SeamAudit Run(NurbsModel model){
  var report=new SeamAudit();
  var edges=new Dictionary<(int,int),(int f,int e,int start)>();
  for(int f=0;f<model.Faces.Count;f++)for(int e=0;e<4;e++){
   int a=model.Faces[f][e],b=model.Faces[f][(e+1)%4];
   if(a==b)continue; // a collapsed patch edge is not a shared geometric seam
   var key=a<b?(a,b):(b,a);
   if(!edges.TryGetValue(key,out var other)){edges.Add(key,(f,e,a));continue;}
   report.Seams++;
   bool fail=false;
   for(int k=0;k<=8;k++){
    var x=At(model.Tiles[other.f],other.e,k/8.0,false,1);
    var y=At(model.Tiles[f],e,k/8.0,a!=other.start,-1);
    double gap=(x.P-y.P).Length;
    report.Gap=Math.Max(report.Gap,gap);
    if(!x.Regular||!y.Regular){report.Singular++;fail=true;continue;}
    double angle=Vector3D.AngleBetween(x.Normal,y.Normal);
    var diff=x.II-y.II;
    double curvature=Math.Sqrt(diff.LengthSquared+diff.Y*diff.Y);
    report.Angle=Math.Max(report.Angle,angle);
    report.Curvature=Math.Max(report.Curvature,curvature);
    if(!(gap<=1e-5&&angle<=.01&&curvature<=1e-4))fail=true;
   }
   if(fail)report.Failed++;
  }
  return report;
 }
}

