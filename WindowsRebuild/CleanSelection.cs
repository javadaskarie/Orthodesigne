using System;
using System.Windows;
namespace OrthoDesign;
internal enum CleanShape { Line, Circle, Rectangle, Diamond, Polygon, Lasso, Brush }
internal static class CleanSelection {
 public static bool Contains(CleanShape shape, Point point, Point center, double width, double height) {
 if(width<=0 || height<=0)return false;
 double x=Math.Abs(point.X-center.X)/(width/2), y=Math.Abs(point.Y-center.Y)/(height/2);
 return shape switch { CleanShape.Circle=>x*x+y*y<=1, CleanShape.Diamond=>x+y<=1, _=>x<=1&&y<=1 };
 }
 public static bool NearLine(Point p, Point a, Point b, double thickness) {
 if(thickness<=0)return false;
 Vector d=b-a; double t=d.LengthSquared>0?Math.Clamp(Vector.Multiply(p-a,d)/d.LengthSquared,0,1):0;
 return (p-(a+d*t)).LengthSquared<=thickness*thickness/4;
 }
 public static bool InPolygon(Point p, System.Collections.Generic.IReadOnlyList<Point> vertices) {
 if(vertices.Count<3)return false;
 bool inside=false;
 for(int i=0,j=vertices.Count-1;i<vertices.Count;j=i++){
 var a=vertices[i];var b=vertices[j];
 if(NearLine(p,a,b,0.000001))return true;
 if((a.Y>p.Y)!=(b.Y>p.Y) && p.X<(b.X-a.X)*(p.Y-a.Y)/(b.Y-a.Y)+a.X)inside=!inside;
 }
 return inside;
 }
 public static bool OnCutSide(Point p,Point a,Point b,bool reverse=false){
 var d=b-a;if(d.LengthSquared<1e-12)return false;
 double cross=d.X*(p.Y-a.Y)-d.Y*(p.X-a.X);
 return reverse?cross<=0:cross>=0;
 }
 public static bool InBrush(Point p,System.Collections.Generic.IReadOnlyList<Point> stroke,double diameter){
 if(diameter<=0||stroke.Count==0)return false;
 if(stroke.Count==1)return (p-stroke[0]).LengthSquared<=diameter*diameter/4;
 for(int i=1;i<stroke.Count;i++)if(NearLine(p,stroke[i-1],stroke[i],diameter))return true;
 return false;
 }
}
