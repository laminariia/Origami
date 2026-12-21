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

        Texture2D Artwork(Kind kind) => kind==Kind.Frog ? madeFrog : kind==Kind.Turtle ? madeTurtle : null;

        Action<float> DressFolded(Kind kind, GameObject model)
        {
            if(!Artwork(kind)) return null;
            bool turtle=kind==Kind.Turtle;
            var paper=turtle ? turtlePaper : frogPaper;
            if(!paper[0])
            {
                string sheet=(turtle ? TurtlePath : portraitPath)+".sheet";
                if(!File.Exists(sheet)) return null;
                try
                {
                    using var reader=new BinaryReader(File.OpenRead(sheet));
                    if(reader.BaseStream.Length!=2*SheetBytes) throw new InvalidDataException();
                    for(int i=0;i<2;i++)
                    {
                        var bytes=reader.ReadBytes(SheetBytes);
                        if(bytes.Length!=SheetBytes) throw new EndOfStreamException();
                        var texture=new Texture2D(PaperInk.Size,PaperInk.Size,TextureFormat.RGBA32,true);
                        texture.wrapMode=TextureWrapMode.Clamp;
                        texture.SetPixelData(bytes,0);
                        texture.Apply();
                        paper[i]=new Material(paperShader) {mainTexture=texture, color=Color.white};
                    }
                }
                catch(Exception e) when (e is IOException || e is UnauthorizedAccessException || e is InvalidDataException)
                {
                    ClearPaper(paper);
                    Say("Рисунок не открылся. Портрет остался в мастерской.");
                    return null;
                }
            }
            foreach(var mesh in model.GetComponentsInChildren<MeshRenderer>()) mesh.enabled=false;
            if(!cutEdge) cutEdge=new Material(paperShader) {color=new Color32(217,215,155,255)};
            return FrogWorkshop.FoldForBattle(model.transform,paper[0],paper[1],cutEdge,
                turtle ? WorkshopTemplates.Turtle.Folds : null);
        }
    }
}
