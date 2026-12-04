using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Security.Cryptography;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Area;
using Kingmaker.GameModes;
using Kingmaker.Globalmap.Blueprints;
using Kingmaker.Globalmap.State;
using Newtonsoft.Json.Linq;
using KingmakerMountedCombat.Integration;

namespace Kingmaker.GameModes { enum GameModeType { Default, GlobalMap, Cutscene } }
namespace Kingmaker.Blueprints.Area {
 class BlueprintArea { public string AssetGuidThreadSafe, name; public bool IsCapital; }
 class BlueprintAreaEnterPoint { public string AssetGuidThreadSafe, name; public BlueprintArea Area; }
}
namespace Kingmaker.Globalmap.Blueprints { class BlueprintLocation { public string AssetGuidThreadSafe, name; public BlueprintAreaEnterPoint AreaEntrance; } }
namespace Kingmaker.Globalmap.State {
 class LocationData { public BlueprintLocation Blueprint; public bool IsSeen=true,IsRevealed=true,IsExplored=true,IsClosed; public BlueprintAreaEnterPoint Entry; public Action OnRead; public BlueprintAreaEnterPoint AreaEntrance {get {OnRead?.Invoke();return Entry;}} }
 class GlobalMapState { public Dictionary<BlueprintLocation,LocationData> Locations=new Dictionary<BlueprintLocation,LocationData>(); }
}
namespace Kingmaker.Blueprints {
 static class ResourcesLibrary { public static Dictionary<string,object> Rows=new Dictionary<string,object>();public static T TryGetBlueprint<T>(string id) where T:class {object value;return Rows.TryGetValue(id,out value)?value as T:null;} }
}
namespace Kingmaker {
 class Player { public string GameId="campaign";public bool IsInCombat;public GlobalMapState GlobalMap=new GlobalMapState(); }
 class Game { public static Game Instance;public Player Player=new Player();public BlueprintArea CurrentlyLoadedArea;public GameModeType CurrentMode=GameModeType.Default; }
}
namespace KingmakerMountedCombat.Diagnostics {
 class Descriptor {public string Area=Chunk7OwnerSeedAreaEntry.SourceArea,GameId="campaign",GameName="Native",FileName="Manual_303_KMC_C7_SEED_WORLD.zks",Sha256=new string('5',64),InternalName;public long Length;}
 class Target {public string Area=Chunk7OwnerSeedAreaEntry.DestinationArea,EnterPoint=Chunk7OwnerSeedAreaEntry.Entry,AutoSaveMode="AfterEntry";}
 static class Chunk7OwnerSeedManticoreEntry { public const string SourceArea = Chunk7OwnerSeedAreaEntry.SourceArea; }
 class Selection {
  public bool IsManticoreReturnArea => false;
  public string[] PairIds => new[] { RiderAId, MountAId, RiderBId, MountBId };
  public string[] PartyIds => PairIds.Concat(new[] { Chunk7OwnedPairsSelection.FourthHorsePriorRider,
   Chunk7OwnedPairsSelection.FourthHorsePriorMount, "owner-four", "pet-four" }).ToArray();
 public const string Scenario="chunk7-owned-two-pair-campaign",OwnerSeedManualName="KMC_C7_SEED_WORLD";public string Case="owner-seed-checkpoint-save",SourceArea=Chunk7OwnerSeedAreaEntry.SourceArea;public bool Cold;public bool IsOwnerSeedCheckpointSave=>Case=="owner-seed-checkpoint-save";public bool IsOwnerSeedCheckpointLoad=>Case=="owner-seed-checkpoint-load";public string SourceRunId="producer",SourceArchiveSha256=new string('5',64),SeedId="seed",SeedSha256=new string('9',64),CheckpointSourceRunId,CheckpointSourceArtifactSha256,RiderAId="A",MountAId="MA",RiderBId="B",MountBId="MB";public bool CrossCandidateAllowedFor(string checkpoint)=>IsOwnerSeedCheckpointSave||IsOwnerSeedCheckpointLoad||Case=="owner-seed-persistence-load"&&checkpoint=="multi-exploration-three-loads-manual";}
 class Chunk7OwnedPairsSelection:Selection {
  /* ACTUAL_FOURTH_PINS */
 }
 static class HorseCompanionBlueprintService
 {
  public const string UnitGuid = "4016c7db400ab721ff125aef9e65e202";
  public const string FeatureGuid = "7db7c50677e39f09feef56f3831fc723";
 }
 class RuntimeRequest {public Selection OwnedPairs=new Selection();public string PersistenceCase="multi-area-autosave",RunId="consumer",Commit=new string('1',40),DllSha256=new string('2',64),DllMvid="33333333-3333-4333-8333-333333333333";public Target PersistenceAreaTarget=new Target();public Descriptor PersistenceLoad=new Descriptor();}
 static class Chunk7WorldScenarioEngine {public const string EvidenceKind="chunk7-world-evidence",OwnerSeedManualReceiptContract="owner-seed-derived-manual-v1",OwnerSeedDerivedAncestry="owner-seed-derived";}
 class SourceFixture {
  internal RuntimeRequest request=new RuntimeRequest();internal Selection selection;private JObject observations,sourceWorld,sourceArrangement;private JObject[] ownerRows;
  internal JObject OwnerSeedBoundary,OwnerSeedArchive,OwnerSeedCandidates;internal int OwnerSeedProcessId;
  internal SourceFixture()
  {
   selection = request.OwnedPairs;
   request.PersistenceLoad.GameId = "aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa";
   selection.RiderAId = "11111111-1111-4111-8111-111111111111";
   selection.MountAId = "22222222-2222-4222-8222-222222222222";
   selection.RiderBId = "33333333-3333-4333-8333-333333333333";
   selection.MountBId = "44444444-4444-4444-8444-444444444444";
  }
  internal void Read(JObject artifact){observations=(JObject)artifact["observations"];ReadOwnerSeedDerivedSource(artifact);}
  internal void ReadFourthHorse(JObject artifact){observations=(JObject)artifact["observations"];ReadFourthHorseSource(artifact);}
  internal void ReadManticore(JObject artifact){observations=(JObject)artifact["observations"];ReadManticoreManualSource(artifact);}
  internal JObject World => sourceWorld;
  private static void Require(bool value,string reason){if(!value)throw new InvalidOperationException(reason);}
  /* ACTUAL_SOURCE_METHODS */
 }
 class Actor { }
 class Persistence {public int SemanticRestoreCount,PresentationRestoreCount,ArchivePostLoadObservedCount,AreaSuspensionCount,AreaResumeCount,FailedAreaPairCount,NativeWorldDisposalCount;}
 class Chunk7NativeWorldScope {
  public string Area;public Chunk7NativeWorldScope(RuntimeRequest r,Actor[] p,string area){Area=area;}
  public void RequireDeclaredAreaDestination(string area,object blueprint){if(Game.Instance.CurrentlyLoadedArea.AssetGuidThreadSafe!=area||!ReferenceEquals(blueprint,Game.Instance.CurrentlyLoadedArea))throw new InvalidOperationException("wrong actual destination");}
 }
 class Fixture {
  public bool bound=true,released,Foreign,RequestChanged,AuthorityChanged,NotReady;
  public Selection selection;public RuntimeRequest request;public Game game;public Persistence persistence=new Persistence();public Actor[] Party={new Actor(),new Actor(),new Actor(),new Actor()};public Chunk7NativeWorldScope Scope;
  private int replayExpectedLoad,replayExpectedArea;private object admittedPlayer;
  private bool areaAutosavePending,areaAutosaveAdopted;private BlueprintArea areaAutosaveDestination;
  private int areaAutosaveSemanticBaseline,areaAutosavePresentationBaseline,areaAutosavePostLoadBaseline;
  public Fixture(bool seed){request=new RuntimeRequest();selection=request.OwnedPairs;if(!seed)selection.Case="persistence-save";game=Game.Instance=new Game{CurrentlyLoadedArea=new BlueprintArea{AssetGuidThreadSafe=selection.SourceArea}};admittedPlayer=game.Player;Scope=new Chunk7NativeWorldScope(request,Party,selection.SourceArea);if(seed){persistence.SemanticRestoreCount=4;persistence.PresentationRestoreCount=2;persistence.ArchivePostLoadObservedCount=4;}}
  private static void Require(bool value,string reason){if(!value)throw new InvalidOperationException(reason);}
  private void RequireRequest(){Require(!RequestChanged,"request changed");}private void RequireAuthority(){Require(!AuthorityChanged,"authority changed");}
  private void RequirePreserved(){Require(!Foreign,"foreign inherited actors");}private void RequireReplayFieldReady(){Require(!NotReady,"unfinished native field");}
  public void Begin(BlueprintArea area){BeginAreaAutosave(area);}public void Adopt(BlueprintArea area){AdoptAreaAutosave(area);}public bool Pending=>areaAutosavePending;public bool Adopted=>areaAutosaveAdopted;
  public void Arrive(BlueprintArea area){game.CurrentlyLoadedArea=area;persistence.AreaSuspensionCount=1;persistence.AreaResumeCount=2;}
  /* ACTUAL_AREA_METHODS */
 }
 static class Program {
  static int passed,failed;
  static void Check(string n,Action a){try{a();passed++;Console.WriteLine("PASS "+n);}catch(Exception e){failed++;Console.WriteLine("FAIL "+n+": "+e.Message);}}
  static void True(bool v,string m){if(!v)throw new Exception(m);}static void Refuse(Action a){bool yes=false;try{a();}catch(InvalidOperationException){yes=true;}True(yes,"invalid boundary admitted");}
  sealed class Rig {
   public RuntimeRequest Request=new RuntimeRequest();public Game Game;public BlueprintLocation Location;public LocationData Data;public BlueprintAreaEnterPoint Entry;
   public Rig(){Game=Kingmaker.Game.Instance=new Game{CurrentlyLoadedArea=new BlueprintArea{AssetGuidThreadSafe=Chunk7OwnerSeedAreaEntry.SourceArea,name="SpiderCave"}};Entry=new BlueprintAreaEnterPoint{AssetGuidThreadSafe=Chunk7OwnerSeedAreaEntry.Entry,name="OlegEntry",Area=new BlueprintArea{AssetGuidThreadSafe=Chunk7OwnerSeedAreaEntry.DestinationArea,name="OlegsTradingPost"}};Location=new BlueprintLocation{AssetGuidThreadSafe=Chunk7OwnerSeedAreaEntry.Location,name="OlegLocation",AreaEntrance=Entry};Data=new LocationData{Blueprint=Location,Entry=Entry};Game.Player.GlobalMap.Locations.Add(Location,Data);ResourcesLibrary.Rows=new Dictionary<string,object>{{Chunk7OwnerSeedAreaEntry.Location,Location},{Chunk7OwnerSeedAreaEntry.Entry,Entry}};}
   public BlueprintAreaEnterPoint Resolve(out JObject o){return Chunk7OwnerSeedAreaEntry.Resolve(Game,Request,out o);}
  }
  static BlueprintArea Destination()=>new BlueprintArea{AssetGuidThreadSafe=Chunk7OwnerSeedAreaEntry.DestinationArea};

  static JObject Archive(SourceFixture fixture, int writer, bool mounted)
  {
   var roles = fixture.selection.PairIds;
   var graph = new MountedArchiveData
   {
    SchemaVersion = MountedArchiveData.Schema, CampaignId = fixture.request.PersistenceLoad.GameId,
    AreaId = Chunk7OwnerSeedAreaEntry.SourceArea, GameTimeTicks = 1000, Policy = MountedSaveData.PairedPolicy,
    RulesId = MountedSaveData.Rules, Participations = Array.Empty<SavedPairParticipation>(),
    Slots = Array.Empty<SavedMountedSlot>(), StepTravel = Array.Empty<SavedStepTravel>(),
    Pairs = mounted ? Enumerable.Range(0, 2).Select(index => new SavedMountedPair
    {
     PairId = new Guid(index + 1, 0, 0x4000, 0x80, 0, 0, 0, 0, 0, 0, 0).ToString("N"), Generation = index + 7,
     ProfileId = "medium-humanoid-horse-v1", Rider = new SavedNativeActor { Id = roles[index * 2] },
     Mount = new SavedNativeActor { Id = roles[index * 2 + 1] }
    }).ToArray() : Array.Empty<SavedMountedPair>()
   };
   var wire = JObject.Parse(MountedArchiveCodec.Encode(graph));
   if (writer == 3) { wire["SchemaVersion"] = 3; wire.Remove("StepTravel"); }
   return wire;
  }

  static JObject ManticoreManual(SourceFixture fixture, bool prior)
  {
   var receipt = Source(fixture, prior);
   var observations = (JObject)receipt["observations"];
   var write = (JObject)observations["nativeWrite"];
   var descriptor = fixture.request.PersistenceLoad;
   descriptor.Area = Chunk7OwnedPairsSelection.ManticoreFixtureArea;
   descriptor.FileName = "Manual_305_KMC_C7_AREA_FIXTURE.zks";
   fixture.request.PersistenceCase = "manticore-fixture-cold-manual";
   fixture.selection.Case = "owner-seed-persistence-load";
   receipt["evidenceKind"] = "chunk7-persistence-evidence";
   observations["checkpoint"] = Chunk7OwnedPairsSelection.ManticoreFixtureCheckpoint;
   observations["nativeSchema"] = prior ? 3 : 4;
   observations["processId"] = 4242;
   write.Remove("sourceSchema");
   write["path"] = descriptor.FileName;
   write["nativeName"] = Chunk7OwnedPairsSelection.ManticoreFixtureManualName;
   var archive = (JObject)write["archive"];
   archive["AreaId"] = descriptor.Area;
   var pairs = (JArray)archive["Pairs"];
   var arrangement = new JObject { ["money"] = 17 };
   observations["inheritedFixture"] = new JObject { ["arrangement"] = arrangement.DeepClone() };
   observations["manticoreFixturePreparation"] = new JObject
   {
    ["contract"] = "owner-seed-manticore-fixture-v1", ["completedArchiveSha256"] = descriptor.Sha256,
    ["afterSave"] = new JObject
    {
     ["area"] = descriptor.Area, ["activeSlots"] = archive["Slots"].DeepClone(),
     ["native"] = new JObject
     {
      ["gameTicks"] = archive["GameTimeTicks"],
      ["owners"] = new JArray(pairs.Select(pair => new JObject
      {
       ["riderId"] = pair["Rider"]["Id"], ["mountId"] = pair["Mount"]["Id"], ["ownerId"] = pair["PairId"],
       ["generation"] = pair["Generation"], ["state"] = "Active"
      }))
     },
     ["field"] = new JObject
     {
      ["area"] = descriptor.Area,
      ["actors"] = new JArray(fixture.selection.PartyIds.Select(id => new JObject { ["id"] = id, ["blueprint"] = new string('b', 32) })),
      ["custody"] = new JObject
      {
       ["sourceCase"] = Chunk7OwnedPairsSelection.OwnerSeedManualCase, ["arrangement"] = arrangement,
       ["partyIds"] = new JArray(fixture.selection.PartyIds),
       ["pairs"] = new JArray(pairs.Select(pair => new JObject
       {
        ["riderId"] = pair["Rider"]["Id"], ["mountId"] = pair["Mount"]["Id"], ["profileId"] = pair["ProfileId"],
        ["sourceGuid"] = new string('a', 32), ["rank"] = 1
       }))
      }
     }
    }
   };
   return receipt;
  }

  static JObject CombatCheckpoint(SourceFixture fixture, JObject wire, bool prior)
  {
   var receipt = Source(fixture, prior);
   var request = fixture.request;
   var input = request.PersistenceLoad;
   var selection = fixture.selection;
   selection.Case = "owner-seed-checkpoint-load";
   selection.CheckpointSourceRunId = "selected-combat-checkpoint";
   request.PersistenceCase = "multi-tb-debt-manual";
   input.InternalName = "KMC_C7_SEED_CHECKPOINT";
   input.FileName = "Manual_304_KMC_C7_SEED_CHECKPOINT.zks";
   input.Sha256 = new string('6', 64);
   input.Length = 10123;
   input.GameId = (string)wire["CampaignId"];
   input.Area = (string)wire["AreaId"];
   receipt["runId"] = selection.CheckpointSourceRunId;
   receipt["evidenceKind"] = "chunk7-persistence-evidence";
   receipt["observations"] = new JObject
   {
    ["checkpoint"] = request.PersistenceCase, ["cold"] = false, ["processId"] = 4242,
    ["inheritedManualSha256"] = selection.SourceArchiveSha256, ["nativeSchema"] = wire["SchemaVersion"],
    ["nativeWrite"] = new JObject {
     ["nativeName"] = input.InternalName, ["nativeType"] = "Manual", ["path"] = input.FileName,
     ["sha256"] = input.Sha256, ["length"] = input.Length, ["sourceSchema"] = wire["SchemaVersion"], ["archive"] = wire
    }
   };
   return receipt;
  }

  static string StageCombatCheckpoint(SourceFixture fixture, JObject receipt, string output, string suffix)
  {
   var path = Path.Combine(output, "combat-checkpoint-" + suffix + ".json");
   var bytes = new System.Text.UTF8Encoding(false, true).GetBytes(receipt.ToString(Newtonsoft.Json.Formatting.None));
   File.WriteAllBytes(path, bytes);
   using (var hash = SHA256.Create())
    fixture.selection.CheckpointSourceArtifactSha256 = BitConverter.ToString(hash.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
   return path;
  }

  static void CombatCheckpointIntake(string fixturePath, string output)
  {
   var document = JObject.Parse(File.ReadAllText(fixturePath));
   var wire = (JObject)document["fixtures"].Single(row => (string)row["name"] == "persistence-load-multi-tb-debt-manual")["artifact"]["observations"]["loadedArchive"];
   wire["Combat"]["Allocations"][0]["Movement"]["MetresStepped"] = 0.375f;
   var previous = MountedArchiveCodec.Decode(wire.ToString(Newtonsoft.Json.Formatting.None));
   var actor = (string)wire["Combat"]["Allocations"][0]["ActorId"];
   var current = JObject.Parse(MountedArchiveCodec.Encode(previous.Data));
   foreach (var prior in new[] { true, false })
   {
    Check("actual combat cold source reads pinned writer " + (prior ? 3 : 4) + " into restored writer 4", () =>
    {
     var candidate = new SourceFixture();
     var archive = prior ? wire : current;
     var read = MountedArchiveCodec.Decode(archive.ToString(Newtonsoft.Json.Formatting.None));
     var receipt = CombatCheckpoint(candidate, archive, prior);
     var path = StageCombatCheckpoint(candidate, receipt, output, prior ? "writer3" : "writer4");
     var proof = SourceFixture.ReadCombatCheckpointProducer(path, candidate.request, read, 5252);
     var row = read.Data.Combat.Allocations.Single(value => value.ActorId == actor);
     var pair = read.Data.Pairs[0];
     True((int)proof["writer"] == (prior ? 3 : 4) && read.Data.SchemaVersion == 4 &&
      row.Movement.MetresStepped == 0.375f && row.StepTravelled == 0.375f && !string.IsNullOrEmpty(row.GrantId) &&
      row.GrantId == (string)wire["Combat"]["Allocations"][0]["GrantId"] &&
      pair.PairId == (string)wire["Pairs"][0]["PairId"] && pair.Generation == (long)wire["Pairs"][0]["Generation"] &&
      (string)proof["artifactSha256"] == candidate.selection.CheckpointSourceArtifactSha256 &&
      (string)proof["archiveSha256"] != candidate.selection.SourceArchiveSha256,
      "checkpoint source, restored owner or migration balances changed");
     Console.WriteLine("COMBAT CHECKPOINT source=" + (int)proof["writer"] + " restored=" + read.Data.SchemaVersion +
      " actor=" + actor + " owner=" + pair.PairId + ":" + pair.Generation + " grant=" + row.GrantId + " nativeStep=" + row.Movement.MetresStepped +
      " physicalStep=" + row.StepTravelled);
    });
   }
   Check("actual combat cold source refuses wrong receipt bytes, on-wire version, graph and same-candidate earlier writer", () =>
   {
    var fixture = new SourceFixture();
    var receipt = CombatCheckpoint(fixture, wire, true);
    var path = StageCombatCheckpoint(fixture, receipt, output, "wrong-pin");
    File.AppendAllText(path, " ");
    Refuse(() => SourceFixture.ReadCombatCheckpointProducer(path, fixture.request, previous, 5252));
    path = StageCombatCheckpoint(fixture, receipt, output, "wrong-source");
    var read4 = MountedArchiveCodec.Decode(current.ToString(Newtonsoft.Json.Formatting.None));
    Refuse(() => SourceFixture.ReadCombatCheckpointProducer(path, fixture.request, read4, 5252));
    var wrong = CombatCheckpoint(fixture, wire, true);
    wrong["observations"]["nativeWrite"]["archive"]["Combat"]["Allocations"][0]["Movement"]["MetresStepped"] = 0.5f;
    path = StageCombatCheckpoint(fixture, wrong, output, "wrong-balance");
    Refuse(() => SourceFixture.ReadCombatCheckpointProducer(path, fixture.request, previous, 5252));
    path = StageCombatCheckpoint(fixture, CombatCheckpoint(fixture, wire, false), output, "wrong-candidate");
    Refuse(() => SourceFixture.ReadCombatCheckpointProducer(path, fixture.request, previous, 5252));
   });
  }

  static JObject FourthHorse(SourceFixture fixture)
  {
   var input = fixture.request.PersistenceLoad;
   input.Sha256 = Chunk7OwnedPairsSelection.FourthHorseSourceArchive;
   var roles = fixture.selection.PairIds;
   var party = fixture.selection.PartyIds;
   var saved = new JObject { ["actors"] = new JArray(party.Select(id => new JObject { ["actorId"] = id })) };
   return new JObject
   {
    ["scenario"] = Selection.Scenario, ["evidenceKind"] = Chunk7WorldScenarioEngine.EvidenceKind,
    ["runId"] = Chunk7OwnedPairsSelection.FourthHorseSourceRun, ["status"] = "PASS", ["errors"] = new JArray(),
    ["observations"] = new JObject
    {
     ["nativeWrite"] = new JObject { ["sha256"] = input.Sha256, ["fileName"] = input.FileName,
      ["gameId"] = input.GameId, ["gameName"] = input.GameName, ["area"] = input.Area,
      ["sourceSchema"] = 3, ["archive"] = Archive(fixture, 3, false) },
     ["thirdHorseSetup"] = new JObject
     {
      ["contract"] = "small-source-third-native-horse-setup-v1", ["fixtureSetupOnly"] = true, ["sixPairQualified"] = false,
      ["targetRiderId"] = Chunk7OwnedPairsSelection.FourthHorsePriorRider, ["nativeCommitCount"] = 4,
      ["nativeHorse"] = new JObject
      {
       ["mountId"] = Chunk7OwnedPairsSelection.FourthHorsePriorMount, ["mountMasterId"] = Chunk7OwnedPairsSelection.FourthHorsePriorRider,
       ["riderPetId"] = Chunk7OwnedPairsSelection.FourthHorsePriorMount, ["blueprint"] = HorseCompanionBlueprintService.UnitGuid,
       ["featureGuid"] = HorseCompanionBlueprintService.FeatureGuid, ["sourceGuid"] = "source", ["rank"] = 1
      }
     },
     ["thirdHorseManual"] = new JObject { ["contract"] = "small-third-horse-manual-producer-v1",
      ["setupCompletedBeforeSave"] = true, ["boundary"] = saved, ["arrangementAfterSave"] = saved.DeepClone() },
     ["inheritedFixture"] = new JObject { ["pairs"] = new JArray(Enumerable.Range(0, 2).Select(index => new JObject
      { ["riderId"] = roles[index * 2], ["mountId"] = roles[index * 2 + 1], ["sourceGuid"] = "source", ["rank"] = 1 })) },
     ["cleanup"] = new JObject { ["cleanupCustodySettled"] = true,
      ["partyAfter"] = new JArray(party.Select(id => new JObject { ["id"] = id, ["blueprint"] = "fixture" })) }
    }
   };
  }

  static JObject Source(SourceFixture f,bool prior=false){var r=f.request;var s=f.selection;return new JObject{["scenario"]=Selection.Scenario,["evidenceKind"]=Chunk7WorldScenarioEngine.EvidenceKind,["runId"]=s.SourceRunId,["status"]="PASS",["errors"]=new JArray(),["commit"]=prior?new string('f',40):r.Commit,["dllSha256"]=prior?new string('f',64):r.DllSha256,["dllMvid"]=prior?"ffffffff-ffff-4fff-8fff-ffffffffffff":r.DllMvid,["observations"]=new JObject{["nativeWrite"]=new JObject{["sourceSchema"]=prior?3:4,["archive"]=Archive(f,prior?3:4,true),["sha256"]=s.SourceArchiveSha256,["fileName"]="Manual_303_KMC_C7_SEED_WORLD.zks",["nativeName"]=Selection.OwnerSeedManualName,["nativeType"]="Manual",["gameId"]=r.PersistenceLoad.GameId,["gameName"]=r.PersistenceLoad.GameName,["area"]=Chunk7OwnerSeedAreaEntry.SourceArea},["ownerSeedManual"]=new JObject{["contract"]=Chunk7WorldScenarioEngine.OwnerSeedManualReceiptContract,["ancestry"]="owner-seed-derived",["disclosedAssistance"]=true,["acquisitionProof"]=false,["levelUpSave"]=false,["seedId"]=s.SeedId,["seedSha256"]=s.SeedSha256,["seedCopyUnchanged"]=true,["boundary"]=new JObject(),["processId"]=4242,["fieldWorld"]=new JObject{["gameId"]=r.PersistenceLoad.GameId,["area"]=Chunk7OwnerSeedAreaEntry.SourceArea},["twoOwners"]=new JArray(new JObject{["actorId"]=s.RiderAId,["petId"]=s.MountAId},new JObject{["actorId"]=s.RiderBId,["petId"]=s.MountBId}),["arrangement"]=new JObject{["money"]=17},["arrangementAfterSave"]=new JObject{["money"]=17}}}};}
  static int Main(string[] args){
   if (args.Length != 3) throw new ArgumentException("Expected managed, fixture and output paths.");
   var managed = args[0];
   AppDomain.CurrentDomain.AssemblyResolve += (sender, request) =>
   {
    var name = new System.Reflection.AssemblyName(request.Name).Name;
    if (name != "UnityEngine" && name != "UnityEngine.CoreModule") return null;
    return System.Reflection.Assembly.LoadFrom(System.IO.Path.Combine(managed, name + ".dll"));
   };
   Check("actual visited-entry gate returns registered actual campaign entry without adding a map row",()=>{var r=new Rig();var before=r.Game.Player.GlobalMap.Locations.Count;JObject o;var e=r.Resolve(out o);True(ReferenceEquals(e,r.Entry)&&before==r.Game.Player.GlobalMap.Locations.Count&&(bool)o["navigationAssisted"]&&!(bool)o["ordinaryTravelProof"]&&!(bool)o["authoredExitProof"]&&(int)o["transferRequests"]==0&&(int)o["saveRequests"]==0,"gate mutated or overclaimed navigation");});
   foreach(var flaw in new[]{"wrong-case","wrong-family","wrong-source","wrong-target","wrong-entry","before-exit","combat","global-map","missing-location","closed","unexplored","unseen","unrevealed","foreign-data","different-entrance","different-area","map-mutation"}){var name=flaw;Check("actual visited-entry gate refuses "+name,()=>{var r=new Rig();switch(name){case "wrong-case":r.Request.PersistenceCase="multi-exploration-auto";break;case "wrong-family":r.Request.OwnedPairs.Case="persistence-save";break;case "wrong-source":r.Request.OwnedPairs.SourceArea=new string('a',32);break;case "wrong-target":r.Request.PersistenceAreaTarget.Area=new string('a',32);break;case "wrong-entry":r.Request.PersistenceAreaTarget.EnterPoint=new string('a',32);break;case "before-exit":r.Request.PersistenceAreaTarget.AutoSaveMode="BeforeExit";break;case "combat":r.Game.Player.IsInCombat=true;break;case "global-map":r.Game.CurrentMode=GameModeType.GlobalMap;break;case "missing-location":r.Game.Player.GlobalMap.Locations.Clear();break;case "closed":r.Data.IsClosed=true;break;case "unexplored":r.Data.IsExplored=false;break;case "unseen":r.Data.IsSeen=false;break;case "unrevealed":r.Data.IsRevealed=false;break;case "foreign-data":r.Data.Blueprint=new BlueprintLocation{AssetGuidThreadSafe=r.Location.AssetGuidThreadSafe};break;case "different-entrance":r.Data.Entry=new BlueprintAreaEnterPoint{AssetGuidThreadSafe=r.Entry.AssetGuidThreadSafe,Area=r.Entry.Area};break;case "different-area":r.Entry.Area.AssetGuidThreadSafe=new string('a',32);break;case "map-mutation":r.Data.OnRead=()=>r.Game.Player.GlobalMap.Locations.Add(new BlueprintLocation(),new LocationData());break;}JObject o=null;Refuse(()=>r.Resolve(out o));True(o==null,"failed gate supplied successful observation");});}
   foreach(var seed in new[]{false,true}){var selected=seed;Check("actual area fixture adopts only declared native destination with original baseline seed="+selected,()=>{var f=new Fixture(selected);var d=Destination();var prior=f.Scope;f.Begin(d);True(f.Pending&&!f.Adopted,"admitted before transfer");f.Arrive(d);f.Adopt(d);True(f.Adopted&&!f.Pending&&!ReferenceEquals(prior,f.Scope)&&f.persistence.SemanticRestoreCount==(selected?4:0)&&f.persistence.PresentationRestoreCount==(selected?2:0)&&f.persistence.ArchivePostLoadObservedCount==(selected?4:0),"native counters reset or wrong scope retained");Refuse(()=>f.Adopt(d));});}
   foreach(var bad in new[]{"semantic","presentation","postload"}){var name=bad;Check("actual restored-start admission refuses baseline drift "+name,()=>{var f=new Fixture(true);if(name=="semantic")f.persistence.SemanticRestoreCount=0;if(name=="presentation")f.persistence.PresentationRestoreCount=0;if(name=="postload")f.persistence.ArchivePostLoadObservedCount=0;Refuse(()=>f.Begin(Destination()));True(!f.Pending,"failed preparation claimed transfer");});}
   foreach(var bad in new[]{"extra-semantic","extra-presentation","extra-postload","partial-resume","no-suspension","world-disposal","foreign-world","wrong-blueprint","request","authority","field"}){var name=bad;Check("actual area adoption retains custody on "+name,()=>{var f=new Fixture(true);var d=Destination();f.Begin(d);f.Arrive(d);var prior=f.Scope;switch(name){case "extra-semantic":f.persistence.SemanticRestoreCount++;break;case "extra-presentation":f.persistence.PresentationRestoreCount++;break;case "extra-postload":f.persistence.ArchivePostLoadObservedCount++;break;case "partial-resume":f.persistence.AreaResumeCount=1;break;case "no-suspension":f.persistence.AreaSuspensionCount=0;break;case "world-disposal":f.persistence.NativeWorldDisposalCount=1;break;case "foreign-world":f.game.Player=new Player();break;case "wrong-blueprint":f.game.CurrentlyLoadedArea=Destination();break;case "request":f.RequestChanged=true;break;case "authority":f.AuthorityChanged=true;break;case "field":f.Foreign=true;break;}Refuse(()=>f.Adopt(d));True(ReferenceEquals(prior,f.Scope)&&f.Pending&&!f.Adopted,"failed transfer dropped captured custody");});}
   Check("actual source reader keeps original Manual area separate from area cold destination",()=>{var f=new SourceFixture();f.selection.Case="owner-seed-checkpoint-load";f.request.PersistenceLoad.Area=Chunk7OwnerSeedAreaEntry.DestinationArea;f.request.PersistenceLoad.FileName="Auto_1.zks";f.request.PersistenceLoad.Sha256=new string('3',64);var a=Source(f,true);f.Read(a);True((string)f.OwnerSeedArchive["AreaId"]==Chunk7OwnerSeedAreaEntry.SourceArea&&(bool)f.OwnerSeedCandidates["crossCandidateAllowed"]&&!(bool)f.OwnerSeedCandidates["sameCandidate"],"original source was rewritten or candidate relabelled");});
   Check("actual repeated source reader admits only recorded earlier candidate",()=>{var f=new SourceFixture();f.selection.Case="owner-seed-persistence-load";f.request.PersistenceCase="multi-exploration-three-loads-manual";f.Read(Source(f,true));True(!(bool)f.OwnerSeedCandidates["sameCandidate"],"earlier source relabelled");});
   Check("actual ordinary first cold source remains same candidate",()=>{var f=new SourceFixture();f.selection.Case="owner-seed-persistence-load";f.request.PersistenceCase="multi-exploration-manual";f.Read(Source(f));Refuse(()=>f.Read(Source(f,true)));});
   foreach(var fault in new[]{"source-area","input-aliases-manual","input-aliases-seed","write-area","field-area","wrong-source-run","failed-source","schema2-write","schema2-archive","missing-disclosure","acquisition-claim","modified-seed","wrong-rider","wrong-mount","arrangement-change","malformed-candidate"}){var name=fault;Check("actual area cold source reader refuses "+name,()=>{var f=new SourceFixture();f.selection.Case="owner-seed-checkpoint-load";f.request.PersistenceLoad.Area=Chunk7OwnerSeedAreaEntry.DestinationArea;f.request.PersistenceLoad.FileName="Auto_1.zks";f.request.PersistenceLoad.Sha256=new string('3',64);var a=Source(f,true);var o=(JObject)a["observations"];switch(name){case "source-area":f.selection.SourceArea=f.request.PersistenceLoad.Area;break;case "input-aliases-manual":f.request.PersistenceLoad.Sha256=f.selection.SourceArchiveSha256;break;case "input-aliases-seed":f.request.PersistenceLoad.Sha256=f.selection.SeedSha256;break;case "write-area":o["nativeWrite"]["area"]=f.request.PersistenceLoad.Area;break;case "field-area":o["ownerSeedManual"]["fieldWorld"]["area"]=f.request.PersistenceLoad.Area;break;case "wrong-source-run":a["runId"]="other";break;case "failed-source":a["status"]="FAIL";break;case "schema2-write":o["nativeWrite"]["sourceSchema"]=2;break;case "schema2-archive":o["nativeWrite"]["archive"]["SchemaVersion"]=2;break;case "missing-disclosure":o["ownerSeedManual"]["disclosedAssistance"]=false;break;case "acquisition-claim":o["ownerSeedManual"]["acquisitionProof"]=true;break;case "modified-seed":o["ownerSeedManual"]["seedCopyUnchanged"]=false;break;case "wrong-rider":o["ownerSeedManual"]["twoOwners"][0]["actorId"]="B";break;case "wrong-mount":o["ownerSeedManual"]["twoOwners"][1]["petId"]="MA";break;case "arrangement-change":o["ownerSeedManual"]["arrangementAfterSave"]["money"]=18;break;case "malformed-candidate":a["dllMvid"]="bad";break;}Refuse(()=>f.Read(a));});}

   Check("actual cross-candidate writer 3 keeps wire bytes and normalizes the two exact pairs for writer 4", () =>
   {
    var fixture = new SourceFixture();
    var receipt = Source(fixture, true);
    var wire = (JObject)receipt["observations"]["nativeWrite"]["archive"];
    var before = wire.ToString(Newtonsoft.Json.Formatting.None);
    fixture.Read(receipt);
    var restored = MountedArchiveCodec.Decode(fixture.OwnerSeedArchive.ToString(Newtonsoft.Json.Formatting.None));
    True(wire.ToString(Newtonsoft.Json.Formatting.None) == before && (int)wire["SchemaVersion"] == 3 &&
     (int)fixture.OwnerSeedCandidates["manualSchema"] == 3 && restored.SourceSchema == 4 &&
     JToken.DeepEquals(wire["Pairs"], fixture.OwnerSeedArchive["Pairs"]) &&
     restored.Data.Pairs.SelectMany(pair => new[] { pair.Rider.Id, pair.Mount.Id }).SequenceEqual(fixture.selection.PairIds),
     "writer normalization changed the original evidence, the pair identities or the consumer shape");
   });
   Check("actual source reader refuses contradictory writer, malformed graph and old same-candidate claim", () =>
   {
    var fixture = new SourceFixture();
    var wrongWriter = Source(fixture, true);
    wrongWriter["observations"]["nativeWrite"]["sourceSchema"] = 4;
    Refuse(() => fixture.Read(wrongWriter));
    var wrongQualification = Source(fixture, true);
    wrongQualification["observations"]["capability"] = new JObject { ["nativeWriterSchema"] = 4 };
    Refuse(() => fixture.Read(wrongQualification));
    var wrongIdentity = Source(fixture, true);
    wrongIdentity["observations"]["nativeWrite"]["archive"]["CampaignId"] = "cccccccc-cccc-4ccc-8ccc-cccccccccccc";
    Refuse(() => fixture.Read(wrongIdentity));
    var wrongShape = Source(fixture, true);
    ((JObject)wrongShape["observations"]["nativeWrite"]["archive"])["StepTravel"] = new JArray();
    Refuse(() => fixture.Read(wrongShape));
    var wrongCandidate = Source(fixture);
    wrongCandidate["observations"]["nativeWrite"]["sourceSchema"] = 3;
    wrongCandidate["observations"]["nativeWrite"]["archive"] = Archive(fixture, 3, true);
    Refuse(() => fixture.Read(wrongCandidate));
   });
   Check("actual batch171-shaped fourth-Horse reader accepts its pinned schema-3 writer and exact roles", () =>
   {
    var fixture = new SourceFixture();
    var receipt = FourthHorse(fixture);
    var before = receipt.ToString(Newtonsoft.Json.Formatting.None);
    fixture.ReadFourthHorse(receipt);
    True(receipt.ToString(Newtonsoft.Json.Formatting.None) == before &&
     (string)fixture.World["mainActorId"] == fixture.selection.RiderAId &&
     fixture.World["party"].Any(row => (string)row["id"] == Chunk7OwnedPairsSelection.FourthHorsePriorMount),
     "historical receipt bytes or exact roles changed");
   });
   Check("actual fourth-Horse reader refuses the wrong pin and a substituted writer shape", () =>
   {
    var fixture = new SourceFixture();
    var wrongHash = FourthHorse(fixture);
    wrongHash["observations"]["nativeWrite"]["sha256"] = new string('a', 64);
    Refuse(() => fixture.ReadFourthHorse(wrongHash));
    var wrongWriter = FourthHorse(fixture);
    wrongWriter["observations"]["nativeWrite"]["archive"] = Archive(fixture, 4, false);
    Refuse(() => fixture.ReadFourthHorse(wrongWriter));
   });
   foreach (var prior in new[] { true, false })
   {
    Check("actual Manticore Manual intake uses its outer writer-" + (prior ? 3 : 4) + " declaration", () =>
    {
     var fixture = new SourceFixture();
     var receipt = ManticoreManual(fixture, prior);
     var original = receipt.DeepClone();
     fixture.ReadManticore(receipt);
     True(JToken.DeepEquals(original, receipt) && receipt["observations"]["nativeWrite"]["sourceSchema"] == null &&
      (int)fixture.OwnerSeedArchive["SchemaVersion"] == 4 && (int)fixture.OwnerSeedCandidates["manualSchema"] == (prior ? 3 : 4) &&
      (bool)fixture.OwnerSeedCandidates["sameCandidate"] == !prior &&
      JToken.DeepEquals(fixture.OwnerSeedArchive["Pairs"], receipt["observations"]["nativeWrite"]["archive"]["Pairs"]) &&
      JToken.DeepEquals(fixture.OwnerSeedArchive["Slots"], receipt["observations"]["nativeWrite"]["archive"]["Slots"]),
      "producer or restored identities changed");
    });
   }
   Check("actual Manticore Manual intake refuses a contradictory writer, changed graph or wrong raw pin", () =>
   {
    var fixture = new SourceFixture();
    var wrongWriter = ManticoreManual(fixture, true);
    wrongWriter["observations"]["nativeWrite"]["sourceSchema"] = 4;
    Refuse(() => fixture.ReadManticore(wrongWriter));
    var wrongGraph = ManticoreManual(fixture, true);
    wrongGraph["observations"]["nativeWrite"]["archive"]["Pairs"][0]["Generation"] = 99;
    Refuse(() => fixture.ReadManticore(wrongGraph));
    var wrongPin = ManticoreManual(fixture, false);
    wrongPin["observations"]["nativeWrite"]["sha256"] = new string('9', 64);
    Refuse(() => fixture.ReadManticore(wrongPin));
   });
   CombatCheckpointIntake(args[1], args[2]);
   Console.WriteLine("OWNER SEED ACTUAL AREA CONNECTION PASS="+passed+" FAIL="+failed+"; actual gate, scope and source methods; native containers and dispatch are facades.");return failed==0?0:1;
  }
 }
}
