using System;
using System.Collections.Generic;
using System.Windows.Media.Media3D;
namespace OrthoDesign;
internal static class SolidClosure {
 internal static MeshGeometry3D Close(MeshGeometry3D source,double tolerance=0.2){
 if(!(tolerance>0))throw new ArgumentException("Positive tolerance required.");
 var result=new MeshGeometry3D();
 foreach(var p in source.Positions)result.Positions.Add(p);
 foreach(int i in source.TriangleIndices)result.TriangleIndices.Add(i);
 foreach(var boundary in SurfaceGeometry.Boundaries(source)){
 var loop=new List<int>(boundary);loop.Reverse();
 var origin=source.Positions[loop[0]];var normal=new Vector3D();
 for(int i=0;i<loop.Count;i++)normal+=Vector3D.CrossProduct(source.Positions[loop[i]]-origin,source.Positions[loop[(i+1)%loop.Count]]-origin);
 if(normal.LengthSquared<1e-16)throw new InvalidOperationException("Degenerate opening.");
 normal.Normalize();var u=source.Positions[loop[1]]-origin;u-=normal*Vector3D.DotProduct(u,normal);u.Normalize();var v=Vector3D.CrossProduct(normal,u);
 var xy=new Dictionary<int,(double x,double y)>();
 foreach(int i in loop){var d=source.Positions[i]-origin;if(Math.Abs(Vector3D.DotProduct(d,normal))>tolerance)throw new InvalidOperationException("Nonplanar opening requires reconstruction.");xy[i]=(Vector3D.DotProduct(d,u),Vector3D.DotProduct(d,v));}
 double Cross(int a,int b,int c){var p=xy[a];var q=xy[b];var r=xy[c];return(q.x-p.x)*(r.y-p.y)-(q.y-p.y)*(r.x-p.x);}
 void Tri(int a,int b,int c){result.TriangleIndices.Add(a);result.TriangleIndices.Add(b);result.TriangleIndices.Add(c);}
 while(loop.Count>3){bool found=false;for(int i=0;i<loop.Count;i++){int a=loop[(i+loop.Count-1)%loop.Count],b=loop[i],c=loop[(i+1)%loop.Count];if(Cross(a,b,c)<=1e-10)continue;bool occupied=false;foreach(int p in loop){if(p==a||p==b||p==c)continue;if(Cross(a,b,p)>=-1e-10&&Cross(b,c,p)>=-1e-10&&Cross(c,a,p)>=-1e-10){occupied=true;break;}}if(occupied)continue;Tri(a,b,c);loop.RemoveAt(i);found=true;break;}if(!found)throw new InvalidOperationException("Cannot triangulate opening safely.");}
 if(Cross(loop[0],loop[1],loop[2])<=1e-10)throw new InvalidOperationException("Degenerate cap.");Tri(loop[0],loop[1],loop[2]);
 }
 if(SurfaceGeometry.Boundaries(result).Count!=0)throw new InvalidOperationException("Open solid.");
 return result;
 }
}
