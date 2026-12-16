using System;
namespace OrthoDesign;
internal static class InfillPatterns {
 internal enum Pattern { Solid, Honeycomb, Grid, Cubic, Zigzag }
 static double Wrap(double x)=>x-Math.Floor(x+0.5);
 static double Line(double x)=>Math.Abs(Wrap(x));
 // Periodic distance-like fields in normalized cell coordinates.
 internal static double Field(Pattern pattern,double x,double y,double z){
 switch(pattern){
 case Pattern.Solid:return 0;
 case Pattern.Grid:return Math.Min(Line(x),Line(y));
 case Pattern.Cubic:return Math.Min(Math.Sqrt(Line(x)*Line(x)+Line(y)*Line(y)),Math.Min(Math.Sqrt(Line(y)*Line(y)+Line(z)*Line(z)),Math.Sqrt(Line(z)*Line(z)+Line(x)*Line(x))));
 case Pattern.Zigzag:return Line(y-0.5*Math.Abs(Wrap(x))*2);
 case Pattern.Honeycomb:
 double best=double.PositiveInfinity;
 // Hexagon tiling: nearest boundary of regular hexagonal cells.
 double h=Math.Sqrt(3);
 x*=2;y*=2;x-=3*Math.Floor(x/3);y-=h*Math.Floor(y/h);
 int col=(int)Math.Floor(x/1.5);
 for(int i=col-1;i<=col+1;i++){
 double cx=1.5*i,shift=h*.5*(i&1);int row=(int)Math.Floor((y-shift)/h);
 for(int j=row-1;j<=row+1;j++){
 double cy=h*j+shift;
 for(int k=0;k<6;k++){
 double a=k*Math.PI/3,b=(k+1)*Math.PI/3;
 double ax=cx+Math.Cos(a),ay=cy+Math.Sin(a),bx=cx+Math.Cos(b),by=cy+Math.Sin(b);
 double dx=bx-ax,dy=by-ay,t=Math.Clamp(((x-ax)*dx+(y-ay)*dy)/(dx*dx+dy*dy),0,1);
 best=Math.Min(best,Math.Sqrt(Math.Pow(x-ax-t*dx,2)+Math.Pow(y-ay-t*dy,2))*.5);
 }
 }}
 return best;
 default:throw new ArgumentOutOfRangeException(nameof(pattern));
 }}
 // Calibrate threshold from sampled field values; approximate volume fraction.
 internal static double Threshold(Pattern pattern,double density){
 if(!double.IsFinite(density)||density<1||density>100)throw new ArgumentOutOfRangeException(nameof(density));
 if(pattern==Pattern.Solid||density==100)return double.PositiveInfinity;
 const int n=32;var samples=new double[n*n*n];int k=0;
 double sx=pattern==Pattern.Honeycomb?1.5:1,sy=pattern==Pattern.Honeycomb?Math.Sqrt(3)/2:1;
 for(int z=0;z<n;z++)for(int y=0;y<n;y++)for(int x=0;x<n;x++)samples[k++]=Field(pattern,(x+0.5)*sx/n,(y+0.5)*sy/n,(z+0.5)/n);
 Array.Sort(samples);return samples[Math.Clamp((int)Math.Ceiling(samples.Length*density/100)-1,0,samples.Length-1)];
 }
 internal static bool Contains(Pattern pattern,double x,double y,double z,double cellSize,double threshold){
 if(!double.IsFinite(cellSize)||cellSize<=0)throw new ArgumentOutOfRangeException(nameof(cellSize));
 return Field(pattern,x/cellSize,y/cellSize,z/cellSize)<=threshold;
 }
}
