package com.orthodesign;
import java.util.*;
final class ShellGeometry {
 interface Field { float value(float[] p); }
 static Field gradient(float[] a,float[] b,float start,float end,boolean smooth){
 final float[] origin=a.clone(), direction={b[0]-a[0],b[1]-a[1],b[2]-a[2]};
 final double length=(double)direction[0]*direction[0]+(double)direction[1]*direction[1]+(double)direction[2]*direction[2];
 if(!(length>0)||!Double.isFinite(length)||!Float.isFinite(start)||!Float.isFinite(end))throw new IllegalArgumentException("Invalid gradient");
 return p->{double t=((p[0]-origin[0])*direction[0]+(p[1]-origin[1])*direction[1]+(p[2]-origin[2])*direction[2])/length;t=Math.max(0,Math.min(1,t));if(smooth)t=t*t*(3-2*t);return (float)(start+(end-start)*t);};
 }
 static Scan build(Scan source, BitSet hidden,float offset,float thickness){return build(source,hidden,p->offset,p->thickness,p->0);}
 static Scan build(Scan source, BitSet hidden,Field offset,Field thickness,Field depth){

 Scan mesh=new Scan();Map<String,Integer> weld=new HashMap<>();int[] map=new int[source.points.size()];
 for(int i=0;i<map.length;i++){float[] p=source.points.get(i);String k=Arrays.toString(p);Integer j=weld.get(k);if(j==null){j=mesh.points.size();weld.put(k,j);mesh.add(p[0],p[1],p[2]);}map[i]=j;}
 Map<Long,int[]> edges=new HashMap<>();float[][] normals=new float[mesh.points.size()][3];ArrayList<int[]> triangles=new ArrayList<>();
 for(int[] f:source.faces){boolean skip=false;for(int v:f)if(v<0||v>=map.length||hidden.get(v)){skip=true;break;}if(skip)continue;
 for(int j=1;j+1<f.length;j++){int a=map[f[0]],b=map[f[j]],c=map[f[j+1]];if(a==b||b==c||c==a)continue;float[] p=mesh.points.get(a),q=mesh.points.get(b),r=mesh.points.get(c);float x=q[0]-p[0],y=q[1]-p[1],z=q[2]-p[2],u=r[0]-p[0],v=r[1]-p[1],w=r[2]-p[2];float[] n={y*w-z*v,z*u-x*w,x*v-y*u};if(n[0]==0&&n[1]==0&&n[2]==0)continue;int[] t={a,b,c};triangles.add(t);for(int k=0;k<3;k++){for(int d=0;d<3;d++)normals[t[k]][d]+=n[d];int h=t[k],l=t[(k+1)%3];long key=((long)Math.min(h,l)<<32)|(Math.max(h,l)&0xffffffffL);int[] e=edges.get(key);if(e==null)edges.put(key,new int[]{h,l,1});else{if(++e[2]>2)throw new IllegalArgumentException("Non-manifold edge");if(e[0]==h)throw new IllegalArgumentException("Inconsistent face winding");}}}}
 if(triangles.isEmpty())throw new IllegalArgumentException("Surface mesh required");
 Scan out=new Scan();int count=mesh.points.size();for(int layer=0;layer<2;layer++){for(int i=0;i<count;i++){float[] p=mesh.points.get(i),n=normals[i];float o=offset.value(p),t=thickness.value(p),d=depth.value(p);if(!Float.isFinite(o)||!Float.isFinite(t)||!Float.isFinite(d)||t<=0)throw new IllegalArgumentException("Invalid local shell dimensions");float distance=o+d+layer*t;double len=Math.sqrt((double)n[0]*n[0]+(double)n[1]*n[1]+(double)n[2]*n[2]);if(len==0)out.add(p[0],p[1],p[2]);else out.add((float)(p[0]+distance*n[0]/len),(float)(p[1]+distance*n[1]/len),(float)(p[2]+distance*n[2]/len));}}
 for(int[] t:triangles){out.faces.add(new int[]{t[2],t[1],t[0]});out.faces.add(new int[]{t[0]+count,t[1]+count,t[2]+count});}
 for(int[] e:edges.values())if(e[2]==1){int a=e[0],b=e[1];out.faces.add(new int[]{a,b,b+count});out.faces.add(new int[]{a,b+count,a+count});}return out;
 }
}
