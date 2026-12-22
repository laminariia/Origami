using System.Collections.Generic;
using Origami.Core.Dice;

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
        public readonly Kind Kind;
        public string StepCount
        {
            get
            {
                int n=Folds.Count;
                string unit=n%100>=11&&n%100<=14?"шагов":n%10==1?"шаг":n%10>=2&&n%10<=4?"шага":"шагов";
                return n+" "+unit;
            }
        }
        public WorkshopTemplate(string id,string title,IFoldSequence folds,Kind kind)
        {
            Id=id; Title=title; Folds=folds; Kind=kind;
        }
    }

    public sealed class TemplateInventory
    {
        readonly List<WorkshopTemplate> available=new List<WorkshopTemplate>{WorkshopTemplates.Frog};
        public IReadOnlyList<WorkshopTemplate> Available=>available;
        public bool Owns(WorkshopTemplate item)=>available.Contains(item);

        internal void Use(Journey journey)
        {
            available.Clear();
            var first=WorkshopTemplates.For(journey.party[0].kind);
            available.Add(first);
            foreach(var item in WorkshopTemplates.All)
                if(item!=first && journey.HasPlan(item.Kind))available.Add(item);
        }

        public void Grant(string id)
        {
            foreach(var item in WorkshopTemplates.All)
                if(item.Id==id&&!Owns(item))available.Add(item);
        }
    }

    public static class WorkshopTemplates
    {
        public static readonly WorkshopTemplate Frog = new WorkshopTemplate("frog","Лягушка",new FrogSequence(),Kind.Frog);
        public static readonly WorkshopTemplate Turtle = new WorkshopTemplate("turtle","Черепаха",new TurtleSequence(),Kind.Turtle);
        public static readonly WorkshopTemplate Crane = new WorkshopTemplate("crane","Журавль",new CraneSequence(),Kind.Crane);
        public static readonly WorkshopTemplate Lion = new WorkshopTemplate("lion","Лев",new LionSequence(),Kind.Lion);
        public static readonly WorkshopTemplate Helper = new WorkshopTemplate("helper","Миньон",new HelperSequence(),Kind.Helper);
        public static readonly IReadOnlyList<WorkshopTemplate> All = new [] { Turtle,Frog,Helper,Crane,Lion };
        public static WorkshopTemplate For(Kind kind)
        {
            foreach(var item in All)if(item.Kind==kind)return item;
            return null;
        }
    }
}
