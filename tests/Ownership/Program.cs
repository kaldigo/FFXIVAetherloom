using Newtonsoft.Json.Linq;
using System.Text.Json;
using Aetherloom;

if(args.Length==2&&args[0]=="--analyse-appearance")
{
    var input=(JObject)JObject.Parse(File.ReadAllText(args[1]))["Plans"]!;
    var requests=AppearanceDiscovery.Requests(input).ToArray();
    var count=requests.Select(pair=>AppearanceDiscovery.Settings(pair.Base,pair.Plan))
        .Count(x=>x.HasValues);
    Console.WriteLine($"Scanned {input.Count} plans, found {requests.Length} candidate requests, {count} with managed settings.");
    return;
}
AppearanceDiscoveryChecks.Run();
CrestChecks.Run();
FormStateChecks.Run();
OverlayChecks.Run();

const uint boots = 400;
void Check(OwnershipSnapshot snapshot, string expected, bool current = true, bool exempt = false)
{
    var actual = snapshot.Availability(boots, exempt, current);
    if (actual != expected) throw new Exception($"Expected {expected}, got {actual}.");
}

var empty = new OwnershipSnapshot([], [], [], [], []);
Check(empty, "Missing");
Check(empty with { Bags = [boots] }, "Inventory");
Check(empty with { Bags = [], Armoury = [boots] }, "Armoury Chest");
Check(empty with { Equipped = [boots] }, "Equipped");
Check(empty with { Dresser = [boots] }, "Glamour Dresser");
Check(empty with { Armoire = [boots] }, "Armoire");
Check(empty with { Armoury = null }, "Unconfirmed");
Check(empty with { Armoury = null, Bags = [boots] }, "Inventory");
Check(empty with { Bags = [boots] }, "Unconfirmed", current: false);
Check(empty, "Source exemption", exempt: true);
var stored = JsonSerializer.Serialize(empty with { Armoury = [boots] });
Check(JsonSerializer.Deserialize<OwnershipSnapshot>(stored)!, "Armoury Chest");
var legacy = JsonSerializer.Deserialize<OwnershipSnapshot>("""{"Dresser":[400],"Armoire":[]}""")!;
Check(legacy, "Glamour Dresser");
Check(legacy with { Dresser = [] }, "Unconfirmed");
// A cold login loads yesterday's armoire and refreshes carried containers before the cabinet opens.
var persistedArmoire=JsonSerializer.Serialize(empty with { Armoire=[boots] });
var login=JsonSerializer.Deserialize<OwnershipSnapshot>(persistedArmoire)! with { Bags=[99],Armoury=[],Equipped=[] };
Check(JsonSerializer.Deserialize<OwnershipSnapshot>(JsonSerializer.Serialize(login))!, "Armoire");
Check(login.RefreshArmoire(false,()=>throw new Exception("Read closed armoire at login")), "Armoire");
Check(login.RefreshArmoire(true,()=>null), "Armoire");
Check(login.RefreshArmoire(true,()=>[]), "Missing");
Check((login with { Armoire=null }).RefreshArmoire(false,()=>[]), "Unconfirmed");
Console.WriteLine("Ownership checks passed.");

var planned=JObject.Parse("""{"Body":{"ItemId":50,"Stain":3,"Stain2":7,"Apply":true,"ApplyStain":true},"Ears":{"ItemId":400,"Apply":true},"Feet":{"ItemId":50,"Apply":false},"Hat":{"Show":false,"Apply":true}}""");
var original=planned.DeepClone();
var playerLook=JObject.Parse("""{"Race":{"Value":4,"Apply":true},"Hairstyle":{"Value":2,"Apply":true}}""");
var hair=JObject.Parse("""{"Hairstyle":{"Value":22,"Apply":true}}""");
var weapon=JObject.Parse("""{"ItemId":50,"Apply":true}""");
var playerGear=JObject.Parse("""{"MainHand":{"ItemId":41,"Apply":true}}""");
foreach(bool bypass in new[]{false,true,false})
{
    var skipped=new List<string>();
    var plan=new JObject { ["Equipment"]=planned,["Customize"]=hair,["BypassOwnership"]=bypass };
    var payload=WardrobeApplication.BuildPlan(playerGear,playerLook,plan,
        ["MainHand","Body","Ears","Feet"],["Hairstyle"],weapon,id=>id==400,skipped,out var applyLook);
    var gear=payload["Equipment"]!;
    if((gear["Body"]!=null)!=bypass || gear["MainHand"]!.Value<uint>("ItemId")!=(bypass?50u:41u)
        || gear["MainHand"]!.Value<bool>("Apply")!=bypass || gear["Ears"]==null || gear["Feet"]!=null
        || (bypass && gear["Body"]!.Value<byte>("Stain2")!=7) || skipped.Count!=(bypass?0:2)
        || !applyLook || payload["Customize"]!["Race"]!.Value<bool>("Apply")
        || payload["Customize"]!["Hairstyle"]!.Value<byte>("Value")!=22 || !JToken.DeepEquals(planned,original))
        throw new Exception("Ownership bypass changed the wrong slots, appearance or saved plan.");
}
Console.WriteLine("Wardrobe application checks passed.");

foreach(var field in new[]{"Weapon","Hat","Visor","VieraEars"})
foreach(bool show in new[]{false,true})
foreach(bool manual in new[]{false,true})
{
    string attribute=field=="Visor"?"IsToggled":"Show";
    var currentGear=(JObject)playerGear.DeepClone();
    currentGear[field]=new JObject{[attribute]=!show};
    var design=new JObject{["Equipment"]=new JObject{[field]=new JObject{[attribute]=show,["Apply"]=true}},["Customize"]=new JObject()};
    var payload=WardrobeApplication.BuildPlan(currentGear,playerLook,design,["MainHand","OffHand"],["Hairstyle"],null,_=>false,[],out var applyLook);
    if(!WardrobeApplication.PlanRestoration(new JObject(),payload,currentGear,playerLook,manual,_=>null,["Hairstyle"],out var displayTracked,out _)
        || payload["Equipment"]![field]!.Value<bool>(attribute)!=show || !payload["Equipment"]![field]!.Value<bool>("Apply")
        || payload["Equipment"]!["MainHand"]!.Value<bool>("Apply") || applyLook
        || ((JObject)payload["Customize"]!).Properties().Any(p=>p.Value is JObject entry && entry.Value<bool>("Apply"))
        || displayTracked[field]!.Value<bool>("Applied")!=show)
        throw new Exception("Display-only design changed equipment or appearance, or lost its display setting.");
    var actualGear=(JObject)currentGear.DeepClone();
    actualGear[field]=payload["Equipment"]![field]!.DeepClone();
    var cleared=WardrobeApplication.BuildPlan(actualGear,playerLook,new JObject{["Equipment"]=new JObject(),["Customize"]=new JObject()},["MainHand","OffHand"],[],null,_=>false,[],out _);
    if(!WardrobeApplication.PlanRestoration(displayTracked,cleared,actualGear,playerLook,false,_=>null,[],out _,out _)
        || cleared["Equipment"]![field]!.Value<bool>(attribute)!=!show)
        throw new Exception("Assignment fallback did not restore the display setting.");
}

var zoneDesign=Guid.NewGuid();
var jobDesign=Guid.NewGuid();
var otherJob=Guid.NewGuid();
var bindings=new JObject{["Zones"]=new JObject{["200"]=zoneDesign.ToString()},["Jobs"]=new JObject{["10"]=jobDesign.ToString(),["11"]=otherJob.ToString()}};
var plans=new Dictionary<Guid,JObject>();
foreach(var designId in new[]{zoneDesign,jobDesign,otherJob})
    plans[designId]=new JObject{["Equipment"]=planned.DeepClone(),["Customize"]=hair.DeepClone(),["BypassOwnership"]=designId==zoneDesign};
foreach(bool zoneBypass in new[]{true,false})
{
    plans[zoneDesign]["BypassOwnership"]=zoneBypass;
    plans[jobDesign]["BypassOwnership"]=!zoneBypass;
    plans[otherJob]["BypassOwnership"]=!zoneBypass;
    foreach(var (job,zone,expected) in new[]{(10u,100u,jobDesign),(10u,200u,zoneDesign),(11u,200u,zoneDesign),(11u,100u,otherJob)})
    {
        var target=WardrobeAssignment.Resolve(bindings,123,job,zone,plans.ContainsKey);
        if(target?.Design!=expected)throw new Exception("Incorrect zone/job priority or job fallback.");
        var skipped=new List<string>();
        var payload=WardrobeApplication.BuildPlan(playerGear,playerLook,plans[target.Value.Design],
            ["Body","Ears","Feet"],["Hairstyle"],null,id=>id==400,skipped,out _);
        if((payload["Equipment"]!["Body"]!=null)!=plans[expected].Value<bool>("BypassOwnership") || payload["Equipment"]!["Feet"]!=null)
            throw new Exception("Assignment applied the wrong design's ownership policy.");
    }
}
if(WardrobeAssignment.Resolve(bindings,123,12,100,plans.ContainsKey)!=null
    || WardrobeAssignment.Resolve(bindings,123,10,200,id=>id!=zoneDesign)?.Design!=jobDesign)
    throw new Exception("Unassigned or deleted design fallback failed.");
Console.WriteLine("Job and zone assignment checks passed.");

{
    var plan=JObject.Parse("""{"Equipment":{"MainHand":{"ItemId":100},"OffHand":{"ItemId":300,"Stain2":12,"Apply":true}},"AdditionalMainHands":{"MainHand/paladin":{"ItemId":200}}}""");
    WardrobeWeapons.Upgrade(plan,(main,off)=>main==200 && off==300);
    var hands=WardrobeWeapons.Hands(plan).ToArray();
    var shield=WardrobeWeapons.OffHand(plan,hands[1].Key,hands[1].Slot,2,false)!;
    if(shield.Value<uint>("ItemId")!=300 || shield.Value<byte>("Stain2")!=12 || plan["Equipment"]!["OffHand"]!=null)
        throw new Exception("Legacy shield was not retained with its compatible alternate.");
    if(WardrobeWeapons.OffHand(plan,hands[0].Key,hands[0].Slot,3,false)!=null ||
        WardrobeWeapons.OffHand(plan,hands[0].Key,hands[0].Slot,84,true)!.Value<uint>("ItemId")!=100)
        throw new Exception("Independent and built-in off hands were confused.");
    if(!WardrobeStore.ItemIds(new JObject{["design"]=plan},new[]{"MainHand","OffHand"},_=>true).SequenceEqual(new uint[]{100,200,300}))
        throw new Exception("Steward lost a paired item.");
    ((JObject)plan["PairedOffHands"]!).Remove(hands[1].Key);
    var emptyShield=WardrobeWeapons.OffHand(plan,hands[1].Key,hands[1].Slot,2,false)!;
    if(!emptyShield.Value<bool>("Apply") || emptyShield.Value<uint>("ItemId")!=WardrobeWeapons.EmptyShield ||
        WardrobeWeapons.OffCategory(8)!=11 || WardrobeWeapons.OffCategory(9)!=0 || WardrobeWeapons.OffCategory(12)!=13)
        throw new Exception("Empty shield or off-hand eligibility failed.");
}
var wearablePlan=JObject.Parse("""{"Equipment":{"Body":{"ItemId":1,"Apply":true},"Ears":{"ItemId":2,"Apply":false,"ApplyStain":true}},"AdditionalMainHands":{"MainHand/2":{"ItemId":3,"Apply":true}},"Tags":["gender:Male"],"BypassOwnership":true}""");
int ItemMask(ulong id)=>id switch {1=>WardrobeWearability.Everyone,2=>0x101,3=>0x280,_=>0};
int Mask()=>WardrobeWearability.DesignMask(wearablePlan,["Body","Ears"],ItemMask);
var gearMask=Mask();
if(!WardrobeWearability.Allows(gearMask,8,1) || WardrobeWearability.Allows(gearMask,1,1) || WardrobeWearability.Allows(gearMask,8,0))
    throw new Exception("Re-evaluate the same equipment against the visible race and gender.");
wearablePlan["Equipment"]!["Ears"]!["Apply"]=true;
if(WardrobeWearability.Allows(Mask(),8,1))throw new Exception("An incompatible accessory must hide the design.");
wearablePlan.Remove("AdditionalMainHands");
if(!WardrobeWearability.Allows(Mask(),1,0))throw new Exception("Compatible restricted gear must remain available.");
Console.WriteLine("Wardrobe wearability checks passed.");

var chainRules=new JObject();
string[] coast=["region:22","any"], limsa=["city:500","cities",..coast], inn=["territory:177","inn",..limsa];
string[] warrior=["job:21","role:0","any"], paladin=["job:19","role:0","any"];
Guid regional=Guid.NewGuid(), cityTank=Guid.NewGuid(),cityWar=Guid.NewGuid(),innOwner=Guid.NewGuid();
void Demand(bool value,string why){if(!value)throw new Exception(why);}
bool Visible(Guid _)=>true;
Demand(WardrobeAssignment.Edit(chainRules,"region:22|job:21",regional,null,false),"Create region rule");
Demand(WardrobeAssignment.Winner(chainRules,inn,warrior,Visible)?.Design==regional,"Inn inherits region without entry history");
Demand(WardrobeAssignment.Previous(chainRules,limsa,warrior,"job:21",Visible)?.Design==regional,"Editor reports the next regional Warrior rule");
WardrobeAssignment.Edit(chainRules,"city:500|role:0",cityTank,null,false);
WardrobeAssignment.Edit(chainRules,"city:500|job:21",cityWar,null,false);
Demand(WardrobeAssignment.Winner(chainRules,inn,warrior,Visible)?.Design==cityWar && WardrobeAssignment.Winner(chainRules,inn,paladin,Visible)?.Design==cityTank,"City/job specificity inside inn");
Demand(WardrobeAssignment.Previous(chainRules,inn,warrior,"any",Visible)?.Design==cityWar,"Inn generic overrides city specific");
WardrobeAssignment.Edit(chainRules,"inn|any",innOwner,null,false);
Demand(WardrobeAssignment.Winner(chainRules,inn,warrior,Visible)?.Design==innOwner,"Inn rule wins");
Demand(!WardrobeAssignment.Edit(chainRules,"inn|any",cityTank,null,false) && !WardrobeAssignment.Edit(chainRules,"inn|any",cityTank,cityWar,false),"Duplicate or stale move rejected");
Demand(WardrobeAssignment.Edit(chainRules,"inn|any",cityTank,innOwner,false) && chainRules.Count==4,"Confirmed move replaces one owner");
var allCities=Guid.NewGuid();
Demand(WardrobeAssignment.Edit(chainRules,"cities|any",allCities,null,false),"Create all-cities assignment");
Demand(!WardrobeAssignment.Edit(chainRules,"cities|any",regional,null,false),"Reject duplicate all-cities assignment");
Demand(WardrobeAssignment.Winner(chainRules,["territory:178","inn","city:504","cities","region:24","any"],warrior,Visible)?.Design==cityTank,"Inn override wins above all cities");
Demand(WardrobeAssignment.Winner(chainRules,["city:504","cities","region:24","any"],warrior,Visible)?.Design==allCities,"All cities matches a different city");
Demand(WardrobeAssignment.Winner(chainRules,limsa,warrior,Visible)?.Design==cityWar,"Specific city wins above all cities");
Demand(WardrobeAssignment.Previous(chainRules,limsa,warrior,"any",Visible)?.Design==allCities,"City editor shows all cities as its fallback");
Demand(WardrobeAssignment.Winner(chainRules,coast,warrior,Visible)?.Design==regional,"Countryside retains its regional assignment");
var batchRules=new JObject{["cities|job:21"]=cityWar.ToString()};
var batchOriginal=batchRules.DeepClone();
var requested=new Dictionary<string,Guid?>{["cities|job:19"]=null,["cities|job:21"]=null};
Demand(!WardrobeAssignment.EditMany(batchRules,regional,requested) && JToken.DeepEquals(batchRules,batchOriginal),"Conflicting batch must not partially save");
requested["cities|job:21"]=cityWar;
Demand(WardrobeAssignment.EditMany(batchRules,regional,requested) && batchRules.Count==2
    && batchRules.Properties().All(p=>p.Value.ToString()==regional.ToString()),"Confirmed batch adds and moves all assignments");
var retry=requested.Keys.ToDictionary(key=>key,_=>(Guid?)regional);
Demand(WardrobeAssignment.EditMany(batchRules,regional,retry) && batchRules.Count==2,"Repeated batch does not duplicate assignments");
var aliases=JObject.Parse("""{"Jobs":{"021":"invalid","21":"00000000-0000-0000-0000-000000000001","0021":"00000000-0000-0000-0000-000000000002","bad":{}}}""");
Demand(WardrobeAssignment.Rules(aliases).Count==1 && WardrobeAssignment.Rules(aliases).Count==1,"Malformed and duplicate legacy conditions migrate idempotently");
// Location simplification preserves owners and archives ambiguous/removed conditions.
var simplified=new JObject{["100"]=new JObject{["Rules"]=new JObject{
    ["city:500|any"]=cityWar.ToString(),["territory:128|any"]=cityWar.ToString(),
    ["territory:129|any"]=regional.ToString(),["area:128:5|any"]=regional.ToString(),
    ["territory:282|job:21"]=cityWar.ToString(),["personal|any"]=cityTank.ToString(),
    ["territory:135|any"]=regional.ToString(),
    ["territory:128|job:21"]=cityWar.ToString(),["territory:129|job:21"]=regional.ToString(),
    ["territory:128|job:19"]=cityWar.ToString(),["territory:129|job:19"]=cityWar.ToString()}}};
string? CanonicalPlace(string place)=>place switch {
    "territory:128" or "territory:129"=>"city:500",
    "area:128:5" or "territory:282"=>null,
    _=>place};
Demand(WardrobeLocationPolicy.Migrate(simplified,CanonicalPlace),"Location migration runs once");
var simplifiedSettings=(JObject)simplified["100"]!;
var simplifiedRules=(JObject)simplifiedSettings["Rules"]!;
Demand(simplifiedRules.Count==4 && WardrobeAssignment.Owner(simplifiedRules,"city:500|any")==cityWar,"Canonical rule wins; same-owner aliases deduplicate");
Demand(simplifiedSettings["ReviewRules"] is JObject {Count:5},"Conflicts, removed areas and house sizes remain available for review");
Demand(simplifiedSettings["ReviewRules"]?["territory:129|any"]?["Design"]?.ToString()==regional.ToString(),"Conflicting owner is retained");
Demand(simplifiedRules["city:500|job:21"]==null,"Conflicting aliases without an existing canonical owner do not choose a winner");
Demand(WardrobeAssignment.Owner(simplifiedRules,"city:500|job:19")==cityWar,"Same-owner aliases without a canonical rule migrate once");
var migratedSnapshot=simplified.DeepClone();
Demand(!WardrobeLocationPolicy.Migrate(simplified,CanonicalPlace) && JToken.DeepEquals(simplified,migratedSnapshot),"Migration is idempotent including review entries");
foreach(var property in new[]{"personal","apartment","fc","chambers"})
{
    var propertyChain=WardrobeLocationPolicy.PropertyChain(property);
    Demand(propertyChain[0]==property && propertyChain[^1]=="properties","Specific property precedes its umbrellas");
    Demand(propertyChain[1]==(property is "personal" or "apartment"?"mine":"fc-properties"),"Personal and FC properties remain separate");
}
Demand(WardrobeLocationPolicy.FieldOperation(41) && WardrobeLocationPolicy.FieldOperation(48) && WardrobeLocationPolicy.FieldOperation(61)
    && !WardrobeLocationPolicy.FieldOperation(3),"Eureka, Bozja and new field operations are included without dungeons");
Demand(WardrobeLocationPolicy.HousingChain(14,null).SequenceEqual(new[]{"inside","housing"}),"Unnamed remodelled housing is still an interior");
var remodelledHall=WardrobeLocationPolicy.PropertyChain("fc").Concat(WardrobeLocationPolicy.HousingChain(14,null)).Append("any").ToArray();
var fcRules=new JObject{["any|job:21"]=regional.ToString(),["properties|any"]=cityWar.ToString()};
Demand(WardrobeAssignment.Winner(fcRules,remodelledHall,warrior,Visible)?.Design==cityWar,"My and FC properties overrides the job outfit in a remodelled FC hall");
Demand(WardrobeLocationPolicy.Zone(49) && WardrobeLocationPolicy.Zone(1) && WardrobeLocationPolicy.Zone(61)
    && !WardrobeLocationPolicy.Zone(4),"Zone includes Island Sanctuary and field operations without ordinary duties");
var islandRules=new JObject{["any|job:21"]=regional.ToString(),["territory:1055|any"]=cityWar.ToString()};
Demand(WardrobeAssignment.Winner(islandRules,["territory:1055","any"],warrior,Visible)?.Design==cityWar,"Island Sanctuary overrides a job-only assignment");
var nativePlan=JObject.Parse("""{"Equipment":{"MainHand":{"ItemId":100,"Apply":true,"ApplyStain":true,"Stain":3,"Stain2":4},"Body":{"ItemId":200,"Apply":true,"ApplyStain":false},"Head":{"ItemId":0,"Apply":true},"Hands":{"ItemId":300,"Apply":false,"ApplyStain":false},"RFinger":{"ItemId":401,"Apply":true},"LFinger":{"ItemId":402,"Apply":true}},"AdditionalMainHands":{"MainHand/2":{"ItemId":101,"Apply":true,"ApplyStain":true,"Stain":7,"Stain2":8}},"Customize":{"Hairstyle":{"Value":8,"Apply":true}}}""");
var nativeRequests=WardrobePlatePlan.Build(nativePlan,"MainHand/2",(_,_)=>WardrobeWeapons.Empty());
Demand(nativeRequests.Single(p=>p.Slot=="MainHand") is {Item:101,First:7,Second:8},"Plate copy uses the previewed main hand and both dyes");
Demand(nativeRequests.Single(p=>p.Slot=="OffHand") is {Item:0,ApplyItem:true},"Empty paired shield explicitly clears the native plate slot");
Demand(nativeRequests.Single(p=>p.Slot=="Head") is {Item:0,ApplyItem:true} && !nativeRequests.Any(p=>p.Slot=="Hands"),"Plate copy keeps explicit empty slots and omits disabled slots");
Demand(nativeRequests.Single(p=>p.Slot=="RFinger").Index==10 && nativeRequests.Single(p=>p.Slot=="LFinger").Index==11,"Native plate rings map to their proper sides");
Demand(nativeRequests.Single(p=>p.Slot=="Body") is {ApplyItem:true,ApplyDye:false} && nativeRequests.Length==6,"Plate copy preserves item/dye flags and excludes appearance");
foreach(byte valuable in new byte[]{101,102,103})
{
    var dyeChoices=new[]{new PlateSource(0,0,100,0,3),new PlateSource(1,7,100,valuable,0)};
    Demand(WardrobePlatePlan.Choose(100,valuable,3,dyeChoices) is {Kind:1,SourceId:7},"Preserve an existing valuable dye before an ordinary dye");
    Demand(WardrobePlatePlan.Choose(100,valuable,0,new[]{new PlateSource(0,0,100,0,0),new PlateSource(1,8,100,valuable,3)}) is {Kind:1},"An unstained match must not outweigh preservation of a valuable dye");
}
Demand(WardrobePlatePlan.Choose(100,101,102,new[]{new PlateSource(0,0,100,101,0),new PlateSource(1,9,100,101,102)}) is {SourceId:9},"Preserve both valuable channels when a matching copy exists");
Demand(WardrobePlatePlan.Choose(100,0,3,new[]{new PlateSource(0,0,100,0,0),new PlateSource(1,8,100,4,3)}) is {Kind:1},"Prefer an actual ordinary dye match to an unstained channel");
Demand(WardrobePlatePlan.Choose(100,104,3,new[]{new PlateSource(0,0,100,0,3),new PlateSource(1,8,100,104,0)}) is {Kind:0},"Valuable-dye priority applies only to the agreed three dyes");
var shieldOnly=(JObject)nativePlan.DeepClone();shieldOnly["Equipment"]!["MainHand"]!["Apply"]=false;shieldOnly["Equipment"]!["MainHand"]!["ApplyStain"]=false;
Demand(WardrobePlatePlan.Build(shieldOnly,"MainHand",(_,_)=>new JObject{["ItemId"]=44,["Apply"]=true}).Single(p=>p.Slot=="OffHand").Item==44,"Paired shield can be copied independently of a disabled main hand");
var plateSources=new[]{new PlateSource(0,0,100,0,0),new PlateSource(1,4,1000100,3,4),new PlateSource(2,9,100,0,0)};
Demand(WardrobePlatePlan.Choose(100,3,4,plateSources) is {Kind:1,SourceId:4},"Prefer a dresser copy already carrying both dyes, including HQ item IDs");
Demand(WardrobePlatePlan.Choose(100,0,0,plateSources) is {Kind:0},"Keep the current plate item when it already matches");
Demand(WardrobePlatePlan.Choose(999,0,0,plateSources)==null,"A missing physical item does not get invented by the native plate copy");
Console.WriteLine("Native plate planning and source selection passed.");

// Physical equipment emptiness wins over stored ownership and the ownership bypass.
var followPlan=JObject.Parse("""{"Equipment":{"Head":{"ItemId":99,"Apply":true,"ApplyStain":true},"Body":{"ItemId":50,"Apply":true,"ApplyStain":true},"Ears":{"ItemId":400,"Apply":true}},"Customize":{"Hairstyle":{"Value":22,"Apply":true}}}""");
var physicalEmpty=new HashSet<string>{"Head","Body","Ears"};
foreach(bool bypassEmpty in new[]{false,true})
{
    followPlan["BypassOwnership"]=bypassEmpty;
    var constrained=WardrobeApplication.BuildPlan(new(),playerLook,followPlan,["Head","Body","Ears"],["Hairstyle"],null,_=>true,[],out var keepsLook,physicalEmpty);
    Demand(!((JObject)constrained["Equipment"]!).Properties().Any() && keepsLook && constrained["Customize"]!["Hairstyle"]!.Value<int>("Value")==22,"Empty equipped slots suppress gear without suppressing the design appearance");
    foreach(bool manualFollow in new[]{false,true})
    {
        var priorManaged=JObject.Parse("""{"Head":3,"Body":3,"Ears":1}""");
        var clear=(JObject)constrained.DeepClone();
        Demand(WardrobeApplication.PlanRestoration(priorManaged,clear,new(),playerLook,manualFollow,_=>new JObject{["ItemId"]=0,["Stain"]=0,["Stain2"]=0},["Hairstyle"],out var trackedEmpty,out _,null,physicalEmpty),"Empty slots release in manual and assignment mode");
        Demand(clear["Equipment"]!["Head"]!.Value<uint>("ItemId")==0 && clear["Equipment"]!["Head"]!.Value<bool>("Apply")
            && trackedEmpty["Head"]==null && trackedEmpty["Body"]==null && trackedEmpty["Ears"]==null,"Unequipping clears the previous overrides and stops tracking those equipment slots");
    }
}
var gearOnly=WardrobeApplication.BuildPlan(new(),playerLook,followPlan,["Head","Body","Ears"],[],null,_=>true,[],out var changedLook,physicalEmpty);
var linkedTracking=JObject.Parse("""{"Head":3,"Body":3,"Hairstyle":{"Before":2,"Applied":22,"Base":true},"Race":{"Before":1,"Applied":4,"Base":true}}""");
Demand(WardrobeApplication.PlanRestoration(linkedTracking,gearOnly,new(),playerLook,true,_=>new JObject{["ItemId"]=0},[],out var keepBase,out _,null,physicalEmpty)
    && !changedLook && JToken.DeepEquals(keepBase["Hairstyle"],linkedTracking["Hairstyle"]) && JToken.DeepEquals(keepBase["Race"],linkedTracking["Race"]),"Following removed gear preserves linked base and appearance tracking");
var reEquipped=WardrobeApplication.BuildPlan(new(),playerLook,followPlan,["Head","Body","Ears"],[],null,_=>true,[],out _,new HashSet<string>{"Ears"});
Demand(reEquipped["Equipment"]!["Head"]!.Value<bool>("Apply") && reEquipped["Equipment"]!["Body"]!.Value<bool>("Apply") && reEquipped["Equipment"]!["Ears"]==null,"Putting gear back on allows the active design to apply to those slots again");
var wornTwin=new JObject{["ItemId"]=100,["Worn"]=true,["Stain"]=4};var noOff=new JObject{["ItemId"]=0,["Worn"]=false};
Demand(WardrobeWeapons.EffectiveOffHand(wornTwin,noOff,84,true).Value<bool>("Worn"),"Implicit paired weapons stay present when the separate off-hand inventory slot is empty");
Demand(!WardrobeWeapons.EffectiveOffHand(wornTwin,noOff,2,true).Value<bool>("Worn"),"An unequipped shield remains empty rather than inheriting the main hand");
Console.WriteLine("Equipped-slot following and appearance preservation passed.");

var clearedSlot=new JObject{["ItemId"]=50,["Apply"]=true,["ApplyStain"]=true,["Stain"]=3};
WardrobeSlotActions.Remove(clearedSlot);
Demand(clearedSlot.Value<uint>("ItemId")==0 && !clearedSlot.Value<bool>("Apply") && !clearedSlot.Value<bool>("ApplyStain"),"Empty slot removes the design item and dye overrides");
var clearedPlan=new JObject{["Equipment"]=new JObject{["Body"]=clearedSlot},["Customize"]=new JObject()};
foreach(bool clearManually in new[]{false,true})
{
    var clearPayload=WardrobeApplication.BuildPlan(new(),playerLook,clearedPlan,["Body"],[],null,_=>false,[],out _);
    var clearPrior=new JObject{["Body"]=3,["Head"]=1};
    Demand(WardrobeApplication.PlanRestoration(clearPrior,clearPayload,new(),playerLook,clearManually,_=>new JObject{["ItemId"]=777,["Stain"]=4,["Stain2"]=5},[],out var clearNext,out _),"Explicit empty slot releases old overrides in both modes");
    Demand(clearPayload["Equipment"]!["Body"]!.Value<uint>("ItemId")==777 && clearPayload["Equipment"]!["Body"]!.Value<byte>("Stain2")==5
        && clearPayload["Equipment"]!["Body"]!["Revert"]==null && clearNext["Body"]==null,"Empty slot shows equipped gear and dyes without tracking a new design item");
}
var clearedNative=WardrobePlatePlan.Build(clearedPlan,"MainHand",(_,_)=>null).Single();
Demand(clearedNative is {Slot:"Body",Item:0,ApplyItem:true},"An explicitly emptied design slot clears its native plate image");
Demand(WardrobeSlotActions.InvisibleItem("Body")==10033 && WardrobeSlotActions.InvisibleItem("Head")==10032
    && WardrobeSlotActions.InvisibleItem("RFinger")==9295 && WardrobeSlotActions.InvisibleItem("LFinger")==9295
    && WardrobeSlotActions.InvisibleItem("MainHand")==0 && WardrobeSlotActions.InvisibleItem("OffHand")==0,"Invisible picks the matching Emperor item only for supported slots");
var invisiblePlan=new JObject{["Equipment"]=new JObject{["Body"]=new JObject{["ItemId"]=10033,["Apply"]=true}},["Customize"]=new JObject()};
var lockedInvisible=WardrobeApplication.BuildPlan(new(),new(),invisiblePlan,["Body"],[],null,_=>false,[],out _);
Demand(lockedInvisible["Equipment"]!["Body"]==null,"Invisible items still obey ownership restrictions");
Console.WriteLine("Empty slot versus invisible selection and restoration passed.");

var restrictions=new WardrobeRestrictions();
Demand(restrictions.Exempts(1) && restrictions.Exempts(2) && restrictions.Exempts(3) && !restrictions.Exempts(4) && !restrictions.Exempts(8),"Default restrictions preserve store and event exceptions while restricting gameplay sources");
Demand(!restrictions.With("Store",true).Exempts(3) && restrictions.With("Store",true).Exempts(2),"Store restriction includes overlapping store/event items without restricting event-only gear");
Demand(restrictions.With("PvP",false).Exempts(4) && !restrictions.With("PvP",false).Exempts(12),"PvP exemption does not bypass a restricted normal acquisition route");
Demand(!restrictions.With("Other",false).Exempts(16) && !restrictions.With("Other",false).Exempts(17) && !restrictions.Exempts(0) && !restrictions.Exempts(32),"Unknown acquisition sources remain restricted");
var roundTrip=JObject.FromObject(restrictions.With("PvP",false).With("Store",true)).ToObject<WardrobeRestrictions>();
Demand(roundTrip==new WardrobeRestrictions(true,false,false,true),"Restrictions persist independently of individual designs");
var completedOnly=restrictions.With("CompletedDuties",false);
var marketableOnly=restrictions.With("Marketable",false);
var completedDuties=new HashSet<uint>{100};
Demand(!restrictions.Exempts(8,true,[100],completedDuties),"New allowances default off");
Demand(marketableOnly.Exempts(16,true,[],new HashSet<uint>()) && !marketableOnly.Exempts(16,false,[],new HashSet<uint>()),"Marketability is an independent allowance even with unknown acquisition sources");
Demand(completedOnly.Exempts(8,false,[200,100],completedDuties) && !completedOnly.Exempts(8,false,[200],completedDuties),"Any completed exact source duty qualifies, without unlocking other difficulties");
Demand(!completedOnly.Exempts(8,false,[],completedDuties) && !completedOnly.Exempts(8,false,[100],new HashSet<uint>()),"Unmapped items and another character's empty completion cache do not qualify");
var cachedCompletion=JsonSerializer.Deserialize<OwnershipSnapshot>(JsonSerializer.Serialize(empty with {CompletedDuties=completedDuties}))!;
Demand(cachedCompletion.CompletedDuties!.SetEquals(completedDuties) && legacy.CompletedDuties==null,"Completion cache survives sessions and legacy caches remain readable");
Demand(JObject.FromObject(completedOnly.With("Marketable",false)).ToObject<WardrobeRestrictions>()==new WardrobeRestrictions(AllowMarketable:true,AllowCompletedDuties:true),"Both allowances survive settings serialization");
var pastSeriesOnly=restrictions.With("PastPvPSeries",false);
Demand(restrictions.Requires("PastPvPSeries") && !pastSeriesOnly.Requires("PastPvPSeries"),"Past series allowance defaults off and can be enabled independently");
Demand(!restrictions.Exempts(4,false,[],new HashSet<uint>(),true) && pastSeriesOnly.Exempts(4,false,[],new HashSet<uint>(),true),"Exclusive past series gear bypasses ownership only when enabled");
Demand(!pastSeriesOnly.Exempts(4,false,[],new HashSet<uint>(),false),"Ordinary and purchasable PvP gear remains restricted");
Demand(!WardrobePvPSeries.IsPast([7],0) && !WardrobePvPSeries.IsPast([],12) && !WardrobePvPSeries.IsPast([0],12),"Unknown series cannot unlock rewards");
Demand(WardrobePvPSeries.IsPast([7,9],12) && !WardrobePvPSeries.IsPast([7,12],12) && !WardrobePvPSeries.IsPast([13],12),"Every occurrence must belong to a previous series");
Demand(JObject.FromObject(pastSeriesOnly).ToObject<WardrobeRestrictions>()==pastSeriesOnly,"Past series allowance survives saved settings");
Demand(JObject.Parse("{}").ToObject<WardrobeRestrictions>()!.Requires("PastPvPSeries"),"Legacy settings do not enable the new allowance");
using(var seriesCatalog=typeof(WardrobeRestrictions).Assembly.GetManifestResourceStream("Aetherloom.WardrobePvPSeries.json")!)
{
    var series=WardrobePvPSeries.Read(seriesCatalog);
    Demand(series[44641].SequenceEqual(new uint[]{7}) && !series.ContainsKey(36822),"Bundled series catalog loads and excludes vendor-returned rewards");
}
using(var dutyCatalog=typeof(WardrobeRestrictions).Assembly.GetManifestResourceStream("Aetherloom.WardrobeDutySources.json")!)
{
    var duties=WardrobeDutySources.Read(dutyCatalog);
    Demand(duties.Count>1000,"Bundled duty catalog loads at startup");
    var cloakDuties=duties[49393];
    Demand(cloakDuties.SequenceEqual(new uint[]{103}),"Mistwake cloak maps to InstanceContent, not ContentFinderCondition");
    Demand(completedOnly.Exempts(16,false,cloakDuties,new HashSet<uint>{103})
        && !completedOnly.Exempts(16,false,cloakDuties,new HashSet<uint>{1064})
        && !restrictions.Exempts(16,false,cloakDuties,new HashSet<uint>{103}),
        "Mistwake cloak is exempt only with its exact clear and the completed-duty allowance enabled");
}
Console.WriteLine("Marketability, exact duty completion and persisted completion cache checks passed.");
var restrictedPlan=(JObject)followPlan.DeepClone();restrictedPlan["BypassOwnership"]=false;
var blockedPayload=WardrobeApplication.BuildPlan(new(),playerLook,restrictedPlan,["Body"],[],null,_=>false,new List<string>(),out _);
Demand(WardrobeApplication.PlanRestoration(new JObject{["Body"]=3},blockedPayload,new(),playerLook,true,_=>new JObject{["ItemId"]=777,["Stain"]=2,["Stain2"]=4},[],out var unblockedTrack,out _,null,null,new HashSet<string>{"Body"})
    && blockedPayload["Equipment"]!["Body"]!.Value<uint>("ItemId")==777 && unblockedTrack["Body"]==null,"Enabling restrictions releases a now-blocked item even in manual mode");
var exportFixture=new Dictionary<uint,WardrobeExportItem>{[1]=new(1,"Alpha","Body","Missing"),[2]=new(2,"Beta","Head","Glamour Dresser"),[3]=new(3,"Gamma","Feet","Unconfirmed")};
var allExport=WardrobeExport.Items(new uint[]{3,1,2,1},id=>exportFixture.GetValueOrDefault(id),false);
Demand(allExport.Select(item=>item.Id).SequenceEqual(new uint[]{1,2,3}),"Full export lists all unique item IDs in name order");
Demand(WardrobeExport.Items(new uint[]{1,2,3},id=>exportFixture[id],true).Select(item=>item.Id).SequenceEqual(new uint[]{1,3}),"Missing export includes physically unowned and unconfirmed gear");
var physicalSnapshot=new OwnershipSnapshot([],[],[],[],[]);
Demand(physicalSnapshot.Availability(400,true,true)=="Source exemption" && physicalSnapshot.Availability(400,false,true)=="Missing","Physical missing status includes exempt store/event items");
Demand(WardrobeExport.Text(new[]{new WardrobeExportItem(4,"Name\twith\ncontrols","Body","Missing")}).Contains("4\tName with controls\tBody\tMissing"),"Clipboard TSV keeps names and columns intact");
Console.WriteLine("Ownership source restrictions and wardrobe exports passed.");

using(var badCatalog=new MemoryStream(System.Text.Encoding.UTF8.GetBytes("""{"-11100":16,"0":8,"4294967296":1,"not-an-id":1,"100":1,"101":"bad-mask","102":-1}""")))
{
    var safe=WardrobeRestrictions.ReadCatalog(badCatalog);
    Demand(safe.Count==3 && safe[100]==1 && safe[101]==16 && safe[102]==16,"Catalogue loader skips synthetic and invalid item IDs and safely restricts malformed source masks");
}
using(var shippedCatalog=typeof(WardrobeRestrictions).Assembly.GetManifestResourceStream("Aetherloom.WardrobeSources.json")!)
{
    var loaded=WardrobeRestrictions.ReadCatalog(shippedCatalog);
    Demand(loaded.Count>10000 && loaded[36335]==1 && restrictions.Exempts(loaded[52414]),"The actual bundled catalogue loads through the runtime parser and retains store exemptions");
}
Console.WriteLine("Bundled source catalogue startup parsing passed.");

var individualInns=new JObject{["inn|any"]=cityTank.ToString(),["inn|job:21"]=cityWar.ToString()};
Demand(WardrobeAssignment.Edit(individualInns,"territory:177|any",innOwner,null,false),"Create a specific inn assignment alongside All inns");
Demand(!WardrobeAssignment.Edit(individualInns,"territory:177|any",regional,null,false),"Duplicate specific-inn conditions are rejected");
Demand(WardrobeAssignment.Winner(individualInns,inn,warrior,Visible)?.Design==innOwner,"A specific inn for any job overrides All inns for an exact job");
Demand(WardrobeAssignment.Winner(individualInns,["territory:178","inn","city:504","cities","region:24","any"],warrior,Visible)?.Design==cityWar,"Another inn uses the All inns job fallback");
Demand(WardrobeAssignment.Previous(individualInns,inn,warrior,"any",Visible)?.Design==cityWar,"Specific inn assignment shows its All inns fallback in the priority note");

var housingPriorities=new[]{"personal","mine","properties","inside","territory:339","housing","region:22","any"};
var priorityRules=new JObject();
for(int i=housingPriorities.Length-1;i>=0;i--)
{
    priorityRules[housingPriorities[i]+"|any"]=Guid.NewGuid().ToString();
    Demand(WardrobeAssignment.Winner(priorityRules,housingPriorities,warrior,Visible)?.Key==housingPriorities[i]+"|any","Each housing specificity level wins over its parents");
}
Console.WriteLine("Simplified location migration and housing priorities passed.");

var activeFields=JObject.Parse("""{"Body":3,"Head":3,"Hairstyle":{"Before":2,"Applied":5},"FacePaint":{"Before":4,"Applied":8}}""");
var visibleLook=JObject.Parse("""{"Hairstyle":{"Value":5},"FacePaint":{"Value":9},"Race":{"Value":8}}""");
var transition=JObject.Parse("""{"Equipment":{"Body":{"Apply":true,"ApplyStain":true,"ItemId":30}},"Customize":{}}""");
JObject RealGear(int index)=>new(){["ItemId"]=100+index,["Stain"]=2,["Stain2"]=4};
Demand(WardrobeApplication.PlanRestoration(activeFields,transition,new(),visibleLook,false,RealGear,["Hairstyle","FacePaint"],out var remaining,out var lookChanged),"Restore on fallback");
Demand(lookChanged && (int?)transition["Customize"]?["Hairstyle"]?["Value"]==2 && transition["Customize"]?["FacePaint"]==null && transition["Customize"]?["Race"]==null,"Restore unchanged managed hair, preserve external face paint and race");
Demand((int?)transition["Equipment"]?["Head"]?["ItemId"]==102 && (int?)transition["Equipment"]?["Head"]?["Stain2"]==4 && (int?)remaining["Body"]==3 && remaining.Count==1,"Released slot reads actual equipped gear and dyes");
Console.WriteLine("Assignment chain, conflicts, migration and restoration checks passed.");

var origin=JObject.Parse("""{"Clan":{"Value":1},"Race":{"Value":1},"Hairstyle":{"Value":5},"Face":{"Value":3}}""");
var baseA=JObject.Parse("""{"Clan":{"Value":15,"Apply":true},"Hairstyle":{"Value":3,"Apply":true},"Height":{"Value":99,"Apply":false}}""");
var outfit=JObject.Parse("""{"Hairstyle":{"Value":7,"Apply":true},"Face":{"Value":9,"Apply":true}}""");
var merged=WardrobeBase.Compose(baseA,outfit);
Demand((int?)merged["Race"]?["Value"]==8 && (int?)merged["Hairstyle"]?["Value"]==7 && merged["Height"]==null && merged["Face"]==null,"Base composition respects enabled fields, clan and outfit precedence");
var based=new JObject{["Equipment"]=new JObject(),["Customize"]=merged};
var trackedFields=WardrobeBase.Appearance.Select(f=>f.Key).ToArray();
Demand(WardrobeApplication.PlanRestoration(new(),based,new(),origin,true,RealGear,trackedFields,out var tracked,out _,baseA),"Manual base applied");
var actual=(JObject)merged.DeepClone();actual["Face"]=new JObject{["Value"]=2};
WardrobeBase.RecordApplied(new(),tracked,origin,actual,baseA,merged);
foreach(bool manual in new[]{true,false})
{
    var clean=new JObject{["Equipment"]=new JObject(),["Customize"]=new JObject()};
    Demand(WardrobeApplication.PlanRestoration(tracked,clean,new(),actual,manual,RealGear,trackedFields,out var released,out var restore),"Switch away from linked base");
    Demand(restore && released.Count==0 && (int?)clean["Customize"]?["Race"]?["Value"]==1 && (int?)clean["Customize"]?["Face"]?["Value"]==3,"Restore explicit and normalized fields in either mode");
}
var baseB=JObject.Parse("""{"Clan":{"Value":5,"Apply":true}}""");
var second=new JObject{["Equipment"]=new JObject(),["Customize"]=WardrobeBase.Compose(baseB,new())};
Demand(WardrobeApplication.PlanRestoration(tracked,second,new(),actual,false,RealGear,trackedFields,out var secondTracked,out _,baseB),"Replace one linked base with another");
Demand((int?)secondTracked["Clan"]?["Before"]==1 && (int?)secondTracked["Clan"]?["Applied"]==5 && (int?)second["Customize"]?["Hairstyle"]?["Value"]==5,"Replacing a base keeps the original clan for later restoration and releases its hairstyle");
var edited=(JObject)actual.DeepClone();edited["Face"]!["Value"]=4;
var withoutBase=new JObject{["Equipment"]=new JObject(),["Customize"]=new JObject()};
Demand(WardrobeApplication.PlanRestoration(tracked,withoutBase,new(),edited,true,RealGear,trackedFields,out var afterEdit,out _) && withoutBase["Customize"]!["Face"]==null && afterEdit["Face"]==null,"Preserve a later external edit while clearing the old link");
Console.WriteLine("Linked appearance layering and restoration checks passed.");

var lips=new JObject{["Value"]=173,["Apply"]=true};
var baseMakeup=JObject.Parse("""{"LipColor":{"Value":8,"Apply":true},"Lipstick":{"Value":0,"Apply":true}}""");
var painted=WardrobeBase.WithLipColor(baseMakeup,lips,1,null);
Demand((int?)painted["LipColor"]?["Value"]==173 && (int?)painted["Lipstick"]?["Value"]==128,"Apply light lip shade over a linked appearance");
Demand(ReferenceEquals(WardrobeBase.WithLipColor(baseMakeup,null,1,null),baseMakeup),"An existing outfit inherits its base makeup");
var fur=WardrobeBase.Compose(JObject.Parse("""{"Clan":{"Value":13,"Apply":true},"LipColor":{"Value":3,"Apply":true}}"""),new());
Demand(ReferenceEquals(WardrobeBase.WithLipColor(fur,lips,1,null),fur),"A linked Hrothgar appearance keeps its fur pattern");
Console.WriteLine("Lip shade composition checks passed.");

var wornHair=JObject.Parse("""{"Hairstyle":{"Before":3,"Applied":11,"Base":false},"HairColor":{"Before":8,"Applied":4},"Highlights":{"Before":0,"Applied":128},"HighlightsColor":{"Before":22,"Applied":16}}""");
foreach(var (key,_,mask) in WardrobeBase.Appearance.Where(f=>wornHair.ContainsKey(f.Key)))
{
    byte shown=wornHair[key]!.Value<byte>("Applied");
    Demand(WardrobeBase.TryValue(key,shown,mask,new(),wornHair,out var neutral) && neutral==wornHair[key]!.Value<byte>("Before"),"Ignore the worn outfit's "+key+" in another preview");
}
var styled=JObject.Parse("""{"Hairstyle":{"Value":7,"Apply":true}}""");
foreach(var target in new[]{WardrobeBase.Compose(styled,new()),WardrobeBase.Compose(null,styled)})
    Demand(WardrobeBase.TryValue("Hairstyle",11,255,target,wornHair,out var shown) && shown==7,"The previewed base or outfit sets its own hair");
Demand(!WardrobeBase.TryValue("Hairstyle",9,255,new(),wornHair,out var changedHair) && changedHair==9,"Keep a later external hairstyle change");
var appearanceBytes=new byte[26];
var appliedAppearance=new JObject();
var underlying=new byte[26];
foreach(var (key,index,mask) in WardrobeBase.Appearance)
{
    byte before=(byte)(0x55&mask), after=(byte)(0xaa&mask);
    appearanceBytes[index]|=after;
    underlying[index]|=before;
    appliedAppearance[key]=new JObject{["Before"]=before,["Applied"]=after,["Base"]=false};
}
WardrobeBase.RestorePreviewAppearance(appearanceBytes,appliedAppearance);
Demand(appearanceBytes.SequenceEqual(underlying),"Remove all tracked outfit appearance before applying the preview, including packed face, lipstick and paint bits");
Console.WriteLine("Worn outfit appearance isolation checks passed.");

MigrationChecks.Run();
if(args is ["--rehearse",var configRoot])MigrationChecks.Rehearse(configRoot);
if(args is ["--stage-migration",var root,var staged])MigrationChecks.Rehearse(root,staged);

// Appearance libraries resolve independently of outfit assignments and never restore a stale base.
var manualAppearance=Guid.NewGuid();var regionAppearance=Guid.NewGuid();var innAppearance=Guid.NewGuid();var outfitBase=Guid.NewGuid();
var appearanceIds=new HashSet<Guid>{manualAppearance,regionAppearance,innAppearance,outfitBase};
var appearanceCharacter=new JObject{["SelectedAppearance"]=manualAppearance.ToString(),["Rules"]=new JObject{["region:22|job:21"]=regionAppearance.ToString(),["inn|any"]=innAppearance.ToString()}};
var noBase=new JObject{["Equipment"]=new JObject(),["Customize"]=new JObject()};
var withBase=(JObject)noBase.DeepClone();withBase["BaseDesign"]=outfitBase.ToString();
Demand(WardrobeAppearance.Resolve(withBase,appearanceCharacter,true,["inn","region:22","any"],["job:21","role:0","any"],appearanceIds.Contains)==outfitBase,"Outfit base takes priority without overwriting the manual appearance");
Demand(WardrobeAppearance.Resolve(noBase,appearanceCharacter,true,["inn","region:22","any"],["job:21","role:0","any"],appearanceIds.Contains)==innAppearance,"Specific location appearance wins over regional job appearance");
Demand(WardrobeAppearance.Resolve(noBase,appearanceCharacter,true,["region:22","any"],["job:21","any"],appearanceIds.Contains)==regionAppearance,"Removing an outfit base recomputes the current appearance assignment");
Demand(WardrobeAppearance.Resolve(noBase,appearanceCharacter,false,["inn","region:22"],["job:21","any"],appearanceIds.Contains)==manualAppearance,"Manual mode uses the persisted manual selection instead of assignments");
var reopenedAppearance=JObject.Parse(appearanceCharacter.ToString());
Demand(WardrobeAppearance.Resolve(noBase,reopenedAppearance,false,[],[],appearanceIds.Contains)==manualAppearance,"Manual appearance survives a restart");
reopenedAppearance.Remove("SelectedAppearance");
Demand(WardrobeAppearance.Resolve(noBase,reopenedAppearance,false,[],[],appearanceIds.Contains)==null,"Reset state falls back to actual game appearance");
var appearanceSettings=JObject.Parse("""{"bodyhair":"None","part:Chest":"Medium","nail:Finger1":"#FFFFFF"}""");
var appearanceOverrides=JObject.Parse("""{"bodyhair":"Light"}""");
var composedSettings=WardrobeAppearance.MergeSettings(appearanceSettings,appearanceOverrides);
Demand(composedSettings.Value<string>("bodyhair")=="Light" && composedSettings.Value<string>("part:Chest")=="Medium" && appearanceSettings.Value<string>("bodyhair")=="None","Outfit settings override the appearance preset without mutating either source");
var filterItem=new WardrobeItem(77,"Example coat",0,2,"BRD / MCH",65,280,"Crafting|Dungeons",true,"Example dungeon","Ranged");
Demand(new WardrobeGearFilter(Job:"BRD",Source:"Dungeons",MinLevel:60,MaxLevel:70,DyeChannels:2,WearableOnly:true).Matches(filterItem,"Glamour Dresser"),"Gear filters combine source, job, levels, dyes and wearability");
Demand(new WardrobeGearFilter(Job:"role:Ranged",Source:"Raids|Crafting").Matches(filterItem,"Inventory"),"Gear roles and multiple selected acquisition sources work together");
Demand(!new WardrobeGearFilter(Job:"PLD").Matches(filterItem,"Inventory") && !new WardrobeGearFilter(MaxItemLevel:270).Matches(filterItem,"Inventory"),"Gear filtering rejects incompatible job and item level");
Demand(!new WardrobeGearFilter().Matches(filterItem,"Source exemption") && new WardrobeGearFilter(Availability:"Allowed").Matches(filterItem,"Source exemption"),"Owned and allowed gear remain distinct");
Demand(!new WardrobeGearFilter(WearableOnly:true).Matches(filterItem with{Wearable=false},"Equipped"),"Wearability filtering respects race/gender restrictions");
Demand(!WardrobeAppearance.AssignedAppearance(noBase,new JObject{["SelectedAppearance"]=manualAppearance.ToString()},true,["any"],["any"],appearanceIds.Contains),"Applying a fallback appearance preserves outfit assignment mode");
Demand(WardrobeAppearance.AssignedAppearance(withBase,new(),true,["any"],["any"],appearanceIds.Contains),"An outfit-linked appearance requires manual replacement");
Demand(WardrobeAppearance.AssignedAppearance(noBase,appearanceCharacter,true,["inn","region:22","any"],["job:21","any"],appearanceIds.Contains),"A matching assigned appearance requires manual replacement");
Demand(!WardrobeAppearance.AssignedAppearance(withBase,appearanceCharacter,false,["inn","any"],["job:21","any"],appearanceIds.Contains),"Manual appearance application remains manual");
Console.WriteLine("Appearance priority, restart persistence, setting composition and expanded gear filters passed.");
var legacyAppearanceId=Guid.NewGuid();var legacyOutfitId=Guid.NewGuid();var secondOutfit=Guid.NewGuid();
var legacyAppearance=JObject.Parse("""{"Name":"Existing base","Customize":{"Race":{"Value":4,"Apply":true},"Clan":{"Value":7,"Apply":true}},"Equipment":{"Body":{"ItemId":999}}}""");
var originalAppearance=legacyAppearance.DeepClone();
var beforeAppearanceMigration=new JObject{["Plans"]=new JObject{[legacyOutfitId.ToString()]=new JObject{["BaseDesign"]=legacyAppearanceId.ToString(),["Equipment"]=new JObject()},[secondOutfit.ToString()]=new JObject{["BaseDesign"]=legacyAppearanceId.ToString(),["Equipment"]=new JObject()}},["Assignments"]=appearanceCharacter.DeepClone(),["FavouriteDesigns"]=new JArray(legacyOutfitId.ToString())};
var missedMigration=(JObject)beforeAppearanceMigration.DeepClone();
Demand(!WardrobeAppearance.MigrateBases(missedMigration,_=>null)&&JToken.DeepEquals(missedMigration,beforeAppearanceMigration),"Unavailable legacy bases leave the wardrobe and links untouched");
Demand(WardrobeAppearance.MigrateBases(beforeAppearanceMigration,id=>id==legacyAppearanceId?legacyAppearance:null),"Existing linked bases import into the local appearance library");
Demand(((JObject)beforeAppearanceMigration["Plans"]!).Count==3 && WardrobeAppearance.IsPreset(beforeAppearanceMigration["Plans"]![legacyAppearanceId.ToString()] as JObject)
    && ((JObject)beforeAppearanceMigration["Plans"]![legacyAppearanceId.ToString()]!["Equipment"]!).Count==0
    && JToken.DeepEquals(originalAppearance,legacyAppearance),"Shared bases are copied once, appearance-only, without changing the Glamourer source");
Demand(!WardrobeAppearance.MigrateBases(beforeAppearanceMigration,_=>throw new Exception("Read an already migrated base")),"Appearance base migration is idempotent");
Console.WriteLine("Shared legacy-base migration, missing-source preservation and idempotence passed.");
((JObject)beforeAppearanceMigration["Plans"]![legacyOutfitId.ToString()]!["Equipment"]!)["Body"]=new JObject{["ItemId"]=456,["Apply"]=true};
Demand(WardrobeStore.ItemIds((JObject)beforeAppearanceMigration["Plans"]!,["Body"],_=>true).SequenceEqual(new uint[]{456}),"Steward sees outfit items and ignores the equipment in original appearance-base sources");

var outfitTreeId=Guid.NewGuid();var appearanceTreeId=Guid.NewGuid();
var separateTrees=new JObject{
    ["LibraryVersion"]=1,
    ["Folders"]=new JArray("[AL] Clothes","[AL] Clothes/Empty","[AL] People","[AL] People/Empty","[AL] Shared","[AL] Shared/Gear","[AL] Shared/Looks","[AL] Unused"),
    ["Plans"]=new JObject{
        [outfitTreeId.ToString()]=new JObject{["Name"]="Outfit",["Folder"]="[AL] Shared/Gear",["Equipment"]=new JObject{["Body"]=new JObject{["ItemId"]=456}}},
        [appearanceTreeId.ToString()]=new JObject{["Kind"]="Appearance",["Name"]="Base",["Folder"]="[AL] Shared/Looks",["Equipment"]=new JObject()},
        [Guid.NewGuid().ToString()]=new JObject{["Folder"]="[AL] Clothes",["Equipment"]=new JObject()},
        [Guid.NewGuid().ToString()]=new JObject{["Kind"]="Appearance",["Folder"]="[AL] People",["Equipment"]=new JObject()}},
    ["FavouriteDesigns"]=new JArray(outfitTreeId.ToString(),appearanceTreeId.ToString()),
    ["Assignments"]=new JObject{["kept"]=true}};
var beforeTrees=(JObject)separateTrees.DeepClone();
Demand(WardrobeFolderTrees.Migrate(separateTrees),"A shared folder library migrates to separate trees");
Demand(separateTrees["AppearanceFolders"]!.Values<string>().ToHashSet().SetEquals(new[]{"[AL] People","[AL] People/Empty","[AL] Shared","[AL] Shared/Looks"}),"Appearance-only branches and empty children belong to the appearance tree");
Demand(separateTrees["Folders"]!.Values<string>().ToHashSet().SetEquals(new[]{"[AL] Clothes","[AL] Clothes/Empty","[AL] Shared","[AL] Shared/Gear","[AL] Unused"}),"Outfit folders, shared ancestors and unused legacy folders are preserved");
Demand(JToken.DeepEquals(beforeTrees["Plans"],separateTrees["Plans"]) && JToken.DeepEquals(beforeTrees["Assignments"],separateTrees["Assignments"]) && JToken.DeepEquals(beforeTrees["FavouriteDesigns"],separateTrees["FavouriteDesigns"]),"Splitting trees does not alter designs, IDs, favourites or assignments");
Demand(!WardrobeFolderTrees.Migrate(separateTrees),"Folder tree migration is idempotent");
var originalOutfit=(JObject)separateTrees["Plans"]![outfitTreeId.ToString()]!.DeepClone();
var originalOutfitFolders=separateTrees["Folders"]!.DeepClone();
WardrobeStore.ChangeFolder(separateTrees,"[AL] Shared","","Appearance shared",true);
Demand(JToken.DeepEquals(separateTrees["Folders"],originalOutfitFolders) && JToken.DeepEquals(separateTrees["Plans"]![outfitTreeId.ToString()],originalOutfit),"Renaming an appearance folder leaves the outfit tree and contents untouched");
Demand(separateTrees["Plans"]![appearanceTreeId.ToString()]!.Value<string>("Folder")=="[AL] Appearance shared/Looks","Appearance folder descendants move with their own tree");
WardrobeStore.ChangeFolder(separateTrees,"[AL] Appearance shared","",null,true);
Demand(JToken.DeepEquals(separateTrees["Plans"]![outfitTreeId.ToString()],originalOutfit),"Deleting an appearance folder cannot move outfit designs");
var beforeMoveAppearance=separateTrees["AppearanceFolders"]!.DeepClone();
WardrobeStore.ChangeFolder(separateTrees,"[AL] Shared","[AL] Clothes","Shared");
Demand(JToken.DeepEquals(separateTrees["AppearanceFolders"],beforeMoveAppearance),"Dragging an outfit folder affects only its own tree");
Demand(WardrobeStore.ItemIds((JObject)separateTrees["Plans"]!,["Body"],_=>true).SequenceEqual(new uint[]{456}),"Steward item visibility is unchanged by folder separation and moves");
Console.WriteLine("Independent folder migration, rename, move, delete and preservation checks passed.");

Demand(!WardrobeAppearance.VisibleSetting("body:Seam Connectors") && !WardrobeAppearance.VisibleSetting("body:Yet Another Skeleton") && !WardrobeAppearance.VisibleSetting("flag:Yet Another Skeleton:Animation/General Usage") && WardrobeAppearance.VisibleSetting("body:Skin Materials") && WardrobeAppearance.VisibleSetting("bodyhair"),"Appearance controls exclude infrastructure choices without hiding body detail options");
