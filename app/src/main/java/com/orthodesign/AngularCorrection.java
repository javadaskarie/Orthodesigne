package com.orthodesign;
final class AngularCorrection {
 // Plane normal axis and rotation axis are expressed in model coordinates.
 static Scan apply(Scan source,int planeAxis,float position,boolean positiveSide,float[] pivot,float[] rotationAxis,float degrees,float width){
 if(planeAxis<0||planeAxis>2||pivot.length!=3||rotationAxis.length!=3||!Float.isFinite(position)||!Float.isFinite(degrees)||!Float.isFinite(width)||width<=0)throw new IllegalArgumentException("Invalid correction");
 for(int i=0;i<3;i++)if(!Float.isFinite(pivot[i])||!Float.isFinite(rotationAxis[i]))throw new IllegalArgumentException("Invalid pivot or axis");
 double len=Math.sqrt((double)rotationAxis[0]*rotationAxis[0]+(double)rotationAxis[1]*rotationAxis[1]+(double)rotationAxis[2]*rotationAxis[2]);if(!(len>0))throw new IllegalArgumentException("Rotation axis required");
 double x=rotationAxis[0]/len,y=rotationAxis[1]/len,z=rotationAxis[2]/len;
 Scan out=new Scan();
 for(float[] p:source.points){double d=(p[planeAxis]-position)*(positiveSide?1:-1);if(d<=0){out.add(p[0],p[1],p[2]);continue;}double t=Math.min(1,d/width);t=t*t*(3-2*t);double a=Math.toRadians(degrees)*t,c=Math.cos(a),s=Math.sin(a);double u=p[0]-pivot[0],v=p[1]-pivot[1],w=p[2]-pivot[2],dot=x*u+y*v+z*w;
 out.add((float)(pivot[0]+u*c+(y*w-z*v)*s+x*dot*(1-c)),(float)(pivot[1]+v*c+(z*u-x*w)*s+y*dot*(1-c)),(float)(pivot[2]+w*c+(x*v-y*u)*s+z*dot*(1-c)));}
 for(int[] f:source.faces)out.faces.add(f.clone());out.colors.addAll(source.colors);return out;
 }
}
