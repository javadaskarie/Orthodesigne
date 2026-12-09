package com.orthodesign;
import java.util.*;
final class MeshSection {
 static ArrayList<float[][]> intersect(Scan mesh,int axis,float position){
 if(axis<0||axis>2||!Float.isFinite(position))throw new IllegalArgumentException("Invalid section plane");
 ArrayList<float[][]> result=new ArrayList<>();
 for(int[] f:mesh.faces){for(int j=1;j+1<f.length;j++){float[][] p={mesh.points.get(f[0]),mesh.points.get(f[j]),mesh.points.get(f[j+1])};ArrayList<float[]> hits=new ArrayList<>(3);
 boolean coplanar=true;for(float[] q:p)if(q[axis]!=position)coplanar=false;if(coplanar)continue;
 for(int k=0;k<3;k++){float[] a=p[k],b=p[(k+1)%3];double da=(double)a[axis]-position,db=(double)b[axis]-position;if(da==0)add(hits,a.clone());if((da<0&&db>0)||(da>0&&db<0)){double t=da/(da-db);float[] q=new float[3];for(int d=0;d<3;d++)q[d]=(float)(a[d]+t*((double)b[d]-a[d]));q[axis]=position;add(hits,q);}}
 if(hits.size()==2)result.add(new float[][]{hits.get(0),hits.get(1)});
 }}return result;
 }
 private static void add(ArrayList<float[]> hits,float[] p){for(float[] q:hits)if(Arrays.equals(p,q))return;hits.add(p);}
}
