using System;
using System.Collections.Generic;
using System.Windows.Media.Media3D;
namespace OrthoDesign;
internal static class SurfaceSmoothing {
 // Detect small-scale normal residuals against a broader local reference.
 // Only outward residuals are candidates; anatomical identity cannot be inferred from geometry alone.
 internal static MeshGeometry3D AutoSmooth(MeshGeometry3D source,double strength,double radiusMm,double maxCorrectionMm){
 if(!double.IsFinite(strength)||strength<0||strength>100||!double.IsFinite(radiusMm)||radiusMm<=0||!double.IsFinite(maxCorrectionMm)||maxCorrectionMm<=0)throw new ArgumentException("Invalid smoothing parameters.");
 var p=source.Positions;var normals=SurfaceGeometry.Normals(source);var neighbors=new HashSet<int>[p.Count];for(int i=0;i<p.Count;i++)neighbors[i]=new HashSet<int>();
 var edges=new Dictionary<(int,int),int>();var t=source.TriangleIndices;
 void Edge(int a,int b){neighbors[a].Add(b);neighbors[b].Add(a);var k=(Math.Min(a,b),Math.Max(a,b));edges.TryGetValue(k,out int n);edges[k]=n+1;}
 for(int i=0;i<t.Count;i+=3){Edge(t[i],t[i+1]);Edge(t[i+1],t[i+2]);Edge(t[i+2],t[i]);}
 var locked=new bool[p.Count];foreach(var e in edges)if(e.Value!=2){locked[e.Key.Item1]=true;locked[e.Key.Item2]=true;}
 var result=source.Clone();
 for(int i=0;i<p.Count;i++){
 if(locked[i]||normals[i].LengthSquared<.5)continue;
 var distances=new Dictionary<int,double>{{i,0}};var queue=new PriorityQueue<int,double>();queue.Enqueue(i,0);
 double sum=0,weight=0;int count=0;
 while(queue.TryDequeue(out int j,out double d)){
 if(d>distances[j]||d>radiusMm)continue;
 if(j!=i&&d>=radiusMm*.45&&Vector3D.DotProduct(normals[i],normals[j])>.7){
 double w=1-d/(radiusMm*1.01);sum+=w*Vector3D.DotProduct(p[i]-p[j],normals[i]);weight+=w;count++;
 }
 foreach(int k in neighbors[j]){double nd=d+(p[k]-p[j]).Length;if(nd>radiusMm||(distances.TryGetValue(k,out double old)&&old<=nd))continue;distances[k]=nd;queue.Enqueue(k,nd);}
 }
 if(count<6||weight<=0)continue;
 double residual=sum/weight;
 if(residual<=0||residual>maxCorrectionMm)continue;
 // Suppress large-scale convex anatomy by requiring opposing nearby normal slopes.
 bool positive=false,negative=false;Vector3D axis=new Vector3D();
 foreach(int j in neighbors[i]){var v=normals[j]-normals[i];if(v.LengthSquared>axis.LengthSquared)axis=v;}
 if(axis.LengthSquared<.0025)continue;
 foreach(int j in neighbors[i]){double s=Vector3D.DotProduct(normals[j]-normals[i],axis);positive|=s>0;negative|=s<-.1*axis.LengthSquared;}
 if(!positive||!negative)continue;
 result.Positions[i]=p[i]-normals[i]*(residual*strength/100);
 }
 result.Normals.Clear();return result;
 }
 internal static MeshGeometry3D Smooth(MeshGeometry3D source,double strength,bool preserveAnatomy,Func<Point3D,double>? region=null){
 if(!double.IsFinite(strength)||strength<0||strength>100)throw new ArgumentOutOfRangeException(nameof(strength));
 var p=new Point3D[source.Positions.Count];source.Positions.CopyTo(p,0);
 var neighbors=new HashSet<int>[p.Length];for(int i=0;i<p.Length;i++)neighbors[i]=new HashSet<int>();
 var edges=new Dictionary<(int,int),int>();
 void Edge(int a,int b){neighbors[a].Add(b);neighbors[b].Add(a);var k=(Math.Min(a,b),Math.Max(a,b));edges.TryGetValue(k,out int n);edges[k]=n+1;}
 for(int i=0;i<source.TriangleIndices.Count;i+=3){int a=source.TriangleIndices[i],b=source.TriangleIndices[i+1],c=source.TriangleIndices[i+2];Edge(a,b);Edge(b,c);Edge(c,a);}
 var locked=new bool[p.Length];foreach(var e in edges)if(e.Value!=2){locked[e.Key.Item1]=true;locked[e.Key.Item2]=true;}
 var weights=new double[p.Length];for(int i=0;i<p.Length;i++)weights[i]=Math.Clamp(region?.Invoke(p[i])??1,0,1);
 void Pass(double factor){
 var q=(Point3D[])p.Clone();
 for(int i=0;i<p.Length;i++){if(locked[i]||neighbors[i].Count==0)continue;
 var delta=new Vector3D();double sum=0;
 foreach(int j in neighbors[i]){var v=p[j]-p[i];double w=1/Math.Max(v.Length,1e-6);delta+=v*w;sum+=w;}
 delta/=sum;
 double local=1;
 if(preserveAnatomy){double mean=0;foreach(int j in neighbors[i])mean+=(p[j]-p[i]).Length;mean/=neighbors[i].Count;local=1/(1+16*delta.LengthSquared/Math.Max(mean*mean,1e-12));}
 q[i]=p[i]+delta*(factor*weights[i]*local);
 }p=q;
 }
 if(strength>0)for(int i=0;i<(int)Math.Ceiling(strength/10);i++){Pass(.45*strength/100);Pass(-.47*strength/100);}
 var result=new MeshGeometry3D();foreach(var v in p)result.Positions.Add(v);foreach(int i in source.TriangleIndices)result.TriangleIndices.Add(i);foreach(var uv in source.TextureCoordinates)result.TextureCoordinates.Add(uv);return result;
 }
}
