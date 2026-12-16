using System;
using System.Collections.Generic;
using System.Windows.Media.Media3D;
namespace OrthoDesign;
internal static class VolumeMeshing {
 // signedDistance: negative inside, positive outside, in millimeters.
 internal static MeshGeometry3D Build(Rect3D bounds,Func<Point3D,double> signedDistance,InfillPatterns.Pattern pattern,double density,double cell,double wall,double step,out double actualDensity,int previewPart=0,int sectionAxis=2,double sectionFraction=1){
 if(!double.IsFinite(step)||step<=0||!double.IsFinite(wall)||wall<=0||!double.IsFinite(cell)||cell<=0)throw new ArgumentException("Invalid dimensions.");
 double threshold=InfillPatterns.Threshold(pattern,density);
 int nx=(int)Math.Ceiling(bounds.SizeX/step),ny=(int)Math.Ceiling(bounds.SizeY/step),nz=(int)Math.Ceiling(bounds.SizeZ/step);
 if(nx<=0||ny<=0||nz<=0||(long)nx*ny*nz>4000000)throw new ArgumentException("Voxel budget exceeded.");
 var filled=new bool[nx,ny,nz];int interior=0,material=0;
 for(int x=0;x<nx;x++)for(int y=0;y<ny;y++)for(int z=0;z<nz;z++){
 var p=new Point3D(bounds.X+(x+.5)*step,bounds.Y+(y+.5)*step,bounds.Z+(z+.5)*step);
 double d=signedDistance(p);if(!double.IsFinite(d))throw new InvalidOperationException("Invalid distance field.");if(d>0)continue;
 bool shell=d>=-wall;bool infill=InfillPatterns.Contains(pattern,p.X,p.Y,p.Z,cell,threshold);
 if(!shell){interior++;if(infill)material++;}
 bool section=previewPart!=3||(sectionAxis==0?(x+.5)/nx:sectionAxis==1?(y+.5)/ny:(z+.5)/nz)<=Math.Clamp(sectionFraction,0,1);
 filled[x,y,z]=section&&(previewPart==1?!shell&&infill:previewPart==2?shell:shell||infill);
 }
 actualDensity=interior==0?100:100.0*material/interior;
 var mesh=new MeshGeometry3D();var vertices=new Dictionary<(int,int,int),int>();
 int Vertex(int x,int y,int z){var key=(x,y,z);if(!vertices.TryGetValue(key,out int i)){i=mesh.Positions.Count;vertices.Add(key,i);mesh.Positions.Add(new Point3D(bounds.X+x*step,bounds.Y+y*step,bounds.Z+z*step));}return i;}
 bool Has(int x,int y,int z)=>x>=0&&y>=0&&z>=0&&x<nx&&y<ny&&z<nz&&filled[x,y,z];
 void Quad(int a,int b,int c,int d){foreach(int i in new[]{a,b,c,a,c,d})mesh.TriangleIndices.Add(i);}
 for(int x=0;x<nx;x++)for(int y=0;y<ny;y++)for(int z=0;z<nz;z++)if(filled[x,y,z]){
 int a=Vertex(x,y,z),b=Vertex(x+1,y,z),c=Vertex(x+1,y+1,z),d=Vertex(x,y+1,z),e=Vertex(x,y,z+1),f=Vertex(x+1,y,z+1),g=Vertex(x+1,y+1,z+1),h=Vertex(x,y+1,z+1);
 if(!Has(x,y,z-1))Quad(a,d,c,b);if(!Has(x,y,z+1))Quad(e,f,g,h);
 if(!Has(x-1,y,z))Quad(a,e,h,d);if(!Has(x+1,y,z))Quad(b,c,g,f);
 if(!Has(x,y-1,z))Quad(a,b,f,e);if(!Has(x,y+1,z))Quad(d,h,g,c);
 }
 return mesh;
 }
 internal static MeshGeometry3D Scale(MeshGeometry3D source,Point3D pivot,double percentChange){
 double factor=1+percentChange/100;if(!double.IsFinite(factor)||factor<=0)throw new ArgumentException("Scale must be positive.");
 var result=new MeshGeometry3D();foreach(var p in source.Positions)result.Positions.Add(pivot+(p-pivot)*factor);
 foreach(int i in source.TriangleIndices)result.TriangleIndices.Add(i);
 foreach(var n in source.Normals)result.Normals.Add(n);foreach(var uv in source.TextureCoordinates)result.TextureCoordinates.Add(uv);
 return result;
 }
}
