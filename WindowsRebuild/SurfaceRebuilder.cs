using System;
using System.Windows.Media.Media3D;
namespace OrthoDesign;

// Rebuild the selected (possibly edited/smoothed) surface, not the original
// scan. Work with stitched topology, avoiding disconnected display tiles and
// zero-area triangles at collapsed NURBS patch edges.
internal static class SurfaceRebuilder {
 internal sealed record Result(NurbsModel Model,MeshGeometry3D Mesh,double Deviation,int WorkingTriangles,bool RetainedDensity);
 internal static Result Rebuild(MeshGeometry3D source,NurbsModel? previous,double density,Action<string>? progress=null){
  if(!double.IsFinite(density)||density<=0||density>1)throw new ArgumentException("Invalid rebuild density.");
  NurbsConnectivity? connected=previous==null?null:new NurbsConnectivity(previous,source);
  var reference=connected?.ConnectedMesh()??ScanSurfaceProcessing.PrepareEditableMesh(source);
  int count=reference.TriangleIndices.Count/3;
  if(count==0)throw new InvalidOperationException("The selected surface has no triangles.");
  int baseCount=connected==null?count:connected.Coarse().triangles.Length/3;
  int target=Math.Min(count,Math.Clamp((int)Math.Ceiling(baseCount*density),4,100000));
  int ceiling=Math.Min(count,120000);
  while(true){
   progress?.Invoke($"Rebuild: preparing {target:N0} working triangles");
   var working=ScanSurfaceProcessing.WorkingMesh(reference,Math.Max(4,target),n=>progress?.Invoke($"Rebuild: simplifying | {n:N0} triangles"));
   if(working.TriangleIndices.Count/3>120000)break;
   try{
    progress?.Invoke("Rebuild: fitting editable NURBS");
    var model=SubdNurbsConversion.Build(ScanSurfaceProcessing.BuildCage(working)).FitBounds(source.Bounds);
    var mesh=model.Display();
    progress?.Invoke("Rebuild: checking deviation from selected surface");
    double error=ScanSurfaceProcessing.CheckFidelity(reference,mesh);
    return new(model,mesh,error,working.TriangleIndices.Count/3,false);
   }catch(ScanSurfaceProcessing.FidelityException){if(target>=ceiling)break;target=Math.Min(ceiling,target*2);}
   catch(InvalidOperationException) when(previous!=null){break;}
  }
  if(connected!=null&&previous!=null){
   // If the requested density loses shape, refit every existing bicubic
   // control net from its stitched sample grid instead of destroying detail.
   // This is a genuine net reconstruction but intentionally retains density.
   progress?.Invoke("Rebuild: retaining density to preserve fine detail");
   var refitted=connected.ApplyDisplacements(previous,connected.Points,true);
   var mesh=refitted.Display();
   double error=ScanSurfaceProcessing.CheckFidelity(reference,mesh);
   return new(refitted,mesh,error,baseCount,true);
  }
  throw new InvalidOperationException("The requested rebuild exceeds the shape tolerance or surface budget. The selected surface was preserved.");
 }
}
