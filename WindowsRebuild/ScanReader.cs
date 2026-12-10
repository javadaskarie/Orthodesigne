using System;
using System.IO;
using System.Text;
using System.Globalization;
using System.Collections.Generic;
using System.Windows.Media.Media3D;
namespace OrthoDesign;
static class ScanReader {
 static double Num(string s)=>double.Parse(s,CultureInfo.InvariantCulture);
 static string[] Parts(string s)=>s.Split((char[]?)null,StringSplitOptions.RemoveEmptyEntries);
 static void Face(MeshGeometry3D m,List<int> ids){for(int i=1;i+1<ids.Count;i++){foreach(int k in new[]{ids[0],ids[i],ids[i+1]}){if(k<0||k>=m.Positions.Count)throw new InvalidDataException("Invalid vertex index");m.TriangleIndices.Add(k);}}}
 public static MeshGeometry3D Load(string path){var m=new MeshGeometry3D();switch(Path.GetExtension(path).ToLowerInvariant()){
 case ".obj": foreach(var line in File.ReadLines(path)){var p=Parts(line);if(p.Length==0)continue;if(p[0]=="v"&&p.Length>=4)m.Positions.Add(new Point3D(Num(p[1]),Num(p[2]),Num(p[3])));if(p[0]=="f"){var ids=new List<int>();for(int i=1;i<p.Length&&!p[i].StartsWith("#");i++){int k=int.Parse(p[i].Split('/')[0]);ids.Add(k<0?m.Positions.Count+k:k-1);}Face(m,ids);}}break;
 case ".stl": using(var r=new BinaryReader(File.OpenRead(path))){if(r.BaseStream.Length>=84){r.ReadBytes(80);uint n=r.ReadUInt32();if(84L+50L*n==r.BaseStream.Length){for(uint i=0;i<n;i++){r.ReadBytes(12);for(int j=0;j<3;j++){m.TriangleIndices.Add(m.Positions.Count);m.Positions.Add(new Point3D(r.ReadSingle(),r.ReadSingle(),r.ReadSingle()));}r.ReadUInt16();}break;}}}foreach(var line in File.ReadLines(path)){var p=Parts(line);if(p.Length==4&&p[0]=="vertex"){m.TriangleIndices.Add(m.Positions.Count);m.Positions.Add(new Point3D(Num(p[1]),Num(p[2]),Num(p[3])));}}break;
 case ".ply": Ply(path,m);break;
 default:throw new InvalidDataException("Unsupported scan format");}return m;}
 static string Line(BinaryReader r){var b=new List<byte>();while(true){int x=r.BaseStream.ReadByte();if(x<0)throw new EndOfStreamException();if(x==10)break;if(x!=13)b.Add((byte)x);}return Encoding.ASCII.GetString(b.ToArray());}
 static void Ply(string path,MeshGeometry3D m){using var r=new BinaryReader(File.OpenRead(path));if(Line(r)!="ply")throw new InvalidDataException("Invalid PLY");string format="";var elements=new List<(string name,int count,List<string[]> props)>();while(true){var p=Parts(Line(r));if(p.Length==0)continue;if(p[0]=="end_header")break;if(p[0]=="format")format=p[1];if(p[0]=="element")elements.Add((p[1],int.Parse(p[2]),new List<string[]>()));if(p[0]=="property")elements[elements.Count-1].props.Add(p);}
 bool ascii=format=="ascii";bool big=format=="binary_big_endian";if(!ascii&&!big&&format!="binary_little_endian")throw new InvalidDataException("Unsupported PLY encoding");
 foreach(var el in elements){for(int i=0;i<el.count;i++){string[] tokens=ascii?Parts(Line(r)):Array.Empty<string>();int at=0;double Read(string type){if(ascii)return Num(tokens[at++]);int n=type switch{"char" or "uchar" or "int8" or "uint8"=>1,"short" or "ushort" or "int16" or "uint16"=>2,"int" or "uint" or "int32" or "uint32" or "float" or "float32"=>4,"double" or "float64"=>8,_=>throw new InvalidDataException("Unsupported PLY property")};byte[] b=r.ReadBytes(n);if(b.Length!=n)throw new EndOfStreamException();if(big)Array.Reverse(b);return type switch{"char" or "int8"=>(sbyte)b[0],"uchar" or "uint8"=>b[0],"short" or "int16"=>BitConverter.ToInt16(b),"ushort" or "uint16"=>BitConverter.ToUInt16(b),"int" or "int32"=>BitConverter.ToInt32(b),"uint" or "uint32"=>BitConverter.ToUInt32(b),"float" or "float32"=>BitConverter.ToSingle(b),_=>BitConverter.ToDouble(b)};}
 double x=0,y=0,z=0;foreach(var p in el.props){if(p[1]=="list"){int count=checked((int)Read(p[2]));if(count<0||count>1000000)throw new InvalidDataException("Invalid PLY list");var ids=new List<int>();for(int j=0;j<count;j++){double v=Read(p[3]);if(el.name=="face"&&(p[4]=="vertex_indices"||p[4]=="vertex_index"))ids.Add((int)v);}if(ids.Count>0)Face(m,ids);}else{double v=Read(p[1]);if(p[2]=="x")x=v;if(p[2]=="y")y=v;if(p[2]=="z")z=v;}}if(el.name=="vertex")m.Positions.Add(new Point3D(x,y,z));}}}
}