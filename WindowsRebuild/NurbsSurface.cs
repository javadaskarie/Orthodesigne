using System;
using System.Windows.Media.Media3D;
namespace OrthoDesign;

// Independent geometric model; tessellation is a derived display representation.
internal sealed class NurbsSurface {
 private readonly Point3D[,] points;
 private readonly double[,] weights;
 private readonly double[] ku,kv;
 internal int DegreeU {get;}
 internal int DegreeV {get;}
 internal int CountU=>points.GetLength(0);
 internal int CountV=>points.GetLength(1);
 internal NurbsSurface(Point3D[,] controlPoints,double[,] controlWeights,int degreeU=3,int degreeV=3){
 points=(Point3D[,])controlPoints.Clone(); weights=(double[,])controlWeights.Clone();
 DegreeU=degreeU;DegreeV=degreeV;
 if(weights.GetLength(0)!=CountU||weights.GetLength(1)!=CountV)throw new ArgumentException("Weight dimensions");
 ku=Knots(CountU,degreeU);kv=Knots(CountV,degreeV);
 for(int i=0;i<CountU;i++)for(int j=0;j<CountV;j++){var p=points[i,j];if(!double.IsFinite(p.X)||!double.IsFinite(p.Y)||!double.IsFinite(p.Z)||!double.IsFinite(weights[i,j])||weights[i,j]<=0)throw new ArgumentException("Invalid control net");}
 }
 private static double[] Knots(int n,int p){
 if(p<1||n<=p)throw new ArgumentException("Invalid degree");
 var k=new double[n+p+1];for(int i=0;i<k.Length;i++)k[i]=i<=p?0:i>=n?1:(double)(i-p)/(n-p);return k;
 }
 private static double[] Basis(double t,int n,int p,double[] k){
 if(!double.IsFinite(t)||t<0||t>1)throw new ArgumentOutOfRangeException(nameof(t));
 var b=new double[n+p];if(t==1){b[n-1]=1;return b;}
 for(int i=0;i<b.Length;i++)if(k[i]<=t&&t<k[i+1])b[i]=1;
 for(int d=1;d<=p;d++)for(int i=0;i<b.Length-d;i++){
 double a=k[i+d]-k[i],c=k[i+d+1]-k[i+1];
 b[i]=(a>0?(t-k[i])*b[i]/a:0)+(c>0?(k[i+d+1]-t)*b[i+1]/c:0);
 }return b;
 }
 internal Point3D Evaluate(double u,double v){
 var a=Basis(u,CountU,DegreeU,ku);var b=Basis(v,CountV,DegreeV,kv);
 double x=0,y=0,z=0,w=0;
 for(int i=0;i<CountU;i++)for(int j=0;j<CountV;j++){double f=a[i]*b[j]*weights[i,j];var p=points[i,j];x+=f*p.X;y+=f*p.Y;z+=f*p.Z;w+=f;}
 if(!(w>0))throw new InvalidOperationException("Invalid rational basis");return new Point3D(x/w,y/w,z/w);
 }
 internal Point3D GetControlPoint(int i,int j)=>points[i,j];
 internal NurbsSurface WithControlPoint(int i,int j,Point3D value){
 var p=(Point3D[,])points.Clone();p[i,j]=value;return new NurbsSurface(p,weights,DegreeU,DegreeV);
 }
 internal MeshGeometry3D Tessellate(int uSegments,int vSegments){
 if(uSegments<1||vSegments<1||uSegments>2048||vSegments>2048)throw new ArgumentOutOfRangeException();
 var m=new MeshGeometry3D();
 for(int i=0;i<=uSegments;i++)for(int j=0;j<=vSegments;j++)m.Positions.Add(Evaluate((double)i/uSegments,(double)j/vSegments));
 int stride=vSegments+1;
 for(int i=0;i<uSegments;i++)for(int j=0;j<vSegments;j++){int a=i*stride+j,b=a+stride;m.TriangleIndices.Add(a);m.TriangleIndices.Add(b);m.TriangleIndices.Add(a+1);m.TriangleIndices.Add(a+1);m.TriangleIndices.Add(b);m.TriangleIndices.Add(b+1);}
 m.Freeze();return m;
 }
}
