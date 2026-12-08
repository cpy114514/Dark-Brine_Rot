using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using UnityEngine;

// The supplied Blender 2.79 file needs its original object matrices during conversion.
public sealed class ChairLiftSourceReader
{
    public sealed class Field { public string type, name; public int offset, size; }
    public sealed class Block { public string code; public int offset, length, dna, count; public ulong address; }
    readonly byte[] bytes;
    readonly int pointerSize;
    readonly List<string> names = new List<string>(), types = new List<string>();
    readonly List<int> lengths = new List<int>();
    readonly List<List<Field>> structures = new List<List<Field>>();
    readonly List<int> structureTypes = new List<int>();
    public readonly List<Block> blocks = new List<Block>();

    public ChairLiftSourceReader(string path)
    {
        bytes = File.ReadAllBytes(path);
        if (bytes[0] == 31 && bytes[1] == 139)
        {
            using var input = new GZipStream(new MemoryStream(bytes), CompressionMode.Decompress);
            using var output = new MemoryStream();
            input.CopyTo(output);
            bytes = output.ToArray();
        }
        if (Encoding.ASCII.GetString(bytes, 0, 7) != "BLENDER") throw new InvalidDataException("Not a Blender file.");
        pointerSize = bytes[7] == (byte)'_' ? 4 : 8;
        if (bytes[8] != (byte)'v') throw new NotSupportedException("Big-endian Blender files are not supported.");
        int p = 12;
        while (p + 16 + pointerSize <= bytes.Length)
        {
            var block = new Block { code = Encoding.ASCII.GetString(bytes,p,4).TrimEnd('\0'), length=I(p+4),
                address=pointerSize==8 ? BitConverter.ToUInt64(bytes,p+8) : BitConverter.ToUInt32(bytes,p+8),
                dna=I(p+8+pointerSize), count=I(p+12+pointerSize), offset=p+16+pointerSize };
            blocks.Add(block); p=block.offset+block.length;
            if (block.code=="ENDB") break;
        }
        var dna=blocks.First(b=>b.code=="DNA1");
        p=dna.offset+8;
        int count=I(p);p+=4;
        for(int i=0;i<count;i++) names.Add(ReadString(ref p));
        p=Align(p);
        p+=4;count=I(p);p+=4;
        for(int i=0;i<count;i++) types.Add(ReadString(ref p));
        p=Align(p);p+=4;
        for(int i=0;i<count;i++){lengths.Add(U(p));p+=2;}
        p=Align(p);p+=4;count=I(p);p+=4;
        for(int i=0;i<count;i++)
        {
            int type=U(p), fields=U(p+2);p+=4;
            structureTypes.Add(type);
            var entries=new List<Field>();int offset=0;
            for(int f=0;f<fields;f++)
            {
                int ft=U(p),fn=U(p+2);p+=4;
                string fieldName=names[fn];
                int n=1;
                foreach(System.Text.RegularExpressions.Match match in System.Text.RegularExpressions.Regex.Matches(fieldName,@"\[(\d+)\]"))
                    n*=int.Parse(match.Groups[1].Value);
                int size=(fieldName.Contains("*") ? pointerSize : lengths[ft])*n;
                entries.Add(new Field{type=types[ft],name=fieldName,offset=offset,size=size});
                offset+=size;
            }
            structures.Add(entries);
        }
    }
    int I(int p)=>BitConverter.ToInt32(bytes,p);
    int U(int p)=>BitConverter.ToUInt16(bytes,p);
    int Align(int p)=>(p+3)&~3;
    string ReadString(ref int p){int start=p;while(bytes[p]!=0)p++;string s=Encoding.UTF8.GetString(bytes,start,p-start);p++;return s;}
    public List<Field> Fields(string type)=>structures[structureTypes.FindIndex(t=>types[t]==type)];
    int Offset(string type,string name)=>Fields(type).First(f=>f.name==name || f.name.TrimStart('*')==name).offset;
    public object Inspect()=>new {version=Encoding.ASCII.GetString(bytes,9,3),pointerSize,
        objectFields=Fields("Object").Where(f=>f.name=="id" || f.name.Contains("mat") || f.name.StartsWith("loc") || f.name.StartsWith("rot") || f.name.StartsWith("size")).ToArray(),
        objects=Objects().Select(o=>new {o.name,position=o.matrix.GetColumn(3).ToString(),scale=o.matrix.lossyScale.ToString()}).ToArray()};
    public sealed class SourceObject { public string name; public Matrix4x4 matrix; }
    public List<SourceObject> Objects()
    {
        int index=structureTypes.FindIndex(t=>types[t]=="Object");
        int matrixOffset=Offset("Object","obmat[4][4]");
        int nameOffset=Offset("Object","id")+Offset("ID","name[66]");
        var result=new List<SourceObject>();
        foreach(var b in blocks.Where(b=>b.dna==index && b.code!="DNA1"))
        for(int n=0;n<b.count;n++)
        {
            int at=b.offset+n*lengths[structureTypes[index]];
            int end=at+nameOffset;while(end<at+nameOffset+66 && bytes[end]!=0)end++;
            string name=Encoding.UTF8.GetString(bytes,at+nameOffset+2,Math.Max(0,end-at-nameOffset-2));
            var matrix=new Matrix4x4();
            for(int column=0;column<4;column++)for(int row=0;row<4;row++)
                matrix[row,column]=BitConverter.ToSingle(bytes,at+matrixOffset+(column*4+row)*4);
            result.Add(new SourceObject{name=name,matrix=matrix});
        }
        return result;
    }
}
