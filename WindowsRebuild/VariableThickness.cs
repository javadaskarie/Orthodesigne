using System;
using System.Windows.Media.Media3D;
namespace OrthoDesign;
internal static class VariableThickness {
 // The inner surface stays fixed; reinforcement is integrated into the outer shell.
 internal static MeshGeometry3D Build(MeshGeometry3D inner,double baseThickness,double extraThickness,Func<Point3D,double> region){
 if(!double.IsFinite(baseThickness)||!double.IsFinite(extraThickness)||baseThickness<=0||baseThickness+Math.Min(0,extraThickness)<=0)throw new ArgumentException("Invalid thickness.");
 var loops=SurfaceGeometry.Boundaries(inner);
 if(loops.Count==0)throw new ArgumentException("An open design surface is required.");
 var normals=SurfaceGeometry.Normals(inner);int n=inner.Positions.Count;
 var result=new MeshGeometry3D();
 foreach(var p in inner.Positions)result.Positions.Add(p);
 for(int i=0;i<n;i++){
 var p=inner.Positions[i];double w=region(p);
 if(!double.IsFinite(w)||normals[i].LengthSquared<1e-20)throw new InvalidOperationException("Invalid surface normal or weight.");
 result.Positions.Add(p+normals[i]*(baseThickness+extraThickness*Math.Clamp(w,0,1)));
 }
 void Tri(int a,int b,int c){result.TriangleIndices.Add(a);result.TriangleIndices.Add(b);result.TriangleIndices.Add(c);}
 var t=inner.TriangleIndices;
 for(int i=0;i<t.Count;i+=3){
 int a=t[i],b=t[i+1],c=t[i+2];
 var original=Vector3D.CrossProduct(inner.Positions[b]-inner.Positions[a],inner.Positions[c]-inner.Positions[a]);
 var outer=Vector3D.CrossProduct(result.Positions[b+n]-result.Positions[a+n],result.Positions[c+n]-result.Positions[a+n]);
 if(Vector3D.DotProduct(original,outer)<=0)throw new InvalidOperationException("Offset folds a triangle; reduce thickness or increase transition.");
 Tri(c,b,a);Tri(a+n,b+n,c+n);
 }
 foreach(var loop in loops)for(int i=0;i<loop.Count;i++){int a=loop[i],b=loop[(i+1)%loop.Count];Tri(a,b,b+n);Tri(a,b+n,a+n);}
 if(SurfaceGeometry.Boundaries(result).Count!=0)throw new InvalidOperationException("Shell is not closed.");
 return result;
 }
}
