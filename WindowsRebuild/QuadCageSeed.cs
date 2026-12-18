using System;
using System.Collections.Generic;
using System.Windows.Media.Media3D;
using Complex = System.Numerics.Complex;
namespace OrthoDesign;

internal static class QuadCageSeed {
 static (int,int) Key(int a,int b)=>(Math.Min(a,b),Math.Max(a,b));
 static double Dot(Vector3D a,Vector3D b)=>Vector3D.DotProduct(a,b);
 static Vector3D Cross(Vector3D a,Vector3D b)=>Vector3D.CrossProduct(a,b);
 static Vector3D Unit(Vector3D v){v.Normalize();return v;}

 // A fourth power represents both perpendicular axes and both signs identically.
 sealed class Frame {
  internal readonly Vector3D X,Y,N;
  internal Complex Field;
  internal Frame(Point3D a,Point3D b,Point3D c){
   X=Unit(b-a); N=Unit(Cross(X,c-a)); Y=Cross(N,X);
  }
  internal Complex Axis(Vector3D edge){
   var z=new Complex(Dot(edge,X),Dot(edge,Y));
   if(z.Magnitude==0)return Complex.Zero;
   z/=z.Magnitude;
   return z*z*z*z;
  }
  internal double Cost(Vector3D edge)=>
   Field.Magnitude-(Field*Complex.Conjugate(Axis(edge))).Real;
 }

 static Frame[] Directions(MeshGeometry3D mesh){
  var p=mesh.Positions;var t=mesh.TriangleIndices;
  var frames=new Frame[t.Count/3];
  var open=new Dictionary<(int,int),(int face,int start)>();
  var links=new List<(int a,int b,Complex rotation,double weight)>();
  var anchors=new Complex[frames.Length];var mass=new double[frames.Length];
  for(int i=0;i<frames.Length;i++){
   frames[i]=new Frame(p[t[3*i]],p[t[3*i+1]],p[t[3*i+2]]);
   for(int k=0;k<3;k++){
    int u=t[3*i+k],v=t[3*i+(k+1)%3];
    if(!open.Remove(Key(u,v),out var other)){open.Add(Key(u,v),(i,u));continue;}
    if(other.start==u)throw new ArgumentException("Inconsistent triangle winding.");
    int j=other.face;
    var edge=p[v]-p[u];
    var a=frames[i].Axis(edge);var b=frames[j].Axis(edge);
    double cosine=Math.Clamp(Dot(frames[i].N,frames[j].N),-1,1);
    double bend=Math.Acos(cosine);
    anchors[i]+=bend*a;anchors[j]+=bend*b;
    mass[i]+=bend;mass[j]+=bend;
    // Unfold adjacent faces around their shared edge before averaging.
    links.Add((i,j,a*Complex.Conjugate(b),Math.Max(0,cosine)));
   }
  }
  foreach(var pair in open){
   int i=pair.Value.face;
   anchors[i]+=frames[i].Axis(p[pair.Key.Item1]-p[pair.Key.Item2]);mass[i]++;
  }
  // Minimize sum w |field_i - rotation_ij field_j|^2 plus the
  // boundary and bend constraints, using diagonally preconditioned CG.
  int count=frames.Length;
  var diagonal=mass;
  foreach(var (i,j,_,w) in links){diagonal[i]+=w;diagonal[j]+=w;}
  var residual=anchors; // zero initial estimate
  var direction=new Complex[count];
  var product=new Complex[count];
  static double Inner(Complex a,Complex b)=>a.Real*b.Real+a.Imaginary*b.Imaginary;
  double rho=0;
  for(int i=0;i<count;i++){
   // Isolated unconstrained faces keep zero confidence.
   if(diagonal[i]==0)diagonal[i]=1;
   direction[i]=residual[i]/diagonal[i];
   rho+=Inner(residual[i],direction[i]);
  }
  double stop=rho*1e-12;
  for(int pass=0;pass<128 && rho>stop;pass++){
   for(int i=0;i<count;i++)product[i]=diagonal[i]*direction[i];
   foreach(var (i,j,r,w) in links){
    product[i]-=w*r*direction[j];
    product[j]-=w*Complex.Conjugate(r)*direction[i];
   }
   double denominator=0;
   for(int i=0;i<count;i++)denominator+=Inner(direction[i],product[i]);
   if(!(denominator>0))break;
   double alpha=rho/denominator,next=0;
   for(int i=0;i<count;i++){
    frames[i].Field+=alpha*direction[i];
    residual[i]-=alpha*product[i];
    next+=Inner(residual[i],residual[i])/diagonal[i];
   }
   double beta=next/rho;
   for(int i=0;i<count;i++)direction[i]=residual[i]/diagonal[i]+beta*direction[i];
   rho=next;
  }
  foreach(var frame in frames){
   double magnitude=frame.Field.Magnitude;
   if(!double.IsFinite(magnitude))throw new InvalidOperationException("Invalid orientation field.");
   if(magnitude>1)frame.Field/=magnitude;
  }
  return frames;
 }

 internal static QuadSubdivision Build(MeshGeometry3D mesh,double tolerance,double minLength,double maxLength){
 var h=new List<double>(AdaptiveSurfaceAnalysis.TargetLengths(mesh,tolerance,minLength,maxLength));
 var frames=Directions(mesh);
 var p=new List<Point3D>(mesh.Positions);
 var input=mesh.TriangleIndices;
 var split=new Dictionary<(int,int),int>();
 // Final polygon-to-quad conversion already halves each edge. Add one
 // conforming refinement pass where that would still exceed local sizing.
 int Cut(int a,int b){
  if((p[b]-p[a]).Length<=2*Math.Sqrt(h[a]*h[b]))return -1;
  var key=Key(a,b);
  if(split.TryGetValue(key,out int id))return id;
  id=p.Count;split.Add(key,id);
  p.Add(p[a]+(p[b]-p[a])*.5);h.Add((h[a]+h[b])*.5);return id;
 }
 var t=new List<int>();var parent=new List<int>();
 for(int i=0;i<frames.Length;i++){
  void Tri(int u,int v,int w){t.Add(u);t.Add(v);t.Add(w);parent.Add(i);}
  int a=input[3*i],b=input[3*i+1],c=input[3*i+2];
  int x=Cut(a,b),y=Cut(b,c),z=Cut(c,a);
  int count=(x>=0?1:0)+(y>=0?1:0)+(z>=0?1:0);
  if(count==0){Tri(a,b,c);continue;}
  if(count==3){Tri(a,x,z);Tri(x,b,y);Tri(z,y,c);Tri(x,y,z);continue;}
  while(x<0 || (count==2 && y<0)){(a,b,c)=(b,c,a);(x,y,z)=(y,z,x);}
  if(count==1){Tri(a,x,c);Tri(x,b,c);continue;}
  Tri(x,b,y);
  if((p[a]-p[y]).LengthSquared<(p[x]-p[c]).LengthSquared){Tri(a,x,y);Tri(a,y,c);}
  else {Tri(a,x,c);Tri(x,y,c);}
 }
 int n=parent.Count;
 var edges=new Dictionary<(int,int),List<(int face,int a,int b,int c)>>();
 void Add(int f,int a,int b,int c){var k=Key(a,b);if(!edges.TryGetValue(k,out var l))edges[k]=l=new();l.Add((f,a,b,c));}
 for(int i=0;i<n;i++){int a=t[3*i],b=t[3*i+1],c=t[3*i+2];Add(i,a,b,c);Add(i,b,c,a);Add(i,c,a,b);}
 var candidates=new List<(double score,int f,int g,int[] quad)>();
 foreach(var e in edges.Values){
 if(e.Count!=2)continue;var a=e[0];var b=e[1];if(a.a!=b.b||a.b!=b.a||a.c==b.c)continue;
 int[] q={a.a,b.c,a.b,a.c};double score=0;bool valid=true;
 var first=frames[parent[a.face]];var second=frames[parent[b.face]];
 if(Dot(first.N,second.N)<=0)continue;
 var normal=first.N;
 for(int j=0;j<4;j++){int u=q[j],v=q[(j+1)%4],w=q[(j+2)%4];var x=p[v]-p[u];var y=p[w]-p[v];if(x.Length<=1e-12||y.Length<=1e-12||Vector3D.DotProduct(Vector3D.CrossProduct(x,y),normal)<=0||Dot(Cross(x,y),second.N)<=0){valid=false;break;}double ratio=x.Length/(2*Math.Sqrt(h[u]*h[v]));score+=(j<2?second:first).Cost(x)+Math.Abs(Math.Log(ratio))+Math.Abs(Vector3D.DotProduct(x,y)/(x.Length*y.Length));}
 if(valid)candidates.Add((score,a.face,b.face,q));
 }
 candidates.Sort((a,b)=>(a.score,a.f,a.g).CompareTo((b.score,b.f,b.g)));var used=new bool[n];var polygons=new List<int[]>();
 foreach(var c in candidates){if(used[c.f]||used[c.g])continue;used[c.f]=used[c.g]=true;polygons.Add(c.quad);}
 for(int i=0;i<n;i++)if(!used[i])polygons.Add(new[]{t[3*i],t[3*i+1],t[3*i+2]});
 // Split every polygon consistently so unmatched triangles never create T-junctions.
 var mids=new Dictionary<(int,int),int>();int Mid(int a,int b){var k=Key(a,b);if(mids.TryGetValue(k,out int id))return id;id=p.Count;p.Add(p[a]+(p[b]-p[a])*.5);mids[k]=id;return id;}
 var faces=new List<int[]>();foreach(var f in polygons){Vector3D center=new();foreach(int v in f)center+=(Vector3D)p[v]/f.Length;int c=p.Count;p.Add((Point3D)center);for(int j=0;j<f.Length;j++)faces.Add(new[]{f[j],Mid(f[j],f[(j+1)%f.Length]),c,Mid(f[(j+f.Length-1)%f.Length],f[j])});}
 return new QuadSubdivision(p.ToArray(),faces.ToArray());
 }
}
