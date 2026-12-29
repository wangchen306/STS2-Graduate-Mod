using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Models.Encounters;
using MegaCrit.Sts2.Core.Models.Monsters;
using MegaCrit.Sts2.Core.Rooms;
using Godot;
using System.Reflection;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.RestSite;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.TestSupport;
using MegaCrit.Sts2.Core.Unlocks;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Saves.Test;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Multiplayer;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Models.Events;
using Graduate.GraduateCode;
using Graduate.GraduateCode.Cards;
using Graduate.GraduateCode.Relics;
using Graduate.GraduateCode.Research;
using Scholar=Graduate.GraduateCode.Character.Graduate;
using Strength=MegaCrit.Sts2.Core.Models.Powers.StrengthPower;
using Dexterity=MegaCrit.Sts2.Core.Models.Powers.DexterityPower;

public partial class Smoke : Node
{
    // Stop at the run manager boundary. The isolated combat has no map history to save.
    private static int _winCalls;
    private static bool CaptureWin(ref Task __result)
    {
        _winCalls++;
        __result=Task.CompletedTask;
        return false;
    }

    private static async Task CheckArchitect(RunState run,Player player)
    {
        var architect=(TheArchitect)ModelDb.Event<TheArchitect>().ToMutable();
        foreach (int wins in new[]{0,1,20})
        {
            var options=architect.DialogueSet.GetValidDialogues(player.Character.Id,wins,wins,false);
            Check(options.Any(d=>d.Lines.Count==1 && d.Lines[0].LineText?.GetFormattedText().Contains("答辩")==true),
                $"Graduate Architect dialogue available after {wins} wins");
        }
        await architect.BeginEvent(player,new EventCombatSynchronizer(run,run),false);
        var proceed=architect.CurrentOptions.Single();
        Check(proceed.TextKey=="PROCEED","Architect proceed option");
        var test=new HarmonyLib.Harmony("Graduate.Tests.Architect");
        var win=typeof(RunManager).GetMethod(nameof(RunManager.WinRun))!;
        var capture=typeof(Smoke).GetMethod(nameof(CaptureWin),BindingFlags.NonPublic|BindingFlags.Static)!;
        test.Patch(win,prefix:new HarmonyLib.HarmonyMethod(capture));
        try
        {
            await proceed.Chosen();
            Check(_winCalls==1 && architect.CurrentOptions.Count==0,"Architect proceed calls WinRun once and clears choices");
        }
        finally { test.Unpatch(win,capture); }
    }

    static void Check(bool ok, string label)
    {
        if(!ok) throw new Exception(label);
        GD.Print("PASS ",label);
    }
    public override async void _Ready()
    {
        try
        {
            TestMode.IsOn = true;
            var save = new SaveManager(new MockGodotFileIo("user://test"),true);
            SaveManager.MockInstanceForTesting(save);
            var roots = OS.GetCmdlineUserArgs();
            Check(ProjectSettings.LoadResourcePack(roots[0]+"/SlayTheSpire2.pck",false),"base pack");
            var add = (List<Mod>)ModManager.Mods;
            foreach(var tuple in new[]{("BaseLib",roots[1],typeof(BaseLib.BaseLibMain).Assembly),("Graduate",roots[2],typeof(MainFile).Assembly)})
            {
                var (id,path,a)=tuple;
                Check(ProjectSettings.LoadResourcePack(path+"/"+id+".pck"), id+" pack");
                using var f = System.IO.File.OpenRead(path+"/"+id+".json");
                var manifest = ModManifest.ReadFromStream(f,out var errors);
                Check(manifest?.id == id && (errors?.Count??0)==0,id+" manifest");
                add.Add(new Mod{path=path,state=ModLoadState.Loaded,manifest=manifest,assemblies=[a]});
            }
            typeof(ModManager).GetProperty("State")!.SetValue(null,ModManagerState.Initialized);
            Godot.Bridge.ScriptManagerBridge.LookupScriptsInAssembly(typeof(Player).Assembly);
            BaseLib.BaseLibMain.Initialize();
            MainFile.Initialize();
            AssemblyInfo.Init();
            ModelDb.Init();
            MegaCrit.Sts2.Core.Multiplayer.Serialization.ModelIdSerializationCache.Init();
            ModelDb.InitIds();
            GD.Print("PASS ModelDb");
            save.InitSettingsDataForTest();
            save.SettingsSave.Language="zhs";
            save.InitProfileId(1);
            save.InitPrefsDataForTest();
            save.InitProgressData();
            LocManager.Initialize();
            ModelDb.Preload();
            var hero = ModelDb.Character<Scholar>();
            Check(hero.Title.GetFormattedText()=="研究生","character title "+hero.Title.GetFormattedText());
            Check(hero.StartingDeck.Count()==10,"ten cards");
            Check(hero.StartingRelics.Single() is SeniorDrive,"starter");
            var allCards=hero.CardPool.AllCards.ToArray();
            Check(allCards.Length==90 && allCards.Select(c=>c.Id).Distinct().Count()==90,"90 unique cards");
            Check(allCards.Count(c=>c.Rarity==CardRarity.Common)==34 &&
                allCards.Count(c=>c.Rarity==CardRarity.Uncommon)==30 &&
                allCards.Count(c=>c.Rarity==CardRarity.Rare)==20,"84 reward cards in 34/30/20 rarities");
            var rewards=allCards.Where(c=>c.Rarity is CardRarity.Common or CardRarity.Uncommon or CardRarity.Rare).ToArray();
            Check(rewards.Count(c=>c.Type==CardType.Attack)==34 && rewards.Count(c=>c.Type==CardType.Skill)==39 &&
                rewards.Count(c=>c.Type==CardType.Power)==11,"reward types 34/39/11");
            Check(rewards.Where(c=>c.EnergyCost.CostsX).Select(c=>c.Title).ToHashSet().SetEquals(["附录比正文长","回顾性研究","算力全开"]) &&
                rewards.All(c=>c.Id.Entry!="GRADUATE-GRID_SEARCH"),"two X skills and one X attack");
            foreach (var (title, rarity, cost, target) in new[] {
                ("暴力求解", CardRarity.Common, 2, TargetType.AnyEnemy),
                ("全盘推翻", CardRarity.Common, 2, TargetType.AllEnemies),
                ("导师质问", CardRarity.Common, 1, TargetType.AnyEnemy),
                ("赶在死线前", CardRarity.Common, 1, TargetType.AnyEnemy),
                ("学术打假", CardRarity.Uncommon, 1, TargetType.AnyEnemy),
                ("降维打击", CardRarity.Uncommon, 2, TargetType.AnyEnemy),
                ("算力全开", CardRarity.Rare, -1, TargetType.RandomEnemy),
                ("厚积薄发", CardRarity.Rare, 2, TargetType.AnyEnemy),
                ("学术泰斗", CardRarity.Rare, 3, TargetType.AllEnemies),
                ("最终答辩", CardRarity.Rare, 2, TargetType.AnyEnemy)
            }) {
                var attack = rewards.Single(c => c.Title == title);
                Check(attack.Type == CardType.Attack && attack.Rarity == rarity && attack.TargetType == target &&
                    (attack.EnergyCost.CostsX ? -1 : attack.EnergyCost.GetWithModifiers(CostModifiers.None)) == cost,
                    "attack reward " + title);
            }
            var potions=hero.PotionPool.AllPotions.ToArray();
            Check(potions.Count(p=>p.Rarity==MegaCrit.Sts2.Core.Entities.Potions.PotionRarity.Common)==1 &&
                potions.Count(p=>p.Rarity==MegaCrit.Sts2.Core.Entities.Potions.PotionRarity.Uncommon)==2 &&
                potions.Count(p=>p.Rarity==MegaCrit.Sts2.Core.Entities.Potions.PotionRarity.Rare)==1,"potion rarities");
            Check(potions.Length==4 && potions.Select(p=>p.Id).Distinct().Count()==4,"four exclusive potions");
            foreach(var potion in potions)
                Check(ResourceLoader.Exists(potion.ImagePath) && ResourceLoader.Exists(potion.OutlinePath) && ResourceLoader.Exists(potion.LargeImagePath)
                    && !potion.Title.GetFormattedText().Contains("MISSING") &&
                    !potion.DynamicDescription.GetFormattedText().Contains("MISSING"),"potion "+potion.Title.GetFormattedText());
            foreach(int q in Enumerable.Range(1,4))
            {
                var testDraft=(Draft)ModelDb.Card<Draft>().ToMutable();
                var testReview=(Revision)ModelDb.Card<Revision>().ToMutable();
                testDraft.Tier=testReview.Tier=q;
                Check(testDraft.Title==$"初稿 {" 一二三四"[q]}区" && testReview.Title==$"返修稿 {" 一二三四"[q]}区","titles Q"+q);
            }
            Check(allCards.Count(c=>c is Manuscript)==2 && allCards.OfType<Manuscript>()
                .All(c=>!c.IsUpgradable && c.MaxUpgradeLevel==0 && !c.CanBeGeneratedInCombat && !c.CanBeGeneratedByModifiers),
                "both manuscripts stay unupgradable and outside random generation");
            Check(hero.RelicPool.AllRelics.Count()==9,"9 relics");
            foreach (var power in new Graduate.GraduateCode.Powers.GraduatePower[] {
                ModelDb.Power<Graduate.GraduateCode.Powers.GuidancePower>(),
                ModelDb.Power<Graduate.GraduateCode.Powers.TrackedChangesPower>(),
                ModelDb.Power<Graduate.GraduateCode.Powers.DeadlinePressurePower>(),
                ModelDb.Power<Graduate.GraduateCode.Powers.ResearchSeriesPower>(),
                ModelDb.Power<Graduate.GraduateCode.Powers.LabScriptPower>(),
                ModelDb.Power<Graduate.GraduateCode.Powers.ExhibitionPower>(),
                ModelDb.Power<Graduate.GraduateCode.Powers.AcceptancePower>(),
                ModelDb.Power<Graduate.GraduateCode.Powers.WorkingCodePower>()
            }) {
                Check(ResourceLoader.Exists(power.CustomPackedIconPath) && ResourceLoader.Exists(power.CustomBigIconPath)
                    && !power.Title.GetFormattedText().Contains("MISSING") && power.HasSmartDescription,
                    "power assets "+power.Title.GetFormattedText());
            }
            foreach(var card in hero.CardPool.AllCards){
                var text=card.GetDescriptionForPile(PileType.None);
                Check(ResourceLoader.Exists(card.PortraitPath) && ResourceLoader.Exists(card.PortraitPath.Replace("card_portraits/","card_portraits/big/")) &&
                    !card.Title.Contains("MISSING") &&
                    !text.Contains("MISSING") && !text.Contains('{'),card.Id.Entry+" "+card.Title);
                GD.Print(text);
            }
            foreach(var relic in hero.RelicPool.AllRelics) Check(!relic.Title.GetFormattedText().Contains("MISSING"),relic.Title.GetFormattedText());
            foreach(var c in hero.CardPool.AllCards.Where(c=>c is not Manuscript)){
                var card=c.ToMutable();
                card.UpgradeInternal();
                card.FinalizeUpgradeInternal();
                var plus=card.GetDescriptionForPile(PileType.None);
                Check(card.IsUpgraded && !plus.Contains("MISSING") && !plus.Contains('{') &&
                    (plus!=c.GetDescriptionForPile(PileType.None) ||
                     card.EnergyCost.GetWithModifiers(CostModifiers.None)!=c.EnergyCost.GetWithModifiers(CostModifiers.None)),
                    "upgrade "+card.Title);
                GD.Print(plus);
            }
            var bg=ResourceLoader.Load<PackedScene>(hero.CharacterSelectBg).Instantiate<Control>();
            Check(bg.GetChildCount()==2,"select scene");
            bg.Free();
            var p=Player.CreateForNewRun<Scholar>(UnlockState.all,1);
            var run=RunState.CreateForTest(players:[p],seed:"GRADUATE");
            RunManager.Instance.SetUpTest(run,new NetSingleplayerGameService());
            Check(RestSiteOption.Generate(p).OfType<OvernightOption>().Count()==1,"rest site");
            for(int i=0;i<3;i++)await new OvernightOption(p).OnSelect();
            Check(p.Deck.Cards.OfType<Draft>().Single().PaperNumber==1,"rest -> draft");
            var copy=Player.FromSerializable(p.ToSerializable());
            Check(copy.Deck.Cards.OfType<Draft>().Single().PaperNumber==1,"draft save/load");
            var room = new CombatRoom(ModelDb.Encounter<NibbitsNormal>().ToMutable(),run);
            run.PushRoom(room);
            var state=room.CombatState;
            state.AddPlayer(p);
            var enemy=state.CreateCreature(ModelDb.Monster<BigDummy>().ToMutable(), CombatSide.Enemy,null);
            state.AddCreature(enemy);
            var cm=CombatManager.Instance;
            cm.SetUpCombat(state);
            var ts=typeof(CombatManager).GetField("_turnState",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(cm)!;
            ts.GetType().GetProperty("IsInProgress")!.SetValue(ts,true);
            ts.GetType().GetProperty("IsStarting")!.SetValue(ts,false);
            await Hook.BeforeCombatStart(run,state);
            await Hook.AfterEnergyReset(state,p);
            MegaCrit.Sts2.Core.Context.LocalContext.NetId=1;
            var ctx=new BlockingPlayerChoiceContext();
            var hand=PileType.Hand.GetPile(p);
            Task Play(CardModel card) => card.OnPlayWrapper(ctx,card.Type==CardType.Attack?enemy:null,true,default,true);
            async Task<T> Make<T>() where T:CardModel {
                var c=state.CreateCard<T>(p);
                await CardPileCmd.AddGeneratedCardToCombat(c,PileType.Hand,p);
                return c;
            }
            var initial = PileType.Draw.GetPile(p).Cards.OfType<Draft>().Single();
            await CardPileCmd.Add(initial,PileType.Hand);
            var review=await Make<LiteratureReview>();
            await Play(review);
            Check(hand.Cards.Count==2 && p.Creature.Block==4,"research block and USB draw");
            var hp=enemy.CurrentHp;
            await Play(await Make<GroupMeeting>());
            Check(enemy.CurrentHp==hp-14,"group meeting 8+6");
            await Play(initial);
            var revision=hand.Cards.OfType<Revision>().Single();
            Check(p.Deck.Cards.OfType<Revision>().Single().PaperNumber==1,"submission");
            var clone=revision.CreateClone();
            await CardPileCmd.AddGeneratedCardToCombat(clone,PileType.Hand,p);
            await Play(clone);
            Check(!p.Deck.Cards.OfType<Manuscript>().Any() && !hand.Cards.OfType<Manuscript>().Any(),"clone publishes once and removes original");
            for(int i=0;i<11;i++)await Play(await Make<LiteratureReview>());
            Check(p.Deck.Cards.OfType<Draft>().Count()==2,"12 repeated reviews -> two drafts");
            await Play(await Make<BatchSubmission>());
            var drafts=hand.Cards.OfType<Draft>().ToArray();
            Check(drafts.Length==2 && drafts.All(c=>c.EnergyCost.GetWithModifiers(CostModifiers.All)==0),"free manuscripts");
            foreach(var d in drafts){
                await Play(d);
                var rev=hand.Cards.OfType<Revision>().Single();
                Check(rev.EnergyCost.GetWithModifiers(CostModifiers.All)==0,"new free revision");
                await Play(rev);
            }
            Check(p.Deck.Cards.Count==10,"publish two independent papers");
            await Hook.AfterCombatVictory(run,state,room);
            var serializer=typeof(Player).Assembly.GetType("MegaCrit.Sts2.Core.Saves.MegaCritSerializerContext")!;
            var info=(System.Text.Json.Serialization.Metadata.JsonTypeInfo<MegaCrit.Sts2.Core.Saves.Runs.SerializablePlayer>)serializer.GetProperty("SerializablePlayer")!.GetValue(serializer.GetProperty("Default")!.GetValue(null))!;
            var json=System.Text.Json.JsonSerializer.Serialize(p.ToSerializable(),info);
            Check(json.Contains("Graduate_JournalV1"),"saved journal");
            var restored=Player.FromSerializable(System.Text.Json.JsonSerializer.Deserialize(json,info)!);
            var json2=System.Text.Json.JsonSerializer.Serialize(restored.ToSerializable(),info);
            Check(json2.Contains("1/1/0/LLL"),"journal JSON roundtrip after publishing between active research actions");
            // Two Q4 papers and one point of progress before resting twice.
            Lab.For(p).Record=Journal.Load("1/1/0/LL");
            await RelicCmd.Replace(p.GetRelic<SeniorDrive>()!, ModelDb.Relic<LegacyDisk>().ToMutable());
            await RelicCmd.Obtain<SecondMonitor>(p);
            await RelicCmd.Obtain<RedPen>(p);
            await RelicCmd.Obtain<MultiPipette>(p);
            await RelicCmd.Obtain<TomatoClock>(p);
            await RelicCmd.Obtain<LabPass>(p);
            await RelicCmd.Obtain<RemoteAccess>(p);
            await RelicCmd.Obtain<CitationManager>(p);
            await new OvernightOption(p).OnSelect();
            await new OvernightOption(p).OnSelect();
            Check(p.Deck.Cards.OfType<LiteratureReview>().Single().IsUpgraded,"pass upgrades only research");
            await Hook.BeforeCombatStart(run,state);
            Check(p.Creature.GetPowerAmount<Strength>()==0 && p.Creature.GetPowerAmount<Dexterity>()==0,
                "Q4 does not grant opening stats");
            await Hook.AfterEnergyReset(state,p);
            Lab.For(p).Fight.NextResearchBonus=6;
            var first=await Make<LiteratureReview>();
            int Cost(CardModel c) => c.EnergyCost.GetWithModifiers(CostModifiers.All);
            Check(Cost(first)==0,"tomato ready at nine");
            int count=hand.Cards.Count;
            var block=p.Creature.Block;
            await Play(first);
            Check(p.Creature.Block==block+8 && hand.Cards.Count==count+2 && Lab.For(p).Record.Progress==7,
                "monitor, one-shot bonus once, disk draws 2 after draft");
            Check(p.GetRelic<MultiPipette>()!.DisplayAmount==2,"monitor counts twice");
            var next=await Make<LiteratureReview>();
            Check(Cost(next)==1,"tomato spent");
            count=hand.Cards.Count;
            await Play(next);
            Check(hand.Cards.Count==count && p.GetRelic<MultiPipette>()!.DisplayAmount==0 &&
                Lab.For(p).Record.Progress==9,"third research draws one without a Q4 bonus");
            var draft=hand.Cards.OfType<Draft>().Single();
            var hard=await Make<HardBinding>();
            Check(Cost(hard)==1,"binding discount");
            await Play(draft);
            var revised=hand.Cards.OfType<Revision>().Single();
            Check(Cost(revised)==0,"red pen");
            var news=await Make<Bulletin>();
            await Play(news);
            await Play(await Make<Reimbursement>());
            var energy=p.PlayerCombatState!.Energy;
            await Play(revised);
            Check(Cost(hard)==2 && hand.Cards.Contains(news) && Cost(news)==0,"publication returns bulletin and restores binding cost");
            Check(p.PlayerCombatState.Energy==energy+2,"reimbursement");
            await Play(news);
            await Play(hard);
            using var selector=MegaCrit.Sts2.Core.CardSelection.CardSelectorStack.SetTestSelector(new ChooseFirst());
            var cross=await Make<CrossCitation>();
            var other=await Make<CrossCitation>();
            await CardPileCmd.Add(other,PileType.Discard);
            await Play(cross);
            Check(hand.Cards.Contains(other) && cross.Pile?.Type==PileType.Discard,"citation recovers research immediately");
            await Play(other);
            Check(hand.Cards.Contains(cross),"citation loop");
            await CardPileCmd.Shuffle(ctx,p);
            Check(PileType.Draw.GetPile(p).Cards.First() is ResearchCard,"remote access after shuffle");
            await Play(await Make<NegativeResult>());
            block=p.Creature.Block;
            await Play(await Make<LabNotes>());
            Check(p.Creature.Block==block+2,"negative result");
            await Play(await Make<CrowdedDesk>());
            await Play(await Make<LabNotes>());
            await Play(await Make<LabNotes>());
            await Play(await Make<LabNotes>());
            Check(p.Deck.Cards.OfType<Draft>().Any(),"next draft in deck");
            if (!hand.Cards.OfType<Draft>().Any()){
                var spilled=PileType.Discard.GetPile(p).Cards.OfType<Draft>().Single();
                Check(hand.Cards.Count==CardPile.MaxCardsInHand,"overflow to discard");
                await CardPileCmd.Add(hand.Cards.First(),PileType.Discard);
                await CardPileCmd.Add(spilled,PileType.Hand);
            }
            var manuscriptCount=hand.Cards.OfType<Manuscript>().Count();
            Check(manuscriptCount>0,"next draft");
            block=p.Creature.Block;
            await p.Creature.GetPower<Graduate.GraduateCode.Powers.DeskPower>()!.BeforeSideTurnEnd(ctx,CombatSide.Player,[p.Creature]);
            Check(p.Creature.Block==block+manuscriptCount*2,"desk");
            await Hook.AfterCombatVictory(run,state,room);
            var carry=p.Deck.Cards.OfType<Draft>().Single();
            Check(carry.Tier==4,"mid-combat draft stays Q4");
            for(int q=3;q>=1;q--){
                await Hook.BeforeCombatStart(run,state);
                await Hook.AfterCombatVictory(run,state,room);
                Check(carry.Tier==q,"polish to Q"+q);
            }
            await CardPileCmd.Add(hand.Cards.Where(c=>c is not Draft).ToArray(), PileType.Discard);
            var carriedCopy = hand.Cards.OfType<Draft>().Single();
            carriedCopy.Tier=carry.Tier;
            await Play(carriedCopy);
            var q1 = hand.Cards.OfType<Revision>().Single();
            Check(q1.Tier==1,"Q1 revision");
            await Play(q1);
            Check(Hook.ModifyHandDraw(state,p,5,out _)==5,"no Q1 draw");
            int gold=p.Gold;
            await Hook.BeforeCombatStart(run,state);
            await Hook.AfterCombatVictory(run,state,room);
            Check(p.Gold==gold,"no Q1 gold reward");
            var viewport=new SubViewport { Size=new Vector2I(1920,1080) };
            AddChild(viewport);
            var ui=new Control{ Size=viewport.Size };
            viewport.AddChild(ui);
            viewport.NotifyMouseEntered();
            void Attach(string name) => typeof(MainFile).Assembly.GetType("Graduate.GraduateCode.Research."+name)!
                .GetMethod("Attach",BindingFlags.NonPublic|BindingFlags.Static)!.Invoke(null,[ui,p]);
            Attach("ResearchMeter");
            var meter=ui.GetNode<Label>("GraduateResearch");
            var effects=meter.GetNode<PanelContainer>("PaperEffects");
            Check(meter.Text.Contains("7 分") && !effects.Visible,"research meter, effects initially hidden");
            void MoveMouse(Vector2 pos) => viewport.PushInput(new InputEventMouseMotion { Position=pos, GlobalPosition=pos },true);
            string EffectText() => string.Join("\n", effects.FindChildren("*","Label",true,false).OfType<Label>().Select(l=>l.Text));
            MoveMouse(meter.GetGlobalRect().GetCenter());
            await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            GD.Print("hover target ",viewport.GuiGetHoveredControl(),", meter ",meter.GetGlobalRect(),", effects ",effects.GetGlobalRect());
            Check(effects.IsVisibleInTree() && effects.GetGlobalRect().Position.Y>=meter.GetGlobalRect().End.Y &&
                ui.GetGlobalRect().Encloses(effects.GetGlobalRect()),"hover opens panel below meter within screen");
            var summary=EffectText();
            Check(summary.Contains("1、2、3 点科研进度") && !summary.Contains("周报进度"),"victory awards research progress");
            Check(new[]{"一区 · 科研训练","二区 · 学术津贴","三区 · 学术壁垒","四区 · 劳逸结合",
                "发表得 4 分。每场战斗开始时获得 1 点力量和 1 点敏捷","发表得 3 分。每场战斗胜利后额外获得 10 金币",
                "发表得 2 分。每回合开始时获得 4 点格挡","发表得 1 分。战斗胜利后回复 1 点生命"}
                .All(s=>summary.Contains(s)),"hover shows all tier names, scores and per-paper bonuses");
            Check(new[]{"开战力量 +1、敏捷 +1","尚未获得","3 篇","胜利回复 3 点生命"}
                .All(s=>summary.Contains(s)),"hover distinguishes accumulated and missing bonuses");
            for(int tier=3; tier>=2; tier--){
                while(!p.Deck.Cards.OfType<Draft>().Any()) await new OvernightOption(p).OnSelect();
                var ms=p.Deck.Cards.OfType<Draft>().Single();
                while(ms.Tier>tier){
                    await Hook.BeforeCombatStart(run,state);
                    await Hook.AfterCombatVictory(run,state,room);
                }
                var cc=state.CloneCard(ms);
                cc.DeckVersion=ms;
                await CardPileCmd.AddGeneratedCardToCombat(cc,PileType.Hand,p);
                await Play(cc);
                await Play(hand.Cards.OfType<Revision>().Single());
            }
            Check(EffectText().Contains("开战力量 +1、敏捷 +1") && EffectText().Contains("每回合获得 4 点格挡") &&
                !EffectText().Contains("尚未获得") && meter.Text.Contains("12 分"),"open hover refreshes on publication");
            MoveMouse(effects.GetGlobalRect().GetCenter());
            Check(!effects.Visible,"leaving meter for panel dismisses it");
            var strength = p.Creature.GetPowerAmount<Strength>();
            var dexterity = p.Creature.GetPowerAmount<Dexterity>();
            await Hook.BeforeCombatStart(run,state);
            Check(p.Creature.GetPowerAmount<Strength>()==strength+1 && p.Creature.GetPowerAmount<Dexterity>()==dexterity+1,
                "only the single Q1 grants strength and dexterity despite three Q4");
            block=p.Creature.Block;
            await Hook.AfterEnergyReset(state,p);
            Check(p.Creature.Block==block+4,"Q3 block");
            viewport.Size=new Vector2I(960,540);
            ui.Size=viewport.Size;
            MoveMouse(meter.GetGlobalRect().GetCenter());
            await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            Check(effects.IsVisibleInTree() && ui.GetGlobalRect().Encloses(effects.GetGlobalRect()) &&
                EffectText().Contains("本场科研 0 次") && EffectText().Contains("胜利额外获得 10 金币"),
                "reopen on a narrow screen with current combat details");
            var lab=Lab.For(p);
            gold=p.Gold;
            p.Creature.SetCurrentHpInternal(p.Creature.MaxHp-7);
            await Hook.AfterCombatVictory(run,state,room);
            await Hook.AfterCombatVictory(run,state,room);
            Check(p.Gold==gold+10 && p.Creature.CurrentHp==p.Creature.MaxHp-4,"Q2 gold and stacked Q4 healing only once");
            await Hook.BeforeCombatStart(run,state);
            var savedJournal=lab.Record;
            lab.Record=Journal.Load("1/0/0/L");
            for (int i=1;i<=4;i++){
                lab.Fight.Research(lab.Record,1);
                lab.Update();
                Check(EffectText().Contains($"本场科研 {i} 次") &&
                    lab.Record.Progress==i,$"research unaffected by Q4 after action {i}");
            }
            lab.Record=new Journal();
            lab.Update();
            Check(EffectText().Split('\n').Count(s=>s=="尚未获得")==4 && meter.Text.Contains("发表 0 篇"),
                "before publishing all four bonuses are marked unearned");
            lab.Record=savedJournal;
            lab.Update();
            MoveMouse(Vector2.Zero);
            viewport.Size=new Vector2I(1920,1080);
            ui.Size=viewport.Size;
            Attach("Graduation");
            await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            var panel=ui.GetNode<PanelContainer>("Graduation");
            var lines=panel.GetChild(0).GetChildren().OfType<Label>().Select(x=>x.Text);
            Check(lines.Any(l=>l.Contains("优秀毕业生"))&&lines.Any(l=>l.Contains("全面发展")),"graduation and hidden title");
            GD.Print("panel bounds: ",panel.GetRect());
            Check(panel.Size.X>600 && panel.Size.Y>150 && panel.Position.X>=0 && panel.Position.Y>=0 && panel.GetRect().End.X<=ui.Size.X && panel.GetRect().End.Y<=ui.Size.Y,"graduation layout");
            viewport.Free();
            var vis=hero.CreateVisuals();
            Check(vis.HasNode("%Visuals") && vis.HasNode("%Bounds") && vis.HasNode("%IntentPos"),"combat sprite");
            vis._Ready();
            Check(vis.Body is Sprite2D && vis.Bounds.Size.Y>200,"battle nodes");
            vis.Free();
            var shop=ResourceLoader.Load<PackedScene>(hero.MerchantAnimPath).Instantiate<MegaCrit.Sts2.Core.Nodes.Screens.Shops.NMerchantCharacter>();
            Check(shop.GetChild(0) is Sprite2D,"merchant sprite");
            shop.Free();
            var camp=ResourceLoader.Load<PackedScene>(hero.RestSiteAnimPath).Instantiate<MegaCrit.Sts2.Core.Nodes.RestSite.NRestSiteCharacter>();
            Check(camp.HasNode("ControlRoot/Visuals"),"camp sprite");
            camp.Free();
            var icon=hero.Icon;
            Check(icon!=null,"icon");
            icon!.Free();
            await new ExpansionChecks(p,state,enemy).Run(this);
            await CheckArchitect(run,p);
            GD.Print("TESTS PASSED");
            GetTree().Quit(0);
        } catch(Exception e){ GD.Print("FAIL ",e.ToString());GetTree().Quit(1); }
    }
}
internal sealed class ChooseFirst : ICardSelector
{
    internal static bool DeclineOptional { get; set; }
    internal static bool LastOption { get; set; }
    internal static int SelectionLimit { get; set; } = int.MaxValue;
    public Task<IEnumerable<CardModel>> GetSelectedCards(IEnumerable<CardModel> cards,int min,int max) =>
        Task.FromResult((LastOption ? cards.Reverse() : cards).OrderByDescending(c=>c is CrossCitation).Take(DeclineOptional && min==0 ? 0 : Math.Min(max,SelectionLimit)));
    public CardRewardSelection GetSelectedCardReward(IReadOnlyList<CardCreationResult> options, IReadOnlyList<MegaCrit.Sts2.Core.Entities.CardRewardAlternatives.CardRewardAlternative> alternatives) => throw new NotSupportedException();
}
