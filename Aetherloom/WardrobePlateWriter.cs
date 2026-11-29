using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.Game.UI;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using FFXIVClientStructs.FFXIV.Component.GUI;
using Lumina.Excel.Sheets;
using static FFXIVClientStructs.FFXIV.Client.UI.Agent.AgentMiragePrismMiragePlateData;
using SheetCabinet=Lumina.Excel.Sheets.Cabinet;

namespace Aetherloom;

// Uses the game's plate editor API, as demonstrated by Glamaholic's GameFunctions.
// https://github.com/caitlyn-gg/Glamaholic/blob/main/Glamaholic/GameFunctions.cs
internal sealed unsafe class WardrobePlateWriter : IDisposable
{
    private readonly IFramework framework;
    private readonly IGameGui gui;
    private readonly IDataManager data;
    private readonly IPluginLog log;
    private readonly Dictionary<uint,uint> cabinet;
    private PlateRequest[]? requests;
    private Action<string>? finished;
    private nint editor;
    private uint plate;
    private int index, attempts, copied;
    private long next;
    private readonly List<string> skipped=[], failures=[];
    internal bool Busy=>requests!=null;
    internal string Status=>Busy?"Copying to the open glamour plate…":Ready?"Copies gear and accessories using the previewed weapon. Items must be in the dresser/armoire; dye items must be in your bags. Review the open plate and click Save in game.":"Open Glamour Plate Creation at a dresser or armoire and select a plate first.";
    internal bool Ready=>TryEditor(out _,out _);
    internal WardrobePlateWriter(IFramework framework,IGameGui gui,IDataManager data,IPluginLog log)
    {
        (this.framework,this.gui,this.data,this.log)=(framework,gui,data,log);
        cabinet=data.GetExcelSheet<SheetCabinet>().Where(r=>r.Item.RowId!=0).GroupBy(r=>r.Item.RowId).ToDictionary(g=>g.Key,g=>g.First().RowId);
        framework.Update+=Update;
    }
    private bool Visible(string name)
    {
        var addon=gui.GetAddonByName(name);
        return !addon.IsNull && addon.IsVisible && ((AtkUnitBase*)addon.Address)->IsReady;
    }
    private bool TryEditor(out AgentMiragePrismMiragePlate* agent,out nint address)
    {
        agent=null;address=0;
        if(!Visible("MiragePrismMiragePlate") || !(Visible("MiragePrismPrismBox") || Visible("CabinetWithdraw")))return false;
        agent=AgentMiragePrismMiragePlate.Instance();
        if(agent==null || agent->Data==null || agent->Data->SelectedMiragePlateIndex>=agent->Data->GlamourPlates.Length)return false;
        address=gui.GetAddonByName("MiragePrismMiragePlate").Address;
        return true;
    }
    internal void Start(PlateRequest[] items,Action<string> complete)
    {
        if(Busy){complete("");return;}
        if(!TryEditor(out var agent,out var address)){complete("");return;}
        requests=items;finished=complete;editor=address;plate=agent->Data->SelectedMiragePlateIndex;
        index=attempts=copied=0;skipped.Clear();failures.Clear();next=0;
        log.Information($"Copying {items.Length} wardrobe slots to glamour plate {plate+1}.");
    }
    private void Update(IFramework _)
    {
        if(requests==null || Environment.TickCount64<next)return;
        next=Environment.TickCount64+150;
        try
        {
            if(!TryEditor(out var agent,out var address) || address!=editor || agent->Data->SelectedMiragePlateIndex!=plate)
            {log.Debug("Plate copy stopped because the editor closed or the selected plate changed.");Finish("");return;}
            if(index>=requests.Length)
            {
                log.Information($"Copied {copied} slots to glamour plate {plate+1}.");
                if(skipped.Count>0)log.Debug("Skipped plate slots or dyes: "+string.Join("; ",skipped));
                Finish(failures.Count+skipped.Count==0?"":"Glamour plate copy incomplete: "+string.Join("; ",failures.Concat(skipped))+".");
                return;
            }
            var request=requests[index];
            var state=agent->Data;
            var selected=state->SelectedItemIndex;
            var context=state->ContextMenuItemIndex;
            try
            {
                state->SelectedItemIndex=(uint)request.Index;state->ContextMenuItemIndex=(uint)request.Index;
                ref var current=ref state->CurrentItems[request.Index];
                if(WardrobeWeapons.IsEmptyItem(request.Item))
                {
                    if(request.ApplyItem && current.ItemId!=0)
                    {AtkValue result;agent->ReceiveEvent(&result,null,0,1);state->HasChanges=true;}
                    Advance(true);return;
                }
                if(request.Item>uint.MaxValue || !data.GetExcelSheet<Item>().TryGetRow((uint)request.Item,out var row))
                {Skip(request,"custom model cannot be written to a native plate");return;}
                uint wanted=(uint)request.Item;
                if(!request.ApplyItem && WardrobePlatePlan.BaseItem(current.ItemId)!=wanted)
                {Skip(request,"dye-only slot does not match the item on the plate");return;}
                var sources=Sources(agent,request.Index,wanted);
                byte first=request.ApplyDye?request.First:CurrentDye(current,0),second=request.ApplyDye?request.Second:CurrentDye(current,1);
                var source=WardrobePlatePlan.Choose(wanted,first,second,sources);
                if(source==null){Skip(request,"item is not on the plate or in the dresser/armoire");return;}
                var best=source.Value;
                if(best.Kind!=0)
                {
                    agent->SetSelectedItemData((ItemSource)best.Kind,best.SourceId,best.Item,best.First,best.Second);
                    if(current.ItemId!=best.Item || current.Source!=(ItemSource)best.Kind)
                    {if(++attempts>=5)Skip(request,"game did not load the item",true);return;}
                }
                if(request.ApplyDye)Dye(agent,request,row.DyeCount);
                state->HasChanges=true;Advance(true);
            }
            finally {state->SelectedItemIndex=selected;state->ContextMenuItemIndex=context;}
        }
        catch(Exception ex)
        {
            log.Error(ex,"Could not copy the wardrobe design to a glamour plate.");
            Finish("Could not finish the plate copy: "+ex.Message+" Review the open plate before saving.");
        }
    }
    private List<PlateSource> Sources(AgentMiragePrismMiragePlate* agent,int slot,uint wanted)
    {
        var sources=new List<PlateSource>();
        ref var current=ref agent->Data->CurrentItems[slot];
        if(WardrobePlatePlan.BaseItem(current.ItemId)==wanted)
            sources.Add(new(0,0,current.ItemId,CurrentDye(current,0),CurrentDye(current,1)));
        var box=AgentMiragePrismPrismBox.Instance();
        if(box!=null && box->Data!=null && Visible("MiragePrismPrismBox"))
            foreach(ref var item in box->Data->PrismBoxItems)
                if(item.ItemId!=0 && item.Slot<800 && WardrobePlatePlan.BaseItem(item.ItemId)==wanted)
                    sources.Add(new(1,item.Slot,item.ItemId,item.Stains[0],item.Stains[1]));
        var ui=UIState.Instance();
        if(ui!=null && ui->Cabinet.IsCabinetLoaded() && cabinet.TryGetValue(wanted,out var cabinetId) && ui->Cabinet.IsItemInCabinet(cabinetId))
            sources.Add(new(2,cabinetId,wanted,0,0));
        return sources;
    }
    private static byte CurrentDye(MiragePlateItem item,int channel)=>item.IsPendingStainFromInventoryItem[channel] || item.IsPendingStainFromItemId[channel] || item.PendingStainIds[channel]!=0
        ?item.PendingStainIds[channel]:item.StainIds[channel];
    private void Dye(AgentMiragePrismMiragePlate* agent,PlateRequest request,int channels)
    {
        if(channels==0)return;
        var state=agent->Data;
        ref var current=ref state->CurrentItems[request.Index];
        byte first=CurrentDye(current,0),second=CurrentDye(current,1);
        byte wantedFirst=request.First,wantedSecond=channels>1?request.Second:(byte)0;
        if(first==wantedFirst && second==wantedSecond)return;
        var used=new Dictionary<(InventoryType,int),uint>();
        for(int slot=0;slot<state->CurrentItems.Length;slot++)
        {
            ref var existing=ref state->CurrentItems[slot];
            for(int c=0;c<2;c++)
                if(existing.IsPendingStainFromInventoryItem[c] && (slot!=request.Index || (c==0?first==wantedFirst:second==wantedSecond)))
                {
                    var key=(existing.PendingStainInventoryTypes[c],(int)existing.PendingStainInventorySlots[c]);
                    used[key]=used.GetValueOrDefault(key)+1;
                }
        }
        var one=FindDye(request.Slot,0,first,ref wantedFirst,used,out var oneId);
        var two=FindDye(request.Slot,1,second,ref wantedSecond,used,out var twoId);
        if(wantedFirst!=0)current.Flags|=ItemFlag.HasStain0;
        if(wantedSecond!=0)current.Flags|=ItemFlag.HasStain1;
        agent->SetSelectedItemStains(one,wantedFirst,oneId,two,wantedSecond,twoId);
    }
    private InventoryItem* FindDye(string slot,int channel,byte current,ref byte wanted,Dictionary<(InventoryType,int),uint> used,out uint itemId)
    {
        itemId=0;
        if(wanted==0)return null;
        if(data.GetExcelSheet<Stain>().TryGetRow(wanted,out var currentStain))
            itemId=currentStain.Item.FirstOrDefault(i=>i.RowId!=0).RowId;
        if(current==wanted)return null;
        var inventory=InventoryManager.Instance();
        if(inventory!=null && data.GetExcelSheet<Stain>().TryGetRow(wanted,out var stain))
            foreach(var material in stain.Item)
            {
                if(material.RowId==0)continue;
                itemId=material.RowId;
                foreach(var type in new[]{InventoryType.Inventory1,InventoryType.Inventory2,InventoryType.Inventory3,InventoryType.Inventory4})
                {
                    var bag=inventory->GetInventoryContainer(type);
                    if(bag==null || !bag->IsLoaded)continue;
                    for(int i=0;i<bag->Size;i++)
                    {
                        var item=bag->GetInventorySlot(i);var key=(type,i);
                        if(item==null || item->ItemId!=material.RowId || item->Quantity<=used.GetValueOrDefault(key))continue;
                        used[key]=used.GetValueOrDefault(key)+1;return item;
                    }
                }
            }
        skipped.Add($"{slot} dye channel {channel+1} (dye not in inventory)");
        wanted=current;
        itemId=data.GetExcelSheet<Stain>().TryGetRow(current,out var original)?original.Item.FirstOrDefault(i=>i.RowId!=0).RowId:0;
        return null;
    }
    private void Skip(PlateRequest request,string reason,bool failure=false){(failure?failures:skipped).Add(request.Slot+" ("+reason+")");Advance(false);}
    private void Advance(bool success){if(success)copied++;index++;attempts=0;}
    private void Finish(string message)
    {
        requests=null;var callback=finished;finished=null;if(message.Length>0)log.Warning(message);callback?.Invoke(message);
    }
    public void Dispose(){framework.Update-=Update;requests=null;finished=null;}
}
