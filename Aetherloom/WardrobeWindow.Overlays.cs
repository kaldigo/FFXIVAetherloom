using Newtonsoft.Json.Linq;

namespace Aetherloom;

internal sealed partial class WardrobeWindow
{
    private JObject overlayCatalogue=new();
    private WardrobeOverlayDefinition[] overlayDefinitions=[];
    private WardrobeOverlayRow[] overlayRows=[];
    public bool OverlayListSupported {get{form??=new(plugin);return form.OverlayLists;}}
    public string OverlayStatus=>FormReply.VisibleStatus(overlayCatalogue.Value<string>("Status")??"");
    public bool OverlaysInherited=>!AppearanceMode&&!FormState.Properties().Any(p=>WardrobeOverlays.IsKey(p.Name));
    public IEnumerable<WardrobeOverlayDefinition> OverlayDefinitions
    {
        get{RefreshForm();return overlayDefinitions;}
    }
    public IEnumerable<WardrobeOverlayRow> OverlayRows
    {
        get
        {
            RefreshForm();return overlayRows;
        }
    }
    public void SetOverlayOverride(bool enabled)
    {
        if(Selected==Guid.Empty)return;
        var rows=OverlayRows.ToArray();var target=(JObject)(design["Aetherform"]??=new JObject());
        if(enabled)WardrobeOverlays.Snapshot(target,rows);else WardrobeOverlays.Inherit(target);
        nextFormRefresh=0;Save();
    }
    private void EditOverlays(Action<JObject,WardrobeOverlayRow[]> edit)
    {
        if(Selected==Guid.Empty||!OverlayListSupported)return;
        try
        {
            var rows=OverlayRows.ToArray();var target=(JObject)(design["Aetherform"]??=new JObject());
            var next=(JObject)target.DeepClone();WardrobeOverlays.Snapshot(next,rows);edit(next,rows);
            design["Aetherform"]=next;nextFormRefresh=0;Save();
        }
        catch(System.IO.InvalidDataException ex){Message=ex.Message;}
    }
    public void AddOverlay(string id)
    {
        var definition=OverlayDefinitions.FirstOrDefault(d=>d.Id==id);if(definition==null)return;
        EditOverlays((target,rows)=>WardrobeOverlays.Add(target,definition,rows));
    }
    public void ReplaceOverlay(string id,string next)
    {
        var definition=OverlayDefinitions.FirstOrDefault(d=>d.Id==next);if(definition==null)return;
        EditOverlays((target,rows)=>WardrobeOverlays.Replace(target,id,definition,rows));
    }
    public void RemoveOverlay(string id)=>EditOverlays((target,rows)=>WardrobeOverlays.Remove(target,id,rows));
    public void MoveOverlay(string id,int delta)=>EditOverlays((target,rows)=>WardrobeOverlays.Move(target,id,delta,rows));
}
