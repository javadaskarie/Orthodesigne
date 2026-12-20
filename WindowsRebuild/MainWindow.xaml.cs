using System; using System.IO; using System.Windows; using System.Windows.Controls; using System.Windows.Media; using System.Windows.Media.Media3D;
namespace OrthoDesign;
public partial class MainWindow : Window {
 string displayMode="High Detail"; MeshGeometry3D? activeMesh;
 void DisplayMode(object s,RoutedEventArgs e){if(s is MenuItem item && item.Tag is string mode){displayMode=mode;ModePicker.SelectedItem=mode;RefreshDisplay();}}
 void PickMode(object s,SelectionChangedEventArgs e){if(ModePicker.SelectedItem is string mode && mode!=displayMode){displayMode=mode;RefreshDisplay();}}
 void RefreshDisplay(){comparingSurface=false;RefreshActiveDisplay();RefreshOtherLayers();if(Layers.SelectedItem is DockPanel row&&SolidDisplay(row) is Model3D model&&row.Children[0] is System.Windows.Controls.Primitives.ToggleButton eye&&eye.IsChecked==true)foreach(var visual in scanVisuals)if(visual!=null)visual.Content=model;}
 readonly System.Collections.Generic.Dictionary<DockPanel,(MeshGeometry3D wall,MeshGeometry3D infill,CheckBox showWall,CheckBox showInfill)> solidParts=new();
 void AttachSolidVisibility(DockPanel row,MeshGeometry3D wall,MeshGeometry3D infill){
 var controls=new StackPanel();var label=row.Children[1];row.Children.Remove(label);controls.Children.Add(label);
 var w=new CheckBox{Content="Wall",IsChecked=true};var f=new CheckBox{Content="Infill",IsChecked=true};controls.Children.Add(w);controls.Children.Add(f);row.Children.Add(controls);solidParts[row]=(wall,infill,w,f);
 w.Click+=(o,e)=>RefreshDisplay();f.Click+=(o,e)=>RefreshDisplay();RefreshDisplay();
 }
 Model3D SolidDisplay(DockPanel row){
 if(!solidParts.TryGetValue(row,out var p)||p.showWall.IsChecked==true&&p.showInfill.IsChecked==true)return null;
 var group=new Model3DGroup();var mat=new DiffuseMaterial(scanBrush);
 if(p.showWall.IsChecked==true)group.Children.Add(new GeometryModel3D(p.wall,mat){BackMaterial=mat});
 if(p.showInfill.IsChecked==true)group.Children.Add(new GeometryModel3D(p.infill,mat){BackMaterial=mat});
 if(group.CanFreeze)group.Freeze();return group;
 }
 // Cache only the current mesh's derived render geometry; never reduce the source mesh.
 MeshGeometry3D? renderCacheSource,renderCacheGeometry;
 string renderCacheMode="";
 Model3DGroup? colorRenderCache;
 Color?[]? colorRenderCacheValues;
 void RefreshActiveDisplay(){if(activeMesh==null)return;
 if(!ReferenceEquals(renderCacheSource,activeMesh)){renderCacheSource=activeMesh;renderCacheGeometry=null;renderCacheMode="";colorRenderCache=null;colorRenderCacheValues=null;}SyncLayerSelection();if(Layers.SelectedItem is DockPanel layer&&layer.Children[0] is System.Windows.Controls.Primitives.ToggleButton eye&&eye.IsChecked!=true){foreach(var visual in scanVisuals)if(visual!=null)visual.Content=null;return;}if(WholeEditableSelected()){ShowWholeEditableSelection();return;}if(selected.Count>0){PreviewClean();return;}if(activeMesh.TriangleIndices.Count==0){var points=renderCacheMode=="PointMarkers"&&renderCacheGeometry!=null?renderCacheGeometry:PointMarkers(activeMesh,null);renderCacheMode="PointMarkers";renderCacheGeometry=points;var material=new DiffuseMaterial(ActiveLayerBrush());var pm=new GeometryModel3D(points,material){BackMaterial=material};pm.Freeze();foreach(var v in scanVisuals)if(v!=null)v.Content=pm;return;}if(displayMode=="Original Scan Color"&&!editableSurfaceLayers.Contains(Layers.SelectedItem as DockPanel)){if(ShowOriginalColors())return;Status.Text="No supported original scan colors; showing standard material";}var mat=new MaterialGroup();mat.Children.Add(new DiffuseMaterial(ActiveLayerBrush()));if(displayMode=="Rendered")mat.Children.Add(new SpecularMaterial(Brushes.White,32));if(displayMode=="High Detail")mat.Children.Add(new SpecularMaterial(Brushes.Gray,12));var geometry=activeMesh;
if(displayMode=="Mesh"||displayMode=="Point Cloud"){
if(renderCacheMode==displayMode&&renderCacheGeometry!=null)geometry=renderCacheGeometry;
else{
var g=new MeshGeometry3D();var b=activeMesh.Bounds;double r=Math.Max(b.SizeX,Math.Max(b.SizeY,b.SizeZ))*.0007;
void Tri(Point3D a,Point3D b,Point3D c){int n=g.Positions.Count;g.Positions.Add(a);g.Positions.Add(b);g.Positions.Add(c);g.TriangleIndices.Add(n);g.TriangleIndices.Add(n+1);g.TriangleIndices.Add(n+2);}
void Quad(Point3D a,Point3D b,Point3D c,Point3D d){int n=g.Positions.Count;g.Positions.Add(a);g.Positions.Add(b);g.Positions.Add(c);g.Positions.Add(d);g.TriangleIndices.Add(n);g.TriangleIndices.Add(n+1);g.TriangleIndices.Add(n+2);g.TriangleIndices.Add(n);g.TriangleIndices.Add(n+2);g.TriangleIndices.Add(n+3);}
void Edge(Point3D a,Point3D b){var d=b-a;if(d.LengthSquared<1e-20)return;d.Normalize();var u=Vector3D.CrossProduct(d,new Vector3D(0,0,1));if(u.LengthSquared<.01)u=Vector3D.CrossProduct(d,new Vector3D(0,1,0));u.Normalize();u*=r;var v=Vector3D.CrossProduct(d,u);Quad(a-u,b-u,b+u,a+u);Quad(a-v,b-v,b+v,a+v);}
if(displayMode=="Mesh"){var seen=new System.Collections.Generic.HashSet<(int,int)>();void Add(int a,int b){if(seen.Add((Math.Min(a,b),Math.Max(a,b))))Edge(activeMesh.Positions[a],activeMesh.Positions[b]);}var t=activeMesh.TriangleIndices;for(int i=0;i+2<t.Count;i+=3){Add(t[i],t[i+1]);Add(t[i+1],t[i+2]);Add(t[i+2],t[i]);}}
else{foreach(var p in activeMesh.Positions){var x=new Vector3D(r,0,0);var y=new Vector3D(0,r,0);var z=new Vector3D(0,0,r);Tri(p-x,p+x,p+y);Tri(p-x,p+x,p-y);Tri(p-x,p+x,p+z);Tri(p-x,p+x,p-z);Tri(p-y,p+y,p+z);Tri(p-y,p+y,p-z);}}
g.Freeze();geometry=g;renderCacheGeometry=g;renderCacheMode=displayMode;}}
var model=new GeometryModel3D(geometry,mat){BackMaterial=mat};model.Freeze();var shown=ShowControls(model);foreach(var v in scanVisuals)if(v!=null)v.Content=shown;Status.Text=displayMode=="Original Scan Color"?"No supported original scan colors; showing standard material":string.IsNullOrEmpty(anatomicalWarning)?displayMode:anatomicalWarning;}
 bool ShowOriginalColors(){
 if(activeMesh==null||ScanReader.Colors.Count!=activeMesh.Positions.Count||ScanReader.Colors.Exists(c=>!c.HasValue))return false;
 if(colorRenderCache!=null&&colorRenderCacheValues!=null&&colorRenderCacheValues.Length==ScanReader.Colors.Count){
 bool same=true;for(int i=0;i<colorRenderCacheValues.Length;i++)if(colorRenderCacheValues[i]!=ScanReader.Colors[i]){same=false;break;}
 if(same){foreach(var v in scanVisuals)if(v!=null)v.Content=colorRenderCache;Status.Text="Original Scan Color | approximate vertex RGB";return true;}}
 var group=new Model3DGroup();var buckets=new System.Collections.Generic.Dictionary<int,MeshGeometry3D>();var t=activeMesh.TriangleIndices;
 for(int i=0;i+2<t.Count;i+=3){var a=ScanReader.Colors[t[i]].Value;var b=ScanReader.Colors[t[i+1]].Value;var c=ScanReader.Colors[t[i+2]].Value;
 int r=(a.R+b.R+c.R)/3,g=(a.G+b.G+c.G)/3,bl=(a.B+b.B+c.B)/3;int key=((r>>4)<<8)|((g>>4)<<4)|(bl>>4);
 if(!buckets.TryGetValue(key,out var mesh)){mesh=new MeshGeometry3D();buckets.Add(key,mesh);}
 for(int j=0;j<3;j++){mesh.TriangleIndices.Add(mesh.Positions.Count);mesh.Positions.Add(activeMesh.Positions[t[i+j]]);}}
 foreach(var pair in buckets){int k=pair.Key;var brush=new SolidColorBrush(Color.FromRgb((byte)(((k>>8)&15)*17),(byte)(((k>>4)&15)*17),(byte)((k&15)*17)));var mat=new EmissiveMaterial(brush);group.Children.Add(new GeometryModel3D(pair.Value,mat){BackMaterial=mat});}
 group.Freeze();colorRenderCache=group;colorRenderCacheValues=ScanReader.Colors.ToArray();foreach(var v in scanVisuals)if(v!=null)v.Content=group;Status.Text="Original Scan Color | approximate vertex RGB";return true;
 }
 int expandedView=-1; Brush scanBrush=new SolidColorBrush(Color.FromRgb(232,217,191)); Brush surfaceBrush=new SolidColorBrush(Color.FromRgb(25,185,209));
 readonly System.Collections.Generic.HashSet<DockPanel> editableSurfaceLayers=new();
 Brush LayerBrush(DockPanel row)=>row!=null&&editableSurfaceLayers.Contains(row)?surfaceBrush:scanBrush;
 Brush ActiveLayerBrush()=>LayerBrush(Layers.SelectedItem as DockPanel);
 readonly ModelVisual3D[] scanVisuals=new ModelVisual3D[4]; readonly Point3D scanCenter=new Point3D(0,0,0); Matrix3D baseAlignment=Matrix3D.Identity; Quaternion orientation=Quaternion.Identity; bool scanLoaded; 
 readonly Viewport3D[] ports=new Viewport3D[4]; readonly TextBlock[] viewLabels=new TextBlock[4]; readonly Vector3D[] directions={new(1,-1,1),new(0,0,1),new(0,-1,0),new(1,0,0)};
 public MainWindow(){InitializeComponent(); Title="Orthodesign"; SetupEditingToolbar(); SetupCleanPanel(); Layers.SelectionChanged+=(o,e)=>SelectLayer(); SetupBranding(); string[] names={"Perspective","Top","Front","Lateral"}; for(int i=0;i<4;i++){var panel=new DockPanel{Background=Brushes.Black,Margin=new Thickness(2)}; var label=new TextBlock{Text=names[i],Background=(Brush)Resources["ChromeFace"],Padding=new Thickness(5)}; viewLabels[i]=label; int viewIndex=i; label.MouseLeftButtonDown+=(sender,args)=>{if(args.ClickCount==2&&!curvePicking&&!regionExtractArmed){ToggleView(viewIndex);args.Handled=true;}}; if(i==0){DockPanel.SetDock(label,Dock.Top);panel.Children.Add(label);}else{int index=i; var header=new DockPanel(); var toggle=new Button{Content=new System.Windows.Shapes.Polygon{Points=new PointCollection{new Point(0,0),new Point(10,0),new Point(5,6)},Fill=Brushes.Black,Stretch=Stretch.None,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center},Width=24,Background=Brushes.LightGray,ToolTip="Select view"}; DockPanel.SetDock(toggle,Dock.Right);header.Children.Add(toggle);header.Children.Add(label); var menu=new ContextMenu(); string[] choices=i==1?new[]{"Top","Bottom"}:i==2?new[]{"Front","Back"}:new[]{"Lateral","Medial"}; foreach(string choice in choices){var item=new MenuItem{Header=choice};item.Click+=(sender,args)=>SetView(index,choice);menu.Items.Add(item);}toggle.Click+=(sender,args)=>{menu.PlacementTarget=toggle;menu.IsOpen=true;};DockPanel.SetDock(header,Dock.Top);panel.Children.Add(header);}ports[i]=new Viewport3D{ClipToBounds=true};ports[i].MouseLeftButtonDown+=(sender,args)=>{if(args.ClickCount==2&&!curvePicking&&!regionExtractArmed){ToggleView(viewIndex);args.Handled=true;}};var navigationSurface=new Grid{Background=Brushes.Transparent};navigationSurface.Children.Add(ports[i]);panel.Children.Add(navigationSurface); WireNavigation(panel,viewIndex,navigationSurface);Grid.SetRow(panel,i/2);Grid.SetColumn(panel,i%2);Views.Children.Add(panel);var dir=directions[i];dir.Normalize();var pos=new Point3D()+dir*1400;ports[i].Camera=i==0?new PerspectiveCamera(pos,-dir*1400,ViewUp(i),45):new OrthographicCamera(pos,-dir*1400,ViewUp(i),1000);}SetupGridMenu();UpdateGrids();Loaded+=(s,e)=>FitStartupGrid();}


 void SetupBranding(){
 try{
 var uri=new Uri("pack://application:,,,/Assets/OrthoDesign-logo.png",UriKind.Absolute);
 var resource=Application.GetResourceStream(uri);if(resource==null)return;
 var bitmap=new System.Windows.Media.Imaging.BitmapImage();using(var stream=resource.Stream){bitmap.BeginInit();bitmap.CacheOption=System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;bitmap.StreamSource=stream;bitmap.EndInit();}bitmap.Freeze();
 Icon=bitmap;
 var root=(DockPanel)Content;var bar=(StackPanel)root.Children[1];root.Children.RemoveAt(1);
 var header=new DockPanel{Background=(Brush)Resources["ChromeFace"]};DockPanel.SetDock(header,Dock.Top);
 var logo=new Border{Width=50,Height=50,Margin=new Thickness(4),Padding=new Thickness(2),CornerRadius=new CornerRadius(5),BorderThickness=new Thickness(2),BorderBrush=(Brush)Resources["ChromeEdge"],Background=(Brush)Resources["ChromeFace"],Child=new Image{Source=bitmap,Stretch=Stretch.Uniform},Effect=new System.Windows.Media.Effects.DropShadowEffect{BlurRadius=8,ShadowDepth=3,Opacity=.45}};
 DockPanel.SetDock(logo,Dock.Left);header.Children.Add(logo);header.Children.Add(bar);root.Children.Insert(1,header);
 }catch(IOException){}catch(InvalidOperationException){}
 }
 void FitStartupGrid(){
 if(scanLoaded)return;
 double radius=2000;
 for(int i=0;i<4;i++){
 var port=ports[i]; double aspect=Math.Max(.01,port.ActualWidth/Math.Max(1,port.ActualHeight));
 // Only the three empty orthographic views start 20% closer. Import fits its own cameras.
 if(port.Camera is OrthographicCamera oc)oc.Width=2*radius*.98*Math.Min(1,aspect)/1.125*1.35/Math.Pow(1.2,5);
 else if(port.Camera is PerspectiveCamera pc){
 var dir=directions[i];dir.Normalize();var forward=-dir;
 var right=Vector3D.CrossProduct(forward,pc.UpDirection);right.Normalize();
 var up=Vector3D.CrossProduct(right,forward);double tan=Math.Tan(pc.FieldOfView*Math.PI/360),distance=0;
 foreach(int x in new[]{-1,1})foreach(int y in new[]{-1,1}){
 var corner=new Vector3D(x*radius,y*radius,0);
 distance=Math.Max(distance,Vector3D.DotProduct(corner,dir)+1.06*Math.Max(Math.Abs(Vector3D.DotProduct(corner,right)),aspect*Math.Abs(Vector3D.DotProduct(corner,up)))/tan);
 }
 distance=Math.Min(distance, radius*.65);pc.Position=scanCenter+dir*distance;pc.LookDirection=-dir*distance;
 }
 }
 }
 double gridStep=100; bool gridVisible=true, axesVisible=true;
 readonly ModelVisual3D[] grids=new ModelVisual3D[4];
 void SetupGridMenu(){
 var root=(DockPanel)Content; var menu=(Menu)root.Children[0]; var view=(MenuItem)menu.Items[1];
 var settings=new MenuItem{Header="Grid Settings"};view.Items.Add(settings);
 var sizes=new System.Collections.Generic.List<MenuItem>();
 foreach(double step in new double[]{1,10,100}){var item=new MenuItem{Header=step+" mm",IsCheckable=true,IsChecked=step==gridStep};sizes.Add(item);settings.Items.Add(item);item.Click+=(o,e)=>{gridStep=step;foreach(var choice in sizes)choice.IsChecked=choice==item;UpdateGrids();};}
 settings.Items.Add(new Separator());
 var show=new MenuItem{Header="Show grid",IsCheckable=true,IsChecked=true};settings.Items.Add(show);show.Click+=(o,e)=>{gridVisible=show.IsChecked;UpdateGrids();};
 var axes=new MenuItem{Header="Show axes",IsCheckable=true,IsChecked=true};settings.Items.Add(axes);axes.Click+=(o,e)=>{axesVisible=axes.IsChecked;UpdateGrids();};
 }
 void UpdateGrids(){
 double extent=6000; if(activeMesh!=null){var b=activeMesh.Bounds;extent=Math.Max(extent,Math.Max(b.SizeX,Math.Max(b.SizeY,b.SizeZ))*4);} int count=(int)Math.Clamp(Math.Ceiling(extent/gridStep),10,2000);double radius=count*gridStep;
 for(int i=0;i<4;i++){
 var port=ports[i];if(grids[i]!=null)port.Children.Remove(grids[i]);
 var group=new Model3DGroup();var u=i==3?new Vector3D(0,1,0):new Vector3D(1,0,0);var v=i<2?new Vector3D(0,1,0):new Vector3D(0,0,1);
 void Lines(Brush brush, System.Collections.Generic.List<(Point3D,Point3D)> lines,double width){
 var mesh=new MeshGeometry3D();foreach(var (a,b) in lines){var d=b-a;d.Normalize();var normal=Vector3D.CrossProduct(u,v);var w=Vector3D.CrossProduct(normal,d)*width;int n=mesh.Positions.Count;mesh.Positions.Add(a-w);mesh.Positions.Add(b-w);mesh.Positions.Add(b+w);mesh.Positions.Add(a+w);foreach(int k in new[]{0,1,2,0,2,3})mesh.TriangleIndices.Add(n+k);}
 var mat=new EmissiveMaterial(brush);group.Children.Add(new GeometryModel3D(mesh,mat){BackMaterial=mat});}
 if(gridVisible){var lines=new System.Collections.Generic.List<(Point3D,Point3D)>();for(int j=-count;j<=count;j++){if(j==0&&axesVisible)continue;double t=j*gridStep;lines.Add((scanCenter+u*t-v*radius,scanCenter+u*t+v*radius));lines.Add((scanCenter+v*t-u*radius,scanCenter+v*t+u*radius));}var bg=((DockPanel)Views.Children[i]).Background; Color color=bg is SolidColorBrush sb?sb.Color:bg is GradientBrush gb && gb.GradientStops.Count>0?gb.GradientStops[gb.GradientStops.Count/2].Color:Colors.White; Lines(.2126*color.R+.7152*color.G+.0722*color.B<140?Brushes.White:Brushes.Black,lines,gridStep*.012);}
 if(axesVisible){Lines(i==3?Brushes.Green:Brushes.Red,new(){(scanCenter-u*radius,scanCenter+u*radius)},gridStep*.035);Lines(i<2?Brushes.Green:Brushes.DodgerBlue,new(){(scanCenter-v*radius,scanCenter+v*radius)},gridStep*.035);}
 group.Freeze();grids[i]=new ModelVisual3D{Content=group};port.Children.Insert(0,grids[i]);
 }
 }
 void WireNavigation(DockPanel panel,int i,Grid navigationSurface){
 var port=ports[i]; var stroke=new System.Collections.Generic.List<Point>(); bool selecting=false; int gestureVersion=cleanGestureVersion; Point? selectStart=null,selectEnd=null;
 var overlay=new Canvas{IsHitTestVisible=false,ClipToBounds=true};cleanOverlays[i]=overlay;navigationSurface.Children.Add(overlay);Panel.SetZIndex(overlay,100);
 void SyncGesture(){if(gestureVersion==cleanGestureVersion)return;gestureVersion=cleanGestureVersion;stroke.Clear();selecting=false;selectStart=selectEnd=null;overlay.Children.Clear();}
 long lastGuideTick=0; void Guide(Point p){if(curvePicking&&!cleaning){overlay.Children.Clear();var hit=CurveHit(i,p);navigationSurface.Cursor=hit==null?System.Windows.Input.Cursors.Arrow:System.Windows.Input.Cursors.None;if(curveEditMode==3&&curveMoveIndex>=0){navigationSurface.Cursor=System.Windows.Input.Cursors.Arrow;DrawCurveAxes(i,overlay);return;}if(hit==null)return;DrawCurveGuide(i,p,hit,overlay);return;}navigationSurface.ClearValue(FrameworkElement.CursorProperty);if(!cleaning||activeMesh==null){if(overlay.Children.Count>0)overlay.Children.Clear();return;}overlay.Children.Clear();var ink=Brushes.Yellow;var fill=new SolidColorBrush(Color.FromArgb(45,255,220,0));
 void Shape(System.Windows.Shapes.Shape s){s.Stroke=ink;s.StrokeThickness=1;s.IsHitTestVisible=false;overlay.Children.Add(s);if(s is System.Windows.Shapes.Rectangle||s is System.Windows.Shapes.Ellipse||s is System.Windows.Shapes.Polygon){s.StrokeDashArray=new DoubleCollection{2,2};var animation=new System.Windows.Media.Animation.DoubleAnimation(0,4,new Duration(TimeSpan.FromMilliseconds(450))){RepeatBehavior=System.Windows.Media.Animation.RepeatBehavior.Forever};s.BeginAnimation(System.Windows.Shapes.Shape.StrokeDashOffsetProperty,animation);}}
 void Line(Point a,Point b){Shape(new System.Windows.Shapes.Line{X1=a.X,Y1=a.Y,X2=b.X,Y2=b.Y});}
 void Ellipse(Point center,double w,double h,Brush f){var e=new System.Windows.Shapes.Ellipse{Width=w,Height=h,Fill=f};Canvas.SetLeft(e,center.X-w/2);Canvas.SetTop(e,center.Y-h/2);Shape(e);}
 void Path(System.Collections.Generic.IEnumerable<Point> points,bool closed){var collection=new PointCollection(points);if(closed)Shape(new System.Windows.Shapes.Polygon{Points=collection,Fill=fill});else Shape(new System.Windows.Shapes.Polyline{Points=collection});}
 if(repairMode){Ellipse(p,repairSize,repairSize,fill);return;}
 if(cleanTool=="Select"){navigationSurface.Cursor=System.Windows.Input.Cursors.Arrow;return;}
 if(cleanTool=="Circle"){if(editableWorkspace&&selecting&&stroke.Count>0){double d=Math.Max(2,(p-stroke[0]).Length);Ellipse(stroke[0]+(p-stroke[0])*.5,d,d,fill);}else Ellipse(p,circleSize,circleSize,fill);return;}
 if(cleanTool=="Ellipse"){if(selecting&&stroke.Count>0){var start=stroke[0];var delta=p-start;bool horizontal=Math.Abs(delta.X)>=Math.Abs(delta.Y);var end=horizontal?new Point(p.X,start.Y):new Point(start.X,p.Y);var mid=new Point((start.X+end.X)/2,(start.Y+end.Y)/2);double major=Math.Max(ellipseSize,Math.Max(Math.Abs(delta.X),Math.Abs(delta.Y)));Ellipse(mid,horizontal?major:ellipseSize,horizontal?ellipseSize:major,fill);}else Ellipse(p,ellipseSize,ellipseSize,fill);return;}
 if(cleanTool=="Box Select"&&!selecting&&selectStart.HasValue&&selectEnd.HasValue){var a0=selectStart.Value;var b0=selectEnd.Value;var box=new System.Windows.Shapes.Rectangle{Width=Math.Max(2,Math.Abs(a0.X-b0.X)),Height=Math.Max(2,Math.Abs(a0.Y-b0.Y)),StrokeDashArray=new DoubleCollection{2,2},Fill=fill};Canvas.SetLeft(box,Math.Min(a0.X,b0.X));Canvas.SetTop(box,Math.Min(a0.Y,b0.Y));Shape(box);return;}
 if(cleanTool=="Brush"){if(selecting&&stroke.Count>1){var trail=new System.Windows.Shapes.Polyline{Points=new PointCollection(stroke),Stroke=new SolidColorBrush(Color.FromArgb(100,255,200,0)),StrokeThickness=brushSize,StrokeLineJoin=PenLineJoin.Round,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round};overlay.Children.Add(trail);}Ellipse(p,brushSize,brushSize,fill);return;}
 if(cleanTool=="Polygon"&&stroke.Count>0){var points=new System.Collections.Generic.List<Point>(stroke){p};Path(points,true);foreach(var q in stroke)Ellipse(q,6,6,ink);return;}
 if(!selecting||stroke.Count==0){Line(p-new Vector(7,0),p+new Vector(7,0));Line(p-new Vector(0,7),p+new Vector(0,7));return;}
 var a=stroke[0];var center=new Point((a.X+p.X)/2,(a.Y+p.Y)/2);double w=Math.Max(2,Math.Abs(a.X-p.X)),h=Math.Max(2,Math.Abs(a.Y-p.Y));
 if(cleanTool=="Line Cut"){Line(a,p);var d=p-a;if(d.LengthSquared>1){d.Normalize();var normal=new Vector(-d.Y,d.X);var tip=center+normal*24;Line(center,tip);Line(tip,tip-normal*8+d*5);Line(tip,tip-normal*8-d*5);}return;}
 if(cleanTool=="Diamond"){Path(new[]{new Point(center.X,center.Y-h/2),new Point(center.X+w/2,center.Y),new Point(center.X,center.Y+h/2),new Point(center.X-w/2,center.Y)},true);return;}
 if(cleanTool=="Lasso"){var points=new System.Collections.Generic.List<Point>(stroke){p};Path(points,true);return;}
 var rect=new System.Windows.Shapes.Rectangle{Width=w,Height=h,Fill=fill,StrokeDashArray=new DoubleCollection{2,2}};Canvas.SetLeft(rect,center.X-w/2);Canvas.SetTop(rect,center.Y-h/2);Shape(rect);
 }
 Point last=new Point(); bool dragging=false, orbit=false;
 panel.PreviewMouseLeftButtonDown+=(o,e)=>{if(!cleaning && !curvePicking && e.ClickCount==2 && !(e.OriginalSource is System.Windows.Controls.Primitives.ButtonBase)){ToggleView(i);e.Handled=true;}};
 void Zoom(double factor){if(port.Camera is OrthographicCamera oc)oc.Width=Math.Max(.0001,oc.Width*factor);else if(port.Camera is PerspectiveCamera pc){var target=pc.Position+pc.LookDirection;pc.LookDirection*=factor;pc.Position=target-pc.LookDirection;}}
 void Move(double x,double y,bool rotate){if(port.Camera is not ProjectionCamera c)return;var forward=c.LookDirection;double distance=forward.Length;if(distance<1e-9)return;forward.Normalize();var right=Vector3D.CrossProduct(forward,c.UpDirection);right.Normalize();var up=Vector3D.CrossProduct(right,forward);if(rotate&&i==0){var target=c.Position+c.LookDirection;var q=new Quaternion(up,-x*.35)*new Quaternion(right,-y*.35);var m=Matrix3D.Identity;m.Rotate(q);c.LookDirection=m.Transform(c.LookDirection);c.UpDirection=m.Transform(c.UpDirection);c.Position=target-c.LookDirection;}else{double scale=(c is OrthographicCamera oc?oc.Width:2*distance*Math.Tan(Math.PI/8))/Math.Max(1,port.ActualWidth);c.Position+=(-right*x+up*y)*scale;}}
 panel.PreviewMouseWheel+=(o,e)=>{Zoom(Math.Pow(1.15,-e.Delta/120.0));e.Handled=true;};
 navigationSurface.AddHandler(UIElement.PreviewMouseLeftButtonDownEvent,new System.Windows.Input.MouseButtonEventHandler((o,e)=>{SyncGesture();if(!cleaning||activeMesh==null)return;dragging=false;selectStart=selectEnd=null;if(!repairMode&&cleanTool=="Polygon"){stroke.Add(e.GetPosition(port));if(e.ClickCount==2){SelectClean(i,stroke);stroke.Clear();}Guide(e.GetPosition(port));e.Handled=true;return;}stroke.Clear();stroke.Add(e.GetPosition(port));selecting=true;navigationSurface.CaptureMouse();Guide(e.GetPosition(port));e.Handled=true;}),true); navigationSurface.AddHandler(UIElement.PreviewMouseLeftButtonUpEvent,new System.Windows.Input.MouseButtonEventHandler((o,e)=>{SyncGesture();if(cleaning&&!repairMode&&cleanTool=="Polygon"){e.Handled=true;return;}if(!selecting)return;selecting=false;stroke.Add(e.GetPosition(port));navigationSurface.ReleaseMouseCapture();if(repairMode)PreviewRepair(i,stroke);else if(cleanTool!="Select"||(stroke[0]-stroke[stroke.Count-1]).Length<=5)SelectClean(i,stroke);if(cleanTool=="Box Select"){selectStart=stroke[0];selectEnd=stroke[stroke.Count-1];}stroke.Clear();Guide(e.GetPosition(port));e.Handled=true;}),true); Point? objectPickStart=null;bool curveDrag=false;DockPanel movingRow=null;Transform3D moveStart=null;Vector3D moveDelta=new Vector3D();
 navigationSurface.MouseDown+=(o,e)=>{if(e.StylusDevice!=null)return;
 if(surfaceDrag!=null){e.Handled=true;return;}
 if(editableWorkspace&&e.ChangedButton==System.Windows.Input.MouseButton.Left){
  if(comparingSurface||creatingEditableSurface){e.Handled=true;return;}
  if(regionExtractArmed){e.Handled=true;objectPickStart=null;dragging=false;ExtractRegionAt(i,e.GetPosition(port));return;}
  if(polygonRegion&&curvePicking&&e.ClickCount==1){e.Handled=true;objectPickStart=null;dragging=false;PickSurface(i,e.GetPosition(port));return;}
  if(controlArmed||smoothBrushArmed){
   e.Handled=true;objectPickStart=null;dragging=false;
   if(BeginSurfaceDrag(i,e.GetPosition(port))&&!navigationSurface.CaptureMouse())CancelSurfaceTool();
   return;
  }
 }
 if(polygonRegion&&curvePicking&&!cleaning&&curveEditMode==0&&e.ChangedButton==System.Windows.Input.MouseButton.Left&&e.ClickCount==2){objectPickStart=null;dragging=false;try{if(CurveHit(i,e.GetPosition(port))==null)throw new InvalidOperationException("Double-click the rebuilt surface to close the boundary.");if(!curveClosed){if(curveControls.Count<3)throw new InvalidOperationException("At least three points are required");CloseSurfaceCurve();}Status.Text="Boundary closed | Create Region Surface, then click the side to keep";}catch(Exception ex){Status.Text=ex.Message;}e.Handled=true;return;}if(curvePicking&&!cleaning&&curveEditMode==3&&e.ChangedButton==System.Windows.Input.MouseButton.Left){if(!PickCurveAxis(i,e.GetPosition(port))){curveMoveIndex=-1;if(!PickDisplayedControl(i,e.GetPosition(port)))PickCurveVertex(i,e.GetPosition(port));}Guide(e.GetPosition(port));curveDrag=false;e.Handled=true;return;}if(!cleaning&&!curvePicking&&e.ChangedButton==System.Windows.Input.MouseButton.Left&&HitLayer(i,e.GetPosition(port)) is DockPanel hitRow){Layers.SelectedItem=hitRow;movingRow=hitRow;moveStart=scanVisuals[i].Transform;moveDelta=new Vector3D();last=e.GetPosition(port);navigationSurface.CaptureMouse();e.Handled=true;return;}if(e.ChangedButton==System.Windows.Input.MouseButton.Middle||e.ChangedButton==System.Windows.Input.MouseButton.Right||e.ChangedButton==System.Windows.Input.MouseButton.Left){last=e.GetPosition(port);objectPickStart=!cleaning&&e.ChangedButton==System.Windows.Input.MouseButton.Left?last:(Point?)null;dragging=true;orbit=i==0&&e.ChangedButton!=System.Windows.Input.MouseButton.Middle;navigationSurface.CaptureMouse();}};
 navigationSurface.AddHandler(UIElement.MouseMoveEvent,new System.Windows.Input.MouseEventHandler((o,e)=>{SyncGesture();var pointer=e.GetPosition(port);long now=Environment.TickCount64;if(now-lastGuideTick<16)return;lastGuideTick=now;
 if(surfaceDrag is SurfaceDrag activeDrag&&activeDrag.View==i){UpdateSurfaceDrag(activeDrag,pointer);e.Handled=true;return;}
 if(movingRow!=null){if(port.Camera is ProjectionCamera camera){var forward=camera.LookDirection;double distance=forward.Length;forward.Normalize();var right=Vector3D.CrossProduct(forward,camera.UpDirection);right.Normalize();var up=Vector3D.CrossProduct(right,forward);double scale=(camera is OrthographicCamera oc?oc.Width:2*distance*Math.Tan(((PerspectiveCamera)camera).FieldOfView*Math.PI/360))/Math.Max(1,port.ActualWidth);var d=pointer-last;moveDelta=(right*d.X-up*d.Y)*scale;var m=moveStart.Value;m.Translate(moveDelta);var t=new MatrixTransform3D(m);t.Freeze();foreach(var visual in scanVisuals)if(visual!=null)visual.Transform=t;}e.Handled=true;return;}if(curveDrag){Guide(pointer);e.Handled=true;return;}if(selecting){if((pointer-stroke[stroke.Count-1]).LengthSquared>=16){stroke.Add(pointer);Guide(pointer);if(!repairMode&&cleanTool=="Brush"&&!selectingClean)SelectClean(i,stroke);}e.Handled=true;return;}if(!dragging){Guide(pointer);return;}var p=e.GetPosition(port);Move(p.X-last.X,p.Y-last.Y,orbit);last=p;}),true);
 navigationSurface.MouseUp+=(o,e)=>{var p=e.GetPosition(port);
 if(surfaceDrag is SurfaceDrag finished&&finished.View==i){
  e.Handled=true;
  if(e.ChangedButton==System.Windows.Input.MouseButton.Left){
   UpdateSurfaceDrag(finished,p);surfaceDrag=null;overlay.Children.Clear();
   navigationSurface.ReleaseMouseCapture();FinishSurfaceDrag(finished);
  }
  return;
 }
 if(movingRow!=null&&e.ChangedButton==System.Windows.Input.MouseButton.Left){var row=movingRow;movingRow=null;foreach(var visual in scanVisuals)if(visual!=null)visual.Transform=moveStart;navigationSurface.ReleaseMouseCapture();if((p-last).Length>3)MoveSelectedLayer(row,moveDelta);e.Handled=true;return;}if(curveDrag&&e.ChangedButton==System.Windows.Input.MouseButton.Left){curveDrag=false;navigationSurface.ReleaseMouseCapture();if(CurveHit(i,p)!=null)PickCurveVertex(i,p);else curveMoveIndex=-1;Guide(p);e.Handled=true;return;}bool pick=!cleaning&&e.ChangedButton==System.Windows.Input.MouseButton.Left&&objectPickStart.HasValue&&(p-objectPickStart.Value).Length<=3;objectPickStart=null;dragging=false;navigationSurface.ReleaseMouseCapture();if(pick)PickSurface(i,p);};navigationSurface.LostMouseCapture+=(o,e)=>{if(surfaceDrag?.View==i){surfaceDrag=null;overlay.Children.Clear();}if(movingRow!=null){movingRow=null;foreach(var visual in scanVisuals)if(visual!=null)visual.Transform=moveStart;}curveDrag=false;dragging=false;if(selecting){selecting=false;stroke.Clear();overlay.Children.Clear();}};navigationSurface.MouseLeave+=(o,e)=>{navigationSurface.ClearValue(FrameworkElement.CursorProperty);if(curvePicking)overlay.Children.Clear();if(!selecting&&!(cleanTool=="Box Select"&&selectStart.HasValue))overlay.Children.Clear();};
 panel.IsManipulationEnabled=true;
 panel.ManipulationStarting+=(o,e)=>{e.ManipulationContainer=panel;e.Mode=System.Windows.Input.ManipulationModes.Scale|System.Windows.Input.ManipulationModes.Translate;e.Handled=true;};
 panel.ManipulationDelta+=(o,e)=>{var d=e.DeltaManipulation;int count=0;foreach(var manipulator in e.Manipulators)count++;if(count>=2){double scale=Math.Sqrt(d.Scale.X*d.Scale.Y);if(double.IsFinite(scale)&&scale>0)Zoom(Math.Clamp(Math.Pow(1/scale,2.2),.25,4));}else if(count==1)Move(d.Translation.X,d.Translation.Y,i==0);e.Handled=true;};
 panel.ManipulationInertiaStarting+=(o,e)=>{e.Cancel();e.Handled=true;};
 }
 void ToggleView(int index){
 expandedView=expandedView==index?-1:index;
 for(int j=0;j<4;j++){
 var panel=(DockPanel)Views.Children[j];
 bool full=expandedView==j;
 panel.Visibility=expandedView<0||full?Visibility.Visible:Visibility.Collapsed;
 Grid.SetRow(panel,full?0:j/2);Grid.SetColumn(panel,full?0:j%2);
 Grid.SetRowSpan(panel,full?2:1);Grid.SetColumnSpan(panel,full?2:1);
 }
 }
 Vector3D ViewUp(int i)=>i==1?new Vector3D(0,directions[i].Z>0?-1:1,0):new Vector3D(0,0,1);
 void SetView(int i,string name){directions[i]=name switch{"Top"=>new Vector3D(0,0,1),"Bottom"=>new Vector3D(0,0,-1),"Front"=>new Vector3D(0,-1,0),"Back"=>new Vector3D(0,1,0),"Medial"=>new Vector3D(-1,0,0),_=>new Vector3D(1,0,0)};if((name=="Lateral"||name=="Medial")&&anatomicalLateralSign!=0)directions[i]*=anatomicalLateralSign;viewLabels[i].Text=name;if(ports[i].Camera is OrthographicCamera camera){var target=upperLimbCandidate?camera.Position+camera.LookDirection:scanCenter;double distance=Math.Max(1,(camera.Position-target).Length);var dir=directions[i];dir.Normalize();camera.Position=target+dir*distance;camera.LookDirection=target-camera.Position;camera.UpDirection=ViewUp(i);}}
 void ResetViewDirections(){if(expandedView>=0)ToggleView(expandedView);directions[0]=new(1,-1,1);directions[1]=new(0,0,1);directions[2]=new(0,-1,0);directions[3]=new(1,0,0);string[] names={"Perspective","Top","Front","Lateral"};for(int i=0;i<4;i++)viewLabels[i].Text=names[i];}

 bool cleaning,repairMode;double repairSize=80;MeshGeometry3D repairCandidate,repairSource;
 readonly Canvas[] cleanOverlays=new Canvas[4];
 int cleanGestureVersion;
 void ResetCleanGuides(){pendingClean=null;deleteAfterSelection=false;cleanGestureVersion++;System.Windows.Input.Mouse.Capture(null);foreach(var canvas in cleanOverlays)canvas?.Children.Clear();}

 readonly System.Collections.Generic.HashSet<int> selected=new();
 readonly ModelVisual3D[] selectionVisuals=new ModelVisual3D[4];
 string cleanTool="Select";
 static bool EllipseDragHit(Point p,Point a,Point b,double size){if(size<=0)return false;var d=b-a;bool horizontal=Math.Abs(d.X)>=Math.Abs(d.Y);double major=Math.Max(size,Math.Max(Math.Abs(d.X),Math.Abs(d.Y)));double cx=horizontal?(a.X+b.X)/2:a.X,cy=horizontal?a.Y:(a.Y+b.Y)/2;double rx=(horizontal?major:size)/2,ry=(horizontal?size:major)/2;return Math.Pow((p.X-cx)/rx,2)+Math.Pow((p.Y-cy)/ry,2)<=1;}
 double brushSize=20, circleSize=20, ellipseSize=20;
 bool selectThrough=true;
 void SetupCleanPanel(){
 var root=(DockPanel)Content;
 StackPanel left=null;TabControl tabs=null;
 foreach(UIElement child in root.Children){if(child is StackPanel sp&&DockPanel.GetDock(sp)==Dock.Left)left=sp;if(child is TabControl tc)tabs=tc;}
 if(left==null||tabs==null)return;
 var panel=new StackPanel();var tab=new TabItem{Header="Clean Scan",Content=new ScrollViewer{Content=panel,VerticalScrollBarVisibility=ScrollBarVisibility.Auto}};tab.Visibility=Visibility.Collapsed;tabs.Items.Add(tab);
 var repairPanel=new StackPanel();var repairTab=new TabItem{Header="Repair Scan",Content=repairPanel};repairTab.Visibility=Visibility.Collapsed;tabs.Items.Add(repairTab);
 void ShowTool(TabItem target){target.Visibility=Visibility.Visible;tabs.SelectedItem=target;}
 var toggle=new System.Windows.Controls.Primitives.ToggleButton{Content="Clean Scan",Margin=new Thickness(3),Padding=new Thickness(5)};
 void Activate(bool enabled){if(cleaning!=enabled)ResetCleanGuides();cleaning=enabled;toggle.IsChecked=enabled;foreach(var child in Views.Children)if(child is DockPanel view)view.IsManipulationEnabled=!enabled;Status.Text=enabled?"Clean Scan active: drag with left mouse; right mouse navigates":"Navigation";} toggle.Click+=(o,e)=>{if(toggle.IsChecked==true){ShowTool(tab);Activate(true);}else{tabs.SelectedIndex=0;Activate(false);ClearClean();}};tabs.SelectionChanged+=(o,e)=>{if(e.Source==tabs){Activate(tabs.SelectedItem==tab||tabs.SelectedItem==repairTab);repairMode=tabs.SelectedItem==repairTab;toggle.IsChecked=tabs.SelectedItem==tab;tab.Visibility=tabs.SelectedItem==tab?Visibility.Visible:Visibility.Collapsed;repairTab.Visibility=tabs.SelectedItem==repairTab?Visibility.Visible:Visibility.Collapsed;ResetCleanGuides();}};
 var nav=new Button{Content="➤ Select",ToolTip="Exit active tool and return to navigation"};var row=new System.Windows.Controls.Primitives.UniformGrid{Columns=2,HorizontalAlignment=HorizontalAlignment.Center};left.Width=80;left.Margin=new Thickness(2);var selectIcon=new StackPanel{HorizontalAlignment=HorizontalAlignment.Center};selectIcon.Children.Add(new TextBlock{Text="➤",TextAlignment=TextAlignment.Center,FontSize=9});selectIcon.Children.Add(new TextBlock{Text="Select",TextAlignment=TextAlignment.Center,FontSize=8});nav.Content=selectIcon;StackPanel MeshIcon(string label,bool plus){var stack=new StackPanel{HorizontalAlignment=HorizontalAlignment.Center};var canvas=new Canvas{Width=17,Height=13};canvas.Children.Add(new System.Windows.Shapes.Path{Data=Geometry.Parse("M 1,1 L 8,1 L 4,6 L 1,1 M 1,1 L 1,11 L 4,6 L 8,11 L 1,11 M 8,1 L 12,5 L 4,6 L 8,11"),Stroke=Brushes.Black,StrokeThickness=.8});canvas.Children.Add(new System.Windows.Shapes.Line{X1=10,Y1=9,X2=16,Y2=9,Stroke=Brushes.Black,StrokeThickness=1.5});if(plus)canvas.Children.Add(new System.Windows.Shapes.Line{X1=13,Y1=6,X2=13,Y2=12,Stroke=Brushes.Black,StrokeThickness=1.5});stack.Children.Add(canvas);stack.Children.Add(new TextBlock{Text=label.Replace(" ","\n"),TextAlignment=TextAlignment.Center,FontSize=8,LineHeight=9,LineStackingStrategy=LineStackingStrategy.BlockLineHeight});return stack;}toggle.Content=MeshIcon("Clean Scan",false);var repairButton=new System.Windows.Controls.Primitives.ToggleButton{Content=MeshIcon("Repair Scan",true),Width=38,Height=38,Padding=new Thickness(0),ToolTip="Repair Scan"};nav.Height=38;toggle.Height=38;nav.Width=38;toggle.Width=38;nav.Padding=new Thickness(0);toggle.Padding=new Thickness(0);void Raised(System.Windows.Controls.Primitives.ButtonBase button){
 var template=new ControlTemplate(button.GetType());
 var border=new FrameworkElementFactory(typeof(Border));border.Name="Face";border.SetValue(Border.CornerRadiusProperty,new CornerRadius(6));border.SetValue(Border.BorderThicknessProperty,new Thickness(1));border.SetValue(Border.BorderBrushProperty,(Brush)Resources["ChromeEdge"]);border.SetValue(Border.BackgroundProperty,(Brush)Resources["ChromeFace"]);border.SetValue(UIElement.EffectProperty,new System.Windows.Media.Effects.DropShadowEffect{BlurRadius=4,ShadowDepth=2,Opacity=.38});
 var content=new FrameworkElementFactory(typeof(ContentPresenter));content.SetValue(FrameworkElement.HorizontalAlignmentProperty,HorizontalAlignment.Center);content.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center);content.SetValue(ContentPresenter.ContentSourceProperty,"Content");border.AppendChild(content);template.VisualTree=border;
 var hover=new Trigger{Property=UIElement.IsMouseOverProperty,Value=true};hover.Setters.Add(new Setter(UIElement.OpacityProperty,.85,"Face"));template.Triggers.Add(hover);
 var pressed=new Trigger{Property=System.Windows.Controls.Primitives.ButtonBase.IsPressedProperty,Value=true};pressed.Setters.Add(new Setter(UIElement.EffectProperty,null,"Face"));template.Triggers.Add(pressed);
 if(button is System.Windows.Controls.Primitives.ToggleButton){var checkedState=new Trigger{Property=System.Windows.Controls.Primitives.ToggleButton.IsCheckedProperty,Value=true};checkedState.Setters.Add(new Setter(Border.BorderThicknessProperty,new Thickness(2),"Face"));checkedState.Setters.Add(new Setter(UIElement.EffectProperty,null,"Face"));template.Triggers.Add(checkedState);}
 button.Template=template;button.Margin=new Thickness(1);
 }
 Raised(nav);Raised(toggle);Raised(repairButton);repairButton.Click+=(o,e)=>{if(repairButton.IsChecked==true)ShowTool(repairTab);else tabs.SelectedIndex=0;};tabs.SelectionChanged+=(o,e)=>{if(e.Source==tabs)repairButton.IsChecked=tabs.SelectedItem==repairTab;};repairPanel.Children.Add(new TextBlock{Text="Brush diameter (px)"});var repairSlider=new Slider{Minimum=5,Maximum=300,Value=80};repairPanel.Children.Add(repairSlider);repairSlider.ValueChanged+=(o,e)=>repairSize=e.NewValue;var applyRepair=new Button{Content="Apply repair"};repairPanel.Children.Add(applyRepair);applyRepair.Click+=(o,e)=>ApplyRepair();var cancelRepair=new Button{Content="Cancel preview"};repairPanel.Children.Add(cancelRepair);cancelRepair.Click+=(o,e)=>CancelRepair();row.Children.Add(nav);row.Children.Add(toggle);row.Children.Add(repairButton);left.Children.Insert(0,row);void Navigate(){Activate(false);tabs.SelectedIndex=0;ResetCleanGuides();Cursor=System.Windows.Input.Cursors.Arrow;}nav.Click+=(o,e)=>Navigate();PreviewKeyDown+=(o,e)=>{if(e.Key==System.Windows.Input.Key.Escape){Navigate();e.Handled=true;}};
 row.Children.Remove(repairButton);
 var surfaceIcon=new StackPanel{HorizontalAlignment=HorizontalAlignment.Center};
 var surfaceGlyph=new System.Windows.Shapes.Path{Width=19,Height=12,Stretch=Stretch.Uniform,StrokeThickness=1,Data=Geometry.Parse("M 0,4 Q 10,-2 20,4 L 17,13 Q 8,8 0,13 Z M 0,4 L 9,6 L 0,13 M 9,6 L 20,4 M 9,6 L 17,13 M 9,6 L 10,10")};
 surfaceGlyph.SetResourceReference(System.Windows.Shapes.Shape.StrokeProperty,"ChromeText");surfaceIcon.Children.Add(surfaceGlyph);
 surfaceIcon.Children.Add(new TextBlock{Text="Editable\nSurface",FontSize=8,LineHeight=9,LineStackingStrategy=LineStackingStrategy.BlockLineHeight,TextAlignment=TextAlignment.Center});
 var editableButton=new System.Windows.Controls.Primitives.ToggleButton{Content=surfaceIcon,Width=38,Height=38,Padding=new Thickness(0),ToolTip="Editable Surface"};Raised(editableButton);row.Children.Add(editableButton);
 var surfacePanel=new StackPanel{Margin=new Thickness(4)};
 var surfaceTab=new TabItem{Header="Editable Surface",Content=new ScrollViewer{Content=surfacePanel,VerticalScrollBarVisibility=ScrollBarVisibility.Auto},Visibility=Visibility.Collapsed};tabs.Items.Add(surfaceTab);
 var surfaceHelp=new TextBlock{Text="Click a visible scan in any view, or select its layer.",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(2,4,2,6)};surfacePanel.Children.Add(surfaceHelp);
 string savedCleanTool=cleanTool;bool savedThrough=selectThrough;
 void SurfaceMode(bool region){
 if(creatingEditableSurface)return;
 ClearClean();curvePicking=false;polygonRegion=false;ResetSurfaceCurve();editableRegionMode=region;repairMode=false;
 if(region){cleanTool="Box Select";selectThrough=false;}else{cleanTool=savedCleanTool;selectThrough=savedThrough;}
 Activate(region);toggle.IsChecked=false;
 surfaceHelp.Text=region?"Drag a rectangle in any view to select visible scan vertices. Right mouse navigates.":"Select Entire Scan or click the visible scan; green preview means selected. Then click Create Surface.";
 Status.Text=region?"Editable Surface: select region":"Editable Surface: select entire scan";
 }
 void OpenEditable(){if(tabs.SelectedItem!=surfaceTab)ShowTool(surfaceTab);else editableButton.IsChecked=true;}
 tabs.SelectionChanged+=(o,e)=>{if(e.Source!=tabs)return;
 if(tabs.SelectedItem==surfaceTab){editableButton.IsChecked=true;if(!editableWorkspace){savedCleanTool=cleanTool;savedThrough=selectThrough;editableWorkspace=true;SurfaceMode(false);}}
 else{editableButton.IsChecked=false;surfaceTab.Visibility=Visibility.Collapsed;if(editableWorkspace){CancelSurfaceTool();if(comparingSurface)RefreshDisplay();editableWorkspace=false;editableRegionMode=false;polygonRegion=false;curvePicking=false;ResetSurfaceCurve();cleanTool=savedCleanTool;selectThrough=savedThrough;ClearClean();}}
 };
 editableButton.Click+=(o,e)=>{if(tabs.SelectedItem==surfaceTab)Navigate();else OpenEditable();};
 void SurfaceAction(string name,Action action){var button=new Button{Content=name,Margin=new Thickness(1,2,1,2),Padding=new Thickness(3)};button.Click+=(o,e)=>{
 if(creatingEditableSurface){Status.Text="Surface creation is running; please wait";return;}
 if(name!="Create Region Surface"&&name!="Clear Boundary")CancelSurfaceTool();
 if(comparingSurface&&name!="Surface Comparison")RefreshDisplay();
 if(name=="Smooth Brush"||name=="Insert Points"||name=="Shape Surface"||name=="Raise / Lower")SurfaceMode(false);
 if(activeMesh!=null&&VersionOf(activeMesh).Nurbs!=null&&(name=="Smooth Brush"||name=="Smart Smooth - Auto Smooth"||name=="Rebuild Surface"))
  surfaceHelp.Text="This tool preserves editable NURBS. Undo restores the previous surface.";
 else if(name=="Insert Points")surfaceHelp.Text="Click the rebuilt surface; right drag to orbit. Double-click to close. Then create a region surface.";
 else if(name=="Shape Surface")surfaceHelp.Text="Drag a control or Shift+click for signed XYZ displacement (mm).";
 action();
 };surfacePanel.Children.Add(button);}
 SurfaceAction("Select Entire Scan",()=>{SurfaceMode(false);SelectWholeEditableScan();});
 SurfaceAction("Create Surface",()=>CreateEditableSurface());
 SurfaceAction("Smart Smooth - Auto Smooth",()=>ApplyAutoSurfaceSmooth());
 SurfaceAction("Smooth Brush",ConfigureSmoothBrush);
 SurfaceAction("Align to Origin",AlignEditable);
 SurfaceAction("Surface Comparison",CompareEditable);
 SurfaceAction("Rebuild Surface",RebuildEditableSurface);
 SurfaceAction("Shape Surface",ArmControl);
 SurfaceAction("Raise / Lower",ArmReliefBrush);
 SurfaceAction("Insert Points",ArmBoundary);
 SurfaceAction("Clear Boundary",()=>{ResetSurfaceCurve();regionExtractArmed=false;curvePicking=polygonRegion;Status.Text="Boundary cleared; click to start again";});
 SurfaceAction("Create Region Surface",ArmRegionExtraction);
 SurfaceAction("Offset Surface",OffsetRegion);




 var tools=new ComboBox();foreach(var name in new[]{"Select","Box Select","Brush","Line Cut","Circle","Ellipse","Diamond","Polygon","Lasso"})tools.Items.Add(name);tools.SelectedIndex=0;panel.Children.Add(tools);
 var diameterPanel=new StackPanel{Visibility=Visibility.Collapsed};panel.Children.Add(diameterPanel);var diameterLabel=new TextBlock();diameterPanel.Children.Add(diameterLabel);var slider=new Slider{Minimum=0,Maximum=100,Value=20,TickFrequency=1,IsSnapToTickEnabled=true};diameterPanel.Children.Add(slider);slider.ValueChanged+=(o,e)=>{if(cleanTool=="Brush")brushSize=e.NewValue;else if(cleanTool=="Circle")circleSize=e.NewValue;else if(cleanTool=="Ellipse")ellipseSize=e.NewValue;diameterLabel.Text=(cleanTool=="Ellipse"?"Width: ":"Diameter: ")+e.NewValue.ToString("F0")+" px";};
 var submenus=new System.Collections.Generic.Dictionary<string,StackPanel>();var checks=new System.Collections.Generic.Dictionary<string,CheckBox>();foreach(string name in tools.Items){var sub=new StackPanel{Visibility=name==cleanTool?Visibility.Visible:Visibility.Collapsed};var check=new CheckBox{Content="Select Through",IsChecked=true,Visibility=name=="Select"?Visibility.Collapsed:Visibility.Visible};sub.Children.Add(check);if(name=="Select")sub.Children.Add(new TextBlock{Text="Click one disconnected piece; Delete or Enter removes the red selection.",TextWrapping=TextWrapping.Wrap});panel.Children.Add(sub);submenus[name]=sub;checks[name]=check;check.Checked+=(o,e)=>{if(cleanTool==name){selectThrough=true;ClearClean();}};check.Unchecked+=(o,e)=>{if(cleanTool==name){selectThrough=false;ClearClean();}};}
 tools.SelectionChanged+=(o,e)=>{if(tools.SelectedItem is string name){if(name=="Select"||cleanTool=="Select")ClearClean();cleanTool=name;foreach(var pair in submenus)pair.Value.Visibility=pair.Key==name?Visibility.Visible:Visibility.Collapsed;selectThrough=checks[name].IsChecked==true;ResetCleanGuides();Activate(true);diameterPanel.Visibility=name=="Brush"||name=="Circle"||name=="Ellipse"?Visibility.Visible:Visibility.Collapsed;if(name=="Brush"||name=="Circle"||name=="Ellipse"){slider.Value=name=="Brush"?brushSize:name=="Ellipse"?ellipseSize:circleSize;diameterLabel.Text=(name=="Ellipse"?"Width: ":"Diameter: ")+slider.Value.ToString("F0")+" px";}}};
 void ButtonFor(string name,Action action){var button=new Button{Content=name};button.Click+=(o,e)=>action();panel.Children.Add(button);}
 ButtonFor("Invert selection",()=>{if(activeMesh==null)return;for(int i=0;i<activeMesh.Positions.Count;i++)if(!selected.Remove(i))selected.Add(i);PreviewClean();});
 ButtonFor("Clear Selection",DeleteClean);PreviewKeyDown+=(o,e)=>{if((e.Key==System.Windows.Input.Key.Delete||e.Key==System.Windows.Input.Key.Enter)&&cleaning&&!repairMode&&!editableWorkspace&&(selected.Count>0||selectingClean)&&System.Windows.Input.Keyboard.Modifiers==System.Windows.Input.ModifierKeys.None&&!(e.OriginalSource is System.Windows.Controls.Primitives.TextBoxBase)&&!(System.Windows.Input.Keyboard.FocusedElement is System.Windows.Controls.Primitives.TextBoxBase)){e.Handled=true;if(!e.IsRepeat)DeleteClean();}};
 var command=new System.Collections.Generic.Dictionary<string,Action>(StringComparer.OrdinalIgnoreCase){{"Open Scan",()=>OpenScan(this,new RoutedEventArgs())},{"Clean Scan",()=>{ShowTool(tab);Activate(true);}},{"Navigation",Navigate},{"Undo",()=>editHistory.Undo()},{"Redo",()=>editHistory.Redo()},{"Recenter Scan",RecenterCurrent},{"Clear Selection",DeleteClean}};
 foreach(string name in tools.Items)command[name]=()=>{ShowTool(tab);Activate(true);tools.SelectedItem=name;};
 foreach(string mode in new[]{"High Detail","Shaded","Mesh","Rendered","Point Cloud","Original Scan Color"})command[mode]=()=>ModePicker.SelectedItem=mode;

 command["Flip Superior / Inferior"]=FlipBodySuperior;command["Align Scan"]=RecenterCurrent;command["Align Spine"]=()=>RecenterCurrent(true);command["Align Head and Neck"]=()=>RecenterCurrent(true);command["Align Hand"]=()=>RecenterCurrent(false,true);command["Flip Fingers"]=()=>CorrectHandAlignment(0);command["Flip Palm"]=()=>CorrectHandAlignment(1);command["Swap Thumb Side"]=()=>CorrectHandAlignment(2);command["Move"]=MoveLayerByAxis;command["Editable Surface"]=OpenEditable;command["Select Area"]=()=>{ShowTool(tab);tools.SelectedItem="Box Select";};
 foreach(UIElement child in root.Children)if(child is Menu menu){foreach(var item in menu.Items)if(item is MenuItem toolsMenu&&Equals(toolsMenu.Header,"Tools")){toolsMenu.Items.Clear();void Add(ItemCollection target,string name,Action action){var entry=new MenuItem{Header=name};entry.Click+=(o,e)=>action();target.Add(entry);}
 void Group(string name,Action open,Action<ItemCollection> children){var entry=new MenuItem{Header=name};Add(entry.Items,"Open tool",open);children(entry.Items);toolsMenu.Items.Add(entry);}
 Add(toolsMenu.Items,"Open Scan",command["Open Scan"]);Add(toolsMenu.Items,"Select",Navigate);Add(toolsMenu.Items,"Move selected object (XYZ)",MoveLayerByAxis);
 Group("Clean Scan",command["Clean Scan"],items=>{foreach(string name in tools.Items)Add(items,name,command[name]);Add(items,"Clear Selection",DeleteClean);});
 Add(toolsMenu.Items,"Editable Surface",command["Editable Surface"]);
 Group("Alignment",RecenterCurrent,items=>{Add(items,"Align Scan",command["Align Scan"]);Add(items,"Flip Superior / Inferior",FlipBodySuperior);Add(items,"Align Spine",command["Align Spine"]);Add(items,"Align Head and Neck",command["Align Head and Neck"]);Add(items,"Align Hand",command["Align Hand"]);Add(items,"Flip Fingers",command["Flip Fingers"]);Add(items,"Flip Palm",command["Flip Palm"]);Add(items,"Swap Thumb Side",command["Swap Thumb Side"]);});
 Group("Display",()=>{},items=>{foreach(string mode in new[]{"High Detail","Shaded","Mesh","Rendered","Point Cloud","Original Scan Color"})Add(items,mode,command[mode]);});break;}break;}
 for(int idx=0;idx<root.Children.Count;idx++)if(root.Children[idx] is TextBox old){
 var commandRow=new DockPanel{Margin=old.Margin,Background=Brushes.White};DockPanel.SetDock(commandRow,Dock.Top);
 var label=new TextBlock{Text="Command:",Foreground=Brushes.Black,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(5,0,5,0)};DockPanel.SetDock(label,Dock.Left);commandRow.Children.Add(label);
 var box=new ComboBox{IsEditable=true,IsTextSearchEnabled=false,Background=Brushes.White,Foreground=Brushes.Black,Margin=new Thickness(0),StaysOpenOnEdit=true};commandRow.Children.Add(box);root.Children.RemoveAt(idx);root.Children.Insert(idx,commandRow);
 bool updating=false;void Run(string name){if(!command.TryGetValue(name,out var action))return;updating=true;box.IsDropDownOpen=false;box.SelectedIndex=-1;box.Text="";updating=false;action();}
 box.AddHandler(TextBox.TextChangedEvent,new TextChangedEventHandler((o,e)=>{if(updating||box.SelectedItem!=null)return;var input=box.Text;updating=true;box.Items.Clear();if(input.Length>=1)foreach(var name in command.Keys)if(name.StartsWith(input,StringComparison.OrdinalIgnoreCase))box.Items.Add(name);box.Text=input;box.IsDropDownOpen=box.Items.Count>0;updating=false;}));
 box.SelectionChanged+=(o,e)=>{if(!updating&&box.SelectedItem is string name)Run(name);};
 box.PreviewKeyDown+=(o,e)=>{if(e.Key==System.Windows.Input.Key.Enter){var name=box.Text;if(!command.ContainsKey(name)&&box.Items.Count==1)name=(string)box.Items[0];Run(name);e.Handled=true;}};
 label.MouseLeftButtonDown+=(o,e)=>{box.Focus();if(box.Template.FindName("PART_EditableTextBox",box) is TextBox input)input.Focus();};break;}

 panel.Children.Add(new TextBlock{Text="Drag shapes; polygon: click vertices, double-click to finish.",TextWrapping=TextWrapping.Wrap});
 }

 bool creatingEditableSurface,editableWorkspace,editableRegionMode,polygonRegion;
 MeshGeometry3D? wholeEditableMesh;
 DockPanel? wholeEditableRow;
 bool WholeEditableSelected()=>editableWorkspace&&activeMesh!=null&&ReferenceEquals(wholeEditableMesh,activeMesh)&&ReferenceEquals(wholeEditableRow,Layers.SelectedItem);
 void ShowWholeEditableSelection(){
 if(!WholeEditableSelected()||activeMesh==null)return;
 var green=new DiffuseMaterial(new SolidColorBrush(Color.FromRgb(75,175,90)));green.Freeze();
 var model=new GeometryModel3D(activeMesh,green){BackMaterial=green};
 foreach(var visual in scanVisuals)if(visual!=null)visual.Content=model;
 Status.Text="Entire scan selected | Create Surface";
 }
 void SelectWholeEditableScan(){
 if(!editableWorkspace||creatingEditableSurface)return;
 if(Layers.SelectedItem is DockPanel chosen&&editableSurfaceLayers.Contains(chosen)){Status.Text="Select the original scan layer first";return;}
 if(activeMesh==null||activeMesh.TriangleIndices.Count==0){Status.Text="Select a triangulated scan first";return;}
 if(Layers.SelectedItem is not DockPanel row||row.Children[0] is not System.Windows.Controls.Primitives.ToggleButton eye||eye.IsChecked!=true){Status.Text="Select a visible scan layer first";return;}
 if(selectingClean||deletingClean){Status.Text="Finish the current operation first";return;}
 previewRevision++;selected.Clear();wholeEditableMesh=activeMesh;wholeEditableRow=row;
 try{FitHandTopScale();ShowWholeEditableSelection();}catch(Exception ex){wholeEditableMesh=null;wholeEditableRow=null;RefreshDisplay();Status.Text="Selection failed: "+ex.Message;}
 }
 DockPanel lastEditableSource,lastEditableCreated;
 async void CreateEditableSurface(){
 if(activeMesh==null||activeMesh.TriangleIndices.Count==0){Status.Text="Select a triangulated scan first";return;}
 if(selectingClean||deletingClean){Status.Text="Finish scan cleaning first";return;}
 if(creatingEditableSurface){Status.Text="Editable Surface is already being prepared";return;}
 if(Layers.SelectedItem is not DockPanel selectedRow||editableSurfaceLayers.Contains(selectedRow)||!WholeEditableSelected()){Status.Text="Select Entire Scan first";return;}
 creatingEditableSurface=true;
 try{
 var original=activeMesh;var source=original.IsFrozen?original:original.Clone();if(!source.IsFrozen)source.Freeze();
 var originalColors=ScanReader.Colors.ToArray();var colors=originalColors;
 var sourceRow=selectedRow;
 ClearClean();
 RefreshDisplay();
 var revision=previewRevision;
 Status.Text="Preparing editable surface: repairing triangles";
 var result=await System.Threading.Tasks.Task.Run(()=>{
  var timer=System.Diagnostics.Stopwatch.StartNew();
  var mesh=ScanSurfaceProcessing.PrepareEditableMesh(source);
  return (mesh,colors:Array.Empty<Color?>(),elapsed:timer.Elapsed.TotalSeconds);
 });
 if(!ReferenceEquals(activeMesh,original)||!ReferenceEquals(Layers.SelectedItem,sourceRow)||revision!=previewRevision){Status.Text="Editable Surface canceled: scan or selection changed";return;}
 var next=result.mesh;var newColors=result.colors;
 var visibility=new System.Collections.Generic.List<(System.Windows.Controls.Primitives.ToggleButton eye,bool? state)>();
 foreach(var item in Layers.Items)if(item is DockPanel oldRow&&oldRow.Children[0] is System.Windows.Controls.Primitives.ToggleButton eye)visibility.Add((eye,eye.IsChecked));
 void Set(MeshGeometry3D mesh,Color?[] c){ClearClean();activeMesh=mesh;ScanReader.Colors.Clear();ScanReader.Colors.AddRange(c);Properties.Text=(mesh.TriangleIndices.Count/3).ToString("N0")+" triangles";SyncLayerSelection();RefreshDisplay();}
 versions.Add(next,new SurfaceVersion(source,new Vector3D(),null));
 curvePicking=false;polygonRegion=false;ResetSurfaceCurve();Set(next,newColors);AddLayerRow("Editable Surface",true,true);var created=(DockPanel)Layers.Items[Layers.Items.Count-1];
 lastEditableSource=sourceRow;lastEditableCreated=created;
 // Keep the original layer but hide it so it cannot occlude smoothing and rebuilt geometry.
 if(sourceRow.Children[0] is System.Windows.Controls.Primitives.ToggleButton originalEye)originalEye.IsChecked=false;
 var createdEye=(System.Windows.Controls.Primitives.ToggleButton)created.Children[0];
 var afterVisibility=visibility.ConvertAll(entry=>(eye:entry.eye,state:entry.eye.IsChecked));
 void RestoreSurface(bool redo){
 syncingLayers=true;
 try{
 if(redo){if(!Layers.Items.Contains(created))Layers.Items.Add(created);foreach(var entry in afterVisibility)entry.eye.IsChecked=entry.state;createdEye.IsChecked=true;Set(next,newColors);Layers.SelectedItem=created;lastEditableSource=sourceRow;lastEditableCreated=created;}
 else{Layers.Items.Remove(created);foreach(var entry in visibility)entry.eye.IsChecked=entry.state;Set(original,originalColors);if(sourceRow!=null&&Layers.Items.Contains(sourceRow))Layers.SelectedItem=sourceRow;}
 }finally{syncingLayers=false;}
 SyncLayerSelection();RefreshDisplay();Status.Text=redo?"Editable Surface redone":"Editable Surface undone";
 }
 editHistory.Record(()=>RestoreSurface(false),()=>RestoreSurface(true));
 Status.Text=$"Editable Surface | {next.TriangleIndices.Count/3:N0} triangles | {result.elapsed:F1} s | Smooth before Rebuild Surface";
 }catch(Exception ex){Status.Text="Editable Surface failed: "+ex.Message;MessageBox.Show(this,ex.Message,"Create Surface failed",MessageBoxButton.OK,MessageBoxImage.Error);}finally{creatingEditableSurface=false;}
 }
 void CancelRepair(){repairCandidate=null;repairSource=null;RefreshDisplay();}
 void PreviewRepair(int view,System.Collections.Generic.List<Point> path){
 if(activeMesh==null||activeMesh.TriangleIndices.Count==0)return;
 repairCandidate=null;repairSource=null;RefreshDisplay();
 try{var source=activeMesh;var edges=new System.Collections.Generic.Dictionary<(int,int),(int count,int a,int b)>();var t=source.TriangleIndices;
 void Edge(int a,int b){var key=(Math.Min(a,b),Math.Max(a,b));if(edges.TryGetValue(key,out var e))edges[key]=(e.count+1,e.a,e.b);else edges[key]=(1,a,b);}
 for(int j=0;j+2<t.Count;j+=3){Edge(t[j],t[j+1]);Edge(t[j+1],t[j+2]);Edge(t[j+2],t[j]);}
 var next=new System.Collections.Generic.Dictionary<int,int>();var bad=new System.Collections.Generic.HashSet<int>();foreach(var e in edges.Values)if(e.count==1){if(next.ContainsKey(e.a))bad.Add(e.a);else next[e.a]=e.b;}
 var visited=new System.Collections.Generic.HashSet<int>();var g=source.Clone();int filled=0;var normals=SurfaceGeometry.Normals(source);
 foreach(int first in next.Keys){if(visited.Contains(first))continue;var loop=new System.Collections.Generic.List<int>();int v=first;while(!bad.Contains(v)&&next.ContainsKey(v)&&visited.Add(v)){loop.Add(v);v=next[v];}if(v!=first||loop.Count<3||loop.Count>2048)continue;
 bool hit=false;foreach(int k in loop){var p=ProjectClean(view,source.Positions[k]);if(p.HasValue&&CleanSelection.InBrush(p.Value,path,repairSize)){hit=true;break;}}if(!hit)continue;
 // Curved patch fitted to tangent planes along the hole boundary.
 var c=new Point3D();foreach(int k in loop){var p=source.Positions[k];c.X+=p.X/loop.Count;c.Y+=p.Y/loop.Count;c.Z+=p.Z/loop.Count;}
 var normal=new Vector3D();double radius=0;for(int j=0;j<loop.Count;j++){var u=source.Positions[loop[j]]-c;var w=source.Positions[loop[(j+1)%loop.Count]]-c;normal+=Vector3D.CrossProduct(u,w);radius=Math.Max(radius,u.Length);}if(normal.Length<1e-9||radius<1e-9)continue;normal.Normalize();
 bool safe=true;foreach(int k in loop)if(Math.Abs(Vector3D.DotProduct(source.Positions[k]-c,normal))>radius*.65)safe=false;
 for(int j=0;j<loop.Count;j++)if(Vector3D.DotProduct(Vector3D.CrossProduct(source.Positions[loop[j]]-c,source.Positions[loop[(j+1)%loop.Count]]-c),normal)<=1e-12)safe=false;
 if(!safe)continue;
 double height=0,weight=0;foreach(int k in loop){var n=normals[k];double d=Vector3D.DotProduct(n,normal);if(Math.Abs(d)<.25)continue;double h=Vector3D.DotProduct(n,source.Positions[k]-c)/d;double w=d*d;height+=h*w;weight+=w;}
 height=weight>0?Math.Clamp(height/weight,-radius*.5,radius*.5):0;
 int center=g.Positions.Count;g.Positions.Add(c+normal*height);
 // Multiple interior rings interpolate boundary position and tangent toward the fitted center.
 int levels=4;var rings=new int[levels][];rings[0]=loop.ToArray();
 for(int level=1;level<levels;level++){double t0=(double)level/levels;double blend=t0*t0*(3-2*t0);rings[level]=new int[loop.Count];for(int j=0;j<loop.Count;j++){var p=source.Positions[loop[j]];var n=normals[loop[j]];var radial=c-p;double d=Vector3D.DotProduct(n,normal);double slope=Math.Abs(d)>.25?-Vector3D.DotProduct(n,radial)/d:0;slope=Math.Clamp(slope,-radius,radius);var q=p+radial*t0+normal*(height*blend+slope*t0*(1-t0)*(1-t0));rings[level][j]=g.Positions.Count;g.Positions.Add(q);}}
 void Tri(int a,int b,int d){g.TriangleIndices.Add(a);g.TriangleIndices.Add(b);g.TriangleIndices.Add(d);}
 for(int level=0;level<levels-1;level++)for(int j=0;j<loop.Count;j++){int k=(j+1)%loop.Count;var outer=rings[level];var inner=rings[level+1];Tri(outer[k],outer[j],inner[j]);Tri(outer[k],inner[j],inner[k]);}
 for(int j=0;j<loop.Count;j++)Tri(rings[levels-1][(j+1)%loop.Count],rings[levels-1][j],center);
 filled++;}
 if(filled==0){Status.Text="No suitable closed hole found";return;}g.Normals.Clear();g.TextureCoordinates.Clear();g.Freeze();repairSource=source;repairCandidate=g;var patch=new MeshGeometry3D{Positions=g.Positions};for(int j=t.Count;j<g.TriangleIndices.Count;j++)patch.TriangleIndices.Add(g.TriangleIndices[j]);patch.Freeze();RefreshDisplay();for(int i=0;i<4;i++){var group=new Model3DGroup();group.Children.Add(scanVisuals[i].Content);var material=new DiffuseMaterial(Brushes.LimeGreen);group.Children.Add(new GeometryModel3D(patch,material){BackMaterial=material});scanVisuals[i].Content=group;}Status.Text="Repair preview: "+filled+" hole(s). Apply or cancel.";
 }catch(Exception ex){Status.Text="Repair preview failed: "+ex.Message;}}
 void ApplyRepair(){if(repairCandidate==null||!ReferenceEquals(activeMesh,repairSource))return;var old=activeMesh;var g=repairCandidate;var colors=ScanReader.Colors.ToArray();var updated=new System.Collections.Generic.List<Color?>(colors);if(colors.Length==old.Positions.Count)while(updated.Count<g.Positions.Count)updated.Add(null);void Set(MeshGeometry3D mesh,System.Collections.Generic.IEnumerable<Color?> cs){activeMesh=mesh;ScanReader.Colors.Clear();ScanReader.Colors.AddRange(cs);repairCandidate=null;repairSource=null;Properties.Text=(mesh.TriangleIndices.Count/3).ToString("N0")+" triangles";RefreshDisplay();}Set(g,updated);AddLayerRow("Repair "+(++repairLayerNumber).ToString("D2"));var row=Layers.Items[Layers.Items.Count-1];editHistory.Record(()=>{Set(old,colors);Layers.Items.Remove(row);SyncLayerSelection();},()=>{Set(g,updated);Layers.Items.Add(row);SyncLayerSelection();});Status.Text="Repair applied";}
 void ClearClean(){previewRevision++;ResetCleanGuides();bool hadSelection=selected.Count>0||wholeEditableMesh!=null;wholeEditableMesh=null;wholeEditableRow=null;selected.Clear();if(hadSelection)RefreshDisplay();for(int i=0;i<4;i++)if(selectionVisuals[i]!=null){ports[i].Children.Remove(selectionVisuals[i]);selectionVisuals[i]=null;}}
 Point? ProjectClean(int i,Point3D p){
 var port=ports[i];if(port.Camera is not ProjectionCamera c||port.ActualWidth<=0)return null;
 p=scanVisuals[i].Transform.Transform(p);var f=c.LookDirection;f.Normalize();var right=Vector3D.CrossProduct(f,c.UpDirection);right.Normalize();var up=Vector3D.CrossProduct(right,f);var d=p-c.Position;double depth=Vector3D.DotProduct(d,f);
 if(depth<=0)return null;double scale=c is OrthographicCamera oc?port.ActualWidth/oc.Width:port.ActualWidth/(2*depth*Math.Tan(((PerspectiveCamera)c).FieldOfView*Math.PI/360));
 return new Point(port.ActualWidth/2+Vector3D.DotProduct(d,right)*scale,port.ActualHeight/2-Vector3D.DotProduct(d,up)*scale);
 }
 // Select the nearest triangle of the active scan, then its topological component.
 // Never grow across a distance tolerance: nearby but disjoint surfaces stay separate.
 static System.Collections.Generic.HashSet<int> PickConnectedPiece(MeshGeometry3D mesh,Matrix3D transform,Point3D rayOrigin,Vector3D rayDirection){
 var result=new System.Collections.Generic.HashSet<int>();var triangles=mesh.TriangleIndices;var positions=mesh.Positions;
 if(triangles.Count<3||!transform.HasInverse)return result;
 transform.Invert();rayOrigin=transform.Transform(rayOrigin);rayDirection=transform.Transform(rayDirection);
 if(rayDirection.LengthSquared<1e-20)return result;rayDirection.Normalize();
 int seed=-1;double nearest=double.PositiveInfinity;
 for(int k=0;k+2<triangles.Count;k+=3){
  int a=triangles[k],b=triangles[k+1],c=triangles[k+2];var p=positions[a];var e1=positions[b]-p;var e2=positions[c]-p;
  var cross=Vector3D.CrossProduct(rayDirection,e2);double det=Vector3D.DotProduct(e1,cross);
  if(Math.Abs(det)<=Math.Max(1e-24,1e-12*e1.Length*e2.Length))continue;
  double inv=1/det;var delta=rayOrigin-p;double u=Vector3D.DotProduct(delta,cross)*inv;if(u< -1e-9||u>1+1e-9)continue;
  var q=Vector3D.CrossProduct(delta,e1);double v=Vector3D.DotProduct(rayDirection,q)*inv;if(v< -1e-9||u+v>1+1e-9)continue;
  double distance=Vector3D.DotProduct(e2,q)*inv;if(distance>=0&&distance<nearest){nearest=distance;seed=a;}
 }
 if(seed<0)return result;
 // Union-find: O(vertices + triangles), no recursion or screen-space selection.
 int n=positions.Count;var parent=new int[n];var size=new int[n];var referenced=new bool[n];
 for(int j=0;j<n;j++){parent[j]=j;size[j]=1;}
 int Root(int k){while(parent[k]!=k){parent[k]=parent[parent[k]];k=parent[k];}return k;}
 void Join(int a,int b){a=Root(a);b=Root(b);if(a==b)return;if(size[a]<size[b]){int swap=a;a=b;b=swap;}parent[b]=a;size[a]+=size[b];}
 bool triangleSoup=true;
 for(int k=0;k+2<triangles.Count;k+=3){
  int a=triangles[k],b=triangles[k+1],c=triangles[k+2];
  if(referenced[a]||referenced[b]||referenced[c])triangleSoup=false;
  referenced[a]=referenced[b]=referenced[c]=true;Join(a,b);Join(a,c);
 }
 // STL triangles store independent vertices. Match exact shared edges only,
 // never vertices merely close to one another or surfaces touching at a lone point.
 if(triangleSoup){
  var edges=new System.Collections.Generic.Dictionary<(Point3D,Point3D),int>();
  int Compare(Point3D a,Point3D b){int x=a.X.CompareTo(b.X);if(x!=0)return x;int y=a.Y.CompareTo(b.Y);return y!=0?y:a.Z.CompareTo(b.Z);}
  void Edge(int a,int b){var p=positions[a];var q=positions[b];if(p==q)return;var key=Compare(p,q)<0?(p,q):(q,p);if(edges.TryGetValue(key,out int first))Join(a,first);else edges.Add(key,a);}
  for(int k=0;k+2<triangles.Count;k+=3){int a=triangles[k],b=triangles[k+1],c=triangles[k+2];Edge(a,b);Edge(b,c);Edge(c,a);}
 }
 int root=Root(seed);for(int j=0;j<n;j++)if(referenced[j]&&Root(j)==root)result.Add(j);return result;
 }
 bool selectingClean, deleteAfterSelection;
 (int view,System.Collections.Generic.List<Point> path,int gesture)? pendingClean;
 async void SelectClean(int i,System.Collections.Generic.List<Point> stroke){
 if(activeMesh==null||stroke.Count==0||deletingClean)return;
 if(cleanTool=="Select"&&!repairMode&&activeMesh.TriangleIndices.Count==0){Status.Text="Select requires a triangulated mesh";return;}
 if(cleanTool=="Select"&&scanVisuals[i]?.Content==null){Status.Text="Show the active scan layer first";return;}
 if(selectingClean){pendingClean=(i,new System.Collections.Generic.List<Point>(stroke),cleanGestureVersion);return;}
 var port=ports[i];if(port.Camera is not ProjectionCamera camera||port.ActualWidth<=0||port.ActualHeight<=0)return;
 selectingClean=true;
 try{
 var source=activeMesh;var mesh=source.IsFrozen?source:source.Clone();if(!mesh.IsFrozen)mesh.Freeze();
 var transform=scanVisuals[i].Transform.Value;var forward=camera.LookDirection;forward.Normalize();var right=Vector3D.CrossProduct(forward,camera.UpDirection);right.Normalize();var up=Vector3D.CrossProduct(right,forward);var origin=camera.Position;
 double width=port.ActualWidth,height=port.ActualHeight;bool ortho=camera is OrthographicCamera;double factor=camera is OrthographicCamera oc?width/oc.Width:width/(2*Math.Tan(((PerspectiveCamera)camera).FieldOfView*Math.PI/360));
 bool additive=(System.Windows.Input.Keyboard.Modifiers&System.Windows.Input.ModifierKeys.Control)!=0;var path=new System.Collections.Generic.List<Point>(stroke);var a=path[0];var b=path[path.Count-1];var center=new Point((a.X+b.X)/2,(a.Y+b.Y)/2);string tool=cleanTool;bool through=selectThrough,region=editableWorkspace;double brush=brushSize,circle=circleSize,ellipse=ellipseSize;int revision=++previewRevision,gesture=cleanGestureVersion;
 Status.Text="Selecting scan...";
 var result=await System.Threading.Tasks.Task.Run(()=>{
 if(tool=="Select"){
 var delta=right*((b.X-width/2)/factor)+up*((height/2-b.Y)/factor);
 var rayOrigin=ortho?origin+delta:origin;var rayDirection=ortho?forward:forward+delta;
 return PickConnectedPiece(mesh,transform,rayOrigin,rayDirection);
 }
 int n=mesh.Positions.Count;var points=new Point[n];var depths=new double[n];var valid=new bool[n];var mask=new System.Collections.Generic.HashSet<int>();
 for(int j=0;j<n;j++){var d=transform.Transform(mesh.Positions[j])-origin;double z=Vector3D.DotProduct(d,forward);depths[j]=z;if(z<=0)continue;double scale=ortho?factor:factor/z;var p=new Point(width/2+Vector3D.DotProduct(d,right)*scale,height/2-Vector3D.DotProduct(d,up)*scale);points[j]=p;valid[j]=double.IsFinite(p.X)&&double.IsFinite(p.Y);}
 // Spatial bins contain projected triangles; visibility is evaluated at each actual vertex, not at a reduced mesh.
 const int tile=16;int cols=Math.Max(1,(int)Math.Ceiling(width/tile)),rows=Math.Max(1,(int)Math.Ceiling(height/tile));
 var bins=new System.Collections.Generic.Dictionary<int,System.Collections.Generic.List<int>>();var triangles=mesh.TriangleIndices;
 int X(double x)=>(int)Math.Clamp(Math.Floor(x/tile),0,cols-1);int Y(double y)=>(int)Math.Clamp(Math.Floor(y/tile),0,rows-1);
 if(!through)for(int k=0;k+2<triangles.Count;k+=3){int u=triangles[k],v=triangles[k+1],w=triangles[k+2];if(!valid[u]||!valid[v]||!valid[w])continue;var p=points[u];var q=points[v];var r=points[w];double lx=Math.Min(p.X,Math.Min(q.X,r.X)),hx=Math.Max(p.X,Math.Max(q.X,r.X)),ly=Math.Min(p.Y,Math.Min(q.Y,r.Y)),hy=Math.Max(p.Y,Math.Max(q.Y,r.Y));if(hx<0||hy<0||lx>width||ly>height)continue;for(int y=Y(ly);y<=Y(hy);y++)for(int x=X(lx);x<=X(hx);x++){int key=y*cols+x;if(!bins.TryGetValue(key,out var list)){list=new();bins[key]=list;}list.Add(k);}}
 var pointDepth=new System.Collections.Generic.Dictionary<(int,int),double>(); if(!through&&triangles.Count==0){for(int j=0;j<n;j++){if(!valid[j])continue;var p=points[j];if(p.X<0||p.X>width||p.Y<0||p.Y>height)continue;var key=((int)Math.Floor(p.X),(int)Math.Floor(p.Y));if(!pointDepth.TryGetValue(key,out double z0)||depths[j]<z0)pointDepth[key]=depths[j];}}
 bool Visible(int j){var p=points[j];if(triangles.Count==0){var key=((int)Math.Floor(p.X),(int)Math.Floor(p.Y));return !pointDepth.TryGetValue(key,out double nearest)||depths[j]<=nearest+Math.Max(1e-7,depths[j]*1e-8);}if(!bins.TryGetValue(Y(p.Y)*cols+X(p.X),out var list))return true;double z=depths[j];foreach(int k in list){int u=triangles[k],v=triangles[k+1],w=triangles[k+2];if(u==j||v==j||w==j)continue;var q=points[u];var r=points[v];var t=points[w];double det=(r.Y-t.Y)*(q.X-t.X)+(t.X-r.X)*(q.Y-t.Y);if(Math.Abs(det)<1e-12)continue;double l=((r.Y-t.Y)*(p.X-t.X)+(t.X-r.X)*(p.Y-t.Y))/det,m=((t.Y-q.Y)*(p.X-t.X)+(q.X-t.X)*(p.Y-t.Y))/det,h=1-l-m;if(l< -1e-9||m< -1e-9||h< -1e-9)continue;double front=ortho?l*depths[u]+m*depths[v]+h*depths[w]:1/(l/depths[u]+m/depths[v]+h/depths[w]);if(front<z-Math.Max(1e-7,z*1e-8))return false;}return true;}
 var cutDirection=b-a;double cutLengthSquared=cutDirection.LengthSquared;
 for(int j=0;j<n;j++){if(!valid[j])continue;var p=points[j];if(p.X<0||p.X>width||p.Y<0||p.Y>height)continue;bool hit=tool switch{"Line Cut"=>cutLengthSquared>1e-9&&Vector.Multiply(p-a,cutDirection)>=0&&Vector.Multiply(p-a,cutDirection)<=cutLengthSquared&&CleanSelection.OnCutSide(p,a,b,false),"Polygon" or "Lasso"=>CleanSelection.InPolygon(p,path),"Brush"=>CleanSelection.InBrush(p,path,brush),"Circle"=>region?(p-center).LengthSquared<=Math.Max(1,(b-a).LengthSquared/4):(p-b).LengthSquared<=circle*circle/4,"Ellipse"=>EllipseDragHit(p,a,b,ellipse),"Diamond"=>Math.Abs(p.X-center.X)/Math.Max(1,Math.Abs(a.X-b.X)/2)+Math.Abs(p.Y-center.Y)/Math.Max(1,Math.Abs(a.Y-b.Y)/2)<=1,_=>CleanSelection.Contains(CleanShape.Rectangle,p,center,Math.Max(2,Math.Abs(a.X-b.X)),Math.Max(2,Math.Abs(a.Y-b.Y)))};if(!hit)continue;if(through){mask.Add(j);continue;}if(Visible(j))mask.Add(j);}
 return mask;});
 if(!ReferenceEquals(source,activeMesh)||revision!=previewRevision||gesture!=cleanGestureVersion)return;if(tool=="Select"){if(!additive)selected.Clear();if(result.Count==0){if(!additive)ClearClean();RefreshDisplay();Status.Text="No scan piece under cursor";return;}}selected.UnionWith(result);PreviewClean();
 }catch(Exception ex){Status.Text="Selection failed: "+ex.Message;}finally{selectingClean=false;if(pendingClean is var next && next.HasValue){pendingClean=null;if(next.Value.gesture==cleanGestureVersion)SelectClean(next.Value.view,next.Value.path);}if(!selectingClean&&deleteAfterSelection){deleteAfterSelection=false;DeleteClean();}}
 }
 MeshGeometry3D PointMarkers(MeshGeometry3D mesh,System.Collections.Generic.HashSet<int> mask){var g=new MeshGeometry3D();var b=mesh.Bounds;double r=Math.Max(.00001,Math.Max(b.SizeX,Math.Max(b.SizeY,b.SizeZ))*.001);for(int i=0;i<mesh.Positions.Count;i++){if(mask!=null&&!mask.Contains(i))continue;var p=mesh.Positions[i];int n=g.Positions.Count;g.Positions.Add(p+new Vector3D(r,0,0));g.Positions.Add(p+new Vector3D(-r,0,0));g.Positions.Add(p+new Vector3D(0,r,0));g.Positions.Add(p+new Vector3D(0,-r,0));g.Positions.Add(p+new Vector3D(0,0,r));g.Positions.Add(p+new Vector3D(0,0,-r));foreach(int k in new[]{0,2,4,2,1,4,1,3,4,3,0,4,2,0,5,1,2,5,3,1,5,0,3,5})g.TriangleIndices.Add(n+k);}g.Freeze();return g;}
 int previewRevision;
 async void PreviewClean(){
 if(activeMesh==null)return;
 int revision=++previewRevision;
 var mesh=activeMesh;
 if(!mesh.IsFrozen){mesh=mesh.Clone();mesh.Freeze();}
 var source=activeMesh;
 var mask=new System.Collections.Generic.HashSet<int>(selected);
 var brush=ActiveLayerBrush().CloneCurrentValue();brush.Freeze();
 Status.Text="Preparing selection preview...";
 try{
 var group=await System.Threading.Tasks.Task.Run(()=>{
 // Partition the actual displayed mesh rather than overlaying coplanar faces.
 var kept=new MeshGeometry3D();var marked=new MeshGeometry3D();var t=mesh.TriangleIndices;
 if(t.Count>0){kept.Positions=mesh.Positions;marked.Positions=mesh.Positions;
 for(int j=0;j+2<t.Count;j+=3){var target=mask.Contains(t[j])||mask.Contains(t[j+1])||mask.Contains(t[j+2])?marked:kept;target.TriangleIndices.Add(t[j]);target.TriangleIndices.Add(t[j+1]);target.TriangleIndices.Add(t[j+2]);}}
 else{var rest=new System.Collections.Generic.HashSet<int>();for(int j=0;j<mesh.Positions.Count;j++)if(!mask.Contains(j))rest.Add(j);kept=PointMarkers(mesh,rest);marked=PointMarkers(mesh,mask);}
 kept.Freeze();marked.Freeze();var normal=new DiffuseMaterial(brush);var red=new EmissiveMaterial(Brushes.Red);
 var group=new Model3DGroup();group.Children.Add(new GeometryModel3D(kept,normal){BackMaterial=normal});group.Children.Add(new GeometryModel3D(marked,red){BackMaterial=red});group.Freeze();return group;});
 if(revision!=previewRevision||!ReferenceEquals(source,activeMesh)||!selected.SetEquals(mask))return;
 for(int i=0;i<4;i++){if(selectionVisuals[i]!=null){ports[i].Children.Remove(selectionVisuals[i]);selectionVisuals[i]=null;}scanVisuals[i].Content=group;}
 Status.Text=selected.Count+(editableWorkspace?" vertices selected | Create Surface copies highlighted faces":" vertices selected | Clear Selection deletes highlighted area");
 }catch(Exception ex){if(revision==previewRevision)Status.Text="Selection preview failed: "+ex.Message;}
 }
 bool deletingClean;
 async void DeleteClean(){
 if(editableWorkspace)return;
 if(selectingClean){deleteAfterSelection=true;return;}if(deletingClean||activeMesh==null||selected.Count==0)return;
 deletingClean=true;try{var old=activeMesh;var source=old.IsFrozen?old:old.Clone();if(!source.IsFrozen)source.Freeze();var mask=new System.Collections.Generic.HashSet<int>(selected);var revision=++previewRevision;var oldColors=ScanReader.Colors.ToArray();Status.Text="Deleting selection...";
 var result=await System.Threading.Tasks.Task.Run(()=>{var g=new MeshGeometry3D();var map=new System.Collections.Generic.Dictionary<int,int>();var newColors=new System.Collections.Generic.List<Color?>();var t=source.TriangleIndices;
 for(int j=0;j+2<t.Count;j+=3){if(mask.Contains(t[j])||mask.Contains(t[j+1])||mask.Contains(t[j+2]))continue;for(int k=0;k<3;k++){int v=t[j+k];if(!map.TryGetValue(v,out int n)){n=g.Positions.Count;map[v]=n;g.Positions.Add(source.Positions[v]);if(oldColors.Length==source.Positions.Count)newColors.Add(oldColors[v]);}g.TriangleIndices.Add(n);}}
 if(t.Count==0){for(int j=0;j<source.Positions.Count;j++){if(mask.Contains(j))continue;g.Positions.Add(source.Positions[j]);if(oldColors.Length==source.Positions.Count)newColors.Add(oldColors[j]);}}g.Freeze();return (mesh:g,colors:newColors);});
 if(!ReferenceEquals(activeMesh,old)||revision!=previewRevision||!selected.SetEquals(mask))return;
 var g=result.mesh;var newColors=result.colors;if(g.Positions.Count==0){Status.Text="Cannot delete entire scan";return;}
 void Set(MeshGeometry3D mesh,System.Collections.Generic.IEnumerable<Color?> colors){previewRevision++;ResetCleanGuides();selected.Clear();for(int i=0;i<4;i++)if(selectionVisuals[i]!=null){ports[i].Children.Remove(selectionVisuals[i]);selectionVisuals[i]=null;}activeMesh=mesh;ScanReader.Colors.Clear();ScanReader.Colors.AddRange(colors);Properties.Text=mesh.TriangleIndices.Count==0?mesh.Positions.Count.ToString("N0")+" points":(mesh.TriangleIndices.Count/3).ToString("N0")+" triangles";RefreshDisplay();}
 var sourceRow=Layers.SelectedItem as DockPanel;
 var visibility=new System.Collections.Generic.List<(System.Windows.Controls.Primitives.ToggleButton eye,bool? state)>();
 foreach(var item in Layers.Items)if(item is DockPanel previous&&previous.Children.Count>0&&previous.Children[0] is System.Windows.Controls.Primitives.ToggleButton eye)visibility.Add((eye,eye.IsChecked));
 Set(g,newColors);AddLayerRow("Clean "+(++cleanLayerNumber).ToString("D2"));var layerRow=(DockPanel)Layers.Items[Layers.Items.Count-1];
 var createdEye=(System.Windows.Controls.Primitives.ToggleButton)layerRow.Children[0];
 var afterVisibility=visibility.ConvertAll(entry=>(eye:entry.eye,state:entry.eye.IsChecked));
 void RestoreClean(bool redo){
 syncingLayers=true;
 try{
 if(redo){if(!Layers.Items.Contains(layerRow))Layers.Items.Add(layerRow);foreach(var entry in afterVisibility)entry.eye.IsChecked=entry.state;createdEye.IsChecked=true;Set(g,newColors);Layers.SelectedItem=layerRow;}
 else{Layers.Items.Remove(layerRow);foreach(var entry in visibility)entry.eye.IsChecked=entry.state;Set(old,oldColors);if(sourceRow!=null&&Layers.Items.Contains(sourceRow))Layers.SelectedItem=sourceRow;}
 }finally{syncingLayers=false;}
 SyncLayerSelection();RefreshDisplay();Status.Text=redo?"Clean step redone":"Clean step undone";
 }
 editHistory.Record(()=>RestoreClean(false),()=>RestoreClean(true));Status.Text="Selection deleted";
 }catch(Exception ex){Status.Text="Delete failed: "+ex.Message;}finally{deletingClean=false;}
 }
 readonly EditHistory editHistory=new();
 void SetupEditingToolbar(){
 var root=(DockPanel)Content;
 var bar=(StackPanel)root.Children[1];
 bar.MinHeight=58;bar.VerticalAlignment=VerticalAlignment.Center;
 Button Add(string label, string tip, Action action,int index){var button=new Button{Content=label,ToolTip=tip};button.Click+=(s,e)=>action();bar.Children.Insert(index,button);return button;}
 var undo=Add("↶","Undo (Ctrl+Z)",()=>editHistory.Undo(),1);undo.FontSize=22;undo.Width=42;undo.Padding=new Thickness(2);
 var redo=Add("↷","Redo (Ctrl+Y)",()=>editHistory.Redo(),2);redo.FontSize=22;redo.Width=42;redo.Padding=new Thickness(2);
 Add("⊕ Align Scan","Align and center scan at world origin",RecenterCurrent,3);
 foreach(UIElement child in bar.Children){if(child is Button b){b.Height=32;b.Margin=new Thickness(3,2,3,2);b.Padding=new Thickness(7,2,7,2);b.VerticalAlignment=VerticalAlignment.Center;}else if(child is ComboBox combo){combo.Height=32;combo.VerticalAlignment=VerticalAlignment.Center;}}
 PreviewKeyDown+=(s,e)=>{
 if(e.Key==System.Windows.Input.Key.Escape&&(controlArmed||smoothBrushArmed||comparingSurface||polygonRegion||regionExtractArmed)){
  CancelSurfaceTool();RefreshDisplay();Status.Text="Surface tool closed";e.Handled=true;return;
 }
 if(surfaceDrag!=null)return;
 if(System.Windows.Input.Keyboard.Modifiers!=System.Windows.Input.ModifierKeys.Control)return;if(e.Key==System.Windows.Input.Key.Z){e.Handled=true;if(!e.IsRepeat)editHistory.Undo();}else if(e.Key==System.Windows.Input.Key.Y){e.Handled=true;if(!e.IsRepeat)editHistory.Redo();}};
 }
 void RecenterCurrent()=>RecenterCurrent(false);
 void RecenterCurrent(bool headOnly,bool handOnly=false){
 if(activeMesh==null||scanVisuals[0]==null)return;
 ClearClean();var before=(baseAlignment,orientation,upperLimbCandidate,anatomicalLateralSign,anatomicalWarning);
 var oldTransform=scanVisuals[0].Transform;
 var oldCameras=new Camera[4];var oldDirections=(Vector3D[])directions.Clone();var oldLabels=new string[4];for(int i=0;i<4;i++){oldCameras[i]=(Camera)ports[i].Camera.Clone();oldLabels[i]=viewLabels[i].Text;}
 orientation=Quaternion.Identity;AutoAlign(activeMesh,headOnly,handOnly);
 if(handOnly&&!upperLimbCandidate){(baseAlignment,orientation,upperLimbCandidate,anatomicalLateralSign,anatomicalWarning)=before;Status.Text="Hand not confidently detected; original alignment retained";return;}
 ApplyOrientation();
 bool handAligned=upperLimbCandidate;
 if(handAligned)ResetHandCameras();else ResetBodyCameras();
 var newCameras=new Camera[4];var newDirections=(Vector3D[])directions.Clone();var newLabels=new string[4];for(int i=0;i<4;i++){newCameras[i]=(Camera)ports[i].Camera.Clone();newLabels[i]=viewLabels[i].Text;}
 var after=(baseAlignment,orientation,upperLimbCandidate,anatomicalLateralSign,anatomicalWarning);
 var newTransform=scanVisuals[0].Transform;
 void Restore(bool redo){
 (baseAlignment,orientation,upperLimbCandidate,anatomicalLateralSign,anatomicalWarning)=redo?after:before;
 foreach(var v in scanVisuals)if(v!=null)v.Transform=redo?newTransform:oldTransform;
 foreach(var pair in otherLayerVisuals)foreach(var v in pair.Value)v.Transform=redo?newTransform:oldTransform;
 for(int i=0;i<4;i++){ports[i].Camera=(Camera)(redo?newCameras[i]:oldCameras[i]).Clone();directions[i]=(redo?newDirections:oldDirections)[i];viewLabels[i].Text=(redo?newLabels:oldLabels)[i];}
 UpdateGrids();if(redo&&!string.IsNullOrEmpty(anatomicalWarning))Status.Text=anatomicalWarning;
 }
 Restore(true);editHistory.Record(()=>Restore(false),()=>Restore(true));
 }

 // Body cameras share world Z as superior and are reset together after alignment.
 void ResetBodyCameras(){
 var bounds=Rect3D.Empty;var transform=scanVisuals[0].Transform;foreach(var p in activeMesh.Positions)bounds.Union(transform.Transform(p));
 double span=Math.Max(1,Math.Max(bounds.SizeX,Math.Max(bounds.SizeY,bounds.SizeZ)));
 directions[0]=new Vector3D(.45,-1,.35);directions[1]=new Vector3D(0,0,1);directions[2]=new Vector3D(0,-1,0);directions[3]=new Vector3D(anatomicalLateralSign==0?1:anatomicalLateralSign,0,0);
 string[] labels={"Perspective","Top","Front","Lateral"};
 for(int i=0;i<4;i++){
 viewLabels[i].Text=labels[i];var dir=directions[i];dir.Normalize();var target=new Point3D(bounds.X+bounds.SizeX/2,bounds.Y+bounds.SizeY/2,bounds.Z+bounds.SizeZ/2);var position=target+dir*span*3;
 var up=ViewUp(i);
 if(i==0)ports[i].Camera=new PerspectiveCamera(position,target-position,up,45);
 else{double aspect=Math.Max(1,ports[i].ActualWidth/Math.Max(1,ports[i].ActualHeight));ports[i].Camera=new OrthographicCamera(position,target-position,up,span*1.6*aspect);}
 }
 }
 void FlipBodySuperior(){
 if(activeMesh==null||upperLimbCandidate){Status.Text="Load a body scan first; use Flip Fingers for hands";return;}
 var before=baseAlignment;var prior=orientation;var after=baseAlignment;after.Rotate(orientation);after.Rotate(new Quaternion(new Vector3D(0,1,0),180));
 void Apply(Matrix3D matrix,Quaternion rotation){baseAlignment=matrix;orientation=rotation;ApplyOrientation();ResetBodyCameras();UpdateGrids();Status.Text="Superior direction manually corrected; verify all views";}
 Apply(after,Quaternion.Identity);editHistory.Record(()=>Apply(before,prior),()=>Apply(after,Quaternion.Identity));
 }
 // Hand camera convention: whole scan centered in XY; lowest proximal extent at Z=0.
 void ResetHandCameras(){
 var b=Rect3D.Empty;var t=scanVisuals[0].Transform;foreach(var p in activeMesh.Positions)b.Union(t.Transform(p));
 var target=new Point3D(b.X+b.SizeX/2,b.Y+b.SizeY/2,b.Z+b.SizeZ/2);
 double span=Math.Max(1,Math.Max(b.SizeX,Math.Max(b.SizeY,b.SizeZ)));
 // World Z is distal (fingers up); -Y is the palm; the side camera follows the thumb.
 directions[0]=new Vector3D(.75*(anatomicalLateralSign==0?1:anatomicalLateralSign),-1,.35);
 directions[1]=new Vector3D(0,0,1);directions[2]=new Vector3D(0,-1,0);directions[3]=new Vector3D(anatomicalLateralSign==0?1:anatomicalLateralSign,0,0);
 string[] labels={"Perspective","Top","Front","Lateral"};
 for(int i=0;i<4;i++){viewLabels[i].Text=labels[i];var dir=directions[i];dir.Normalize();var up=ViewUp(i);var position=target+dir*(span*3);
 // Fit the transformed hand/arm bounds in each camera without independently rotating the mesh.
 double aspect=ports[i].ActualWidth>1&&ports[i].ActualHeight>1?ports[i].ActualWidth/ports[i].ActualHeight:1;
 var right=Vector3D.CrossProduct(-dir,up);right.Normalize();
 var screenUp=Vector3D.CrossProduct(right,-dir);screenUp.Normalize();
 double Extent(Vector3D axis)=>Math.Abs(axis.X)*b.SizeX+Math.Abs(axis.Y)*b.SizeY+Math.Abs(axis.Z)*b.SizeZ;
 double width=Math.Max(1,Math.Max(Extent(right),Extent(screenUp)*aspect))*1.25;
 if(i==0){
  double distance=Math.Max(span*1.5,width/(2*Math.Tan(Math.PI/8))+Extent(dir)/2);
  position=target+dir*distance;ports[i].Camera=new PerspectiveCamera(position,target-position,up,45);
 }else ports[i].Camera=new OrthographicCamera(position,target-position,up,width);
 }
 FitHandTopScale();
 }
 void FitHandTopScale(){
 if(!upperLimbCandidate||ports[1].Camera is not OrthographicCamera top||ports[2].Camera is not OrthographicCamera front||ports[3].Camera is not OrthographicCamera lateral)return;
 if(ports[1].ActualWidth<=1||ports[2].ActualWidth<=1||ports[3].ActualWidth<=1)return;
 double scale=Math.Max(front.Width/ports[2].ActualWidth,lateral.Width/ports[3].ActualWidth);
 top.Width=Math.Max(top.Width,scale*ports[1].ActualWidth);
 }
 void CorrectHandAlignment(int mode){
 if(!upperLimbCandidate||activeMesh==null){Status.Text="Use Align Hand first";return;}
 var oldBase=baseAlignment;var oldSide=anatomicalLateralSign;var oldOrientation=orientation;
 var next=baseAlignment;next.Rotate(orientation);
 if(mode==0)next.Rotate(new Quaternion(new Vector3D(0,1,0),180));
 if(mode==1)next.Rotate(new Quaternion(new Vector3D(0,0,1),180));
 int newSide=oldSide==0?1:-oldSide;
 void Set(Matrix3D matrix,Quaternion rotation,int side){baseAlignment=matrix;orientation=rotation;anatomicalLateralSign=side;ApplyOrientation();ResetHandCameras();UpdateGrids();Status.Text="Hand alignment corrected; verify palm and thumb";}
 Set(next,Quaternion.Identity,newSide);
 editHistory.Record(()=>Set(oldBase,oldOrientation,oldSide),()=>Set(next,Quaternion.Identity,newSide));
 }
 void Exit(object s,RoutedEventArgs e)=>Close();
 int cleanLayerNumber,repairLayerNumber;bool syncingLayers;
 readonly System.Collections.Generic.Dictionary<DockPanel,ModelVisual3D[]> otherLayerVisuals=new();
 void RefreshOtherLayers(){
 foreach(var pair in otherLayerVisuals)for(int i=0;i<4;i++)if(ports[i]!=null)ports[i].Children.Remove(pair.Value[i]);
 otherLayerVisuals.Clear();
 if(activeMesh==null||scanVisuals[0]==null)return;
 foreach(var item in Layers.Items){
 if(item is not DockPanel row||row.Tag is not ValueTuple<MeshGeometry3D,Color?[]> state||ReferenceEquals(state.Item1,activeMesh)||row.Children[0] is not System.Windows.Controls.Primitives.ToggleButton eye||eye.IsChecked!=true||state.Item1.TriangleIndices.Count==0)continue;
 var material=new DiffuseMaterial(LayerBrush(row));var model=new GeometryModel3D(state.Item1,material){BackMaterial=material};if(model.CanFreeze)model.Freeze();
 var visuals=new ModelVisual3D[4];for(int i=0;i<4;i++){visuals[i]=new ModelVisual3D{Content=SolidDisplay(row)??model,Transform=scanVisuals[i].Transform};ports[i].Children.Add(visuals[i]);}otherLayerVisuals.Add(row,visuals);
 }}
 readonly System.Collections.Generic.Dictionary<int,Vector3D> curveOffsets=new();
 Point3D CurvePosition(int id)=>curveMesh.Positions[id]+(curveOffsets.TryGetValue(id,out var d)?d:new Vector3D());
 MeshGeometry3D smoothIndexMesh;
 System.Collections.Generic.Dictionary<int,System.Collections.Generic.List<int>> smoothFaces;
 void EnsureSmoothFaces(){
 if(ReferenceEquals(smoothIndexMesh,curveMesh)&&smoothFaces!=null)return;
 var map=new System.Collections.Generic.Dictionary<int,System.Collections.Generic.List<int>>();
 var indices=curveMesh.TriangleIndices;
 for(int i=0;i<indices.Count;i+=3)for(int k=0;k<3;k++){int id=indices[i+k];if(!map.TryGetValue(id,out var list)){list=new System.Collections.Generic.List<int>();map[id]=list;}list.Add(i);}
 smoothFaces=map;smoothIndexMesh=curveMesh;
 }
 Point3D ProjectSmoothLocal(Point3D p,int vertex,Point3D fallback){
 var positions=curveMesh.Positions;var indices=curveMesh.TriangleIndices;
 if(!smoothFaces.TryGetValue(vertex,out var faces))return fallback;
 var best=fallback;double distance=(p-best).LengthSquared;
 void Consider(Point3D q){double d=(p-q).LengthSquared;if(d<distance){distance=d;best=q;}}
 void Edge(Point3D a,Point3D b){var v=b-a;double n=v.LengthSquared;if(n>1e-20)Consider(a+v*Math.Max(0,Math.Min(1,Vector3D.DotProduct(p-a,v)/n)));}
 foreach(int i in faces){var a=positions[indices[i]];var b=positions[indices[i+1]];var c=positions[indices[i+2]];var u=b-a;var v=c-a;var w=p-a;
 double uu=u.LengthSquared,vv=v.LengthSquared,uv=Vector3D.DotProduct(u,v),wu=Vector3D.DotProduct(w,u),wv=Vector3D.DotProduct(w,v),det=uu*vv-uv*uv;
 if(det>1e-24){double x=(wu*vv-wv*uv)/det,y=(wv*uu-wu*uv)/det;if(x>=0&&y>=0&&x+y<=1)Consider(a+x*u+y*v);}
 Edge(a,b);Edge(b,c);Edge(c,a);}
 return best;
 }
 Point3D[] CurveDisplayPositions(System.Collections.Generic.List<int> path){
 var result=new Point3D[path.Count];if(path.Count==0)return result;
 var controls=new System.Collections.Generic.HashSet<int>(curveControls);
 int left=0;result[0]=CurvePosition(path[0]);
 while(left<path.Count-1){
 int right=left+1;while(right<path.Count-1&&!controls.Contains(path[right]))right++;
 var a=curveOffsets.TryGetValue(path[left],out var da)?da:new Vector3D();
 var b=curveOffsets.TryGetValue(path[right],out var db)?db:new Vector3D();
 double total=0;for(int j=left+1;j<=right;j++)total+=(curveMesh.Positions[path[j]]-curveMesh.Positions[path[j-1]]).Length;
 double distance=0;for(int j=left+1;j<=right;j++){distance+=(curveMesh.Positions[path[j]]-curveMesh.Positions[path[j-1]]).Length;double f=total>1e-12?distance/total:(double)(j-left)/(right-left);result[j]=curveMesh.Positions[path[j]]+(1-f)*a+f*b;}
 // Only lifted segments may leave the scan; retain the surface path elsewhere.
 double strength=Math.Max(0,Math.Min(1,curvePreview!=null?curvePreviewStrength:curveSmoothStrength));
 bool lifted=a.LengthSquared>1e-16||b.LengthSquared>1e-16;
 if(strength>0&&right-left>1){
 if(!lifted)EnsureSmoothFaces();
 int passes=1+(int)(strength*5);var scratch=new Point3D[right-left+1];
 for(int pass=0;pass<passes;pass++){
 for(int j=left+1;j<right;j++){
 var p=result[j];var prev=result[j-1];var next=result[j+1];
 double dl=(p-prev).Length,dr=(next-p).Length,sum=dl+dr;
 if(sum<1e-12){scratch[j-left]=p;continue;}
 var weighted=prev+(next-prev)*(dl/sum);
 var candidate=p+(weighted-p)*(strength*.5);scratch[j-left]=lifted?candidate:ProjectSmoothLocal(candidate,path[j],p);
 }
 for(int j=left+1;j<right;j++)result[j]=scratch[j-left];
 }
 }
 left=right;
 }
 return result;
 }
 void MoveCurveAxis(int axis,double mm){
 if(curveMoveIndex<0||curveMoveIndex>=curveControls.Count){Status.Text="Select a control point first";return;}
 if(double.IsNaN(mm)||double.IsInfinity(mm))return;
 RecordCurve(CaptureCurve());int id=curveControls[curveMoveIndex];curveOffsets.TryGetValue(id,out var old);
 var delta=axis==0?new Vector3D(mm,0,0):axis==1?new Vector3D(0,mm,0):new Vector3D(0,0,mm);var inv=scanVisuals[0].Transform.Value;if(inv.HasInverse){inv.Invert();delta=inv.Transform(delta);}curveOffsets[id]=old+delta;
 curvePreview=null;RefreshCurveVisual();Status.Text="Control moved in mesh coordinates";
 }
 Button curveToggleButton;
 bool curvePicking,curveClosed;
 MeshGeometry3D curveMesh;
 MeshSurfacePaths curvePaths;
 readonly System.Collections.Generic.List<int> curveVertices=new();
 readonly ModelVisual3D[] curveVisuals=new ModelVisual3D[4];
 // Reference patch preserves anatomical coordinates and original vertex correspondence.
 (MeshGeometry3D Mesh,System.Collections.Generic.Dictionary<int,int> Map) ExtractCurveReferencePatch(){
 if(!curveClosed||curveMesh==null||curveVertices.Count<4)throw new InvalidOperationException("Close the curve first.");
 long EdgeKey(int a,int b)=>((long)Math.Min(a,b)<<32)|(uint)Math.Max(a,b);
 var barrier=new System.Collections.Generic.HashSet<long>();
 for(int i=0;i<curveVertices.Count;i++){int a=curveVertices[i],b=curveVertices[(i+1)%curveVertices.Count];if(a!=b)barrier.Add(EdgeKey(a,b));}
 var indices=curveMesh.TriangleIndices;int count=indices.Count/3;
 var edges=new System.Collections.Generic.Dictionary<long,System.Collections.Generic.List<int>>();
 for(int t=0;t<count;t++)for(int k=0;k<3;k++){long e=EdgeKey(indices[3*t+k],indices[3*t+(k+1)%3]);if(!edges.TryGetValue(e,out var list)){list=new System.Collections.Generic.List<int>();edges[e]=list;}list.Add(t);}
 foreach(long e in barrier)if(!edges.ContainsKey(e))throw new InvalidOperationException("Curve boundary is not a mesh edge loop.");
 var visited=new bool[count];System.Collections.Generic.List<int> best=null;double bestArea=double.PositiveInfinity;
 foreach(long seedEdge in barrier)foreach(int seed in edges[seedEdge]){
 if(visited[seed])continue;
 var faces=new System.Collections.Generic.List<int>();var touched=new System.Collections.Generic.HashSet<long>();var queue=new System.Collections.Generic.Queue<int>();queue.Enqueue(seed);visited[seed]=true;double area=0;
 while(queue.Count>0){int t=queue.Dequeue();faces.Add(t);int a=indices[3*t],b=indices[3*t+1],c=indices[3*t+2];area+=Vector3D.CrossProduct(curveMesh.Positions[b]-curveMesh.Positions[a],curveMesh.Positions[c]-curveMesh.Positions[a]).Length*.5;
 for(int k=0;k<3;k++){long e=EdgeKey(indices[3*t+k],indices[3*t+(k+1)%3]);if(barrier.Contains(e)){touched.Add(e);continue;}foreach(int next in edges[e])if(!visited[next]){visited[next]=true;queue.Enqueue(next);}}}
 if(touched.Count==barrier.Count&&area<bestArea){best=faces;bestArea=area;}
 }
 if(best==null)throw new InvalidOperationException("No complete patch bounded by the curve was found.");
 var patch=new MeshGeometry3D();var remap=new System.Collections.Generic.Dictionary<int,int>();
 foreach(int t in best)for(int k=0;k<3;k++){int id=indices[3*t+k];if(!remap.TryGetValue(id,out int local)){local=patch.Positions.Count;remap[id]=local;patch.Positions.Add(curveMesh.Positions[id]);}patch.TriangleIndices.Add(local);}
 patch.Freeze();return (patch,remap);
 }
 MeshGeometry3D panelReference,panelSource;
 System.Collections.Generic.Dictionary<int,int> panelMap;
 int[] panelLoop;
 double panelTransition=30;
 readonly System.Collections.Generic.Dictionary<int,double> regionalTransition=new();
 double TransitionAt(int id)=>regionalTransition.TryGetValue(id,out double d)?d:30;
 double[] BoundaryTransitions(){var widths=new double[panelLoop.Length];int left=0;while(left<panelLoop.Length-1){int right=left+1;while(right<panelLoop.Length-1&&!curveControls.Contains(panelLoop[right]))right++;double total=0;for(int j=left+1;j<=right;j++)total+=(curveMesh.Positions[panelLoop[j]]-curveMesh.Positions[panelLoop[j-1]]).Length;double d=0; widths[left]=TransitionAt(panelLoop[left]);for(int j=left+1;j<=right;j++){d+=(curveMesh.Positions[panelLoop[j]]-curveMesh.Positions[panelLoop[j-1]]).Length;double f=total>1e-12?d/total:(double)(j-left)/(right-left);widths[j]=(1-f)*TransitionAt(panelLoop[left])+f*TransitionAt(panelLoop[right]);}left=right;}return widths;}

 double[] panelDistances;
 int[] panelNearest;
 readonly ModelVisual3D[] livePanelVisuals=new ModelVisual3D[4];
 void ClearLivePanel(){for(int i=0;i<4;i++){if(livePanelVisuals[i]!=null&&ports[i]!=null)ports[i].Children.Remove(livePanelVisuals[i]);livePanelVisuals[i]=null;}panelReference=null;panelSource=null;panelMap=null;panelLoop=null;}
 void CreateLivePanel(){
 var patch=ExtractCurveReferencePatch();ClearLivePanel();panelReference=patch.Mesh;panelMap=patch.Map;panelSource=curveMesh;panelLoop=curveVertices.ToArray();
 int n=panelReference.Positions.Count;var graph=new System.Collections.Generic.List<int>[n];for(int i=0;i<n;i++)graph[i]=new System.Collections.Generic.List<int>();
 var ix=panelReference.TriangleIndices;for(int i=0;i<ix.Count;i+=3)for(int k=0;k<3;k++){int u=ix[i+k],v=ix[i+(k+1)%3];graph[u].Add(v);graph[v].Add(u);}
 panelDistances=new double[n];panelNearest=new int[n];Array.Fill(panelDistances,double.PositiveInfinity);Array.Fill(panelNearest,-1);
 var queue=new System.Collections.Generic.PriorityQueue<int,double>();
 for(int j=0;j<panelLoop.Length;j++){int u=panelMap[panelLoop[j]];panelDistances[u]=0;panelNearest[u]=j;queue.Enqueue(u,0);}
 while(queue.TryDequeue(out int u,out double d)){if(d>panelDistances[u])continue;foreach(int v in graph[u]){double next=d+(panelReference.Positions[u]-panelReference.Positions[v]).Length;if(next>=panelDistances[v])continue;panelDistances[v]=next;panelNearest[v]=panelNearest[u];queue.Enqueue(v,next);}}
 RefreshLivePanel();Status.Text="Live surface created";
 }
 void RefreshLivePanel(){
 if(panelReference==null)return;
 if(!curveClosed||!ReferenceEquals(panelSource,curveMesh)||panelLoop.Length!=curveVertices.Count){ClearLivePanel();return;}
 for(int j=0;j<panelLoop.Length;j++)if(panelLoop[j]!=curveVertices[j]){ClearLivePanel();return;}
 var widths=BoundaryTransitions();var boundary=CurveDisplayPositions(curveVertices);var offsets=new Vector3D[boundary.Length];for(int j=0;j<boundary.Length;j++)offsets[j]=boundary[j]-curveMesh.Positions[panelLoop[j]];
 var mesh=new MeshGeometry3D{TriangleIndices=panelReference.TriangleIndices};
 for(int i=0;i<panelReference.Positions.Count;i++){var p=panelReference.Positions[i];int j=panelNearest[i];double t=Math.Min(1,panelDistances[i]/Math.Max(.01,j<0?30:widths[j]));double w=1-t*t*t*(10+t*(-15+6*t));mesh.Positions.Add(j<0?p:p+w*offsets[j]);}
 for(int j=0;j<boundary.Length;j++)mesh.Positions[panelMap[panelLoop[j]]]=boundary[j];
 mesh.Freeze();var mat=new DiffuseMaterial(surfaceBrush);var model=new GeometryModel3D(mesh,mat){BackMaterial=mat};model.Freeze();
 for(int i=0;i<4;i++){if(ports[i]==null||scanVisuals[i]==null)continue;if(livePanelVisuals[i]==null){livePanelVisuals[i]=new ModelVisual3D();ports[i].Children.Add(livePanelVisuals[i]);}livePanelVisuals[i].Transform=scanVisuals[i].Transform;livePanelVisuals[i].Content=model;}
 }
 void RefreshCurveVisual(){
 RefreshLivePanel();
 if(curveToggleButton!=null)curveToggleButton.Content=curveClosed?"Open Curve":"Close Curve";
 for(int i=0;i<4;i++){if(curveVisuals[i]!=null&&ports[i]!=null)ports[i].Children.Remove(curveVisuals[i]);curveVisuals[i]=null;}
 if(curveMesh==null||curveVertices.Count==0||scanVisuals[0]==null)return;
 var mesh=new MeshGeometry3D();double radius=Math.Max(.08,Math.Max(curveMesh.Bounds.SizeX,Math.Max(curveMesh.Bounds.SizeY,curveMesh.Bounds.SizeZ))*.00065);
 void Tube(Point3D a,Point3D b){var d=b-a;if(d.LengthSquared<1e-16)return;d.Normalize();var u=Vector3D.CrossProduct(d,Math.Abs(d.Z)<.9?new Vector3D(0,0,1):new Vector3D(0,1,0));u.Normalize();var v=Vector3D.CrossProduct(d,u);int start=mesh.Positions.Count;for(int j=0;j<8;j++){double angle=j*Math.PI/4;var offset=radius*(Math.Cos(angle)*u+Math.Sin(angle)*v);mesh.Positions.Add(a+offset);mesh.Positions.Add(b+offset);}for(int j=0;j<8;j++){int x=start+2*j,y=start+2*((j+1)%8);foreach(int k in new[]{x,y,x+1,y,y+1,x+1})mesh.TriangleIndices.Add(k);}}
 var displayedCurve=curvePreview??curveVertices;var displayPositions=CurveDisplayPositions(displayedCurve);double phase=0,dash=radius*8,period=dash*1.7;for(int j=1;j<displayedCurve.Count;j++){var a=displayPositions[j-1];var delta=displayPositions[j]-a;if(polygonRegion){Tube(a,displayPositions[j]);continue;}double length=delta.Length;if(length<1e-12)continue;double x=0;while(x<length-1e-12){double step=Math.Min(length-x,(phase<dash?dash:period)-phase);if(step<1e-12){phase=phase<dash?dash:0;continue;}if(phase<dash)Tube(a+delta*(x/length),a+delta*((x+step)/length));x+=step;phase=(phase+step)%period;}}
 var mat=new EmissiveMaterial(Brushes.LimeGreen);var model=new Model3DGroup();model.Children.Add(new GeometryModel3D(mesh,mat){BackMaterial=mat});var markers=new MeshGeometry3D();foreach(int id in curveControls){var p=CurvePosition(id);double q=radius*3;int n=markers.Positions.Count;foreach(var d in new[]{new Vector3D(q,0,0),new Vector3D(-q,0,0),new Vector3D(0,q,0),new Vector3D(0,-q,0),new Vector3D(0,0,q),new Vector3D(0,0,-q)})markers.Positions.Add(p+d);foreach(int k in new[]{0,2,4,2,1,4,1,3,4,3,0,4,2,0,5,1,2,5,3,1,5,0,3,5})markers.TriangleIndices.Add(n+k);}var markerMat=new DiffuseMaterial(Brushes.Black);if(curveShowPoints)model.Children.Add(new GeometryModel3D(markers,markerMat){BackMaterial=markerMat});model.Freeze();for(int i=0;i<4;i++){if(ports[i]==null||scanVisuals[i]==null)continue;curveVisuals[i]=new ModelVisual3D{Content=model,Transform=scanVisuals[i].Transform};ports[i].Children.Add(curveVisuals[i]);}
 }
 readonly System.Collections.Generic.List<int> curveStops=new();
 void ResetSurfaceCurve(){indexedCurveMesh=null;curveTriangleIndex=null;regionalTransition.Clear();ClearLivePanel();smoothIndexMesh=null;smoothFaces=null;curveOffsets.Clear();guideRoutes.Clear();guidePaths=null;curveUndoHistory.Clear();curveRedoHistory.Clear();curvePreview=null;curveSmoothStrength=0;curveControls.Clear();curveMoveIndex=-1;curveStops.Clear();curveVertices.Clear();curveMesh=null;curveSourceMesh=null;curvePaths=null;curveClosed=false;RefreshCurveVisual();Status.Text="Curve reset";}
 readonly System.Collections.Generic.List<int> curveControls=new();
 MeshGeometry3D curveSourceMesh;
 sealed class SavedCurveLayer{
 internal CurveState State;
 internal Model3D Model;
 internal ModelVisual3D[] Visuals=new ModelVisual3D[4];
 }
 readonly System.Collections.Generic.Dictionary<DockPanel,SavedCurveLayer> savedCurves=new();
 int savedCurveNumber;
 void SaveCurveLayer(){
 if(curveVertices.Count<2)throw new InvalidOperationException("Draw a curve first.");
 curvePreview=null;RefreshCurveVisual();
 var state=CaptureCurve();state.Mesh=state.Mesh.Clone();state.Mesh.Freeze();
 var layer=new SavedCurveLayer{State=state,Model=curveVisuals[0].Content};
 var row=new DockPanel{LastChildFill=true,Margin=new Thickness(2),Tag=layer};
 var eye=new System.Windows.Controls.Primitives.ToggleButton{Content="Eye",IsChecked=true,Width=30};
 var name=new TextBox{Text="Curve "+(++savedCurveNumber),MinWidth=60};
 var delete=new Button{Content="X",ToolTip="Delete curve layer"};
 DockPanel.SetDock(eye,Dock.Left);DockPanel.SetDock(delete,Dock.Right);row.Children.Add(eye);row.Children.Add(delete);row.Children.Add(name);
 savedCurves.Add(row,layer);Layers.Items.Add(row);
 eye.Checked+=(o,e)=>ShowSavedCurve(layer,true);eye.Unchecked+=(o,e)=>ShowSavedCurve(layer,false);
 delete.Click+=(o,e)=>{ShowSavedCurve(layer,false);savedCurves.Remove(row);Layers.Items.Remove(row);};
 ShowSavedCurve(layer,true);ResetSurfaceCurve();Status.Text="Independent curve layer saved";
 }
 void ShowSavedCurve(SavedCurveLayer layer,bool visible){
 for(int i=0;i<4;i++){if(ports[i]==null)continue;if(layer.Visuals[i]!=null)ports[i].Children.Remove(layer.Visuals[i]);layer.Visuals[i]=null;
 if(visible&&scanVisuals[i]!=null){var visual=new ModelVisual3D{Content=layer.Model,Transform=scanVisuals[i].Transform};layer.Visuals[i]=visual;ports[i].Children.Add(visual);}}
 }
 void ClearSavedCurves(){foreach(var layer in savedCurves.Values)ShowSavedCurve(layer,false);savedCurves.Clear();savedCurveNumber=0;}
 sealed class CurveState{
 internal MeshGeometry3D Mesh;
 internal int[] Controls,Vertices;
 internal System.Collections.Generic.Dictionary<int,Vector3D> Offsets;
 internal bool Closed;
 internal double Strength;
 }
 readonly System.Collections.Generic.Stack<CurveState> curveUndoHistory=new(),curveRedoHistory=new();
 CurveState CaptureCurve(MeshGeometry3D mesh=null)=>new CurveState{Mesh=mesh??curveMesh,Controls=curveControls.ToArray(),Vertices=curveVertices.ToArray(),Closed=curveClosed,Strength=curveSmoothStrength,Offsets=new System.Collections.Generic.Dictionary<int,Vector3D>(curveOffsets)};
 void RecordCurve(CurveState state){curveUndoHistory.Push(state);curveRedoHistory.Clear();}
 void RestoreCurveHistory(System.Collections.Generic.Stack<CurveState> from,System.Collections.Generic.Stack<CurveState> to){
 if(from.Count==0)return;
 var state=from.Pop();to.Push(CaptureCurve());curveMesh=state.Mesh;curvePaths=curveMesh==null?null:new MeshSurfacePaths(curveMesh);
 curveOffsets.Clear();foreach(var pair in state.Offsets)curveOffsets[pair.Key]=pair.Value;curveControls.Clear();curveControls.AddRange(state.Controls);curveVertices.Clear();curveVertices.AddRange(state.Vertices);curveClosed=state.Closed;curveSmoothStrength=state.Strength;curvePreview=null;curveMoveIndex=-1;RefreshCurveVisual();Status.Text="Curve history restored";
 }
 double curveSmoothStrength,curvePreviewStrength;
 System.Collections.Generic.List<int> curvePreview;
 bool curveShowPoints=true;
 int curveEditMode,curveMoveIndex=-1;
 System.Collections.Generic.List<int> CalculateCurve(System.Collections.Generic.List<int> controls,bool closed,double strength){
 if(closed&&controls.Count<3)throw new InvalidOperationException("Closed curve needs three control points.");
 var candidate=new System.Collections.Generic.List<int>();var used=new System.Collections.Generic.HashSet<int>();
 if(controls.Count>0){candidate.Add(controls[0]);used.Add(controls[0]);}
 int segments=closed?controls.Count:Math.Max(0,controls.Count-1);
 for(int k=0;k<segments;k++){var path=curvePaths.SmoothPath(controls[k],controls[(k+1)%controls.Count],strength);if(path.Count<2)throw new InvalidOperationException("Duplicate control point.");
 for(int n=1;n<path.Count;n++){int v=path[n];bool final=closed&&k==segments-1&&n==path.Count-1;if(!final&&!used.Add(v))throw new InvalidOperationException("Curve crosses or retraces itself.");candidate.Add(v);}}
 return candidate;
 }
 void RebuildCurve(System.Collections.Generic.List<int> controls,bool closed){
 var candidate=CalculateCurve(controls,closed,curveSmoothStrength);RecordCurve(CaptureCurve());curvePreview=null;
 var retained=new System.Collections.Generic.HashSet<int>(controls);foreach(int id in new System.Collections.Generic.List<int>(curveOffsets.Keys))if(!retained.Contains(id))curveOffsets.Remove(id);curveControls.Clear();curveControls.AddRange(controls);curveVertices.Clear();curveVertices.AddRange(candidate);curveClosed=closed;RefreshCurveVisual();
 }
 void CloseSurfaceCurve(){RebuildCurve(new System.Collections.Generic.List<int>(curveControls),true);}
 void AppendSurfaceVertex(int vertex){var next=new System.Collections.Generic.List<int>(curveControls){vertex};RebuildCurve(next,false);}
 void EditCurveVertex(int v){
 var next=new System.Collections.Generic.List<int>(curveControls);int index=next.IndexOf(v);
 if(curveEditMode==2){if(index<0)throw new InvalidOperationException("Click an existing control point.");next.RemoveAt(index);}
 else if(curveEditMode==3){if(curveMoveIndex<0){if(index<0)throw new InvalidOperationException("Click an existing control point.");curveMoveIndex=index;Status.Text="Enter signed millimeters in X, Y or Z";return;}next[curveMoveIndex]=v;curveMoveIndex=-1;}
 else if(curveEditMode==1){if(index>=0)return;int at=curveVertices.IndexOf(v);if(at<0)throw new InvalidOperationException("Click a vertex on the curve.");int insert=next.Count;for(int k=1;k<next.Count;k++)if(curveVertices.IndexOf(next[k])>at){insert=k;break;}next.Insert(insert,v);}
 RebuildCurve(next,curveClosed);Status.Text="Curve control points: "+curveControls.Count;
 }
 // Split the containing triangle without moving the scan or existing vertex indices.
 // Refine only the private curve reference, preserving original surface and vertex IDs.
 static MeshGeometry3D RefineCurveReference(MeshGeometry3D source){
 if(source.TriangleIndices.Count>300000)return source.Clone();
 var m=new MeshGeometry3D();foreach(var p in source.Positions)m.Positions.Add(p);
 var mids=new System.Collections.Generic.Dictionary<(int,int),int>();
 int Mid(int a,int b){var key=(Math.Min(a,b),Math.Max(a,b));if(mids.TryGetValue(key,out int id))return id;id=m.Positions.Count;m.Positions.Add(source.Positions[a]+(source.Positions[b]-source.Positions[a])*.5);mids[key]=id;return id;}
 void Tri(int a,int b,int c){m.TriangleIndices.Add(a);m.TriangleIndices.Add(b);m.TriangleIndices.Add(c);}
 var t=source.TriangleIndices;for(int i=0;i<t.Count;i+=3){int a=t[i],b=t[i+1],c=t[i+2],ab=Mid(a,b),bc=Mid(b,c),ca=Mid(c,a);Tri(a,ab,ca);Tri(ab,b,bc);Tri(ca,bc,c);Tri(ab,bc,ca);}
 return m;
 }
 sealed class CurveTriangleBvh{
 readonly int[] faces;
 readonly Rect3D[] bounds;
 sealed class Node{internal Rect3D Box;internal int Start,Count;internal Node Left,Right;}
 readonly Node root;
 readonly Rect3D[] appendedBounds=Array.Empty<Rect3D>();
 // Splitting a triangle only shrinks its original bounds; retain the immutable
 // base tree and index newly appended triangles separately per mesh snapshot.
 CurveTriangleBvh(CurveTriangleBvh previous,MeshGeometry3D m){
 faces=previous.faces;bounds=previous.bounds;root=previous.root;
 int extra=m.TriangleIndices.Count/3-faces.Length;
 appendedBounds=new Rect3D[extra];
 Array.Copy(previous.appendedBounds,appendedBounds,previous.appendedBounds.Length);
 for(int j=previous.appendedBounds.Length;j<extra;j++){int i=3*(faces.Length+j);var b=new Rect3D(m.Positions[m.TriangleIndices[i]],new Size3D(0,0,0));b.Union(m.Positions[m.TriangleIndices[i+1]]);b.Union(m.Positions[m.TriangleIndices[i+2]]);appendedBounds[j]=b;}
 }
 internal CurveTriangleBvh AfterSplit(MeshGeometry3D m)=>m.TriangleIndices.Count/3-faces.Length>2048?new CurveTriangleBvh(m):new CurveTriangleBvh(this,m);
 internal CurveTriangleBvh(MeshGeometry3D m){int n=m.TriangleIndices.Count/3;faces=new int[n];bounds=new Rect3D[n];for(int i=0;i<n;i++){faces[i]=i;var b=new Rect3D(m.Positions[m.TriangleIndices[3*i]],new Size3D(0,0,0));b.Union(m.Positions[m.TriangleIndices[3*i+1]]);b.Union(m.Positions[m.TriangleIndices[3*i+2]]);bounds[i]=b;}if(n>0)root=Build(0,n);}
 Node Build(int start,int count){var box=Rect3D.Empty;for(int i=start;i<start+count;i++)box.Union(bounds[faces[i]]);var node=new Node{Box=box,Start=start,Count=count};if(count<=16)return node;int axis=box.SizeX>=box.SizeY&&box.SizeX>=box.SizeZ?0:box.SizeY>=box.SizeZ?1:2;double Center(int id){var b=bounds[id];return axis==0?b.X+b.SizeX*.5:axis==1?b.Y+b.SizeY*.5:b.Z+b.SizeZ*.5;}Array.Sort(faces,start,count,System.Collections.Generic.Comparer<int>.Create((a,b)=>Center(a).CompareTo(Center(b))));int half=count/2;node.Left=Build(start,half);node.Right=Build(start+half,count-half);return node;}
 internal System.Collections.Generic.List<int> Candidates(Point3D p,double epsilon){var result=new System.Collections.Generic.List<int>();void Visit(Node n){if(n==null)return;var b=n.Box;if(p.X<b.X-epsilon||p.X>b.X+b.SizeX+epsilon||p.Y<b.Y-epsilon||p.Y>b.Y+b.SizeY+epsilon||p.Z<b.Z-epsilon||p.Z>b.Z+b.SizeZ+epsilon)return;if(n.Left!=null){Visit(n.Left);Visit(n.Right);}else for(int i=n.Start;i<n.Start+n.Count;i++){int id=faces[i];var q=bounds[id];if(p.X>=q.X-epsilon&&p.X<=q.X+q.SizeX+epsilon&&p.Y>=q.Y-epsilon&&p.Y<=q.Y+q.SizeY+epsilon&&p.Z>=q.Z-epsilon&&p.Z<=q.Z+q.SizeZ+epsilon)result.Add(id*3);}}Visit(root);for(int j=0;j<appendedBounds.Length;j++){var q=appendedBounds[j];if(p.X>=q.X-epsilon&&p.X<=q.X+q.SizeX+epsilon&&p.Y>=q.Y-epsilon&&p.Y<=q.Y+q.SizeY+epsilon&&p.Z>=q.Z-epsilon&&p.Z<=q.Z+q.SizeZ+epsilon)result.Add((faces.Length+j)*3);}return result;}
 }
 readonly System.Runtime.CompilerServices.ConditionalWeakTable<MeshGeometry3D,CurveTriangleBvh> curveIndexCache=new();
 MeshGeometry3D indexedCurveMesh;
 CurveTriangleBvh curveTriangleIndex;
 int InsertCurveFacePoint(MeshGeometry3D m,Point3D p){
 if(!ReferenceEquals(indexedCurveMesh,curveMesh)||curveTriangleIndex==null){curveTriangleIndex=curveIndexCache.GetValue(curveMesh,key=>new CurveTriangleBvh(key));indexedCurveMesh=curveMesh;}
 var candidates=curveTriangleIndex.Candidates(p,1e-5);
 var t=m.TriangleIndices;
 foreach(int i in candidates){
 int a=t[i],b=t[i+1],c=t[i+2];var o=m.Positions[a];var u=m.Positions[b]-o;var v=m.Positions[c]-o;var w=p-o;
 double uu=u.LengthSquared,vv=v.LengthSquared,uv=Vector3D.DotProduct(u,v),wu=Vector3D.DotProduct(w,u),wv=Vector3D.DotProduct(w,v),den=uu*vv-uv*uv;
 if(den<=1e-20)continue;double y=(vv*wu-uv*wv)/den,z=(uu*wv-uv*wu)/den,x=1-y-z;
 if(x< -1e-8||y< -1e-8||z< -1e-8||(w-y*u-z*v).Length>1e-6)continue;
 if(x>1-1e-8)return a;if(y>1-1e-8)return b;if(z>1-1e-8)return c;
 // Edge points need a conforming split of every incident face.
 int e0=-1,e1=-1;if(x<1e-8){e0=b;e1=c;}else if(y<1e-8){e0=c;e1=a;}else if(z<1e-8){e0=a;e1=b;}
 int n=m.Positions.Count;m.Positions.Add(p);
 if(e0>=0){foreach(int k in candidates){for(int j=0;j<3;j++){int f=t[k+j],g=t[k+(j+1)%3],h=t[k+(j+2)%3];if(!((f==e0&&g==e1)||(f==e1&&g==e0)))continue;t[k]=f;t[k+1]=n;t[k+2]=h;t.Add(n);t.Add(g);t.Add(h);break;}}}
 else{t[i]=a;t[i+1]=b;t[i+2]=n;foreach(int k in new[]{b,c,n,c,a,n})t.Add(k);}
 curveIndexCache.Add(m,curveTriangleIndex.AfterSplit(m));
 return n;
 }
 throw new InvalidOperationException("Surface point could not be located on curve mesh.");
 }
 RayMeshGeometry3DHitTestResult CurveHit(int view,Point point){
 RayMeshGeometry3DHitTestResult nearest=null;
 VisualTreeHelper.HitTest(ports[view],null,result=>{
 if(result is RayMeshGeometry3DHitTestResult hit&&ReferenceEquals(hit.VisualHit,scanVisuals[view])&&ReferenceEquals(hit.MeshHit,activeMesh)&&(nearest==null||hit.DistanceToRayOrigin<nearest.DistanceToRayOrigin))nearest=hit;
 return HitTestResultBehavior.Continue;},new PointHitTestParameters(point));
 if(polygonRegion&&nearest!=null&&!ReferenceEquals(HitLayer(view,point),Layers.SelectedItem))return null;
 return nearest;
 }
 MeshSurfacePaths guidePaths;
 double guideStrength;
 readonly System.Collections.Generic.Dictionary<(int,int),System.Collections.Generic.List<int>> guideRoutes=new System.Collections.Generic.Dictionary<(int,int),System.Collections.Generic.List<int>>();
 bool CurveAxisScreen(int view,int axis,out Point origin,out Point tip){
 origin=tip=new Point();if(curveMesh==null||curveMoveIndex<0||curveMoveIndex>=curveControls.Count)return false;
 var p=CurvePosition(curveControls[curveMoveIndex]);double size=Math.Max(1,Math.Max(curveMesh.Bounds.SizeX,Math.Max(curveMesh.Bounds.SizeY,curveMesh.Bounds.SizeZ))*.08);
 var d=axis==0?new Vector3D(size,0,0):axis==1?new Vector3D(0,size,0):new Vector3D(0,0,size);
 var inv=scanVisuals[0].Transform.Value;if(inv.HasInverse){inv.Invert();d=inv.Transform(d);}var a=ProjectClean(view,p);var b=ProjectClean(view,p+d);if(!a.HasValue||!b.HasValue)return false;origin=a.Value;var v=b.Value-origin;if(v.Length<2)return false;v.Normalize();tip=origin+v*48;return true;
 }
 void DrawCurveAxes(int view,Canvas overlay){
 for(int axis=0;axis<3;axis++){if(!CurveAxisScreen(view,axis,out var a,out var b))continue;var ink=new[]{Brushes.Red,Brushes.Green,Brushes.Blue}[axis];var d=b-a;d.Normalize();var n=new Vector(-d.Y,d.X);
 overlay.Children.Add(new System.Windows.Shapes.Line{X1=a.X,Y1=a.Y,X2=b.X,Y2=b.Y,Stroke=ink,StrokeThickness=2});
 overlay.Children.Add(new System.Windows.Shapes.Polygon{Fill=ink,Points=new PointCollection{b,b-d*10+n*4,b-d*10-n*4}});
 var label=new TextBlock{Text=new[]{"X","Y","Z"}[axis],Foreground=ink,FontWeight=FontWeights.Bold};Canvas.SetLeft(label,b.X+3);Canvas.SetTop(label,b.Y-8);overlay.Children.Add(label);}
 }
 bool PickDisplayedControl(int view,Point pointer){
 double best=14;int index=-1;for(int k=0;k<curveControls.Count;k++){var q=ProjectClean(view,CurvePosition(curveControls[k]));if(q.HasValue&&(q.Value-pointer).Length<best){best=(q.Value-pointer).Length;index=k;}}
 if(index<0)return false;curveMoveIndex=index;for(int i=0;i<4;i++){if(cleanOverlays[i]==null)continue;cleanOverlays[i].Children.Clear();DrawCurveAxes(i,cleanOverlays[i]);}return true;
 }
 bool PickCurveAxis(int view,Point pointer){
 for(int axis=0;axis<3;axis++){if(!CurveAxisScreen(view,axis,out var a,out var b)||(pointer-b).Length>12)continue;
 var popup=new Window{Title=new[]{"X","Y","Z"}[axis]+" displacement (mm)",Width=220,Height=135,WindowStartupLocation=WindowStartupLocation.CenterOwner,Owner=this,ResizeMode=ResizeMode.NoResize};
 var panel=new StackPanel{Margin=new Thickness(12)};var input=new TextBox{Text="0"};var ok=new Button{Content="Apply",IsDefault=true};panel.Children.Add(input);panel.Children.Add(ok);popup.Content=panel;int selected=axis;
 ok.Click+=(o,e)=>{if(double.TryParse(input.Text,out double mm)&&!double.IsNaN(mm)&&!double.IsInfinity(mm)){MoveCurveAxis(selected,mm);popup.Close();}};popup.ShowDialog();for(int i=0;i<4;i++){if(cleanOverlays[i]==null)continue;cleanOverlays[i].Children.Clear();DrawCurveAxes(i,cleanOverlays[i]);}return true;}
 return false;
 }
 void DrawCurveGuide(int view,Point pointer,RayMeshGeometry3DHitTestResult hit,Canvas overlay){
 var circle=new System.Windows.Shapes.Ellipse{Width=10,Height=10,Stroke=Brushes.Black,StrokeThickness=1.5,Fill=Brushes.Transparent};Canvas.SetLeft(circle,pointer.X-5);Canvas.SetTop(circle,pointer.Y-5);
 if(polygonRegion){
 // A lightweight straight guide between clicks; the committed path is routed on the actual stitched surface.
 if(!curveClosed&&curveControls.Count>0&&curveMesh!=null){var from=ProjectClean(view,CurvePosition(curveControls[curveControls.Count-1]));if(from.HasValue)overlay.Children.Add(new System.Windows.Shapes.Line{X1=from.Value.X,Y1=from.Value.Y,X2=pointer.X,Y2=pointer.Y,Stroke=Brushes.LimeGreen,StrokeThickness=1.5});}
 overlay.Children.Add(circle);return;
 }
 if(curveMesh!=null&&ReferenceEquals(curveSourceMesh,activeMesh)&&((!curveClosed&&curveEditMode==0)||(curveEditMode==3&&curveMoveIndex>=0))&&curveControls.Count>0){
 try{var a=activeMesh.Positions[hit.VertexIndex1];var b=activeMesh.Positions[hit.VertexIndex2];var c=activeMesh.Positions[hit.VertexIndex3];var exact=a+hit.VertexWeight2*(b-a)+hit.VertexWeight3*(c-a);
 int target=hit.VertexWeight1>=hit.VertexWeight2&&hit.VertexWeight1>=hit.VertexWeight3?hit.VertexIndex1:hit.VertexWeight2>=hit.VertexWeight3?hit.VertexIndex2:hit.VertexIndex3;
 if(!ReferenceEquals(guidePaths,curvePaths)||guideStrength!=curveSmoothStrength){guideRoutes.Clear();guidePaths=curvePaths;guideStrength=curveSmoothStrength;}
 void PreviewSegment(int from,int to){
 var key=(from,to);if(!guideRoutes.TryGetValue(key,out var route)){if(guideRoutes.Count>=8)guideRoutes.Clear();route=from==to?new System.Collections.Generic.List<int>{from}:new System.Collections.Generic.List<int>(curvePaths.SmoothPath(from,to,curveSmoothStrength));guideRoutes[key]=route;}
 var points=new PointCollection();foreach(int id in route){var q=ProjectClean(view,curveMesh.Positions[id]);if(q.HasValue)points.Add(q.Value);}var end=ProjectClean(view,exact);if(end.HasValue)points.Add(end.Value);
 if(points.Count>1)overlay.Children.Add(new System.Windows.Shapes.Polyline{Points=points,Stroke=Brushes.LimeGreen,StrokeThickness=1.2,StrokeLineJoin=PenLineJoin.Round});}
 if(curveEditMode==3){int n=curveControls.Count,k=curveMoveIndex;if(k>0||curveClosed)PreviewSegment(curveControls[(k+n-1)%n],target);if(k+1<n||curveClosed)PreviewSegment(curveControls[(k+1)%n],target);}else PreviewSegment(curveControls[curveControls.Count-1],target);
 }catch(InvalidOperationException){}catch(ArgumentException){}
 }
 overlay.Children.Add(circle);
 }
 void PickCurveVertex(int view,Point point){
 var nearest=CurveHit(view,point);
 if(nearest==null)return;
 if(curvePreview!=null){curvePreview=null;RefreshCurveVisual();}
 if(!ReferenceEquals(curveSourceMesh,activeMesh)){try{ResetSurfaceCurve();var reference=VersionOf(activeMesh).Nurbs is NurbsModel model?new NurbsConnectivity(model,activeMesh).ConnectedMesh():activeMesh;curveMesh=RefineCurveReference(reference);curvePaths=new MeshSurfacePaths(curveMesh);curveSourceMesh=activeMesh;if(polygonRegion)curveSmoothStrength=0;}catch(Exception ex){ResetSurfaceCurve();Status.Text="Cannot prepare boundary: "+ex.Message;return;}}
 if(curveClosed&&curveEditMode==0)return;
 int v=nearest.VertexWeight1>=nearest.VertexWeight2&&nearest.VertexWeight1>=nearest.VertexWeight3?nearest.VertexIndex1:nearest.VertexWeight2>=nearest.VertexWeight3?nearest.VertexIndex2:nearest.VertexIndex3;
 try{
 // Exact barycentric location in the original hit triangle, in mesh coordinates.
 var p0=activeMesh.Positions[nearest.VertexIndex1];var p1=activeMesh.Positions[nearest.VertexIndex2];var p2=activeMesh.Positions[nearest.VertexIndex3];
 var exact=p0+nearest.VertexWeight2*(p1-p0)+nearest.VertexWeight3*(p2-p0);
 double pickRadius=Math.Max(.08,Math.Max(curveMesh.Bounds.SizeX,Math.Max(curveMesh.Bounds.SizeY,curveMesh.Bounds.SizeZ))*.0015)*5;
 int picked=-1;double best=pickRadius*pickRadius;foreach(int id in curveControls){double d=(curveMesh.Positions[id]-exact).LengthSquared;if(d<best){best=d;picked=id;}}
 if(curveEditMode==2||curveEditMode==3&&curveMoveIndex<0){if(picked<0)throw new InvalidOperationException("Click near a control marker.");EditCurveVertex(picked);return;}
 if(curveEditMode==0&&curveControls.Count>=3&&picked==curveControls[0]){CloseSurfaceCurve();Status.Text="Closed surface curve";return;}
 if(curveEditMode==1){
 int edge=-1;Point3D location=exact;best=pickRadius*pickRadius;
 for(int k=1;k<curveVertices.Count;k++){var a=curveMesh.Positions[curveVertices[k-1]];var d=curveMesh.Positions[curveVertices[k]]-a;if(d.LengthSquared<1e-20)continue;double f=Math.Max(0,Math.Min(1,Vector3D.DotProduct(exact-a,d)/d.LengthSquared));var p=a+f*d;double dist=(p-exact).LengthSquared;if(dist<best){best=dist;edge=k;location=p;}}
 if(edge<0)throw new InvalidOperationException("Click near the curve.");
 var oldMesh=curveMesh;var oldPaths=curvePaths;var refinedMesh=curveMesh.Clone();int idNew=InsertCurveFacePoint(refinedMesh,location);
 if(curveControls.Contains(idNew))return;
 var next=new System.Collections.Generic.List<int>(curveControls);int insert=next.Count;for(int k=1;k<next.Count;k++)if(curveVertices.IndexOf(next[k])>=edge){insert=k;break;}next.Insert(insert,idNew);
 curveMesh=refinedMesh;curvePaths=new MeshSurfacePaths(refinedMesh);try{RebuildCurve(next,curveClosed);curveUndoHistory.Peek().Mesh=oldMesh;}catch{curveMesh=oldMesh;curvePaths=oldPaths;throw;}return;
 }
 // For drawing and the destination of a move, refine a private mesh copy.
 // Existing control selection and insertion retain their edge-path semantics.
 if((curveEditMode==0||curveEditMode==3&&curveMoveIndex>=0)){
 var previousMesh=curveMesh;var previousPaths=curvePaths;
 var refined=curveMesh.Clone();
 int index=InsertCurveFacePoint(refined,exact);
 if(index>=0){curveMesh=refined;curvePaths=new MeshSurfacePaths(refined);v=index;}
 try{if(curveEditMode==3)EditCurveVertex(v);else AppendSurfaceVertex(v);curveUndoHistory.Peek().Mesh=previousMesh;}
 catch{curveMesh=previousMesh;curvePaths=previousPaths;throw;}
 Status.Text="Surface curve: "+curveControls.Count+" control points";return;
 }
 if(curveEditMode!=0){EditCurveVertex(v);return;}if(curveControls.Count>=3&&v==curveVertices[0]){CloseSurfaceCurve();Status.Text="Closed surface curve";return;}AppendSurfaceVertex(v);Status.Text="Surface curve: "+curveVertices.Count+" vertices";}catch(Exception ex){Status.Text=ex.Message;}
 }
 DockPanel HitLayer(int view,Point point){
 if(activeMesh==null||scanVisuals[view]==null)return null;
 DockPanel target=null;double distance=double.PositiveInfinity;
 VisualTreeHelper.HitTest(ports[view],null,result=>{
 if(result is RayMeshGeometry3DHitTestResult hit&&hit.DistanceToRayOrigin<=distance+1e-7){
 DockPanel row=null;if(ReferenceEquals(hit.VisualHit,scanVisuals[view]))row=Layers.SelectedItem as DockPanel;
 else foreach(var pair in otherLayerVisuals)if(ReferenceEquals(hit.VisualHit,pair.Value[view])){row=pair.Key;break;}
 if(row!=null&&(hit.DistanceToRayOrigin<distance-1e-7||ReferenceEquals(row,Layers.SelectedItem))){target=row;distance=hit.DistanceToRayOrigin;}}
 return HitTestResultBehavior.Continue;
 },new PointHitTestParameters(point));
 return target;}
 double brushRadius=5,brushStrength=60,brushMaximum=2;bool smoothBrushArmed;
 void SurfaceDetail(){
  displayMode="High Detail";ModePicker.SelectedItem=displayMode;ClearClean();RefreshDisplay();
 }
 static string MeasureEdit(MeshGeometry3D before,MeshGeometry3D after){
  double max=0;int count=0;
  for(int i=0;i<before.Positions.Count;i++){
   double d=(before.Positions[i]-after.Positions[i]).Length;
   if(!double.IsFinite(d))throw new InvalidOperationException("Invalid vertex");
   if(d>1e-7){count++;max=Math.Max(max,d);}
  }
  return count==0?"":$"{count:N0} vertices moved | max {max:G4} mm";
 }
 Model3D ShowControls(Model3D surface){
  if(activeMesh==null||!versions.TryGetValue(activeMesh,out var version))return surface;
  int count=version.Nurbs?.Tiles.Count*16??version.Cage?.Points.Length??0;
  if(count==0)return surface;
  var group=new Model3DGroup();group.Children.Add(surface);
  if(version.Nurbs!=null&&displayMode!="Mesh"&&displayMode!="Point Cloud")group.Children.Add(UvGrid(activeMesh,version.Nurbs));
  if(!controlArmed){group.Freeze();return group;}
  var dots=new MeshGeometry3D();var b=activeMesh.Bounds;
  double r=Math.Max(b.SizeX,Math.Max(b.SizeY,b.SizeZ))*.0018;
  var x=new Vector3D(r,0,0);var y=new Vector3D(0,r,0);var z=new Vector3D(0,0,r);
  int[] tri={0,2,4,2,1,4,1,3,4,3,0,4,2,0,5,1,2,5,3,1,5,0,3,5};
  int stride=Math.Max(1,(count+11999)/12000);
  for(int i=0;i<count;i+=stride){
   var p=version.Control(i);int n=dots.Positions.Count;
   dots.Positions.Add(p+x);dots.Positions.Add(p-x);dots.Positions.Add(p+y);
   dots.Positions.Add(p-y);dots.Positions.Add(p+z);dots.Positions.Add(p-z);
   foreach(int j in tri)dots.TriangleIndices.Add(n+j);
  }
  var gold=new EmissiveMaterial(Brushes.Gold);
  group.Children.Add(new GeometryModel3D(dots,gold){BackMaterial=gold});group.Freeze();return group;
 }
 void ConfigureSmoothBrush(){
 if(Layers.SelectedItem is not DockPanel row||!editableSurfaceLayers.Contains(row)){Status.Text="Select an editable surface first";return;}
 var w=new Window{Title="Smooth Brush",Owner=this,SizeToContent=SizeToContent.WidthAndHeight,WindowStartupLocation=WindowStartupLocation.CenterOwner};
 var panel=new StackPanel{Margin=new Thickness(12)};w.Content=panel;
 panel.Children.Add(new TextBlock{Text="Radius (mm)"});var radius=new TextBox{Width=120,Text=brushRadius>0?brushRadius.ToString():""};panel.Children.Add(radius);
 panel.Children.Add(new TextBlock{Text="Strength (%)"});var strength=new Slider{Minimum=1,Maximum=100,Value=brushStrength,Width=180,AutoToolTipPlacement=System.Windows.Controls.Primitives.AutoToolTipPlacement.TopLeft};panel.Children.Add(strength);
 panel.Children.Add(new TextBlock{Text="Maximum correction per stroke (mm)"});var correction=new TextBox{Width=120,Text=brushMaximum.ToString()};panel.Children.Add(correction);
 var ok=new Button{Content="Start brush",IsDefault=true};panel.Children.Add(ok);
 ok.Click+=(s,e)=>{if(!double.TryParse(radius.Text,out double v)||!double.IsFinite(v)||v<=0){Status.Text="Enter a positive radius";return;}if(!double.TryParse(correction.Text,out double limit)||!double.IsFinite(limit)||limit<=0){correction.Focus();return;}brushRadius=v;brushStrength=strength.Value;brushMaximum=limit;w.DialogResult=true;};
 if(w.ShowDialog()==true){smoothBrushArmed=true;SurfaceDetail();Status.Text="Drag on the surface. Esc exits.";}
 }
 // A mesh version owns its control cage and accumulated object translation.
 // Restoring an old mesh through history also restores its editing state.
 sealed record SurfaceVersion(MeshGeometry3D Reference,Vector3D Offset,QuadSubdivision? Cage,NurbsModel? Nurbs=null){
  internal Point3D Control(int id)=>Nurbs?.Control(id)??Cage!.Points[id];
 }
 readonly System.Runtime.CompilerServices.ConditionalWeakTable<MeshGeometry3D,SurfaceVersion> versions=new();
 SurfaceVersion VersionOf(MeshGeometry3D mesh)=>versions.GetValue(mesh,m=>new SurfaceVersion(m,new Vector3D(),null));
 sealed class SurfaceDrag {
  internal int View,Control=-1;
  internal Point Start,Last;
  internal DockPanel Row;
  internal MeshGeometry3D Mesh;
  internal Vector3D Dx,Dy;
  internal Vector3D? Numeric;
  internal readonly System.Collections.Generic.HashSet<int> Seeds=new();
 }
 SurfaceDrag? surfaceDrag;
 bool controlArmed;
 void CancelSurfaceTool(){
  bool hideControls=controlArmed;controlArmed=smoothBrushArmed=reliefBrushArmed=false;
  if(regionExtractArmed||polygonRegion){regionExtractArmed=false;polygonRegion=false;curvePicking=false;ResetSurfaceCurve();}
  if(hideControls)RefreshDisplay();
  if(surfaceDrag is SurfaceDrag drag){
   surfaceDrag=null;
   cleanOverlays[drag.View].Children.Clear();
   System.Windows.Input.Mouse.Capture(null);
  }
 }
 async void AuditSurface(){
  var mesh=activeMesh;
  if(mesh==null||VersionOf(mesh).Nurbs is not NurbsModel model){Status.Text="Select a NURBS layer";return;}
  creatingEditableSurface=true;
  try{
   Status.Text="Checking shared edges...";
   var audit=await System.Threading.Tasks.Task.Run(()=>SeamAudit.Run(model));
   if(!ReferenceEquals(mesh,activeMesh))return;
   Status.Text=audit.ToString();
   MessageBox.Show(this,audit+"\n"+NurbsModel.DimensionChange(VersionOf(mesh).Reference.Bounds,mesh.Bounds)+
    "\n9 samples per seam including endpoints. Limits: 0.00001 mm, 0.01°, 0.0001/mm. Singular samples fail.\nXYZ compares display bounds. Use Surface Comparison for local deviations.","NURBS inspection");
  }catch(Exception ex){Status.Text=ex.Message;}finally{creatingEditableSurface=false;}
 }
 void ArmControl(){
  if(activeMesh==null||(VersionOf(activeMesh).Cage==null&&VersionOf(activeMesh).Nurbs==null)){Status.Text="Rebuild the selected surface first";return;}
  controlArmed=true;
  SurfaceDetail();
  Status.Text=VersionOf(activeMesh).Nurbs!=null?"Drag a control or Shift+click for XYZ offsets (mm). Esc exits.":"Drag a patch to move its control point in this view. Esc exits.";
 }
 bool NumericControl(SurfaceDrag drag){
  var w=new Window{Owner=this,Title=$"Control {drag.Control} • model coordinates",SizeToContent=SizeToContent.WidthAndHeight,WindowStartupLocation=WindowStartupLocation.CenterOwner};
  var panel=new StackPanel{Margin=new Thickness(14)};
  w.Content=panel;
  var step=new ComboBox{ItemsSource=new[]{"0.1 mm","1 mm","10 mm"},SelectedIndex=1};
  panel.Children.Add(new TextBlock{Text="Offset step"});
  panel.Children.Add(step);
  var fields=new TextBox[3];
  var point=VersionOf(drag.Mesh).Control(drag.Control);
  var xyz=new[]{point.X,point.Y,point.Z};
  for(int i=0;i<3;i++){
   var line=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,5,0,0)};
   panel.Children.Add(line);
   line.Children.Add(new TextBlock{Text=$"{"XYZ"[i]} {xyz[i]:F3} mm",Width=110});
   var field=fields[i]=new TextBox{Text="0",Width=90};
   line.Children.Add(field);
   foreach(int sign in new[]{-1,1}){
    var b=new Button{Content=sign<0?"−":"+",Width=32};
    b.Click+=(s,e)=>{
     if(double.TryParse(field.Text,out double value))
      field.Text=(value+sign*(step.SelectedIndex==0 ? 0.1 : step.SelectedIndex==1?1:10)).ToString("G14");
    };
    line.Children.Add(b);
   }
  }
  var apply=new Button{Content="Apply offsets (mm)",IsDefault=true,Margin=new Thickness(0,10,0,0)};
  panel.Children.Add(apply);
  apply.Click+=(s,e)=>{
   var d=new double[3];
   for(int i=0;i<3;i++)if(!double.TryParse(fields[i].Text,out d[i])||!double.IsFinite(d[i])){
    fields[i].Focus();fields[i].SelectAll();return;
   }
   drag.Numeric=new Vector3D(d[0],d[1],d[2]);
   w.DialogResult=true;
  };
  return w.ShowDialog()==true&&drag.Numeric.GetValueOrDefault().Length>0;
 }
 bool BeginSurfaceDrag(int view,Point point){
  if(creatingEditableSurface||surfaceDrag!=null||Layers.SelectedItem is not DockPanel row||
     !editableSurfaceLayers.Contains(row)||row.Tag is not ValueTuple<MeshGeometry3D,Color?[]> state||
     !ReferenceEquals(activeMesh,state.Item1))return false;
  var hit=CurveHit(view,point);
  if(hit==null){Status.Text="Pick the selected surface in High Detail mode";return false;}
  var drag=new SurfaceDrag{View=view,Row=row,Mesh=state.Item1,Start=point,Last=point};
  if(controlArmed){
   var version=VersionOf(drag.Mesh);
   if(ports[view].Camera is not ProjectionCamera cam)return false;
   int id=Math.Min(hit.VertexIndex1,Math.Min(hit.VertexIndex2,hit.VertexIndex3));
   if(version.Nurbs is NurbsModel model){
    int start=id/16*16;
    double best=double.PositiveInfinity;
    for(int j=start;j<start+16;j++){
     var screen=ProjectClean(view,model.Control(j));
     if(screen.HasValue&&(screen.Value-point).LengthSquared<best){best=(screen.Value-point).LengthSquared;id=j;}
    }
    if(!double.IsFinite(best))return false;
   }else if(version.Cage==null||(uint)id>=(uint)version.Cage.Points.Length)return false;
   var inv=scanVisuals[view].Transform.Value;
   if(!inv.HasInverse)return false;
   if(version.Nurbs!=null&&System.Windows.Input.Keyboard.Modifiers.HasFlag(System.Windows.Input.ModifierKeys.Shift)){
    drag.Control=id;
    if(NumericControl(drag))FinishSurfaceDrag(drag);
    return false;
   }
   var world=inv.Transform(version.Control(id));inv.Invert();
   var forward=cam.LookDirection;forward.Normalize();
   var right=Vector3D.CrossProduct(forward,cam.UpDirection);right.Normalize();
   var up=Vector3D.CrossProduct(right,forward);
   double depth=Vector3D.DotProduct(world-cam.Position,forward);
   double width=cam is OrthographicCamera ortho?ortho.Width:2*depth*Math.Tan(((PerspectiveCamera)cam).FieldOfView*Math.PI/360);
   double scale=width/ports[view].ActualWidth;
   if(!(scale>0)||!double.IsFinite(scale))return false;
   drag.Control=id;drag.Dx=inv.Transform(right*scale);drag.Dy=inv.Transform(-up*scale);
  }
  surfaceDrag=drag;
  cleanOverlays[view].Children.Clear();
  UpdateSurfaceDrag(drag,point);
  return true;
 }
 static Vector3D ControlOffset(SurfaceDrag drag,Point p)=>drag.Numeric??drag.Dx*(p.X-drag.Start.X)+drag.Dy*(p.Y-drag.Start.Y);
 void UpdateSurfaceDrag(SurfaceDrag drag,Point point){
  int view=drag.View;var overlay=cleanOverlays[view];
  if(drag.Control>=0){
   overlay.Children.Clear();
   var original=VersionOf(drag.Mesh).Control(drag.Control);
   var from=ProjectClean(view,original)??drag.Start;
   var delta=ControlOffset(drag,point);
   var to=from+(point-drag.Start);
   overlay.Children.Add(new System.Windows.Shapes.Line{X1=from.X,Y1=from.Y,X2=to.X,Y2=to.Y,Stroke=Brushes.Gold,StrokeThickness=2});
   var marker=new System.Windows.Shapes.Ellipse{Width=12,Height=12,Fill=Brushes.Gold,Stroke=Brushes.Black};
   Canvas.SetLeft(marker,to.X-6);Canvas.SetTop(marker,to.Y-6);overlay.Children.Add(marker);
   Status.Text=$"Control {drag.Control} | displacement {delta.Length:F3} mm";
  }else{
   var span=point-drag.Last;
   int steps=Math.Clamp((int)Math.Ceiling(span.Length/3),1,64);
   for(int k=1;k<=steps;k++){
    var sample=drag.Last+span*((double)k/steps);
    var hit=CurveHit(view,sample);
    if(hit==null)continue;
    int seed=hit.VertexWeight2>hit.VertexWeight1?hit.VertexIndex2:hit.VertexIndex1;
    if(hit.VertexWeight3>Math.Max(hit.VertexWeight1,hit.VertexWeight2))seed=hit.VertexIndex3;
    if(!drag.Seeds.Add(seed))continue;
    var mark=new System.Windows.Shapes.Ellipse{Width=5,Height=5,Fill=Brushes.DeepSkyBlue};
    Canvas.SetLeft(mark,sample.X-2.5);Canvas.SetTop(mark,sample.Y-2.5);overlay.Children.Add(mark);
   }
  }
  drag.Last=point;
 }
 static void CheckEdit(MeshGeometry3D before,MeshGeometry3D after){
  var t=before.TriangleIndices;
  if(t.Count!=after.TriangleIndices.Count||before.Positions.Count!=after.Positions.Count)throw new InvalidOperationException("Topology changed");
  for(int j=0;j<t.Count;j+=3){
   Vector3D Normal(MeshGeometry3D mesh){
    var p=mesh.Positions;var a=p[t[j]];
    return Vector3D.CrossProduct(p[t[j+1]]-a,p[t[j+2]]-a);
   }
   var original=Normal(before);var updated=Normal(after);
   if(original.LengthSquared<1e-20&&updated.LengthSquared<1e-20)continue;
   double dot=Vector3D.DotProduct(original,updated);
   if(!double.IsFinite(dot)||dot<=0)throw new InvalidOperationException("Collapsed or reversed triangle. Try a smaller edit.");
  }
 }
 async void FinishSurfaceDrag(SurfaceDrag drag){
  if(creatingEditableSurface||!ReferenceEquals(activeMesh,drag.Mesh)||drag.Row.Tag is not ValueTuple<MeshGeometry3D,Color?[]> state||!ReferenceEquals(state.Item1,drag.Mesh))return;
  if(drag.Control>=0?(!drag.Numeric.HasValue&&(drag.Last-drag.Start).Length<1):drag.Seeds.Count==0)return;
  creatingEditableSurface=true;
  try{
   var old=VersionOf(drag.Mesh);
   var source=drag.Mesh.IsFrozen?drag.Mesh:drag.Mesh.Clone();
   if(!source.IsFrozen)source.Freeze();
   double radius=brushRadius,strength=brushStrength,maximum=brushMaximum;bool relief=reliefBrushArmed;double reliefAmount=reliefMillimeters;
   Status.Text="Updating editable surface...";
   var result=await System.Threading.Tasks.Task.Run(()=>{
    QuadSubdivision? cage=null;
    MeshGeometry3D mesh;
    NurbsModel? edited=null;
    if(drag.Control>=0&&old.Nurbs is NurbsModel model){
     edited=model.Move(drag.Control,ControlOffset(drag,drag.Last));
     mesh=edited.Display();
    }else if(drag.Control>=0){
     var c=old.Cage!;
     cage=c.WithControl(drag.Control,c.Points[drag.Control]+ControlOffset(drag,drag.Last));
     mesh=cage.Tessellate(1);
    }else{
     if(old.Nurbs is NurbsModel brushModel){
      var smooth=SurfaceFairing.Nurbs(brushModel,source,strength,maximum,false,drag.Seeds,radius);edited=smooth.model;mesh=smooth.mesh;
     }else mesh=SurfaceFairing.Mesh(source,strength,maximum,false,drag.Seeds,radius);
    }
    CheckEdit(source,mesh);
    return (mesh,cage,edited,change:MeasureEdit(source,mesh));
   });
   if(!ReferenceEquals(Layers.SelectedItem,drag.Row)||!ReferenceEquals(activeMesh,drag.Mesh)||
      drag.Row.Tag is not ValueTuple<MeshGeometry3D,Color?[]> now||!ReferenceEquals(now.Item1,drag.Mesh)){
    Status.Text="Edit canceled because the surface changed";return;
   }
   if(result.change.Length==0){Status.Text="No vertices moved. Check the brush area and locked boundaries.";return;}
   versions.Add(result.mesh,old with {Cage=result.cage,Nurbs=result.edited});
   void Set(MeshGeometry3D mesh){
    drag.Row.Tag=(mesh,state.Item2);
    if(ReferenceEquals(Layers.SelectedItem,drag.Row)){activeMesh=mesh;ClearClean();ResetSurfaceCurve();}
    RefreshDisplay();
   }
   Set(result.mesh);editHistory.Record(()=>Set(drag.Mesh),()=>Set(result.mesh));
   Status.Text=result.change+(result.edited==null?"":" | NURBS edited")+" | Esc exits";
  }catch(Exception ex){Status.Text="Edit canceled: "+ex.Message;}
  finally{creatingEditableSurface=false;}
 }
 void AlignEditable(){
  if(Layers.SelectedItem is not DockPanel row||!editableSurfaceLayers.Contains(row)||
     row.Tag is not ValueTuple<MeshGeometry3D,Color?[]> state)return;
  var offset=VersionOf(state.Item1).Offset;
  if(offset.LengthSquared<1e-16){Status.Text="No recorded translation on this surface";return;}
  TranslateLayer(row,state,-offset);
 }
 bool comparingSurface;
 async void CompareEditable(){
  if(comparingSurface){comparingSurface=false;RefreshDisplay();Status.Text="Comparison closed";return;}
  if(Layers.SelectedItem is not DockPanel row||!editableSurfaceLayers.Contains(row)||
     row.Tag is not ValueTuple<MeshGeometry3D,Color?[]> state){Status.Text="Select an editable surface";return;}
  creatingEditableSurface=true;
  try{
   var version=VersionOf(state.Item1);
   MeshGeometry3D Snapshot(MeshGeometry3D m){
    if(m.IsFrozen)return m;
    var copy=m.Clone();copy.Freeze();return copy;
   }
   var mesh=Snapshot(state.Item1);var reference=Snapshot(version.Reference);
   Status.Text="Comparing to the reference scan...";
   var result=await System.Threading.Tasks.Task.Run(()=>{
    var index=new SurfaceTriangleIndex(reference);
    var values=new double[mesh.Positions.Count];double max=0,sum=0;
    if(values.Length==0)throw new InvalidOperationException("Empty surface");
    for(int j=0;j<values.Length;j++){
     var p=mesh.Positions[j]-version.Offset;
     double d=(index.Closest(p)-p).Length;
     values[j]=d;sum+=d*d;max=Math.Max(max,d);
    }
    var map=mesh.Clone();
    var uv=new PointCollection(values.Length);
    foreach(double d in values)uv.Add(new Point(max>0?d/max:0,.5));
    map.TextureCoordinates=uv;map.Freeze();
    return (map,max,rms:Math.Sqrt(sum/values.Length));
   });
   if(!ReferenceEquals(Layers.SelectedItem,row)||!ReferenceEquals(activeMesh,state.Item1)){
    Status.Text="Comparison canceled: surface changed";return;
   }
   if(row.Children[0] is System.Windows.Controls.Primitives.ToggleButton eye&&eye.IsChecked!=true)return;
   var ramp=new LinearGradientBrush(Colors.RoyalBlue,Colors.Red,new Point(0,.5),new Point(1,.5));
   ramp.GradientStops.Add(new GradientStop(Colors.Yellow,.5));
   var material=new DiffuseMaterial(ramp);
   var model=new GeometryModel3D(result.map,material){BackMaterial=material};model.Freeze();
   foreach(var visual in scanVisuals)if(visual!=null)visual.Content=model;
   comparingSurface=true;
   Status.Text=$"Vertex distances, translation removed | RMS {result.rms:F3} mm | blue 0 to red {result.max:F3} mm | Esc closes";
  }catch(Exception ex){Status.Text="Comparison failed: "+ex.Message;}
  finally{creatingEditableSurface=false;}
 }
 void TranslateLayer(DockPanel row,ValueTuple<MeshGeometry3D,Color?[]> state,Vector3D delta){
  var next=state.Item1.Clone();
  for(int j=0;j<next.Positions.Count;j++)next.Positions[j]+=delta;
  next.Freeze();
  if(editableSurfaceLayers.Contains(row)){
   var version=VersionOf(state.Item1);
   QuadSubdivision? cage=null;
   if(version.Cage is QuadSubdivision old){
    var points=(Point3D[])old.Points.Clone();
    for(int j=0;j<points.Length;j++)points[j]+=delta;
    cage=new QuadSubdivision(points,old.Faces);
   }
   versions.Add(next,version with {Offset=version.Offset+delta,Cage=cage,Nurbs=version.Nurbs?.Map(p=>p+delta)});
  }
  void Set(MeshGeometry3D mesh){
   row.Tag=(mesh,state.Item2);
   if(ReferenceEquals(Layers.SelectedItem,row)){activeMesh=mesh;ClearClean();ResetSurfaceCurve();}
   RefreshDisplay();Status.Text="Object translation updated";
  }
  Set(next);editHistory.Record(()=>Set(state.Item1),()=>Set(next));
 }
 void PickSurface(int view,Point point){

 if(curvePicking){PickCurveVertex(view,point);return;}
 var target=HitLayer(view,point);if(target==null)return;
 Layers.SelectedItem=target;Status.Text=editableSurfaceLayers.Contains(target)?"Editable surface selected":"Scan selected";
 }

 async void RebuildEditableSurface(){
 if(creatingEditableSurface||selectingClean||deletingClean)return;
 if(Layers.SelectedItem is not DockPanel row||!editableSurfaceLayers.Contains(row)||row.Tag is not ValueTuple<MeshGeometry3D,Color?[]> state){Status.Text="Select an editable surface first";return;}
 var dialog=new Window{Title="Rebuild Surface",Owner=this,SizeToContent=SizeToContent.WidthAndHeight,WindowStartupLocation=WindowStartupLocation.CenterOwner};
 var panel=new StackPanel{Margin=new Thickness(14)};dialog.Content=panel;
 panel.Children.Add(new TextBlock{Text="Control density (relative to current surface)"});
 var detail=new ComboBox{ItemsSource=new[]{"Coarse (25%)","Balanced (50%)","Fine (100%)"},SelectedIndex=1,MinWidth=220};panel.Children.Add(detail);
 panel.Children.Add(new TextBlock{Text="Preserve shape and dimensions; automatically increase density if needed.",TextWrapping=TextWrapping.Wrap,MaxWidth=260,Margin=new Thickness(0,6,0,6)});
 var edit=new CheckBox{Content="Show and edit control points after rebuild",IsChecked=true,Margin=new Thickness(0,8,0,8)};panel.Children.Add(edit);
 var apply=new Button{Content="Rebuild",IsDefault=true};panel.Children.Add(apply);
 apply.Click+=(s,e)=>dialog.DialogResult=true;if(dialog.ShowDialog()!=true)return;
 double density=detail.SelectedIndex==0?.25:detail.SelectedIndex==1?.5:1;
 bool showControls=edit.IsChecked==true;
 var old=VersionOf(state.Item1);
 var source=state.Item1.IsFrozen?state.Item1:state.Item1.Clone();if(!source.IsFrozen)source.Freeze();
 creatingEditableSurface=true;
 try{
 Status.Text="Rebuilding NURBS surface...";
 IProgress<string> progress=new Progress<string>(message=>{if(creatingEditableSurface)Status.Text=message;});
 var result=await System.Threading.Tasks.Task.Run(()=>SurfaceRebuilder.Rebuild(source,old.Nurbs,density,progress.Report));
 if(!Layers.Items.Contains(row)||!ReferenceEquals(Layers.SelectedItem,row)||row.Tag is not ValueTuple<MeshGeometry3D,Color?[]> current||!ReferenceEquals(current.Item1,state.Item1)){Status.Text="Rebuild canceled: surface changed";return;}
 versions.Add(result.Mesh,old with {Cage=null,Nurbs=result.Model});
 void Set(MeshGeometry3D mesh,Color?[] colors){row.Tag=(mesh,colors);if(ReferenceEquals(Layers.SelectedItem,row)){activeMesh=mesh;ClearClean();ResetSurfaceCurve();Properties.Text=(mesh.TriangleIndices.Count/3).ToString("N0")+" triangles";}RefreshDisplay();}
 var colors=Array.Empty<Color?>();Set(result.Mesh,colors);editHistory.Record(()=>Set(state.Item1,state.Item2),()=>Set(result.Mesh,colors));
 if(showControls)ArmControl();
 Status.Text=$"Rebuilt NURBS | {result.Model.Tiles.Count:N0} patches | sampled max {result.Deviation:F3} mm"+(result.RetainedDensity?" | density retained to preserve shape":"")+(controlArmed?" | Drag a control. Esc exits.":"");
 }catch(Exception ex){Status.Text="Rebuild failed: "+ex.Message;MessageBox.Show(this,Status.Text,"Rebuild Surface");}finally{creatingEditableSurface=false;}
 }
 async void ApplyAutoSurfaceSmooth(){
 if(creatingEditableSurface||selectingClean||deletingClean){Status.Text="Finish the current operation first";return;}
 if(Layers.SelectedItem is not DockPanel row||!editableSurfaceLayers.Contains(row)||row.Tag is not ValueTuple<MeshGeometry3D,Color?[]> state){Status.Text="Select an editable surface first";return;}
 var dialog=new Window{Title="Auto Smooth",Owner=this,SizeToContent=SizeToContent.WidthAndHeight,WindowStartupLocation=WindowStartupLocation.CenterOwner};
 var panel=new StackPanel{Margin=new Thickness(14)};dialog.Content=panel;
 panel.Children.Add(new TextBlock{Text="Strength (%)"});var strength=new Slider{Minimum=1,Maximum=100,Value=60,Width=220,AutoToolTipPlacement=System.Windows.Controls.Primitives.AutoToolTipPlacement.TopLeft};panel.Children.Add(strength);
 panel.Children.Add(new TextBlock{Text="Maximum correction (mm)"});var limit=new TextBox{Text="2",Width=120,HorizontalAlignment=HorizontalAlignment.Left};panel.Children.Add(limit);
 var adaptive=new CheckBox{Content="Only raised wrinkles",IsChecked=false,Margin=new Thickness(0,6,0,6)};panel.Children.Add(adaptive);
 var apply=new Button{Content="Apply",IsDefault=true,Margin=new Thickness(0,8,0,0)};panel.Children.Add(apply);
 double maximum=2;
 apply.Click+=(s,e)=>{if(!double.TryParse(limit.Text,out maximum)||!double.IsFinite(maximum)||maximum<=0){limit.Focus();limit.SelectAll();return;}dialog.DialogResult=true;};
 if(dialog.ShowDialog()!=true)return;
 creatingEditableSurface=true;
 try{
 double amount=strength.Value;bool selective=adaptive.IsChecked==true;
 var old=VersionOf(state.Item1);
 var source=state.Item1.IsFrozen?state.Item1:state.Item1.Clone();if(!source.IsFrozen)source.Freeze();
 Status.Text="Smoothing connected surface...";
 var result=await System.Threading.Tasks.Task.Run(()=>{
  NurbsModel? edited=null;MeshGeometry3D mesh;
  if(old.Nurbs is NurbsModel model){var smooth=SurfaceFairing.Nurbs(model,source,amount,maximum,selective);mesh=smooth.mesh;edited=smooth.model;}
  else mesh=SurfaceFairing.Mesh(source,amount,maximum,selective);
  CheckEdit(source,mesh);return (mesh,edited,change:MeasureEdit(source,mesh));
 });
 if(!ReferenceEquals(Layers.SelectedItem,row)||!ReferenceEquals(activeMesh,state.Item1)||row.Tag is not ValueTuple<MeshGeometry3D,Color?[]> current||!ReferenceEquals(current.Item1,state.Item1)){Status.Text="Smoothing canceled: surface changed";return;}
 if(result.change.Length==0){Status.Text=selective?"No raised wrinkles detected. Try general smoothing.":"No movable vertices changed. Try a higher strength.";return;}
 var next=result.mesh;
 versions.Add(next,old with {Cage=null,Nurbs=result.edited});
 void Set(MeshGeometry3D mesh){row.Tag=(mesh,state.Item2);if(ReferenceEquals(Layers.SelectedItem,row)){activeMesh=mesh;ClearClean();ResetSurfaceCurve();}RefreshDisplay();Status.Text="Surface smoothing updated";}
 Set(next);editHistory.Record(()=>Set(state.Item1),()=>Set(next));
 Status.Text=result.change+(result.edited!=null?" | Editable NURBS retained":"");
 }catch(Exception ex){Status.Text="Auto Smooth failed: "+ex.Message;MessageBox.Show(this,Status.Text,"Auto Smooth");}
 finally{creatingEditableSurface=false;}
 }
 void MoveSelectedLayer(DockPanel row,Vector3D worldDelta){
 if(row==null||row.Tag is not ValueTuple<MeshGeometry3D,Color?[]> state||worldDelta.LengthSquared<1e-16)return;
 var inv=scanVisuals[0].Transform.Value;if(!inv.HasInverse)return;inv.Invert();TranslateLayer(row,state,inv.Transform(worldDelta));}
 void MoveLayerByAxis(){if(Layers.SelectedItem is not DockPanel row||row.Tag is not ValueTuple<MeshGeometry3D,Color?[]>){Status.Text="Select a scan or surface layer first";return;}var w=new Window{Title="Move selected object (mm)",Owner=this,SizeToContent=SizeToContent.WidthAndHeight,WindowStartupLocation=WindowStartupLocation.CenterOwner};var panel=new StackPanel{Margin=new Thickness(12)};w.Content=panel;var inputs=new TextBox[3];for(int j=0;j<3;j++){panel.Children.Add(new TextBlock{Text=new[]{"X","Y","Z"}[j]+" offset (mm)"});inputs[j]=new TextBox{Text="0",Width=140};panel.Children.Add(inputs[j]);}var ok=new Button{Content="Move",Margin=new Thickness(0,8,0,0),IsDefault=true};ok.Click+=(o,e)=>{var v=new double[3];for(int j=0;j<3;j++)if(!double.TryParse(inputs[j].Text,out v[j])||!double.IsFinite(v[j])){Status.Text="Enter valid offsets";return;}w.DialogResult=true;MoveSelectedLayer(row,new Vector3D(v[0],v[1],v[2]));};panel.Children.Add(ok);w.ShowDialog();}
 void SyncLayerSelection(){if(syncingLayers)return;syncingLayers=true;try{foreach(var item in Layers.Items)if(item is DockPanel row&&row.Tag is ValueTuple<MeshGeometry3D,Color?[]> state&&ReferenceEquals(state.Item1,activeMesh)){Layers.SelectedItem=row;break;}}finally{syncingLayers=false;}}
 void SelectLayer(){if(syncingLayers||Layers.SelectedItem is not DockPanel row||row.Tag is not ValueTuple<MeshGeometry3D,Color?[]> state)return;if(!ReferenceEquals(activeMesh,state.Item1)){controlArmed=smoothBrushArmed=reliefBrushArmed=false;if(polygonRegion||regionExtractArmed){curvePicking=polygonRegion=regionExtractArmed=false;ResetSurfaceCurve();}}previewRevision++;ResetCleanGuides();wholeEditableMesh=null;wholeEditableRow=null;selected.Clear();repairSource=null;activeMesh=state.Item1;ScanReader.Colors.Clear();ScanReader.Colors.AddRange(state.Item2);Properties.Text=activeMesh.TriangleIndices.Count==0?activeMesh.Positions.Count.ToString("N0")+" points":(activeMesh.TriangleIndices.Count/3).ToString("N0")+" triangles";RefreshDisplay();Status.Text="Layer selected";}
 void AddLayerRow(string name,bool independent=false,bool editableSurface=false){
 if(!independent)foreach(var item in Layers.Items)if(item is DockPanel previous&&previous.Tag is not SavedCurveLayer&&previous.Children[0] is System.Windows.Controls.Primitives.ToggleButton oldEye)oldEye.IsChecked=false;
 var row=new DockPanel{LastChildFill=true,Margin=new Thickness(2),Tag=(activeMesh,ScanReader.Colors.ToArray())};
 var eye=new System.Windows.Controls.Primitives.ToggleButton{IsChecked=true,Width=25,Height=22,Margin=new Thickness(0,0,5,0),ToolTip="Show or hide selected scan version"};
 var glyph=new System.Windows.Shapes.Path{Width=17,Height=12,Stretch=Stretch.Uniform,Stroke=(Brush)Resources["ChromeText"],StrokeThickness=1.4,Data=Geometry.Parse("M 0,6 Q 8,-4 16,6 Q 8,16 0,6 M 8,3 A 3,3 0 1 1 7.99,3")};eye.Content=glyph;
 eye.Checked+=(s,e)=>{glyph.Opacity=1;RefreshDisplay();};eye.Unchecked+=(s,e)=>{glyph.Opacity=.3;if(ReferenceEquals(Layers.SelectedItem,row)){previewRevision++;ResetCleanGuides();wholeEditableMesh=null;wholeEditableRow=null;selected.Clear();repairSource=null;}RefreshDisplay();};
 DockPanel.SetDock(eye,Dock.Left);row.Children.Add(eye);row.Children.Add(new TextBlock{Text=name,VerticalAlignment=VerticalAlignment.Center,TextTrimming=TextTrimming.CharacterEllipsis});if(editableSurface)editableSurfaceLayers.Add(row);Layers.Items.Add(row);SyncLayerSelection();RefreshDisplay();
 }
 void OpenScan(object s,RoutedEventArgs e){var d=new Microsoft.Win32.OpenFileDialog{Filter="Scan files (*.stl;*.obj;*.ply)|*.stl;*.obj;*.ply|STL|*.stl|OBJ|*.obj|PLY|*.ply"};if(d.ShowDialog()!=true)return;try{var mesh=ScanReader.Load(d.FileName); uint n=(uint)(mesh.TriangleIndices.Count/3); if(mesh.Positions.Count==0)throw new InvalidDataException("Scan contains no points.");mesh.Freeze();ClearClean();editHistory.Clear();ResetSurfaceCurve();activeMesh=mesh;displayMode="High Detail";ModePicker.SelectedIndex=0;var b=mesh.Bounds;var c=new Point3D(b.X+b.SizeX/2,b.Y+b.SizeY/2,b.Z+b.SizeZ/2);double size=Math.Max(1,Math.Max(b.SizeX,Math.Max(b.SizeY,b.SizeZ)));baseAlignment=Matrix3D.Identity;orientation=Quaternion.Identity;scanLoaded=true;var mat=new DiffuseMaterial(scanBrush);var model=new GeometryModel3D(mesh,mat){BackMaterial=mat};model.Freeze();ResetViewDirections();for(int i=0;i<4;i++){var dir=directions[i];dir.Normalize();var up=ViewUp(i);var pos=scanCenter+dir*size*3;ports[i].Camera=i==0?new PerspectiveCamera(pos,scanCenter-pos,up,45):new OrthographicCamera(pos,scanCenter-pos,up,size*1.6*Math.Max(1,ports[i].ActualWidth/Math.Max(1,ports[i].ActualHeight)));ports[i].Children.Clear();ports[i].Children.Add(new ModelVisual3D{Content=new AmbientLight(Color.FromRgb(85,85,85))});foreach(var lightDir in new Vector3D[]{new(1,0,0),new(-1,0,0),new(0,1,0),new(0,-1,0),new(0,0,1),new(0,0,-1)}) ports[i].Children.Add(new ModelVisual3D{Content=new DirectionalLight(Color.FromRgb(105,105,105),lightDir)});scanVisuals[i]=new ModelVisual3D{Content=model};ports[i].Children.Add(scanVisuals[i]);}ClearSavedCurves();Layers.Items.Clear();editableSurfaceLayers.Clear();regionLayers.Clear();polygonRegion=curvePicking=regionExtractArmed=controlArmed=smoothBrushArmed=reliefBrushArmed=false;solidParts.Clear();cleanLayerNumber=0;repairLayerNumber=0;AddLayerRow(Path.GetFileName(d.FileName));Properties.Text=n==0?$"{mesh.Positions.Count:N0} points":$"{n:N0} triangles";upperLimbCandidate=false;anatomicalLateralSign=0;anatomicalWarning="";AutoAlign(mesh);ApplyOrientation();if(upperLimbCandidate)ResetHandCameras();else ResetBodyCameras();RefreshDisplay();UpdateGrids();Status.Text=string.IsNullOrEmpty(anatomicalWarning)?"Scan automatically aligned":anatomicalWarning;}catch(Exception ex){MessageBox.Show(ex.Message);}}
void Theme(object s,RoutedEventArgs e){
var item=(MenuItem)s;string name=(string)item.Header;
var color=(Color)ColorConverter.ConvertFromString(name switch{"Cream"=>"#E8D9BF","White"=>"#F8F4EA","Gray"=>"#999DA5","Black"=>"#17191F","Blue"=>"#0053B3","Deep Blue"=>"#0053B3","Turquoise Blue"=>"#19B9D1","Pistachio Green"=>"#A9C66B","Olive Green"=>"#646B36","Purple"=>"#9562B7",_=>"#E8D9BF"});
var solid=new SolidColorBrush(color);solid.Freeze();
Brush bg=solid;
if(name=="Cream"){var gradient=new LinearGradientBrush(Color.FromRgb(255,248,231),Color.FromRgb(210,190,157),90);gradient.Freeze();bg=gradient;}
Brush fg= (0.2126*color.R+0.7152*color.G+0.0722*color.B)<140?Brushes.White:Brushes.Black;
switch(item.Tag as string){
case "Viewport Background":foreach(DockPanel p in Views.Children)p.Background=bg;UpdateGrids();break;
case "Scan":scanBrush=solid;previewRevision++;if(scanLoaded)RefreshDisplay();break;
case "Surface":surfaceBrush=solid;previewRevision++;if(scanLoaded)RefreshDisplay();break;
default:
Color Mix(Color a,Color b,double t)=>Color.FromRgb((byte)(a.R+(b.R-a.R)*t),(byte)(a.G+(b.G-a.G)*t),(byte)(a.B+(b.B-a.B)*t));
var light=Mix(color,Colors.White,.20);var dark=Mix(color,Colors.Black,.15);
var face=new LinearGradientBrush(light,dark,90);face.Freeze();
var edge=new LinearGradientBrush(Mix(color,Colors.White,.55),Mix(color,Colors.Black,.45),45);edge.Freeze();
Resources["ChromeFace"]=face;Resources["ChromeEdge"]=edge;Resources["ChromeText"]=fg;
Background=face;
foreach(var t in viewLabels){t.Background=face;t.Foreground=fg;}
if(Content is DockPanel root)foreach(UIElement child in root.Children){if(child==Views)continue;if(child is Control control){control.Background=face;control.Foreground=fg;}else if(child is Panel panel){panel.Background=face;System.Windows.Documents.TextElement.SetForeground(panel,fg);}}
break;
}}

// Experimental conservative hand candidate detection; never mirror source geometry.
bool upperLimbCandidate;
int anatomicalLateralSign;
bool TryHandAlignment(MeshGeometry3D mesh, Vector3D up, Vector3D side, Vector3D front, System.Collections.Generic.List<Vector3D> samples, double lo, double hi,bool requireDigits=false){
 double total=hi-lo;
 if(total<55)return false;
 // Evaluate both ends and multiple physical hand lengths. The palm window must not
 // move into the forearm or upper arm merely because more of the limb was scanned.
 double Q(System.Collections.Generic.List<double> v,double f){v.Sort();return v[(int)(f*(v.Count-1))];}
 double best=double.NegativeInfinity;var endScores=new[]{double.NegativeInfinity,double.NegativeInfinity};int bestSign=0;
 Matrix3D bestMatrix=Matrix3D.Identity;int bestLateral=0;bool uncertain=true;
 bool bestDigits=false;
 var lengths=new System.Collections.Generic.HashSet<double>();
 foreach(double l in new[]{70.0,85,100,120,140,160,180,200,225,250,280})if(l<=total*1.02)lengths.Add(l);
 if(total<=300)lengths.Add(total);
 for(int sign=0;sign<2;sign++){
 var z=sign==0?up:-up;double tip=sign==0?hi:-lo;
 var x0=side;var f0=Vector3D.CrossProduct(x0,z);f0.Normalize();
 double endBest=double.NegativeInfinity;
 foreach(double length in lengths){
 double D(Vector3D p)=>tip-Vector3D.DotProduct(p,z);
 var palm=new System.Collections.Generic.List<Vector3D>();Vector3D center=new();
 foreach(var p in samples){double d=D(p);if(d>=length*.28&&d<=length*.62){palm.Add(p);center+=p;}}
 if(palm.Count<35)continue;center/=palm.Count;
 double xx=0,xy=0,yy=0;foreach(var p in palm){var d=p-center;double x=Vector3D.DotProduct(d,x0),y=Vector3D.DotProduct(d,f0);xx+=x*x;xy+=x*y;yy+=y*y;}
 double angle=.5*Math.Atan2(2*xy,xx-yy);
 var xAxis=x0*Math.Cos(angle)+f0*Math.Sin(angle);xAxis.Normalize();
 var face=Vector3D.CrossProduct(xAxis,z);face.Normalize();
 double Width(double from,double to,Vector3D axis){
 var v=new System.Collections.Generic.List<double>();foreach(var p in samples){double d=D(p);if(d>=length*from&&d<=length*to)v.Add(Vector3D.DotProduct(p,axis));}
 return v.Count<15?0:Q(v,.95)-Q(v,.05);}
 double w=Width(.28,.62,xAxis),depth=Width(.28,.62,face);
 if(w<18||depth<3||w/depth<1.35||w/length<.19||w/length>.85)continue;
 double wrist=Width(.75,1.05,xAxis),wristDepth=Width(.75,1.05,face);
 var thumb=new System.Collections.Generic.List<double>();var fingers=new System.Collections.Generic.List<double>();var relief=new System.Collections.Generic.List<double>();
 foreach(var p in samples){double d=D(p),x=Vector3D.DotProduct(p-center,xAxis);if(d>=length*.30&&d<=length*.70)thumb.Add(x);if(d>=length*.03&&d<=length*.23)fingers.Add(x);}
 foreach(var p in palm)if(Math.Abs(Vector3D.DotProduct(p-center,xAxis))<w*.22)relief.Add(Vector3D.DotProduct(p-center,face));
 if(thumb.Count<15||fingers.Count<15||relief.Count<15)continue;
 double low=Q(relief,.10),mid=Q(relief,.50),high=Q(relief,.90);
 // Compare cross-palm concavity on both surfaces in several longitudinal bands.
 // A single median or scan density can otherwise reverse palm and dorsum.
 double shapePolarity=0;int usableBands=0;
 for(int band=0;band<3;band++){
  var leftBand=new System.Collections.Generic.List<double>();
  var middleBand=new System.Collections.Generic.List<double>();
  var rightBand=new System.Collections.Generic.List<double>();
  double start=length*(.30+band*.095),stop=start+length*.095;
  foreach(var p in palm){
   double d=D(p);if(d<start||d>=stop)continue;
   double x=Vector3D.DotProduct(p-center,xAxis)/w,y=Vector3D.DotProduct(p-center,face);
   if(Math.Abs(x)<=.12)middleBand.Add(y);
   else if(x>=-.40&&x<=-.20)leftBand.Add(y);
   else if(x>=.20&&x<=.40)rightBand.Add(y);
  }
  if(leftBand.Count<6||middleBand.Count<6||rightBand.Count<6)continue;
  double positive=(Q(leftBand,.85)+Q(rightBand,.85))*.5-Q(middleBand,.85);
  double negative=Q(middleBand,.15)-(Q(leftBand,.15)+Q(rightBand,.15))*.5;
  shapePolarity+=positive-negative;usableBands++;
 }
 if(usableBands>0)shapePolarity/=usableBands;
 double skew=(high-mid)-(mid-low);
 bool reliablePalm=usableBands>=2&&Math.Abs(shapePolarity)>=Math.Max(.5,depth*.04);
 double polarity=reliablePalm?shapePolarity:skew;
 double radial=(Q(thumb,.95)-Q(fingers,.95))-(Q(fingers,.05)-Q(thumb,.05));
 // Penalize cylindrical arm ends and favor a flattened palm, narrower wrist,
 // and an asymmetric lateral thumb envelope. Missing wrist is allowed for short scans.
 double wristRatio=wrist>0?w/wrist:1.05;
 double tipWidth=Width(.01,.14,xAxis),distalWidth=Width(.12,.30,xAxis),proximalWidth=Width(.90,1.15,xAxis);
 double distalScore=tipWidth>0&&distalWidth>0?Math.Clamp((distalWidth-tipWidth)/w,-.5,.8):0;
 double proximalScore=proximalWidth>0?Math.Clamp((w-proximalWidth)/w,-.5,.5):0;
 double score=Math.Min(3,w/depth)*.6+Math.Min(2,wristRatio)*.65+Math.Min(.5,Math.Abs(radial)/w)*2;
 if(wristDepth>0&&wrist>0)score+=Math.Min(.5,wristDepth/w)*.15;
 if(reliablePalm)score+=.25;
 score+=1.8*distalScore+1.1*proximalScore;
 if(wristRatio<.8)score-=1.2;
 if(tipWidth>w*.95)score-=.8;
 if(Math.Abs(radial)<w*.035)score-=.35;
 // Require repeated gaps between populated finger sections, not just a wide palm.
 int splitBands=0;
 for(int band=0;band<5;band++){
  double start=length*(.045+.05*band);
  var xs=new System.Collections.Generic.List<double>();
  foreach(var sample in samples){
   double distance=D(sample);
   if(distance>=start&&distance<start+length*.045)xs.Add(Vector3D.DotProduct(sample,xAxis));
  }
  if(xs.Count<32)continue;
  xs.Sort();int clusters=0,first=0;
  for(int k=1;k<=xs.Count;k++){
   if(k<xs.Count&&xs[k]-xs[k-1]<Math.Max(1.3,w*.036))continue;
   if(k-first>=5&&xs[k-1]-xs[first]>=w*.055)clusters++;
   first=k;
  }
  if(clusters>=3&&clusters<=5)splitBands++;
 }
 bool digits=splitBands>=2&&w<=145&&w/depth>1.6;
 if(requireDigits&&!digits)continue;
 score+=splitBands*.75;
 double tipDepth=Width(.045,.24,face);
 if(tipDepth>0)score+=1.6*Math.Clamp(1-tipDepth/depth,-.6,.65);
 if(wristDepth>0&&tipDepth>0)score+=Math.Clamp((wristDepth-tipDepth)/depth,-.6,.6);
 if(polarity<0){face=-face;xAxis=-xAxis;radial=-radial;}
 if(score>endBest)endBest=score;
 if(score<=best)continue;
 best=score;bestSign=sign;bestLateral=radial>=0?1:-1;bestDigits=digits;
 bestMatrix=new Matrix3D(xAxis.X,-face.X,z.X,0,xAxis.Y,-face.Y,z.Y,0,xAxis.Z,-face.Z,z.Z,0,0,0,0,1);
 uncertain=Math.Abs(radial)<Math.Max(2,w*.04)||!reliablePalm;
 }
 endScores[sign]=endBest;
 }
 if(best<1.55)return false;
 upperLimbCandidate=true;anatomicalLateralSign=bestLateral;baseAlignment=bestMatrix;
 anatomicalWarning=uncertain||!bestDigits||best-endScores[1-bestSign]<.20?
 "Hand/arm alignment uncertain: verify fingers, palm and thumb; use Alignment corrections.":
 "Experimental hand/arm alignment: verify distal direction, palm and thumb.";
 return true;
}
// Independent foot profile: broad forefoot, narrow heel, flattened plantar axis.
// Long lower-leg scans: use the distal foot and shaft, not the global scan axis.
bool TryLongLegAlignment(Vector3D axis, Vector3D side, System.Collections.Generic.List<Vector3D> samples,double lo,double hi){
 double length=hi-lo;if(length<=380)return false;
 double Q(System.Collections.Generic.List<double> v,double f){v.Sort();return v[(int)((v.Count-1)*f)];}
 Vector3D Mean(System.Collections.Generic.List<Vector3D> v){Vector3D sum=new();foreach(var p in v)sum+=p;return sum/v.Count;}
 for(int sign=0;sign<2;sign++){
 var z=sign==0?axis:-axis;double low=sign==0?lo:-hi;
 var distal=new System.Collections.Generic.List<Vector3D>();var ankle=new System.Collections.Generic.List<Vector3D>();var shaft=new System.Collections.Generic.List<Vector3D>();
 foreach(var p in samples){double h=(Vector3D.DotProduct(p,z)-low)/length;if(h<.13)distal.Add(p);else if(h<.25)ankle.Add(p);else if(h<.48)shaft.Add(p);}
 if(distal.Count<80||ankle.Count<80||shaft.Count<80)continue;
 var ac=Mean(ankle);var sc=Mean(shaft);var dc=Mean(distal);
 var vertical=sc-ac;if(vertical.Length<length*.08)continue;vertical.Normalize();
 if(Vector3D.DotProduct(vertical,z)<.75)continue;
 var forward=dc-ac;forward-=vertical*Vector3D.DotProduct(forward,vertical);
 if(forward.Length<length*.035||forward.Length>length*.30)continue;forward.Normalize();
 var x=Vector3D.CrossProduct(vertical,forward);x.Normalize();
 var lateral=new System.Collections.Generic.List<double>();var reach=new System.Collections.Generic.List<double>();
 foreach(var p in distal){var d=p-ac;lateral.Add(Vector3D.DotProduct(d,x));reach.Add(Vector3D.DotProduct(d,forward));}
 double width=Q(lateral,.95)-Q(lateral,.05),extent=Q(reach,.95)-Q(reach,.05);
 if(width<length*.035||extent<width*1.15||extent>length*.55)continue;
 double center=Q(lateral,.5);var left=new System.Collections.Generic.List<double>();var right=new System.Collections.Generic.List<double>();
 foreach(var p in distal){var d=p-ac;double f=Vector3D.DotProduct(d,forward);if(f<extent*.15)continue;if(Vector3D.DotProduct(d,x)<center)left.Add(f);else right.Add(f);}
 if(left.Count<15||right.Count<15)continue;
 double delta=Q(right,.95)-Q(left,.95);
 // The same proper rotation is used for both feet. Only the side camera changes.
 baseAlignment=new Matrix3D(x.X,-forward.X,vertical.X,0,x.Y,-forward.Y,vertical.Y,0,x.Z,-forward.Z,vertical.Z,0,0,0,0,1);
 anatomicalLateralSign=delta>0?-1:1;
 anatomicalWarning="Experimental long-leg alignment; verify foot side and shaft direction.";
 return true;
 }
 return false;
}
bool TryFootAlignment(Vector3D up, Vector3D side, Vector3D front, System.Collections.Generic.List<Vector3D> samples,double lo,double hi){
 double length=hi-lo;
 if(length<90||length>380)return false;
 double Q(System.Collections.Generic.List<double> v,double f){v.Sort();return v[(int)(f*(v.Count-1))];}
 double Width(double a,double b,Vector3D axis){
 var v=new System.Collections.Generic.List<double>();
 foreach(var p in samples){double h=(Vector3D.DotProduct(p,up)-lo)/length;if(h>=a&&h<=b)v.Add(Vector3D.DotProduct(p,axis));}
 return v.Count<30?0:Q(v,.95)-Q(v,.05);}
 double heel=Width(.05,.25,side), fore=Width(.65,.85,side);
 if(heel>fore){up=-up;double t=lo;lo=-hi;hi=-t; t=heel;heel=fore;fore=t;}
 double depth=Width(.25,.75,front);
 if(heel<25||fore<45||fore/heel<1.2||fore/length<.25||fore/length>.65||depth<10||depth>fore*.8)return false;
 // Estimate hallux side from the distal toe envelope; reject weak asymmetry.
 var left=new System.Collections.Generic.List<double>();var right=new System.Collections.Generic.List<double>();var mid=new System.Collections.Generic.List<double>();
 foreach(var p in samples){double h=(Vector3D.DotProduct(p,up)-lo)/length;if(h>.65&&h<.85)mid.Add(Vector3D.DotProduct(p,side));}
 if(mid.Count<30)return false;double center=Q(mid,.5);
 foreach(var p in samples){double h=(Vector3D.DotProduct(p,up)-lo)/length;if(h>.75){if(Vector3D.DotProduct(p,side)<center)left.Add(h);else right.Add(h);}}
 if(left.Count<30||right.Count<30)return false;
 double delta=Q(right,.95)-Q(left,.95);
 if(Math.Abs(delta)<.035)return false;
 // Fit the plantar support plane from heel and forefoot, then construct a proper rotation.
 front=Vector3D.CrossProduct(up,side);front.Normalize();
 var central=new System.Collections.Generic.List<double>();
 foreach(var p in samples){double h=(Vector3D.DotProduct(p,up)-lo)/length;if(h>.15&&h<.85)central.Add(Vector3D.DotProduct(p,front));}
 if(central.Count<60)return false;
 double bottom=Q(central,.05),middle=Q(central,.5),top=Q(central,.95);
 if(middle-bottom>top-middle)front=-front;
 Vector3D Patch(double a,double b,int half){
 var pts=new System.Collections.Generic.List<Vector3D>();var heights=new System.Collections.Generic.List<double>();
 foreach(var p in samples){double h=(Vector3D.DotProduct(p,up)-lo)/length;double x=Vector3D.DotProduct(p,side);if(h>=a&&h<=b&&(half==0||(half<0?x<center:x>=center))){pts.Add(p);heights.Add(Vector3D.DotProduct(p,front));}}
 if(pts.Count<20)return new Vector3D(double.NaN,0,0);
 double cut=Q(heights,.15);Vector3D sum=new();int count=0;
 foreach(var p in pts)if(Vector3D.DotProduct(p,front)<=cut){sum+=p;count++;}
 return sum/count;
 }
 var heelPoint=Patch(.05,.25,0);var leftPoint=Patch(.60,.85,-1);var rightPoint=Patch(.60,.85,1);
 if(double.IsNaN(heelPoint.X)||double.IsNaN(leftPoint.X)||double.IsNaN(rightPoint.X))return false;
 var longitudinal=(leftPoint+rightPoint)*.5-heelPoint;
 var normal=Vector3D.CrossProduct(longitudinal,rightPoint-leftPoint);
 if(normal.LengthSquared<1e-8)return false;normal.Normalize();
 if(Vector3D.DotProduct(normal,front)<0)normal=-normal;
 if(Vector3D.DotProduct(normal,front)<.75)return false;
 longitudinal-=normal*Vector3D.DotProduct(longitudinal,normal);longitudinal.Normalize();
 var xAxis=Vector3D.CrossProduct(normal,longitudinal);xAxis.Normalize();
 baseAlignment=new Matrix3D(xAxis.X,-longitudinal.X,normal.X,0,xAxis.Y,-longitudinal.Y,normal.Y,0,xAxis.Z,-longitudinal.Z,normal.Z,0,0,0,0,1);
 // Hallux is medial; the lateral camera is on the opposite side.
 anatomicalLateralSign=(delta*Vector3D.DotProduct(side,xAxis)>0)?-1:1;
 anatomicalWarning="Possible foot: toe direction and hallux side estimated; verify sole and left/right.";
 Status.Text=anatomicalWarning;
 return true;
}
string anatomicalWarning="";
void AutoAlign(MeshGeometry3D mesh,bool headOnly=false,bool handOnly=false){
upperLimbCandidate=false; anatomicalLateralSign=0; anatomicalWarning=""; var p=mesh.Positions; int step=Math.Max(1,p.Count/20000); Vector3D mean=new(); int n=0;
for(int i=0;i<p.Count;i+=step){mean+=(Vector3D)p[i];n++;}mean/=n;
double[,] a=new double[3,3];for(int i=0;i<p.Count;i+=step){var d=(Vector3D)p[i]-mean;double[] q={d.X,d.Y,d.Z};for(int j=0;j<3;j++)for(int k=0;k<3;k++)a[j,k]+=q[j]*q[k];}
Vector3D Mul(Vector3D v)=>new(a[0,0]*v.X+a[0,1]*v.Y+a[0,2]*v.Z,a[1,0]*v.X+a[1,1]*v.Y+a[1,2]*v.Z,a[2,0]*v.X+a[2,1]*v.Y+a[2,2]*v.Z);
Vector3D Power(Vector3D v,Vector3D exclude){for(int j=0;j<60;j++){v=Mul(v);v-=exclude*Vector3D.DotProduct(v,exclude);if(v.LengthSquared<1e-20)break;v.Normalize();}return v;}
var up=Power(new Vector3D(1,.73,.41),new Vector3D());var side=Power(new Vector3D(.31,1,.57),up);if(up.LengthSquared<.9||side.LengthSquared<.9){Status.Text="Auto Align unavailable";return;}
var front=Vector3D.CrossProduct(side,up);front.Normalize();
var samples=new System.Collections.Generic.List<Vector3D>();for(int i=0;i<p.Count;i+=step)samples.Add((Vector3D)p[i]-mean);
double Quant(double[] x,double f){Array.Sort(x);return x[(int)((x.Length-1)*f)];}
double[] Heights()=>samples.ConvertAll(d=>Vector3D.DotProduct(d,up)).ToArray();
double lo=Quant(Heights(),.01),hi=Quant(Heights(),.99);
if(hi-lo<1e-8){Status.Text="Auto Align unavailable";return;}




double Profile(double low,double high){var values=new System.Collections.Generic.List<double>();foreach(var d in samples){double h=(Vector3D.DotProduct(d,up)-lo)/(hi-lo);if(h>=low&&h<=high)values.Add(Vector3D.DotProduct(d,front));}return values.Count>0?Quant(values.ToArray(),.5):0;}
if(handOnly){TryHandAlignment(mesh,up,side,front,samples,lo,hi);return;}
// Head/neck: compare robust cross-sectional widths rather than point density.
double SectionWidth(double low,double high,Vector3D axis){var values=new System.Collections.Generic.List<double>();foreach(var d in samples){double h=(Vector3D.DotProduct(d,up)-lo)/(hi-lo);if(h>=low&&h<=high)values.Add(Vector3D.DotProduct(d,axis));}return values.Count<20?0:Quant(values.ToArray(),.95)-Quant(values.ToArray(),.05);}
double lower=SectionWidth(.05,.22,side)*SectionWidth(.05,.22,front),upper=SectionWidth(.78,.95,side)*SectionWidth(.78,.95,front);
double middle=SectionWidth(.35,.65,side)*SectionWidth(.35,.65,front);
// Recognize broad, sustained torso cross-sections before ambiguous limb heuristics.
{
 double spanTorso=hi-lo;
 double w=SectionWidth(.35,.65,side),d=SectionWidth(.35,.65,front);
 double wide=Math.Max(w,d),deep=Math.Min(w,d);
 double endA=SectionWidth(.12,.30,side)*SectionWidth(.12,.30,front);
 double endB=SectionWidth(.70,.88,side)*SectionWidth(.70,.88,front);
 if(headOnly||(spanTorso>=230&&wide>=120&&wide>=spanTorso*.30&&deep>=spanTorso*.12&&wide>=deep*1.08&&middle>0&&Math.Max(endA,endB)>=middle*.45)){
  if(!headOnly&&wide<165&&TryHandAlignment(mesh,up,side,front,samples,lo,hi,true))return;
  // Prefer tapered neck/head end over scanner coordinate sign. Cropped symmetric torsos remain ambiguous.
  double lowWidth=SectionWidth(.02,.15,side),highWidth=SectionWidth(.85,.98,side);
  double lowDepth=SectionWidth(.02,.15,front),highDepth=SectionWidth(.85,.98,front);
  double lowArea=lowWidth*lowDepth,highArea=highWidth*highDepth;
  // Test both directions against a neck followed by a sustained shoulder flare.
  // A waist usually narrows much less and does not lead to a thin terminal section.
  double NeckEvidence(bool highEnd){
   var widths=new System.Collections.Generic.Dictionary<(int,Vector3D),double>();
   double WidthAt(double f,Vector3D axis){
    var key=((int)Math.Round(f*1000),axis);
    if(!widths.TryGetValue(key,out double value))widths[key]=value=SectionWidth(highEnd?1-f-.055:f,highEnd?1-f:f+.055,axis);
    return value;
   }
   double score=0;
   for(int k=0;k<=15;k++){
    double f=.005+.025*k;
    double nw=WidthAt(f,side),nd=WidthAt(f,front);
    if(nw<=0||nd<=0)continue;
    for(int j=2;j<=5;j++){
     double h=f+.045*j;
     double sw=Math.Min(WidthAt(h,side),WidthAt(h+.045,side));
     double sd=Math.Min(WidthAt(h,front),WidthAt(h+.045,front));
     if(sw<=0||sd<=0)continue;
     double neckWidth=w>=d?nw:nd,shoulderWidth=w>=d?sw:sd;
     if(shoulderWidth<wide*.88||neckWidth>shoulderWidth*.75||nw*nd>sw*sd*.74)continue;
     double tip=WidthAt(.025,w>=d?side:front);
     if(tip<=0||tip>shoulderWidth*.85)continue;
     score=Math.Max(score,1-neckWidth/shoulderWidth+.5*(1-nw*nd/(sw*sd))+.3*(1-tip/shoulderWidth));
    }
   }
   return score;
  }
  double neckLow=NeckEvidence(false),neckHigh=NeckEvidence(true);
  bool neckFound=Math.Max(neckLow,neckHigh)>.46&&Math.Abs(neckLow-neckHigh)>.11;
  double EndScore(bool highEnd){
   double W(double a,double b)=>SectionWidth(highEnd?1-b:a,highEnd?1-a:b,side);
   double D(double a,double b)=>SectionWidth(highEnd?1-b:a,highEnd?1-a:b,front);
   double score=0;
   foreach(double f in new[]{.08,.14,.20,.26,.32}){
    double neck=W(f,f+.07)*D(f,f+.07),tip=W(Math.Max(.01,f-.13),Math.Max(.06,f-.025))*D(Math.Max(.01,f-.13),Math.Max(.06,f-.025)),shoulder=W(f+.09,Math.Min(.75,f+.25))*D(f+.09,Math.Min(.75,f+.25));
    if(neck<=0||shoulder<=0)continue;
    double candidate=2*Math.Clamp(1-neck/shoulder,-1,1)+Math.Clamp((tip-neck)/shoulder,-.25,1);
    score=Math.Max(score,candidate);
   }
   return score;
  }
  double lowScore=EndScore(false),highScore=EndScore(true);
  if(neckFound){if(neckLow>neckHigh)up=-up;}
  else if(Math.Abs(lowScore-highScore)>.30){if(lowScore>highScore)up=-up;}
  else if(lowArea>0&&highArea>0&&Math.Min(lowArea,highArea)<Math.Max(lowArea,highArea)*.78){if(lowArea<highArea)up=-up;}
  else if(Vector3D.DotProduct(up,new Vector3D(0,0,1))<0)up=-up;
  lo=Quant(Heights(),.01);hi=Quant(Heights(),.99);
  if(d>w)side=front;
  front=Vector3D.CrossProduct(side,up);front.Normalize();
  double FaceProtrusion(Vector3D axis){var high=new System.Collections.Generic.List<double>();var neck=new System.Collections.Generic.List<double>();foreach(var sample in samples){double h=(Vector3D.DotProduct(sample,up)-lo)/(hi-lo);if(h>=.80&&h<=.96)high.Add(Vector3D.DotProduct(sample,axis));if(h>=.65&&h<=.79)neck.Add(Vector3D.DotProduct(sample,axis));}return high.Count<15||neck.Count<15?0:Quant(high.ToArray(),.97)-Quant(neck.ToArray(),.85);}
  double protrusion=FaceProtrusion(front)-FaceProtrusion(-front);
  if(Math.Abs(protrusion)>spanTorso*.008?protrusion<0:Vector3D.DotProduct(front,new Vector3D(0,-1,0))<0){side=-side;front=-front;}
  baseAlignment=new Matrix3D(side.X,-front.X,up.X,0,side.Y,-front.Y,up.Y,0,side.Z,-front.Z,up.Z,0,0,0,0,1);
  anatomicalWarning=neckFound?"Torso | neck toward +Z | base at Z=0":"Torso | uncertain neck direction: verify +Z before use";
  Status.Text="Align Scan | torso alignment";return;
 }
}
if(!headOnly){
if(hi-lo>380&&TryHandAlignment(mesh,up,side,front,samples,lo,hi,true))return;
if(TryLongLegAlignment(up,side,samples,lo,hi))return;
if(TryHandAlignment(mesh,up,side,front,samples,lo,hi))return;
if(TryFootAlignment(up,side,front,samples,lo,hi))return;
}
double EndCount(bool upper){int count=0;foreach(var d in samples){double h=(Vector3D.DotProduct(d,up)-lo)/(hi-lo);if(upper?h>.85:h<.15)count++;}return count;}
if(EndCount(true)<EndCount(false))up=-up;
lo=Quant(Heights(),.01);hi=Quant(Heights(),.99);
front=Vector3D.CrossProduct(side,up);front.Normalize();
bool headCandidate=headOnly||(middle>0&&Math.Min(lower,upper)>0&&Math.Min(lower,upper)<Math.Max(lower,upper)*.65&&Math.Max(lower,upper)>middle*.45);
if(headCandidate){
if(lower>upper){up=-up;lo=Quant(Heights(),.01);hi=Quant(Heights(),.99);}
front=Vector3D.CrossProduct(side,up);front.Normalize();
// The reported head scan has anterior and lateral axes exchanged.
var oldSide=side;side=front;front=-oldSide;
}
double faceOffset=Profile(.90,1.02)-Profile(.68,.78);
if(faceOffset<0){front=-front;side=-side;}
var m=new Matrix3D(side.X,-front.X,up.X,0,side.Y,-front.Y,up.Y,0,side.Z,-front.Z,up.Z,0,0,0,0,1);
// Refine roll using bilateral symmetry of the anterior head surface.
 // Keep the existing limb early returns and use only a proper rigid rotation.
 double span=hi-lo;
 double Score(double angle){
 double co=Math.Cos(angle),si=Math.Sin(angle),cell=span/45;
 var map=new System.Collections.Generic.Dictionary<(int,int),double>();
 foreach(var d in samples){
 double x=Vector3D.DotProduct(d,side),z=Vector3D.DotProduct(d,up)-(lo+hi)*.5;
 double xx=x*co-z*si,zz=x*si+z*co;
 if(zz<span*.04||zz>span*.42)continue;
 int ix=(int)Math.Floor(xx/cell),iz=(int)Math.Floor(zz/cell);
 double depth=Vector3D.DotProduct(d,front);
 var key=(ix,iz);
 if(!map.TryGetValue(key,out double prior)||depth>prior)map[key]=depth;
 }
 double error=0;int pairs=0,missing=0;
 foreach(var kv in map){
 if(kv.Key.Item1<0)continue;
 if(map.TryGetValue((-1-kv.Key.Item1,kv.Key.Item2),out double other)){
 error+=Math.Min(Math.Abs(kv.Value-other)/cell,4);pairs++;
 }else missing++;
 }
 return pairs<40?double.PositiveInfinity:(error+2.0*missing)/(pairs+missing);
 }
 double best=Score(0),roll=0,initial=best;
 for(int deg=-20;deg<=20;deg++){
 double angle=deg*Math.PI/180,score=Score(angle)+.002*Math.Abs(deg);
 if(score<best){best=score;roll=angle;}
 }
 if(!double.IsInfinity(initial)&&best<initial*.90&&Math.Abs(roll)<20*Math.PI/180){
 // In aligned coordinates the front camera looks along the Y axis.
 m.Rotate(new Quaternion(new Vector3D(0,1,0),-roll*180/Math.PI));
 }
 baseAlignment=m;Status.Text="Auto Align (experimental facial symmetry roll) | verify anatomical direction";
}
void ApplyOrientation(){if(!scanLoaded||activeMesh==null)return;
var m=baseAlignment;m.Rotate(orientation);
var bounds=Rect3D.Empty;foreach(var point in activeMesh.Positions)bounds.Union(m.Transform(point));
if(bounds.IsEmpty)throw new InvalidDataException("Empty scan bounds");
var c=new Point3D(bounds.X+bounds.SizeX/2,bounds.Y+bounds.SizeY/2,bounds.Z+bounds.SizeZ/2);
// The lowest point of the complete upper-limb scan (wrist, forearm, elbow or upper arm) rests at Z=0. Never use a fixed wrist landmark.
 c.Z=bounds.Z;
 m.Translate(scanCenter-c);
var verified=Rect3D.Empty;foreach(var point in activeMesh.Positions)verified.Union(m.Transform(point));
var residual=new Vector3D(verified.X+verified.SizeX/2,verified.Y+verified.SizeY/2,verified.Z);
double tolerance=Math.Max(1e-7,Math.Max(verified.SizeX,Math.Max(verified.SizeY,verified.SizeZ))*1e-9);
if(residual.Length>tolerance)throw new InvalidDataException("Scan origin verification failed");
var t=new MatrixTransform3D(m);t.Freeze();foreach(var visual in scanVisuals)if(visual!=null)visual.Transform=t;foreach(var pair in otherLayerVisuals)foreach(var visual in pair.Value)visual.Transform=t;foreach(var visual in curveVisuals)if(visual!=null)visual.Transform=t;foreach(var layer in savedCurves.Values)foreach(var visual in layer.Visuals)if(visual!=null)visual.Transform=t;
Status.Text=upperLimbCandidate?"Upper-limb scan base on XY plane | original file unchanged":"Scan centered at world origin | original file unchanged";}
}
// Build checkpoint: manual Clean Scan; no automatic cleanup added.
