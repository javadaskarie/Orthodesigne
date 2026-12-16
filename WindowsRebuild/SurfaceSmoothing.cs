using System;
using System.Collections.Generic;
using System.Windows.Media.Media3D;
namespace OrthoDesign;
internal static class SurfaceSmoothing {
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
