using System;
using System.Windows.Media.Media3D;
namespace OrthoDesign;
internal static class RecenterScan {
 public static Matrix3D Calculate(MeshGeometry3D mesh, Matrix3D current) {
 if(mesh.Positions.Count==0)throw new InvalidOperationException("Empty scan");
 var bounds=Rect3D.Empty;
 foreach(var p in mesh.Positions)bounds.Union(current.Transform(p));
 var center=new Vector3D(bounds.X+bounds.SizeX/2,bounds.Y+bounds.SizeY/2,bounds.Z+bounds.SizeZ/2);
 current.Translate(-center);
 return current;
 }
}
