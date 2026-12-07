using Aetherloom;
using Newtonsoft.Json.Linq;

internal static class OverlayChecks
{
    internal static void Run()
    {
        void Check(bool condition,string message){if(!condition)throw new Exception(message);}
        var marks=new WardrobeOverlayDefinition("marks","Marks",["Hair","Moon","Custom"],["Primary","Secondary"],["#010203","#112233"],true);
        var tattoo=new WardrobeOverlayDefinition("tattoo","Tattoo",["Original","Custom"],["Colour"],["#445566"],true);
        WardrobeOverlayRow[] initial=[new("marks",true,"Custom",["#ABCDEF","#123456"])];
        var baseState=new JObject{["nail:Finger1"]="#FFFFFF",["appearance:ear-tips"]="Highlights"};
        WardrobeOverlays.Snapshot(baseState,initial);string original=baseState.ToString();
        var own=new JObject{[WardrobeOverlays.Order]="[]"};
        var cleared=WardrobeAppearance.MergeSettings(baseState,own);
        Check(WardrobeOverlays.Selection(cleared)!.Length==0&&!cleared.ContainsKey(WardrobeOverlays.Key("marks","enabled")),"Explicit empty outfit list merged inherited marks");
        Check(cleared.Value<string>("nail:Finger1")=="#FFFFFF"&&cleared.Value<string>("appearance:ear-tips")=="Highlights"&&baseState.ToString()==original,"List replacement changed nails, ear tips or the base preset");
        WardrobeOverlays.Add(own,tattoo,[]);
        var replaced=WardrobeAppearance.MergeSettings(baseState,own);
        Check(WardrobeOverlays.Selection(replaced)!.SequenceEqual(new[]{"tattoo"})&&!replaced.ContainsKey(WardrobeOverlays.Key("marks","custom")),"Outfit list retained base overlay colours or order");
        var editable=(JObject)baseState.DeepClone();
        WardrobeOverlays.Remove(editable,"marks",initial);
        Check(WardrobeOverlays.Selection(editable)!.Length==0&&editable.Value<string>(WardrobeOverlays.Key("marks","custom:1"))=="#123456","Removal lost remembered secondary ink");
        WardrobeOverlays.Add(editable,marks,[]);
        var rows=WardrobeOverlays.Rows(editable,[],[marks,tattoo]);
        Check(rows.Single().Enabled&&rows.Single().CustomColors.SequenceEqual(initial[0].CustomColors),"Re-adding marks did not restore their saved colours");
        WardrobeOverlays.Add(editable,tattoo,rows);rows=WardrobeOverlays.Rows(editable,[],[marks,tattoo]);
        WardrobeOverlays.Move(editable,"tattoo",-1,rows);
        Check(WardrobeOverlays.Selection(editable)!.SequenceEqual(new[]{"tattoo","marks"}),"Layer order was lost");
        bool duplicate=false;try{WardrobeOverlays.Add(editable,tattoo,rows);}catch(System.IO.InvalidDataException){duplicate=true;}
        Check(duplicate,"Duplicate overlay was accepted");
        var clone=JObject.Parse(editable.ToString());
        Check(WardrobeOverlays.Selection(clone)!.SequenceEqual(new[]{"tattoo","marks"}),"Ordered list did not survive restart");
        var legacy=new JObject{[WardrobeOverlays.Key("marks","custom")]="#DEADBE",[WardrobeOverlays.Key("marks","color")]="Custom"};
        var uniform=WardrobeOverlays.Rows(legacy,[new("marks",true,"Custom",["#DEADBE","#DEADBE"])],[marks]).Single();
        Check(uniform.CustomColors.All(c=>c=="#DEADBE"),"Old single-colour custom preset changed secondary ink");
        string saved=editable.ToString();var old=WardrobeFormState.ForCapabilities(editable,true,true,false,false);
        Check(!old.ContainsKey(WardrobeOverlays.Order)&&!old.ContainsKey(WardrobeOverlays.Key("marks","custom:1"))&&editable.ToString()==saved,"Older-provider filtering changed saved data");
        WardrobeOverlays.Inherit(clone);var inherited=WardrobeAppearance.MergeSettings(baseState,clone);
        Check(WardrobeOverlays.Selection(inherited)!.SequenceEqual(new[]{"marks"})&&clone.Value<string>("appearance:ear-tips")=="Highlights","Returning to base lost inherited order or ear tips");
        Check(WardrobeOverlays.Rows(new(){[WardrobeOverlays.Order]="[bad"},[],[marks]).Length==0,"Malformed order crashed the editor");
        Check(WardrobeOverlays.Rows(new(){[WardrobeOverlays.Order]="[\"unavailable\"]"},[],[marks]).Single().Id=="unavailable","Unavailable layer was silently removed");
        Console.WriteLine("Overlay whole-list inheritance, explicit clearing, colours, ordering, duplicates, persistence and capability fallback passed.");
    }
}
