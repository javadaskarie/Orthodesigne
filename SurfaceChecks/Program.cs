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
 var reduced=ScanSurfaceProcessing.WorkingMesh(dense,12000);
 Check(reduced.TriangleIndices.Count/3<=12000&&dense.TriangleIndices.Count==60000,"working mesh budget and original retained");
 Console.WriteLine("Reduction bend="+bend+" elapsed ms="+timer.ElapsedMilliseconds);
 ScanSurfaceProcessing.CheckFidelity(dense,reduced);
 var displaced=dense.Clone();for(int i=0;i<displaced.Positions.Count;i++)displaced.Positions[i]+=new Vector3D(0,0,10);
 bool rejected=false;try{ScanSurfaceProcessing.CheckFidelity(dense,displaced);}catch(InvalidOperationException){rejected=true;}
 Check(rejected,"fidelity rejects displaced geometry");
}


// Preserve boundary edges, Euler characteristic and disconnected components.
static (int Euler,int Boundary,int Components) Topology(MeshGeometry3D mesh){
 var edges=new System.Collections.Generic.Dictionary<(int,int),int>();
 var parent=new int[mesh.Positions.Count];var used=new bool[parent.Length];
 for(int i=0;i<parent.Length;i++)parent[i]=i;
 int Root(int v){while(parent[v]!=v){parent[v]=parent[parent[v]];v=parent[v];}return v;}
 void Edge(int a,int b){
  used[a]=used[b]=true;parent[Root(a)]=Root(b);
  var k=a<b?(a,b):(b,a);edges.TryGetValue(k,out int n);edges[k]=n+1;if(n>=2)throw new Exception("Non-manifold edge after reduction");
 }
 for(int i=0;i<mesh.TriangleIndices.Count;i+=3){int a=mesh.TriangleIndices[i],b=mesh.TriangleIndices[i+1],c=mesh.TriangleIndices[i+2];Edge(a,b);Edge(b,c);Edge(c,a);}
 int vertices=0,boundary=0,components=0;
 for(int i=0;i<parent.Length;i++)if(used[i]){vertices++;if(Root(i)==i)components++;}
 foreach(int n in edges.Values)if(n==1)boundary++;
 return (vertices-edges.Count+mesh.TriangleIndices.Count/3,boundary,components);
}
static MeshGeometry3D Grid(int n,int sheets){
 var mesh=new MeshGeometry3D();
 for(int sheet=0;sheet<sheets;sheet++){
  int start=mesh.Positions.Count;
  for(int y=0;y<=n;y++)for(int x=0;x<=n;x++){
   double u=(double)x/n,v=(double)y/n;
   mesh.Positions.Add(new Point3D(400*u,130*v,18*Math.Sin(u*12)*Math.Cos(v*7)+4*Math.Sin(v*27)+sheet*0.8));
  }
  for(int y=0;y<n;y++)for(int x=0;x<n;x++){
   int i=start+y*(n+1)+x;foreach(int k in new[]{i,i+1,i+n+2,i,i+n+2,i+n+1})mesh.TriangleIndices.Add(k);
  }
 }
 mesh.Freeze();return mesh;
}
var twoSheets=Grid(120,2);
var separate=ScanSurfaceProcessing.WorkingMesh(twoSheets,12000);
Check(Topology(twoSheets)==Topology(separate),"close disconnected sheets, intact boundaries and Euler characteristic");
Check(separate.Bounds==twoSheets.Bounds,"exact working-mesh XYZ extrema");
Console.WriteLine("Two-sheet sampled deviation: "+ScanSurfaceProcessing.CheckFidelity(twoSheets,separate).ToString("F4")+" mm");
var heavy=Grid(707,1); // 999,698 triangles, no uploaded patient data.
var watch=System.Diagnostics.Stopwatch.StartNew();
var heavyReduced=ScanSurfaceProcessing.WorkingMesh(heavy,50000);
Check(heavyReduced.TriangleIndices.Count/3<=50000,"one-million-triangle reduction reaches working budget");
Check(Topology(heavy)==Topology(heavyReduced)&&heavy.Bounds==heavyReduced.Bounds,"heavy scan boundary, topology and dimensions retained");
Console.WriteLine("Heavy reduction: "+heavyReduced.TriangleIndices.Count/3+" triangles, "+watch.Elapsed.TotalSeconds.ToString("F2")+" seconds");
var heavyModel=SubdNurbsConversion.Build(ScanSurfaceProcessing.BuildCage(heavyReduced)).FitBounds(heavy.Bounds);
var heavyDisplay=heavyModel.Display();
var error=ScanSurfaceProcessing.CheckFidelity(heavy,heavyDisplay);
Check(heavyDisplay.TriangleIndices.Count>0&&heavyModel.Tiles.Count>0,"heavy scan generates editable NURBS geometry");
Check(Math.Abs(heavy.Bounds.SizeX-heavyDisplay.Bounds.SizeX)+Math.Abs(heavy.Bounds.SizeY-heavyDisplay.Bounds.SizeY)+Math.Abs(heavy.Bounds.SizeZ-heavyDisplay.Bounds.SizeZ)<1e-6,"heavy scan output XYZ dimensions");
Console.WriteLine("Heavy end-to-end: "+heavyModel.Tiles.Count+" patches, "+error.ToString("F4")+" mm sampled deviation, "+watch.Elapsed.TotalSeconds.ToString("F2")+" seconds");
