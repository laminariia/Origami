using System;
using System.IO;
using Origami.Core.Dice;
using Origami.Runtime.FirstPlayable;
using UnityEngine;

namespace Origami.Runtime.Dice
{
    public sealed partial class ChapterGame
    {
        const int SheetBytes = PaperInk.Size*PaperInk.Size*4;
        readonly Material[] frogPaper = new Material[2], turtlePaper = new Material[2];
        readonly Material[] cranePaper=new Material[2],lionPaper=new Material[2],helperPaper=new Material[2];
        Material cutEdge;
        Action<float> pressFrog;
        string FoldPath => portraitPath+".sheet";

        static void SaveArtwork(string path, Texture2D portrait, PaperInk ink)
        {
            ink.Apply();
            string sheetPath=path+".sheet";
            string print=path+".tmp", sheet=sheetPath+".tmp", backup=path+".bak";
            try
            {
                File.WriteAllBytes(print,portrait.GetRawTextureData());
                using(var writer=new BinaryWriter(File.Create(sheet)))
                {
                    writer.Write(ink.Texture(true).GetRawTextureData());
                    writer.Write(ink.Texture(false).GetRawTextureData());
                }

                // Both files belong to one figure. Restore the map portrait if the sheet cannot be installed.
                bool replacing=File.Exists(path);
                if(replacing) File.Replace(print,path,backup);
                else File.Move(print,path);
                try
                {
                    if(File.Exists(sheetPath)) File.Replace(sheet,sheetPath,null);
                    else File.Move(sheet,sheetPath);
                }
                catch
                {
                    if(replacing) File.Replace(backup,path,null);
                    else File.Delete(path);
                    throw;
                }
                if(replacing) File.Delete(backup);
            }
            finally
            {
                if(File.Exists(print)) File.Delete(print);
                if(File.Exists(sheet)) File.Delete(sheet);
            }
        }

        void ClearSheet()
        {
            pressFrog=null;
            if(cutEdge) Destroy(cutEdge);
            cutEdge=null;
            ClearPaper(frogPaper);
            ClearPaper(turtlePaper);
            ClearPaper(cranePaper);
            ClearPaper(lionPaper);
            ClearPaper(helperPaper);
        }

        static void ClearPaper(Material[] paper)
        {
            for(int i=0;i<paper.Length;i++)
                if(paper[i])
                {
                    Destroy(paper[i].mainTexture);
                    Destroy(paper[i]);
                    paper[i]=null;
                }
        }

        Texture2D Artwork(Kind kind) => kind switch {
            Kind.Frog=>madeFrog,Kind.Turtle=>madeTurtle,Kind.Crane=>madeCrane,Kind.Lion=>madeLion,
            Kind.Helper=>madeHelper,_=>null
        };

        Action<float> DressFolded(Kind kind, GameObject model)
        {
            if(!Artwork(kind)&&kind!=Kind.Helper) return null;
            var paper=kind switch {Kind.Turtle=>turtlePaper,Kind.Crane=>cranePaper,Kind.Lion=>lionPaper,
                Kind.Helper=>helperPaper,_=>frogPaper};
            if(!paper[0]&&Artwork(kind))
            {
                try
                {
                    var hero=run.party.Find(f=>f.kind==kind);
                    var work=run.works.Find(w=>w.number==hero.work);
                    var piece=work==null?null:SavedOrigami.LoadWork(AlbumFolder,run,work);
                    string sheet=(kind==Kind.Turtle?TurtlePath:portraitPath)+".sheet";
                    if(piece==null && !File.Exists(sheet))return null;
                    using var ink=piece?.ReadPaper();
                    using var reader=piece==null?new BinaryReader(File.OpenRead(sheet)):null;
                    if(reader!=null && reader.BaseStream.Length!=2*SheetBytes) throw new InvalidDataException();
                    for(int i=0;i<2;i++)
                    {
                        var bytes=ink==null?reader.ReadBytes(SheetBytes):ink.Texture(i==0).GetRawTextureData();
                        if(bytes.Length!=SheetBytes) throw new EndOfStreamException();
                        var texture=new Texture2D(PaperInk.Size,PaperInk.Size,TextureFormat.RGBA32,true);
                        texture.wrapMode=TextureWrapMode.Clamp;
                        texture.SetPixelData(bytes,0);
                        texture.Apply();
                        var stock=piece?.Foil==true?Shader.Find("Origami/Pressed paper"):null;
                        paper[i]=new Material(stock?stock:paperShader) {mainTexture=texture, color=Color.white};
                        if(stock)
                        {
                            paper[i].SetTexture("_Foil",Resources.Load<Texture2D>("OrigamiFoil"));
                            paper[i].SetVector("_Axes",piece.Axes);
                            paper[i].SetVector("_Stamp",i==0?piece.Front:piece.Back);
                        }
                    }
                }
                catch(Exception e) when (e is IOException || e is UnauthorizedAccessException || e is InvalidDataException)
                {
                    ClearPaper(paper);
                    Say("Рисунок не открылся. Портрет остался в мастерской.");
                    if(kind!=Kind.Helper)return null;
                }
            }
            // The helper has no prefab to fall back to when its saved drawing is missing.
            if(!paper[0])
            {
                using var blank=new PaperInk(Kind.Helper);
                blank.SetFace(false,true);
                blank.Apply();
                for(int i=0;i<2;i++)
                    paper[i]=new Material(paperShader){mainTexture=Instantiate(blank.Texture(i==0)),color=Color.white};
            }
            foreach(var mesh in model.GetComponentsInChildren<MeshRenderer>()) mesh.enabled=false;
            if(!cutEdge) cutEdge=new Material(paperShader) {color=new Color32(217,215,155,255)};
            return FrogWorkshop.FoldForBattle(model.transform,paper[0],paper[1],cutEdge,
                WorkshopTemplates.For(kind).Folds);
        }
    }
}
