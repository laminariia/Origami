using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Origami.Runtime.FirstPlayable
{
    // One file per piece. A squad member is the same file with a different suffix,
    // so removal can never leave a second inventory or dangling squad reference.
    public sealed class SavedOrigami
    {
        public const int Width=640,Height=360;
        const int PortraitBytes=Width*Height*3;
        const int LegacyFormat=0x0147524F, Format=0x0247524F, RewardFormat=0x0347524F;
        internal string PendingReward {get;private set;}
        string path;
        long drawingOffset;
        int marks;
        public int Number {get;private set;}
        public string Template {get;private set;}
        public static string DefaultName(int number)=>DefaultName(number,WorkshopTemplates.Frog);
        static string DefaultName(int number,WorkshopTemplate template)=>$"{template.Title} № {number}";
        public string Name {get;private set;}
        public bool Lined {get;private set;}
        public bool Eyes {get;private set;}
        public bool Mouth {get;private set;}
        public bool Drawn=>marks>0;
        public bool InSquad=>path.EndsWith(".squad.fold",StringComparison.Ordinal);
        public Vector4 Front {get;private set;}
        public Vector4 Back {get;private set;}
        public Vector4 Axes {get;private set;}
        public bool Foil=>Front.z>0||Back.z>0;

        static void Vector(BinaryWriter writer,Vector4 v)
        {
            writer.Write(v.x);writer.Write(v.y);writer.Write(v.z);writer.Write(v.w);
        }
        static Vector4 Vector(BinaryReader reader)=>
            new Vector4(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());

        internal static SavedOrigami Save(string folder,int number,WorkshopTemplate template,PaperInk ink,
            Vector4 front,Vector4 back,Vector4 axes,byte[] portrait,string name,string pendingReward=null)
        {
            Directory.CreateDirectory(folder);
            string file=Path.Combine(folder,number+".fold");
            string temp=file+".tmp";
            try
            {
                using(var writer=new BinaryWriter(File.Create(temp)))
                {
                    writer.Write(pendingReward==null?Format:RewardFormat);
                    writer.Write(number);
                    writer.Write(template.Id);
                    writer.Write(string.IsNullOrWhiteSpace(name)?DefaultName(number,template):name.Trim());
                    // The eligibility and final name commit together in the same atomic move.
                    if(pendingReward!=null)writer.Write(pendingReward);
                    writer.Write(ink.Lined);writer.Write(ink.EyesEnabled);writer.Write(ink.MouthEnabled);
                    Vector(writer,front);Vector(writer,back);Vector(writer,axes);
                    long position=writer.BaseStream.Position;
                    writer.Write(0);
                    int count=ink.WriteDrawing(writer);
                    writer.Write(portrait);
                    writer.BaseStream.Position=position;
                    writer.Write(count);
                }
                var piece=Read(temp);
                File.Move(temp,file);
                piece.path=file;
                return piece;
            }
            finally {if(File.Exists(temp))File.Delete(temp);}
        }

        static SavedOrigami Read(string file)
        {
            using var reader=new BinaryReader(File.OpenRead(file));
            var version=reader.ReadInt32();
            if(version!=Format&&version!=LegacyFormat&&version!=RewardFormat)throw new InvalidDataException();
            int number=reader.ReadInt32();
            var id=reader.ReadString();
            var template=WorkshopTemplates.All.FirstOrDefault(t=>t.Id==id)??throw new InvalidDataException();
            var piece=new SavedOrigami {
                path=file,Number=number,Template=id,
                Name=version==LegacyFormat?DefaultName(number,template):reader.ReadString(),
                PendingReward=version==RewardFormat?reader.ReadString():null,
                Lined=reader.ReadBoolean(),Eyes=reader.ReadBoolean(),Mouth=reader.ReadBoolean(),
                Front=Vector(reader),Back=Vector(reader),Axes=Vector(reader),marks=reader.ReadInt32(),
                drawingOffset=reader.BaseStream.Position
            };
            if(piece.marks<0||piece.marks>2*PaperInk.Size*PaperInk.Size||
                reader.BaseStream.Length!=piece.drawingOffset+piece.marks*12+PortraitBytes)
                throw new InvalidDataException();
            return piece;
        }

        internal static List<SavedOrigami> Load(string folder)
        {
            var pieces=new List<SavedOrigami>();
            if(Directory.Exists(folder))
                foreach(string file in Directory.EnumerateFiles(folder,"*.fold"))
                {
                    try {pieces.Add(Read(file));}
                    catch(Exception ex) when(ex is InvalidDataException||ex is EndOfStreamException||ex is FormatException)
                    {Debug.LogWarning("Не удалось прочитать оригами: "+Path.GetFileName(file));}
                }
            pieces.Sort((a,b)=>b.Number.CompareTo(a.Number));
            return pieces;
        }

        public PaperInk ReadPaper()
        {
            using var reader=new BinaryReader(File.OpenRead(path));
            reader.BaseStream.Position=drawingOffset;
            var paper=new PaperInk();
            try
            {
                paper.SetLined(Lined);
                paper.SetFace(Eyes,Mouth);
                if(Template==WorkshopTemplates.Turtle.Id)paper.PrintTurtle();
                paper.ReadDrawing(reader,marks);
                return paper;
            }
            catch {paper.Dispose();throw;}
        }

        internal void LoadPrint(Texture2D target)
        {
            using var reader=new BinaryReader(File.OpenRead(path));
            reader.BaseStream.Seek(-PortraitBytes,SeekOrigin.End);
            var data=reader.ReadBytes(PortraitBytes);
            if(data.Length!=PortraitBytes)throw new EndOfStreamException();
            target.SetPixelData(data,0);
            target.Apply(target.mipmapCount>1,false);
        }

        internal void ToggleSquad()
        {
            var next=Path.Combine(Path.GetDirectoryName(path),Number+(InSquad?".fold":".squad.fold"));
            File.Move(path,next);
            path=next;
        }

        internal void Delete()=>File.Delete(path);
    }
}
