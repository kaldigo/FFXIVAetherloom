using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Aetherloom;

internal static class WardrobeOverlays
{
    internal const string Order=WardrobeOverlayKeys.Order;
    internal const string Prefix=WardrobeOverlayKeys.Prefix;
    internal static bool IsKey(string key)=>WardrobeOverlayKeys.IsKey(key);
    internal static string Key(string id,string field)=>WardrobeOverlayKeys.Key(id,field);
    internal static string[]? Selection(JObject state)
    {
        if(!state.ContainsKey(Order))return null;
        if(state[Order]?.Type!=JTokenType.String)return [];
        try{return JArray.Parse(state.Value<string>(Order)??"[]").Values<string>().Select(s=>s??"").ToArray();}
        catch(JsonException){return [];}
    }
    internal static WardrobeOverlayRow[] Rows(JObject state,IEnumerable<WardrobeOverlayRow> supplied,IEnumerable<WardrobeOverlayDefinition> definitions)
    {
        var defaults=supplied.ToDictionary(r=>r.Id);var catalogue=definitions.ToDictionary(d=>d.Id);
        var order=Selection(state)??defaults.Keys.ToArray();
        return order.Distinct().Select(id=>
        {
            defaults.TryGetValue(id,out var row);catalogue.TryGetValue(id,out var definition);
            string color=state.Value<string>(Key(id,"color"))??row?.Color??definition?.Colors.FirstOrDefault()??"";
            bool enabled=state.Value<string>(Key(id,"enabled")) is {} toggle?toggle=="true":row?.Enabled??true;
            var colors=Enumerable.Range(0,definition?.Channels.Length??row?.CustomColors.Length??1).Select(i=>state.Value<string>(Key(id,i==0?"custom":"custom:"+i))??
                row?.CustomColors.ElementAtOrDefault(i)??(i>0?state.Value<string>(Key(id,"custom")):null)??definition?.Defaults.ElementAtOrDefault(i)??"#956556").ToArray();
            return new WardrobeOverlayRow(id,enabled,color,colors);
        }).ToArray();
    }
    internal static void Snapshot(JObject target,IEnumerable<WardrobeOverlayRow> rows)
    {
        var all=rows.ToArray();
        if(all.Select(r=>r.Id).Distinct().Count()!=all.Length)throw new InvalidDataException("An overlay is already in the list.");
        target[Order]=JsonConvert.SerializeObject(all.Select(r=>r.Id));
        foreach(var row in all)
        {
            target[Key(row.Id,"enabled")]=row.Enabled?"true":"false";target[Key(row.Id,"color")]=row.Color;
            for(int i=0;i<row.CustomColors.Length;i++)target[Key(row.Id,i==0?"custom":"custom:"+i)]=row.CustomColors[i];
        }
    }
    internal static void Inherit(JObject target){foreach(var property in target.Properties().Where(p=>IsKey(p.Name)).ToArray())property.Remove();}
    internal static void Add(JObject target,WardrobeOverlayDefinition definition,IEnumerable<WardrobeOverlayRow> current)
    {
        var rows=current.ToList();if(rows.Any(r=>r.Id==definition.Id))throw new InvalidDataException("This overlay is already selected.");
        // A previous removal retains all saved colours, but re-adding enables it.
        string color=target.Value<string>(Key(definition.Id,"color"))??definition.Colors.FirstOrDefault()??"";
        string[] colors=Enumerable.Range(0,definition.Channels.Length).Select(i=>target.Value<string>(Key(definition.Id,i==0?"custom":"custom:"+i))??(i>0?target.Value<string>(Key(definition.Id,"custom")):null)??definition.Defaults.ElementAtOrDefault(i)??"#956556").ToArray();
        rows.Add(new(definition.Id,true,color,colors));Snapshot(target,rows);
    }
    internal static void Remove(JObject target,string id,IEnumerable<WardrobeOverlayRow> current)
    {
        Snapshot(target,current.Where(r=>r.Id!=id));target[Key(id,"enabled")]="false";
    }
    internal static void Move(JObject target,string id,int delta,IEnumerable<WardrobeOverlayRow> current)
    {
        var rows=current.ToList();int index=rows.FindIndex(r=>r.Id==id),next=index+delta;
        if(index<0||next<0||next>=rows.Count)return;
        (rows[index],rows[next])=(rows[next],rows[index]);Snapshot(target,rows);
    }
    internal static void Replace(JObject target,string id,WardrobeOverlayDefinition definition,IEnumerable<WardrobeOverlayRow> current)
    {
        var rows=current.ToArray();int index=Array.FindIndex(rows,r=>r.Id==id);if(index<0||id==definition.Id)return;
        if(rows.Any(r=>r.Id==definition.Id))throw new InvalidDataException("This overlay is already selected.");
        Remove(target,id,rows);Add(target,definition,rows.Where(r=>r.Id!=id));
        var order=Selection(target)!.ToList();order.Remove(definition.Id);order.Insert(index,definition.Id);target[Order]=JsonConvert.SerializeObject(order);
    }
}
