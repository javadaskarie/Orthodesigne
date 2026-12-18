using System;
using System.Windows.Media.Media3D;
namespace OrthoDesign;
internal static class QuadSurfaceFit {
 internal static (QuadSubdivision cage,double rms,double maximum) Fit(QuadSubdivision seed,MeshGeometry3D reference,int iterations){
 if(iterations<0||iterations>30||reference.TriangleIndices.Count==0)throw new ArgumentException("Invalid fitting input.");
 var index=new SurfaceTriangleIndex(reference);
 Point3D Closest(Point3D q)=>index.Closest(q);
 /* previous brute-force implementation
 Point3D Closest(Point3D q){
 var p=reference.Positions;var t=reference.TriangleIndices;double best=double.PositiveInfinity;Point3D result=q;
 void Test(Point3D v){double d=(v-q).LengthSquared;if(d<best){best=d;result=v;}}
 void Edge(Point3D a,Point3D b){var v=b-a;double l=v.LengthSquared;Test(a+v*(l>0?Math.Clamp(Vector3D.DotProduct(q-a,v)/l,0,1):0));}
 for(int i=0;i<t.Count;i+=3){var a=p[t[i]];var b=p[t[i+1]];var c=p[t[i+2]];Edge(a,b);Edge(b,c);Edge(c,a);
 var n=Vector3D.CrossProduct(b-a,c-a);double nn=n.LengthSquared;if(nn<=1e-24)continue;var f=q-n*(Vector3D.DotProduct(q-a,n)/nn);
 if(Vector3D.DotProduct(Vector3D.CrossProduct(b-a,f-a),n)>=0&&Vector3D.DotProduct(Vector3D.CrossProduct(c-b,f-b),n)>=0&&Vector3D.DotProduct(Vector3D.CrossProduct(a-c,f-c),n)>=0)Test(f);}
 return result;
 }
 */
 (double rms,double max) Error(QuadSubdivision cage){var m=cage.Refine();double sum=0,max=0;foreach(var p in m.Points){double d=(Closest(p)-p).Length;sum+=d*d;max=Math.Max(max,d);}return (Math.Sqrt(sum/Math.Max(1,m.Points.Length)),max);}
 var current=seed;var error=Error(current);
 for(int i=0;i<iterations;i++){
 var refined=current.Refine();var delta=new Vector3D[current.Points.Length];
 for(int j=0;j<delta.Length;j++)delta[j]=Closest(refined.Points[j])-refined.Points[j];
 bool accepted=false;
 for(double step=.5;step>=.03125;step*=.5){
 var p=(Point3D[])current.Points.Clone();for(int j=0;j<p.Length;j++)p[j]+=delta[j]*step;
 var candidate=new QuadSubdivision(p,current.Faces);var e=Error(candidate);
 if(e.rms<error.rms&&e.max<=error.max){current=candidate;error=e;accepted=true;break;}
 }
 if(!accepted)break;
 }
 return (current,error.rms,error.max);
 }
}
