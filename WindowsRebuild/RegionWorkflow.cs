using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace OrthoDesign;
public partial class MainWindow {
 bool regionExtractArmed;
 readonly HashSet<DockPanel> regionLayers=new();
 readonly System.Runtime.CompilerServices.ConditionalWeakTable<MeshGeometry3D,GeometryModel3D> uvGrids=new();

 // Isocurves follow the actual U/V samples of each bicubic patch, not triangulation diagonals.
 GeometryModel3D UvGrid(MeshGeometry3D mesh,NurbsModel model)=>uvGrids.GetValue(mesh,_=>{
  var lines=new MeshGeometry3D();var b=mesh.Bounds;
  double radius=Math.Max(.004,Math.Max(b.SizeX,Math.Max(b.SizeY,b.SizeZ))*.00017);
  void Segment(Point3D a,Point3D c){
   var d=c-a;if(d.LengthSquared<1e-18)return;d.Normalize();
   var u=Vector3D.CrossProduct(d,Math.Abs(d.Z)<.9?new Vector3D(0,0,1):new Vector3D(0,1,0));u.Normalize();u*=radius;
   var v=Vector3D.CrossProduct(d,u);
   void Ribbon(Vector3D side){int j=lines.Positions.Count;lines.Positions.Add(a-side);lines.Positions.Add(a+side);lines.Positions.Add(c+side);lines.Positions.Add(c-side);foreach(int i in new[]{0,1,2,0,2,3})lines.TriangleIndices.Add(j+i);}
   Ribbon(u);Ribbon(v);
  }
  // Shared UV boundaries are rendered once, including at the seam of adjacent patches.
  var used=new HashSet<(int,int)>();
  int step=Math.Max(1,(model.Tiles.Count+39999)/40000);
  for(int f=0;f<model.Tiles.Count;f+=step){
   int start=f*16;int[] face=model.Faces[f];
   void Edge(int a,int c,int from,int delta){if(!used.Add((Math.Min(a,c),Math.Max(a,c))))return;for(int k=0;k<3;k++)Segment(mesh.Positions[start+from+k*delta],mesh.Positions[start+from+(k+1)*delta]);}
   Edge(face[0],face[1],0,4);Edge(face[1],face[2],12,1);Edge(face[3],face[2],3,4);Edge(face[0],face[3],0,1);
   // On coarser surfaces, show interior isoparametric rows and columns too.
   if(model.Tiles.Count<=2500)for(int k=1;k<=2;k++)for(int j=0;j<3;j++){
    Segment(mesh.Positions[start+k*4+j],mesh.Positions[start+k*4+j+1]);
    Segment(mesh.Positions[start+j*4+k],mesh.Positions[start+(j+1)*4+k]);
   }
  }
  var material=new EmissiveMaterial(new SolidColorBrush(Color.FromRgb(25,65,75)));
  var geometry=new GeometryModel3D(lines,material){BackMaterial=material};geometry.Freeze();return geometry;
 });

 bool reliefBrushArmed;
 double reliefMillimeters;
 void ArmReliefBrush(){
  if(activeMesh==null||VersionOf(activeMesh).Nurbs==null){Status.Text="Rebuild the editable surface first.";return;}
  var dialog=new Window{Title="Raise / Lower",Owner=this,SizeToContent=SizeToContent.WidthAndHeight,WindowStartupLocation=WindowStartupLocation.CenterOwner};
  var panel=new StackPanel{Margin=new Thickness(14)};dialog.Content=panel;
  panel.Children.Add(new TextBlock{Text="Brush radius (mm)"});var radius=new TextBox{Text=brushRadius.ToString(),MinWidth=160};panel.Children.Add(radius);
  panel.Children.Add(new TextBlock{Text="Signed normal displacement (mm)"});var amount=new TextBox{Text=""};panel.Children.Add(amount);
  panel.Children.Add(new TextBlock{Text="Positive raises along surface normals; negative lowers. Smooth falloff toward the brush edge.",TextWrapping=TextWrapping.Wrap,MaxWidth=280,Margin=new Thickness(0,6,0,6)});
  var apply=new Button{Content="Start brush",IsDefault=true};panel.Children.Add(apply);double r=0,mm=0;
  apply.Click+=(o,e)=>{if(double.TryParse(radius.Text,out r)&&double.IsFinite(r)&&r>0&&double.TryParse(amount.Text,out mm)&&double.IsFinite(mm)&&Math.Abs(mm)>1e-8)dialog.DialogResult=true;else Status.Text="Enter a positive radius and nonzero signed displacement.";};
  if(dialog.ShowDialog()!=true)return;brushRadius=r;reliefMillimeters=mm;reliefBrushArmed=smoothBrushArmed=true;SurfaceDetail();Status.Text="Raise / Lower | drag or click the surface; Esc exits";
 }
 void ArmBoundary(){
  if(activeMesh==null||VersionOf(activeMesh).Nurbs==null){Status.Text="Rebuild the editable surface first.";return;}
  if(Layers.SelectedItem is not DockPanel row||row.Children[0] is not ToggleButton eye||eye.IsChecked!=true){Status.Text="Select a visible rebuilt surface.";return;}
  ResetSurfaceCurve();regionExtractArmed=false;curveEditMode=0;curveShowPoints=true;curvePicking=polygonRegion=true;SurfaceDetail();
  Status.Text="Insert Points | Left-click surface, right-drag to rotate, double-click to close.";
 }
 void ArmRegionExtraction(){
  if(!polygonRegion||!curveClosed||curvePaths==null||!ReferenceEquals(curveSourceMesh,activeMesh)){Status.Text="Insert points and double-click to close the boundary first.";return;}
  regionExtractArmed=true;Status.Text="Click the side of the closed boundary to keep as a new independent surface.";
 }
 void ExtractRegionAt(int view,Point point){
  var source=activeMesh;var hit=CurveHit(view,point);
  if(!regionExtractArmed||source==null||hit==null||curvePaths==null||!ReferenceEquals(curveSourceMesh,source)){Status.Text="Click the rebuilt surface within the desired region.";return;}
  try{
   var a=source.Positions[hit.VertexIndex1];var b=source.Positions[hit.VertexIndex2];var c=source.Positions[hit.VertexIndex3];
   var exact=a+hit.VertexWeight2*(b-a)+hit.VertexWeight3*(c-a);
   var patch=ScanSurfaceProcessing.PrepareEditableMesh(curvePaths.ExtractAt(curveVertices,exact));
   // Validate a real boundary before committing any new layer.
   SurfaceGeometry.Boundaries(patch);
   AddRegionLayer("Region Surface",patch);
   Status.Text="Region surface created | select Offset Surface to set distance in mm";
  }catch(Exception ex){Status.Text="Region not created: "+ex.Message;}
 }
 void AddRegionLayer(string name,MeshGeometry3D result){
  if(Layers.SelectedItem is not DockPanel sourceRow||sourceRow.Tag is not ValueTuple<MeshGeometry3D,Color?[]> before)throw new InvalidOperationException("Select a source surface first.");
  var sourceEye=(ToggleButton)sourceRow.Children[0];bool? wasVisible=sourceEye.IsChecked;
  regionExtractArmed=false;polygonRegion=false;curvePicking=false;ResetSurfaceCurve();controlArmed=smoothBrushArmed=false;
  void Set(MeshGeometry3D mesh,Color?[] colors){activeMesh=mesh;ScanReader.Colors.Clear();ScanReader.Colors.AddRange(colors);ClearClean();Properties.Text=$"{mesh.TriangleIndices.Count/3:N0} triangles";}
  Set(result,Array.Empty<Color?>());AddLayerRow(name,true,true);
  var created=(DockPanel)Layers.Items[Layers.Items.Count-1];regionLayers.Add(created);var createdEye=(ToggleButton)created.Children[0];
  sourceEye.IsChecked=false;Layers.SelectedItem=created;RefreshDisplay();
  editHistory.Record(()=>{
   Layers.Items.Remove(created);sourceEye.IsChecked=wasVisible;Set(before.Item1,before.Item2);Layers.SelectedItem=sourceRow;RefreshDisplay();Status.Text="Region operation undone";
  },()=>{
   Set(result,Array.Empty<Color?>());if(!Layers.Items.Contains(created))Layers.Items.Add(created);sourceEye.IsChecked=false;createdEye.IsChecked=true;Layers.SelectedItem=created;RefreshDisplay();Status.Text="Region operation redone";
  });
 }
 void OffsetRegion(){
  if(activeMesh==null||Layers.SelectedItem is not DockPanel row||!regionLayers.Contains(row)){Status.Text="Select an extracted Region Surface or an offset layer.";return;}
  var dialog=new Window{Title="Offset Surface",Owner=this,SizeToContent=SizeToContent.WidthAndHeight,WindowStartupLocation=WindowStartupLocation.CenterOwner};
  var panel=new StackPanel{Margin=new Thickness(14)};dialog.Content=panel;
  panel.Children.Add(new TextBlock{Text="Signed distance (mm), relative to face normals"});var input=new TextBox{Text="",MinWidth=180};panel.Children.Add(input);
  panel.Children.Add(new TextBlock{Text="Positive follows normals; negative goes the other way. A separate layer is created. Inspect clearance and intersections before fabrication.",TextWrapping=TextWrapping.Wrap,MaxWidth=290,Margin=new Thickness(0,6,0,6)});
  var apply=new Button{Content="Create Offset",IsDefault=true};panel.Children.Add(apply);double mm=0;
  apply.Click+=(o,e)=>{if(double.TryParse(input.Text,out mm)&&double.IsFinite(mm)&&Math.Abs(mm)>1e-8)dialog.DialogResult=true;else{input.Focus();input.SelectAll();}};
  if(dialog.ShowDialog()!=true)return;
  try{
   var source=activeMesh;var result=SurfaceGeometry.Offset(source,mm);CheckEdit(source,result);
   for(int i=0;i<source.Positions.Count;i++)if(Math.Abs((result.Positions[i]-source.Positions[i]).Length-Math.Abs(mm))>1e-6)throw new InvalidOperationException("A surface normal is undefined; offset canceled.");
   var mesh=ScanSurfaceProcessing.PrepareEditableMesh(result);AddRegionLayer($"Offset {mm:+0.###;-0.###} mm",mesh);Status.Text="Offset created; source preserved. Check direction and intersections.";
  }catch(Exception ex){Status.Text="Offset not created: "+ex.Message;}
 }
}
