using System;
using System.Windows.Media.Media3D;
namespace OrthoDesign;
internal static class LocalSurfaceEditing {
 internal enum Shape { Circle, Ellipse, Square, Rectangle }
 // Local tangent coordinates in millimeters; depth limits opposite-side selection.
 internal static Func<Point3D,double> Region(Point3D center,Vector3D normal,Vector3D axis,double width,double height,double angle,double transition,double depth,Shape shape){
 if(!(width>0&&height>0&&depth>0)||transition<0||normal.LengthSquared<1e-20)throw new ArgumentException("Invalid region dimensions.");
 normal.Normalize();axis-=normal*Vector3D.DotProduct(axis,normal);if(axis.LengthSquared<1e-20)throw new ArgumentException("Invalid tangent axis.");axis.Normalize();
 var v=Vector3D.CrossProduct(normal,axis);double a=angle*Math.PI/180;var u=axis*Math.Cos(a)+v*Math.Sin(a);v=Vector3D.CrossProduct(normal,u);
 if(shape==Shape.Circle||shape==Shape.Square)height=width;
 return p=>{var d=p-center;if(Math.Abs(Vector3D.DotProduct(d,normal))>depth)return 0;
 double x=Vector3D.DotProduct(d,u)/(width/2),y=Vector3D.DotProduct(d,v)/(height/2);
 double r=shape==Shape.Circle||shape==Shape.Ellipse?Math.Sqrt(x*x+y*y):Math.Max(Math.Abs(x),Math.Abs(y));
 return SurfaceGeometry.Falloff(r,1,transition/(Math.Min(width,height)/2));};
 }
 internal static MeshGeometry3D Deform(MeshGeometry3D mesh,Func<Point3D,double> region,double mm)=>SurfaceGeometry.Offset(mesh,mm,region);
 // Conservative triangle removal; exact boundary clipping is a separate operation.
 internal static MeshGeometry3D Cut(MeshGeometry3D mesh,Func<Point3D,double> region){
 var result=new MeshGeometry3D();var map=new System.Collections.Generic.Dictionary<int,int>();var t=mesh.TriangleIndices;
 for(int i=0;i<t.Count;i+=3){int a=t[i],b=t[i+1],c=t[i+2];var p=mesh.Positions[a];var q=mesh.Positions[b];var r=mesh.Positions[c];var center=p+((q-p)+(r-p))/3;
 if(region(center)>=.999)continue;
 for(int j=0;j<3;j++){int k=t[i+j];if(!map.TryGetValue(k,out int n)){n=result.Positions.Count;map.Add(k,n);result.Positions.Add(mesh.Positions[k]);}result.TriangleIndices.Add(n);}
 }return result;
 }
}
