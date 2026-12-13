using System;
using System.Windows;
namespace OrthoDesign;
internal enum CleanShape { Line, Circle, Rectangle, Diamond }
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
}
