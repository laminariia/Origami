using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Origami.Core.Dice;
using UnityEngine;

namespace Origami.Runtime.FirstPlayable
{
    // Free play keeps its numbered files. Chapter editions become visible only
    // when the journey pointing to the new file has been committed.
    public sealed class SavedOrigami
    {
        public const int Width=640,Height=360;
        const int PortraitBytes=Width*Height*3,CutoutBytes=384*384*4;
        const int AlbumFormat=0x0447524F;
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
        public PaperStock Stock {get;private set;}
        public bool Lined=>Stock==PaperStock.Lined;
        public Sticker Stickers {get;private set;}
        public WorkshopTemplate Scheme {get;private set;}
        internal Figure Hero {get;private set;}
        internal bool LegacyHero=>path==null;
        internal bool HasCutout {get;private set;}
        readonly Vector3[] badges=new Vector3[3];
        string legacySheet;
        internal bool HasLegacyDrawing=>legacySheet!=null&&File.Exists(legacySheet)&&
            new FileInfo(legacySheet).Length==2*PaperInk.Size*PaperInk.Size*4;
        public bool Eyes {get;private set;}
        public bool Mouth {get;private set;}
        public bool Drawn=>marks>0;
        public bool InSquad=>HasCutout||LegacyHero?Hero?.active==true:path.EndsWith(".squad.fold",StringComparison.Ordinal);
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
            Vector4 front,Vector4 back,Vector4 axes,byte[] portrait,string name,string pendingReward=null,
            SavedOrigami replace=null,Work edition=null,byte[] cutout=null,bool linked=false)
        {
            Directory.CreateDirectory(folder);
            bool album=edition!=null;
            if(album!=(cutout!=null)||album&&cutout.Length!=CutoutBytes||portrait.Length!=PortraitBytes)
                throw new InvalidDataException();
            string file=album?FileName(folder,edition,linked):replace?.path??Path.Combine(folder,number+".fold");
            string temp=file+".tmp";
            try
            {
                using(var writer=new BinaryWriter(File.Create(temp)))
                {
                    writer.Write(AlbumFormat);
                    writer.Write(number);
                    writer.Write(template.Id);
                    writer.Write(string.IsNullOrWhiteSpace(name)?DefaultName(number,template):name.Trim());
                    // The eligibility and final name commit together in the same atomic move.
                    writer.Write(pendingReward??"");
                    writer.Write(album);
                    writer.Write((byte)ink.Stock);
                    foreach(var type in PaperInk.Types)Vector(writer,ink.Position(type));
                    writer.Write(ink.EyesEnabled);writer.Write(ink.MouthEnabled);
                    Vector(writer,front);Vector(writer,back);Vector(writer,axes);
                    long position=writer.BaseStream.Position;
                    writer.Write(0);
                    int count=ink.WriteDrawing(writer);
                    if(album)writer.Write(cutout);
                    writer.Write(portrait);
                    writer.BaseStream.Position=position;
                    writer.Write(count);
                    writer.Flush();
                    ((FileStream)writer.BaseStream).Flush(true);
                }
                var piece=Read(temp);
                if(replace!=null&&!album)File.Replace(temp,file,null);
                else File.Move(temp,file);
                piece.path=file;
                return piece;
            }
            finally {if(File.Exists(temp))File.Delete(temp);}
        }

        static SavedOrigami Read(string file)
        {
            using var reader=new BinaryReader(File.OpenRead(file));
            var version=reader.ReadInt32();
            if(version!=Format&&version!=LegacyFormat&&version!=RewardFormat&&version!=AlbumFormat)throw new InvalidDataException();
            int number=reader.ReadInt32();
            var id=reader.ReadString();
            var template=WorkshopTemplates.All.FirstOrDefault(t=>t.Id==id)??throw new InvalidDataException();
            var piece=new SavedOrigami {
                path=file,Number=number,Template=id,Scheme=template,
                Name=version==LegacyFormat?DefaultName(number,template):reader.ReadString(),
                PendingReward=version==RewardFormat||version==AlbumFormat?reader.ReadString():null
            };
            if(version==AlbumFormat)
            {
                piece.HasCutout=reader.ReadBoolean();
                piece.Stock=(PaperStock)reader.ReadByte();
                for(int i=0;i<PaperInk.Types.Length;i++)
                {
                    Vector3 pos=Vector(reader);
                    piece.badges[i]=pos;
                    if(pos==Vector3.zero)continue;
                    if(!(pos.x>=0&&pos.x<=1&&pos.y>=0&&pos.y<=1)||Mathf.Abs(pos.z)!=1)
                        throw new InvalidDataException();
                    piece.Stickers|=PaperInk.Types[i];
                }
            }
            else piece.Stock=reader.ReadBoolean()?PaperStock.Lined:PaperStock.Plain;
            piece.Eyes=reader.ReadBoolean();piece.Mouth=reader.ReadBoolean();
            piece.Front=Vector(reader);piece.Back=Vector(reader);piece.Axes=Vector(reader);
            piece.marks=reader.ReadInt32();
            piece.drawingOffset=reader.BaseStream.Position;
            if(number<=0||!PaperRules.Valid(piece.Stock,piece.Stickers)||
                piece.marks<0||piece.marks>2*PaperInk.Size*PaperInk.Size||
                reader.BaseStream.Length!=piece.drawingOffset+piece.marks*12+PortraitBytes+(piece.HasCutout?CutoutBytes:0))
                throw new InvalidDataException();
            return piece;
        }

        static string FileName(string folder,Work work,bool linked)
        {
            if(!Guid.TryParseExact(work.edition,"N",out _))throw new InvalidDataException();
            return Path.Combine(folder,work.edition+(linked?".squad.fold":".fold"));
        }

        internal static SavedOrigami LoadWork(string folder,Journey run,Work work)
        {
            string file=FileName(folder,work,true);
            var piece=Read(File.Exists(file)?file:FileName(folder,work,false));
            if(!piece.HasCutout||piece.Number!=work.number||piece.Scheme.Kind!=work.kind||
                piece.Stock!=work.paper||piece.Stickers!=work.stickers)throw new InvalidDataException();
            piece.Hero=run.Owner(work.number);
            return piece;
        }

        internal byte[] Cutout()
        {
            using var reader=new BinaryReader(File.OpenRead(path));
            reader.BaseStream.Seek(-PortraitBytes-CutoutBytes,SeekOrigin.End);
            var data=reader.ReadBytes(CutoutBytes);
            if(data.Length!=CutoutBytes)throw new EndOfStreamException();
            return data;
        }

        internal static List<SavedOrigami> Album(string folder,Journey run,string oldPortrait,out int missing)
        {
            var pieces=new List<SavedOrigami>();
            missing=0;
            foreach(var work in run.works)
            {
                try {pieces.Add(LoadWork(folder,run,work));}
                catch(Exception e) when(e is IOException||e is InvalidDataException||e is UnauthorizedAccessException||e is FormatException)
                {
                    missing++;
                    Debug.LogWarning("Не удалось открыть работу № "+work.number);
                }
            }
            pieces.Sort((a,b)=>b.Number.CompareTo(a.Number));
            if(oldPortrait!=null)
                foreach(var f in run.party)
                {
                    if(f.work!=0)continue;
                    var template=WorkshopTemplates.For(f.kind);
                    if(template==null)continue;
                    string legacy=f.kind==Kind.Frog?oldPortrait:
                        f.kind==Kind.Turtle&&!string.IsNullOrEmpty(f.nickname)?oldPortrait+".turtle":null;
                    pieces.Add(new SavedOrigami {
                        Hero=f,Number=-1-(int)f.kind,Scheme=template,Template=template.Id,
                        Name=f.Name,Stock=f.paper,Eyes=f.kind==Kind.Frog,legacySheet=legacy==null?null:legacy+".sheet"
                    });
                }
            return pieces;
        }

        internal static List<SavedOrigami> Load(string folder)
        {
            var pieces=new List<SavedOrigami>();
            if(Directory.Exists(folder))
                foreach(string file in Directory.EnumerateFiles(folder,"*.fold"))
                {
                    try {var piece=Read(file);if(!piece.HasCutout)pieces.Add(piece);}
                    catch(Exception ex) when(ex is InvalidDataException||ex is EndOfStreamException||ex is FormatException)
                    {Debug.LogWarning("Не удалось прочитать оригами: "+Path.GetFileName(file));}
                }
            pieces.Sort((a,b)=>b.Number.CompareTo(a.Number));
            return pieces;
        }

        public PaperInk ReadPaper()
        {
            var paper=new PaperInk(Scheme.Kind);
            try
            {
                paper.SetStock(Stock);
                paper.SetFace(Eyes,Mouth);
                if(LegacyHero)
                {
                    if(HasLegacyDrawing)
                        paper.ImportFlat(File.ReadAllBytes(legacySheet));
                    else paper.Apply();
                }
                else
                {
                    using var reader=new BinaryReader(File.OpenRead(path));
                    reader.BaseStream.Position=drawingOffset;
                    for(int i=0;i<badges.Length;i++)
                        if(badges[i]!=Vector3.zero)paper.Place(PaperInk.Types[i],badges[i]);
                    paper.ReadDrawing(reader,marks);
                }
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
