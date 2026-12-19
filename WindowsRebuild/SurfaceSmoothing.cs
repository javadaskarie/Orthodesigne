using System;
using System.Collections.Generic;
using System.Windows.Media.Media3D;
namespace OrthoDesign;
internal static class SurfaceSmoothing {
 // Detect small-scale normal residuals against a broader local reference.
 // Signed residuals cover raised and depressed features; anatomy cannot be inferred from geometry alone.
 // Multiscale candidate detector: derive physical scales from local mesh spacing.
 internal static MeshGeometry3D AutoSmoothAdaptive(MeshGeometry3D source,double strength){
 if(!double.IsFinite(strength)||strength<0||strength>100)throw new ArgumentOutOfRangeException(nameof(strength));
 var p=source.Positions;var t=source.TriangleIndices;var normals=SurfaceGeometry.Normals(source);
 var adj=new HashSet<int>[p.Count];for(int i=0;i<p.Count;i++)adj[i]=new HashSet<int>();
 var edges=new Dictionary<(int,int),int>();
 void Edge(int a,int b){adj[a].Add(b);adj[b].Add(a);var k=(Math.Min(a,b),Math.Max(a,b));edges.TryGetValue(k,out int n);edges[k]=n+1;}
 for(int i=0;i<t.Count;i+=3){Edge(t[i],t[i+1]);Edge(t[i+1],t[i+2]);Edge(t[i+2],t[i]);}
 var locked=new bool[p.Count];foreach(var e in edges)if(e.Value!=2){locked[e.Key.Item1]=true;locked[e.Key.Item2]=true;}
 var displacement=new double[p.Count];
 for(int i=0;i<p.Count;i++){
 if(locked[i]||adj[i].Count<3||normals[i].LengthSquared<.5)continue;
 var lengths=new List<double>();foreach(int j in adj[i]){double d=(p[j]-p[i]).Length;if(d>0)lengths.Add(d);}
 if(lengths.Count==0)continue;lengths.Sort();double h=lengths[lengths.Count/2];
 var distances=new Dictionary<int,double>{{i,0}};var queue=new PriorityQueue<int,double>();queue.Enqueue(i,0);
 var samples=new List<(double d,double z)>();
 while(queue.TryDequeue(out int j,out double d)){
 if(d>distances[j]||d>8*h)continue;
 if(j!=i&&Vector3D.DotProduct(normals[i],normals[j])>.75)samples.Add((d,Vector3D.DotProduct(p[i]-p[j],normals[i])));
 foreach(int k in adj[j]){double nd=d+(p[k]-p[j]).Length;if(nd>8*h||(distances.TryGetValue(k,out double old)&&old<=nd))continue;distances[k]=nd;queue.Enqueue(k,nd);}
 }
 // Fit residual versus squared distance at two annular scales; a smooth quadratic
 // anatomical patch should have near-zero intercept.
 double Estimate(double lo,double hi){
 double sx=0,sy=0,sxx=0,sxy=0;int n=0;
 foreach(var s in samples){if(s.d<lo*h||s.d>hi*h)continue;double v=s.d/h;double q=v*v;sx+=q;sy+=s.z;sxx+=q*q;sxy+=q*s.z;n++;}
 double det=n*sxx-sx*sx;return n<8||det<=1e-9?double.NaN:(sy*sxx-sx*sxy)/det;
 }
 double a=Estimate(2,5),b=Estimate(4,8);
 if(!double.IsFinite(a)||!double.IsFinite(b)||a*b<=0||Math.Min(Math.Abs(a),Math.Abs(b))<.5*Math.Max(Math.Abs(a),Math.Abs(b)))continue;
 displacement[i]=Math.Sign(a)*Math.Min(Math.Abs(a),Math.Abs(b))*strength/100;
 }
 var result=source.Clone();
 for(int i=0;i<p.Count;i++){if(displacement[i]==0)continue;double sum=displacement[i];int n=1;foreach(int j in adj[i]){if(Math.Sign(displacement[j])==Math.Sign(displacement[i]))sum+=displacement[j];n++;}result.Positions[i]=p[i]-normals[i]*(Math.Sign(displacement[i])*Math.Min(Math.Abs(displacement[i]),Math.Abs(sum/n)));}
 result.Normals.Clear();return result;
 }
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
 // Geodesic brush footprint avoids affecting nearby disconnected or folded surfaces.
 internal static MeshGeometry3D Brush(MeshGeometry3D source,int seed,double radiusMm,double strength){
 return BrushStroke(source,new[]{seed},radiusMm,strength);
 }
 internal static MeshGeometry3D BrushStroke(MeshGeometry3D source,IEnumerable<int> seeds,double radiusMm,double strength){
 var p=source.Positions;if(!double.IsFinite(radiusMm)||radiusMm<=0)throw new ArgumentException("Invalid brush footprint.");
 var adj=new HashSet<int>[p.Count];for(int i=0;i<p.Count;i++)adj[i]=new HashSet<int>();
 void Edge(int a,int b){adj[a].Add(b);adj[b].Add(a);}
 var t=source.TriangleIndices;for(int i=0;i<t.Count;i+=3){Edge(t[i],t[i+1]);Edge(t[i+1],t[i+2]);Edge(t[i+2],t[i]);}
 var d=new Dictionary<int,double>();var q=new PriorityQueue<int,double>();
 foreach(int seed in seeds){if((uint)seed>=(uint)p.Count)throw new ArgumentException("Invalid brush index.");if(d.TryAdd(seed,0))q.Enqueue(seed,0);}
 while(q.TryDequeue(out int a,out double v)){if(v>d[a])continue;foreach(int b in adj[a]){double n=v+(p[b]-p[a]).Length;if(n>=radiusMm||(d.TryGetValue(b,out double old)&&old<=n))continue;d[b]=n;q.Enqueue(b,n);}}
 var influence=new double[p.Count];
 foreach(var e in d){double u=1-e.Value/radiusMm;influence[e.Key]=u*u*(3-2*u);}
 return Smooth(source,strength,true,null,influence);
 }
 internal static MeshGeometry3D Smooth(MeshGeometry3D source,double strength,bool preserveAnatomy,Func<Point3D,double>? region=null,double[]? influence=null){
 if(!double.IsFinite(strength)||strength<0||strength>100)throw new ArgumentOutOfRangeException(nameof(strength));
 var p=new Point3D[source.Positions.Count];source.Positions.CopyTo(p,0);
 var neighbors=new HashSet<int>[p.Length];for(int i=0;i<p.Length;i++)neighbors[i]=new HashSet<int>();
 var edges=new Dictionary<(int,int),int>();
 void Edge(int a,int b){neighbors[a].Add(b);neighbors[b].Add(a);var k=(Math.Min(a,b),Math.Max(a,b));edges.TryGetValue(k,out int n);edges[k]=n+1;}
 for(int i=0;i<source.TriangleIndices.Count;i+=3){int a=source.TriangleIndices[i],b=source.TriangleIndices[i+1],c=source.TriangleIndices[i+2];Edge(a,b);Edge(b,c);Edge(c,a);}
 var locked=new bool[p.Length];foreach(var e in edges)if(e.Value!=2){locked[e.Key.Item1]=true;locked[e.Key.Item2]=true;}
 var weights=new double[p.Length];for(int i=0;i<p.Length;i++)weights[i]=Math.Clamp(influence?[i]??region?.Invoke(p[i])??1,0,1);
 void Pass(double factor){
 var q=(Point3D[])p.Clone();
 for(int i=0;i<p.Length;i++){if(locked[i]||weights[i]<=0||neighbors[i].Count==0)continue;
 var delta=new Vector3D();double sum=0;
 foreach(int j in neighbors[i]){var v=p[j]-p[i];double w=1/Math.Max(v.Length,1e-6);delta+=v*w;sum+=w;}
 delta/=sum;
 double local=1;
 if(preserveAnatomy){double mean=0;foreach(int j in neighbors[i])mean+=(p[j]-p[i]).Length;mean/=neighbors[i].Count;local=Math.Max(.35,1/(1+4*delta.LengthSquared/Math.Max(mean*mean,1e-12)));}
 q[i]=p[i]+delta*(factor*weights[i]*local);
 }p=q;
 }
 // Scale the last pair continuously. Retain a net smoothing step even at low strength.
 double pairs=strength/5.0;
 for(int i=0;i<pairs;i++){
  double fraction=Math.Min(1,pairs-i);
  Pass(.48*fraction);
  Pass(-.26*fraction);
 }
 var result=new MeshGeometry3D();foreach(var v in p)result.Positions.Add(v);foreach(int i in source.TriangleIndices)result.TriangleIndices.Add(i);foreach(var uv in source.TextureCoordinates)result.TextureCoordinates.Add(uv);return result;
 }
}
