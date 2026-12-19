using System;
using System.Collections.Generic;
using System.Windows.Media.Media3D;
namespace OrthoDesign;

// Alternating orthogonal projections onto shared parametric C2 constraints.
// C2 implies G2 only at regular, nondegenerate surface points.
internal static class PatchContinuity {
 internal sealed class ConvergenceException(string reason):InvalidOperationException(reason) {}
 internal static (int,int) Index(int edge,int k,int depth)=>edge switch {
  0=>(k,depth),1=>(3-depth,k),2=>(3-k,3-depth),_=>(depth,3-k)
 };
 internal static List<NurbsSurface> Reconcile(List<NurbsSurface> surfaces,List<int[]> faces,int iterations,double tolerance){
  var nets=new Point3D[surfaces.Count][,];
  var edges=new Dictionary<(int,int),(int face,int edge,int start)>();
  var pairs=new List<(int a,int ea,int b,int eb,bool reverse)>();
  for(int f=0;f<surfaces.Count;f++){
   nets[f]=new Point3D[4,4];
   for(int i=0;i<4;i++)for(int j=0;j<4;j++)nets[f][i,j]=surfaces[f].GetControlPoint(i,j);
   for(int e=0;e<4;e++){int a=faces[f][e],b=faces[f][(e+1)%4];var key=a<b?(a,b):(b,a);
    if(edges.TryGetValue(key,out var old))pairs.Add((old.face,old.edge,f,e,old.start!=a));
    else edges.Add(key,(f,e,a));
   }
  }
  // Project six coefficients onto equality of position and first/second derivatives.
  // Orthogonal rows: [1,0,0,-1,0,0], [-1,1,0,-1,1,0],
  // [1,-2,1,-1,2,-1]. First and third rows are not orthogonal;
  // cyclic projection converges to their intersection when feasible.
  double[][] rows={new double[]{1,0,0,-1,0,0},new double[]{-1,1,0,-1,1,0},new double[]{1,-2,1,-1,2,-1}};
  var ix=new (int f,int u,int v)[6];
  double Sweep(bool change){
   double max=0;
   foreach(var p in pairs)for(int k=0;k<4;k++){

    for(int d=0;d<3;d++){var a=Index(p.ea,k,d);var b=Index(p.eb,p.reverse?3-k:k,d);ix[d]=(p.a,a.Item1,a.Item2);ix[d+3]=(p.b,b.Item1,b.Item2);}
    foreach(var row in rows){
     Vector3D residual=new Vector3D();double norm=0;
     for(int i=0;i<6;i++){var q=ix[i];var v=nets[q.f][q.u,q.v];residual+=row[i]*new Vector3D(v.X,v.Y,v.Z);norm+=row[i]*row[i];}
     max=Math.Max(max,residual.Length);
     if(change)for(int i=0;i<6;i++){var q=ix[i];nets[q.f][q.u,q.v]-=residual*(row[i]/norm);}
    }
   }
   return max;
  }
  for(int i=0;i<iterations;i++){Sweep(true);if(Sweep(false)<=tolerance)break;}
  double error=Sweep(false);
  if(!double.IsFinite(error)||error>tolerance)throw new ConvergenceException("C2 seam constraints did not converge: "+error.ToString("G6"));
  var result=new List<NurbsSurface>(surfaces.Count);var weights=new double[4,4];
  for(int i=0;i<4;i++)for(int j=0;j<4;j++)weights[i,j]=1;
  foreach(var net in nets)result.Add(new NurbsSurface(net,weights,3,3));
  return result;
 }
}
