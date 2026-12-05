using Aetherloom;
using Newtonsoft.Json.Linq;

internal static class CrestChecks
{
    internal static void Run()
    {
        void Check(bool value,string message){if(!value)throw new Exception(message);}
        Check(WardrobeCrests.Set(1,"Head",true)==3 && WardrobeCrests.Set(7,"OffHand/2",false)==6
            && WardrobeCrests.Set(7,"Body",false)==3 && WardrobeCrests.Set(3,"Hands",true)==3,"Crest changes touched unrelated or unsupported native flags.");
        Check(WardrobeCrests.HumanFlags(0xff,4)==0xfe && WardrobeCrests.HumanFlags(0xfc,2)==0xfd
            && WardrobeCrests.ShieldFlags(0xfe,1)==0xff && WardrobeCrests.ShieldFlags(0xff,6)==0xfe,
            "Preview crest flags confused DrawData shield/head/body bits with model slot bits.");
        var options=new Dictionary<string,string>{{WardrobeCrests.Option,"true"},{"refit:shape","false"}};
        var refits=WardrobeCrests.RefitOptions(options);
        Check(refits.Count==1 && refits["refit:shape"]=="false" && options.Count==2,"Native emblem settings leaked to Aetherform or mutated the pending edit.");
        var removed=new JObject{["Crest"]=true,["ApplyCrest"]=true};WardrobeSlotActions.Remove(removed);
        Check(removed["Crest"]==null && removed["ApplyCrest"]==null,"An empty slot retained a stale emblem setting.");
        var design=JObject.Parse("""{"Equipment":{"Body":{"ItemId":100,"Apply":true,"ApplyCrest":true,"Crest":true},"Head":{"ItemId":200,"Apply":false,"ApplyCrest":true,"Crest":true},"Hands":{"ItemId":300,"Apply":true,"ApplyCrest":true,"Crest":true}},"Customize":{}}""");
        var skipped=new List<string>();
        var payload=WardrobeApplication.BuildPlan(new(),new(),design,["Body","Head","Hands"],[],null,_=>true,skipped,out _);
        Check(payload["Equipment"]!["Body"]!.Value<bool>("ApplyCrest") && payload["Equipment"]!["Body"]!.Value<bool>("Crest"),"Applying a design stripped the supported FC emblem setting.");
        Check(payload["Equipment"]!["Head"]==null && payload["Equipment"]!["Hands"]!["ApplyCrest"]==null,"Disabled or unsupported slots applied a crest.");
        Check(WardrobeApplication.PlanRestoration(new(),payload,new(),new(),false,_=>null,[],out var tracked,out _) && tracked.Value<int>("Body")==5,"The applied emblem was not tracked independently of the item.");
        var cleared=new JObject{["Equipment"]=new JObject(),["Customize"]=new JObject()};
        Check(WardrobeApplication.PlanRestoration(tracked,cleared,new(),new(),false,_=>new JObject{["ItemId"]=900,["Crest"]=false},[],out var next,out _),"Emblem restoration did not finish.");
        var body=cleared["Equipment"]!["Body"]!;
        Check(body.Value<bool>("ApplyCrest") && !body.Value<bool>("Crest") && body.Value<ulong>("ItemId")==900 && !next.ContainsKey("Body"),"An assignment release left the design emblem on actual gear.");
        skipped.Clear();payload=WardrobeApplication.BuildPlan(new(),new(),design,["Body"],[],null,_=>false,skipped,out _);
        Check(payload["Equipment"]!["Body"]==null && skipped.SequenceEqual(["Body"]),"Ownership skipping still applied the item's FC emblem.");
        Console.WriteLine("Native crest flags, refit isolation, application and restoration checks passed.");
    }
}
