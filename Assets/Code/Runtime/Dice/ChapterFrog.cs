using System;
using System.IO;
using Origami.Runtime.FirstPlayable;
using UnityEngine;

namespace Origami.Runtime.Dice
{
    public sealed partial class ChapterGame
    {
        const int SheetBytes = PaperInk.Size*PaperInk.Size*4;
        readonly Material[] frogPaper = new Material[2];
        Material cutEdge;
        Action<float> pressFrog;
        string FoldPath => portraitPath+".sheet";

        void SaveArtwork(Texture2D portrait, PaperInk ink)
        {
            ink.Apply();
            string print=portraitPath+".tmp", sheet=FoldPath+".tmp", backup=portraitPath+".bak";
            try
            {
                File.WriteAllBytes(print,portrait.GetRawTextureData());
                using(var writer=new BinaryWriter(File.Create(sheet)))
                {
                    writer.Write(ink.Texture(true).GetRawTextureData());
                    writer.Write(ink.Texture(false).GetRawTextureData());
                }

                // Both files belong to one frog. Restore the map portrait if the sheet cannot be installed.
                bool replacing=File.Exists(portraitPath);
                if(replacing) File.Replace(print,portraitPath,backup);
                else File.Move(print,portraitPath);
                try
                {
                    if(File.Exists(FoldPath)) File.Replace(sheet,FoldPath,null);
                    else File.Move(sheet,FoldPath);
                }
                catch
                {
                    if(replacing) File.Replace(backup,portraitPath,null);
                    else File.Delete(portraitPath);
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
            for(int i=0;i<frogPaper.Length;i++)
                if(frogPaper[i])
                {
                    Destroy(frogPaper[i].mainTexture);
                    Destroy(frogPaper[i]);
                    frogPaper[i]=null;
                }
        }

        partial void DressFrog(GameObject frog)
        {
            pressFrog=null;
            if(!madeFrog || !File.Exists(FoldPath)) return;
            if(!frogPaper[0])
            {
                try
                {
                    using var reader=new BinaryReader(File.OpenRead(FoldPath));
                    if(reader.BaseStream.Length!=2*SheetBytes) throw new InvalidDataException();
                    for(int i=0;i<2;i++)
                    {
                        var bytes=reader.ReadBytes(SheetBytes);
                        if(bytes.Length!=SheetBytes) throw new EndOfStreamException();
                        var texture=new Texture2D(PaperInk.Size,PaperInk.Size,TextureFormat.RGBA32,true);
                        texture.wrapMode=TextureWrapMode.Clamp;
                        texture.SetPixelData(bytes,0);
                        texture.Apply();
                        frogPaper[i]=new Material(paperShader) {mainTexture=texture, color=Color.white};
                    }
                }
                catch(Exception e) when (e is IOException || e is UnauthorizedAccessException || e is InvalidDataException)
                {
                    ClearSheet();
                    Say("Рисунок не открылся. Портрет остался в мастерской.");
                    return;
                }
            }
            foreach(var mesh in frog.GetComponentsInChildren<MeshRenderer>()) mesh.enabled=false;
            if(!cutEdge) cutEdge=new Material(paperShader) {color=new Color32(217,215,155,255)};
            pressFrog=FrogWorkshop.FoldForBattle(frog.transform,frogPaper[0],frogPaper[1],cutEdge);
        }
    }
}
