using System;
using System.IO;
using System.Linq;
using Origami.Core.Dice;

static class Routes
{
    static bool NeedRest(Journey j) => j.party.Any(f => f.hp * 2 <= f.max);

    // Same policy in every paired run. Heal only at half HP or below, otherwise press a starter.
    static void Route(int seed, string mode, TextWriter table, TextWriter replay)
    {
        var j=new Journey(seed);
        for (int stage=0;stage<=Journey.Last;stage++)
        {
            int hp=j.party.Sum(f=>f.hp);
            if (!j.Enter()) throw new Exception(j.Blocked());
            replay?.WriteLine($"stage={stage} startHp={hp} coins={j.coins}");
            var result=Sim.Fight(j.battle,mode=="immediate"?Policy.Immediate:Policy.Plan,replay);
            var ending=j.battle.heroes;
            int injuries=ending.Count(f=>!f.Alive);
            int post=ending.Sum(f=>f.hp);
            int levels=0,late=0;
            if (!j.Finish()) throw new Exception("unfinished");
            bool wouldRest=NeedRest(j);
            if (result.win>0)
            {
                foreach (var before in ending)
                {
                    var f=j.party.Single(x=>x.kind==before.kind);
                    if (f.level>before.level)
                    {
                        levels++;
                        if (mode=="noHeal") f.hp=before.hp;
                    }
                    if (!f.Alive && mode=="auto")
                    {
                        f.hp=(f.max+1)/2;
                        f.active=true;
                        f.Gain(f.pendingXp);
                        f.pendingXp=0;
                    }
                    if (before.level<ending.Max(x=>x.level) && f.level>before.level) late++;
                }
            }
            string tile="-";
            bool savesRest=result.win>0 && !wouldRest && ending.Any(x=>x.hp*2<=x.max);
            if (j.page==Page.Prize)
            {
                if (!j.Take(0)) throw new Exception("prize");
                var item=j.box.Last();
                foreach(var f in j.party.OrderByDescending(x=>x.Room))
                {
                    for(int slot=0;slot<4 && item.slot<0;slot++)
                        j.Place(j.party.IndexOf(f),item,slot);
                    if (item.slot>=0) break;
                }
                if ((mode!="press" && NeedRest(j)) || mode=="rest")
                {
                    tile="rest";j.Visit(0);
                }
                else
                {
                    var upgraded=j.party.SelectMany(f=>f.kit)
                        .FirstOrDefault(p=>!p.plus && p.slot==0) ??
                        j.party.SelectMany(f=>f.kit).FirstOrDefault(p=>!p.plus) ??
                        j.box.FirstOrDefault(p=>!p.plus);
                    if (upgraded==null) { tile="rest";j.Visit(0); }
                    else
                    {
                        tile="press";
                        if (!j.Visit(1) || !j.Improve(upgraded)) throw new Exception("press");
                    }
                }
                replay?.WriteLine($"loot={item.id} slot={item.slot} choice={tile} team="+
                    string.Join(" ",j.party.Select(f=>$"{f.kind}/{f.hp}/{f.level}/{f.xp}")));
            }
            table.WriteLine($"{seed},{mode},{stage},{hp},{result.win},{result.turns},{post},{injuries},{levels},{late},{(savesRest?1:0)},{tile},{result.by[0]},{result.by[1]},{result.by[2]}");
            if (result.win==0) break;
            if (stage==Journey.Last)
                for(int i=0;i<3;i++) if(!j.FoldCrown())throw new Exception("crown");
        }
    }

    static void Recoveries(int seed,TextWriter table)
    {
        foreach(string recovery in new[]{"press","rest","letter","auto"})
        {
            var j=new Journey(seed){ stage=4 };
            j.party.Clear();
            foreach(var k in Sim.Line) j.party.Add(Sim.Build(k,3,false));
            j.Enter();
            foreach(var e in j.battle.foes) e.hp=0;
            j.battle.heroes[0].hp=12;
            j.battle.heroes[1].hp=15;
            j.battle.heroes[2].hp=0;
            j.Finish();j.Take(2);
            if(recovery=="letter"){j.Visit(2);j.Letter(true);}
            else if(recovery=="rest")j.Visit(0);
            else
            {
                if (recovery=="auto")
                {
                    var crane=j.party[2];crane.active=true;crane.hp=(crane.max+1)/2;
                    crane.Gain(crane.pendingXp);crane.pendingXp=0;
                }
                j.Visit(1);j.Improve(j.party[0].kit[0]);
            }
            j.Enter();
            int total=j.battle.heroes.Sum(x=>x.hp);
            var s=Sim.Fight(j.battle);
            table.WriteLine($"{seed},{recovery},{j.Active},{total},{s.win},{s.turns},{j.battle.heroes.Count(x=>x.Alive)},{s.hurt}");
        }
    }

    static void Difficulty(int seed,TextWriter table)
    {
        foreach(int delta in new[]{-3,0,2,4,6})
        foreach(int missing in new[]{0,6})
        {
            var team=Sim.Line.Select(k=>Sim.Build(k,4,false)).ToArray();
            foreach(var f in team) f.hp-=missing;
            var foes=Journey.Encounter(7,seed);
            foreach(var e in foes) e.hp=e.max=Book.Health[(int)e.kind]+14+delta;
            var s=Sim.Fight(new Battle(team,foes,seed));
            table.WriteLine($"{seed},{delta},{missing},{s.win},{s.turns},{s.guard},{s.heal},{s.hurt}");
        }
    }

    static void Late(int seed,TextWriter table)
    {
        foreach(int level in new[]{1,4})
        {
            var j=new Journey(seed){stage=3};
            j.party.Clear();
            j.party.Add(Sim.Build(Kind.Frog,4,false));
            j.party.Add(Sim.Build(Kind.Turtle,4,false));
            j.party.Add(Sim.Build(Kind.Lion,level,false));
            for(int step=0;step<3;step++)
            {
                if(!j.Enter())throw new Exception("late");
                var s=Sim.Fight(j.battle);
                j.Finish();
                var lion=j.party[2];
                table.WriteLine($"{seed},{level},{step},{s.win},{s.turns},{s.by[0]},{s.by[1]},{s.by[2]},{lion.level},{lion.xp},{lion.hp}");
                if (s.win==0) break;
                j.Take(2);j.Visit(0);
            }
        }
    }

    public static void Run(string path,int start,int count)
    {
        Directory.CreateDirectory(path);
        using var table=new StreamWriter(Path.Combine(path,"runs.csv"));
        using var falls=new StreamWriter(Path.Combine(path,"recovery.csv"));
        using var boss=new StreamWriter(Path.Combine(path,"pace.csv"));
        using var late=new StreamWriter(Path.Combine(path,"late.csv"));
        table.WriteLine("seed,mode,stage,startHp,win,turns,afterHp,falls,levels,catchups,restAvoided,tile,paid1,paid2,paid3");
        falls.WriteLine("seed,recovery,team,startHp,win,turns,survivors,hurt");
        boss.WriteLine("seed,delta,wounds,win,turns,blocked,healed,taken");
        late.WriteLine("seed,initial,step,win,turns,paid1,paid2,paid3,level,xp,hp");
        for(int seed=start;seed<start+count;seed++)
        {
            foreach(string mode in new[]{"adaptive","rest","press","noHeal","auto","immediate"})
            {
                using var trace=seed==start?new StreamWriter(Path.Combine(path,"run-"+mode+".txt")):null;
                Route(seed,mode,table,trace);
            }
            Recoveries(seed,falls);
            Difficulty(seed,boss);
            Late(seed,late);
        }
    }
}
