using System.Collections.Generic;
using UnityEngine;

namespace Origami.Runtime.FirstPlayable
{
    // Loot grants a stable id. A template owns its fold sequence, not its inventory state.
    public interface IFoldSequence
    {
        int Count { get; }
        List<FrogPaper.Face> Begin();
        FrogPaper.Partition Prepare(List<FrogPaper.Face> faces,int index);
        List<FrogPaper.Face> Finish(FrogPaper.Partition fold);
        float CameraScale(int index);
    }

    public sealed class FrogSequence : IFoldSequence
    {
        public int Count => FrogPaper.Recipe.Length;
        public List<FrogPaper.Face> Begin() => FrogPaper.NewSheet();
        public FrogPaper.Partition Prepare(List<FrogPaper.Face> faces,int index) => FrogPaper.Prepare(faces,index);
        public List<FrogPaper.Face> Finish(FrogPaper.Partition fold) => FrogPaper.Complete(fold);
        public float CameraScale(int index) => index<11 ? 1f : index<14 ? .86f : index<16 ? .70f : .57f;
    }

    public sealed class WorkshopTemplate
    {
        public readonly string Id, Title;
        public readonly IFoldSequence Folds;
        public readonly bool Starter;
        public WorkshopTemplate(string id,string title,IFoldSequence folds,bool starter=false)
        {
            Id=id; Title=title; Folds=folds; Starter=starter;
        }
    }

    public sealed class TemplateInventory
    {
        const string Prefix="Origami.Template.";
        // The blueprint belongs to one journey, never to the local player profile.
        internal bool TurtlePlan;
        public bool Owns(WorkshopTemplate item) => TurtlePlan ? item==WorkshopTemplates.Turtle :
            item!=WorkshopTemplates.Turtle && (item.Starter || PlayerPrefs.GetInt(Prefix+item.Id)==1);
        public void Grant(string id)
        {
            if(id==WorkshopTemplates.Turtle.Id)return;
            PlayerPrefs.SetInt(Prefix+id,1);
            PlayerPrefs.Save();
        }
    }

    public static class WorkshopTemplates
    {
        public static readonly WorkshopTemplate Frog = new WorkshopTemplate("frog","Лягушка",new FrogSequence(),true);
        public static readonly WorkshopTemplate Turtle = new WorkshopTemplate("turtle","Черепаха",new TurtleSequence());
        public static readonly IReadOnlyList<WorkshopTemplate> All = new [] { Frog,Turtle };
        internal static readonly IReadOnlyList<WorkshopTemplate> FreePlay = new [] { Frog };
    }
}
