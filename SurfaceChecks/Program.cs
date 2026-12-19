using System;
using System.Windows.Media.Media3D;
using OrthoDesign;

static void Check(bool ok,string name){
 if(!ok)throw new Exception(name);
 Console.WriteLine("PASS "+name);
}
// z=x² with unequal parameter speeds. A C2 coefficient test alone would reject it.
static NurbsSurface Tile(double start,double width,double bend=1,double shift=0,double slope=0){
 var p=new Point3D[4,4];var w=new double[4,4];
 for(int i=0;i<4;i++)for(int j=0;j<4;j++){
  double x=start+width*i/3;
  double z=start*start+2*start*width*i/3+bend*width*width*i*(i-1)/6+slope*x;
  p[i,j]=new Point3D(x,j/3.0,z+shift);w[i,j]=1;
 }
 return new NurbsSurface(p,w);
}
static NurbsModel Pair(NurbsSurface right)=>new(new(){Tile(-1,1),right},new(){new[]{0,1,2,3},new[]{1,4,5,2}},false);
var model=Pair(Tile(0,2));
var good=SeamAudit.Run(model);
Check(good.Passed&&good.Seams==1,"G2 with reversed edge order and unequal speeds");
var bad=SeamAudit.Run(Pair(Tile(0,2,2)));
Check(!bad.Passed&&bad.Curvature>1&&bad.Angle<.01&&bad.Gap<1e-6,"G1 only");
Check(SeamAudit.Run(Pair(Tile(0,2,slope:.2))).Angle>1,"normal jump");
Check(SeamAudit.Run(Pair(Tile(0,2,shift:.1))).Gap>.09,"gap");
Check(SeamAudit.Run(Pair(Tile(0,0))).Singular==9,"degenerate seam");
var before=model.Control(13);
var moved=model.Move(13,new Vector3D(0,0,.15));
Check(moved.Control(13)==moved.Control(17)&&model.Control(13)==before&&before!=moved.Control(13),"linked edge, immutable history");
Check(!SeamAudit.Run(moved).Passed,"curvature changes after edit");
var scan=new MeshGeometry3D();
foreach(var p in new[]{new Point3D(1,2,3),new Point3D(31,2,6),new Point3D(31,22,9),new Point3D(1,22,6)})scan.Positions.Add(p);
foreach(int i in new[]{0,1,2,0,2,3})scan.TriangleIndices.Add(i);
scan.Freeze();
var surface=SubdNurbsConversion.Build(ScanSurfaceProcessing.BuildCage(scan)).FitBounds(scan.Bounds);
var b=surface.Display().Bounds;
Check((b.Location-scan.Bounds.Location).Length<1e-7&&Math.Abs(b.SizeX-30)+Math.Abs(b.SizeY-20)+Math.Abs(b.SizeZ-6)<1e-7,"Create Surface XYZ bounds");
Check(scan.Positions.Count==4&&scan.TriangleIndices.Count==6&&scan.Positions[2]==new Point3D(31,22,9),"frozen scan retained");
var flat=Pair(Tile(0,2)).Map(p=>new Point3D(p.X,p.Y,5));
var fit=flat.FitBounds(new Rect3D(-10,20,30,50,60,0));
Check(SeamAudit.Run(fit).Passed&&Math.Abs(fit.Display().Bounds.Z-30)<1e-8,"planar dimensions and translation");
var fan=new NurbsModel(new(){Tile(0,1),Tile(0,1),Tile(0,1),Tile(0,1)},
 new(){new[]{0,1,2,3},new[]{0,3,4,5},new[]{0,5,6,7},new[]{0,7,8,1}},false);
var corner=fan.Move(0,new Vector3D(1,2,3));
Check(corner.Control(0)==corner.Control(32)&&corner.Control(16)==corner.Control(48)&&corner.Control(0)==corner.Control(16),"four-way shared corner");

foreach(double bend in new[]{0.0,0.15,0.5}){
 var dense=new MeshGeometry3D();const int n=100;
 for(int y=0;y<=n;y++)for(int x=0;x<=n;x++)dense.Positions.Add(new Point3D(x,y,bend*10*Math.Sin(x*.04)*Math.Cos(y*.04)));
 for(int y=0;y<n;y++)for(int x=0;x<n;x++){int i=y*(n+1)+x;foreach(int k in new[]{i,i+1,i+n+2,i,i+n+2,i+n+1})dense.TriangleIndices.Add(k);}
 dense.Freeze();var timer=System.Diagnostics.Stopwatch.StartNew();
 var reduced=ScanSurfaceProcessing.WorkingMesh(dense);
 Check(reduced.TriangleIndices.Count/3<=12000&&dense.TriangleIndices.Count==60000,"working mesh budget and original retained");
 Console.WriteLine("Reduction bend="+bend+" elapsed ms="+timer.ElapsedMilliseconds);
 ScanSurfaceProcessing.CheckFidelity(dense,dense);
 var displaced=dense.Clone();for(int i=0;i<displaced.Positions.Count;i++)displaced.Positions[i]+=new Vector3D(0,0,10);
 bool rejected=false;try{ScanSurfaceProcessing.CheckFidelity(dense,displaced);}catch(InvalidOperationException){rejected=true;}
 Check(rejected,"fidelity rejects displaced geometry");
}
