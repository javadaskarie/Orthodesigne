using System;
using System.Windows.Media.Media3D;
namespace OrthoDesign;
internal static class MeshDistance {
 internal static Func<Point3D,double> Create(MeshGeometry3D mesh){
 var t=mesh.TriangleIndices;var p=mesh.Positions;
 var bounds=new Rect3D[t.Count/3];for(int i=0;i<t.Count;i+=3){var b=Rect3D.Empty;b.Union(p[t[i]]);b.Union(p[t[i+1]]);b.Union(p[t[i+2]]);bounds[i/3]=b;}
 return q=>{
 double best=double.PositiveInfinity,angle=0;
 for(int i=0;i<t.Count;i+=3){
 var a=p[t[i]]-q;var b=p[t[i+1]]-q;var c=p[t[i+2]]-q;
 var box=bounds[i/3];double dx=Math.Max(0,Math.Max(box.X-q.X,q.X-box.X-box.SizeX)),dy=Math.Max(0,Math.Max(box.Y-q.Y,q.Y-box.Y-box.SizeY)),dz=Math.Max(0,Math.Max(box.Z-q.Z,q.Z-box.Z-box.SizeZ));
 if(dx*dx+dy*dy+dz*dz<best){
 var u=b-a;var v=c-a;var n=Vector3D.CrossProduct(u,v);double nn=n.LengthSquared;
 double Edge(Vector3D x,Vector3D y){var d=y-x;double l=d.LengthSquared;return (x+d*(l>0?Math.Clamp(-Vector3D.DotProduct(x,d)/l,0,1):0)).LengthSquared;}
 double d2=Math.Min(Edge(a,b),Math.Min(Edge(b,c),Edge(c,a)));
 if(nn>1e-24){double h=Vector3D.DotProduct(a,n);var foot=n*(h/nn);
 if(Vector3D.DotProduct(Vector3D.CrossProduct(b-a,foot-a),n)>=0&&Vector3D.DotProduct(Vector3D.CrossProduct(c-b,foot-b),n)>=0&&Vector3D.DotProduct(Vector3D.CrossProduct(a-c,foot-c),n)>=0)d2=Math.Min(d2,h*h/nn);}
 best=Math.Min(best,d2);
 }
 double den=a.Length*b.Length*c.Length+Vector3D.DotProduct(a,b)*c.Length+Vector3D.DotProduct(b,c)*a.Length+Vector3D.DotProduct(c,a)*b.Length;
 angle+=2*Math.Atan2(Vector3D.DotProduct(a,Vector3D.CrossProduct(b,c)),den);
 }
 return Math.Sqrt(best)*(Math.Abs(angle)>2*Math.PI?-1:1);
 };
 }
}
