using Lumina.Excel.Sheets;
using Newtonsoft.Json.Linq;

namespace Aetherloom;

internal sealed partial class WardrobeWindow
{
    public bool BypassOwnership
    {
        get => design.Value<bool>("BypassOwnership");
        set { design["BypassOwnership"]=value; Save(); }
    }

    private readonly WardrobeApplyQueue applications=new();
    private ApplyRequest? timedOut;
    private long recoveryDeadline,retryRecovery;
    private JObject? recoveryState,recoveryGear;
    public bool Applying=>applications.ShowProgress(Environment.TickCount64);
    internal bool HasLiveForm=>appliedFormPlan!=null;
    internal void CheckCharacter()
    {
        if(formCharacter==ownership.Character)return;
        applications.Cancel();timedOut=null;recoveryState=recoveryGear=null;
        ReleaseLiveForm();
        followedEquipment=pendingEquipment=null;
        formCharacter=ownership.Character;
        nextFormRefresh=nextFormReconnect=0;
        projection=null;DiscardGlobalAppearance();
    }
    internal void CancelAssignment()
    {
        if(applications.Current is {Manual:false})applications.Cancel();
        timedOut=null;
    }
    public void ApplyToCharacter()
    {
        CheckCharacter();
        if(!AppearanceMode){ApplyById(Selected);return;}
        var id=WardrobeAppearance.Id(CharacterSettings["ActiveDesign"])??Guid.Empty;
        if(Plans[id.ToString()] is JObject outfit&&WardrobeAppearance.Id(outfit["BaseDesign"]) is {} linked&&linked!=Selected)
        {
            applications.Cancel();
            Message="This outfit has a linked base appearance. Change or unlink it before applying another appearance.";
            return;
        }
        StartManual(id,Selected);
    }
    private bool StartManual(Guid designId,Guid appearance)
    {
        CheckCharacter();
        if(!HasCharacter||objects.LocalPlayer is not {} player){Message="Your character is unavailable.";return false;}
        Message="";
        var request=new ApplyRequest(ownership.Character,player.ClassJob.RowId,designId,appearance,true,ModeRevision);
        timedOut=null;
        if(recoveryState!=null){Message="The previous appearance is being restored. Try again shortly.";return false;}
        return RunManual(request);
    }
    private bool RunManual(ApplyRequest request)
    {
        var outcome=RunRequest(request,out var error);
        if(outcome==ApplyOutcome.Applied)
        {
            if(request.Appearance==Guid.Empty)AssignmentMode=false;
            return true;
        }
        if(error.Length!=0)Message=error;
        return false;
    }
    internal bool AdvanceManual(long now)
    {
        if(recoveryState!=null)
        {
            if(now>=retryRecovery)RestoreForm(now);
            return true;
        }
        if(applications.Current is not { Manual:true } request)return false;
        if(!request.Matches(ownership.Character,objects.LocalPlayer?.ClassJob.RowId,ModeRevision))
        {applications.Cancel();return false;}
        RunManual(request);return true;
    }
    internal ApplyOutcome ApplyAssignment(WardrobeAssignment target,out string error)=>
        RunRequest(new(target.Character,target.Job,target.Design,target.Appearance,false,ModeRevision),out error);

    private ApplyOutcome RunRequest(ApplyRequest request,out string error)
    {
        if(timedOut==request){error="";return ApplyOutcome.TimedOut;}
        timedOut=null;
        string detail="";
        var result=applications.Run(request,Environment.TickCount64,()=>
        {
            if(ApplyDesignToCharacter(request.Design,out detail,request.Manual,false,
                request.Manual?request.Appearance:Guid.Empty))return "";
            return detail.Length==0?"Could not apply the wardrobe design.":detail;
        },out error);
        if(result==ApplyOutcome.Applied)error=detail;
        if(result==ApplyOutcome.TimedOut)timedOut=request;
        return result;
    }

    private void RestoreForm(long now)
    {
        if(recoveryState==null)return;
        form??=new(plugin);
        if(form.Apply("Aetherloom.Live",0,recoveryState,recoveryGear!,out var error))
        {recoveryState=recoveryGear=null;return;}
        if(now<recoveryDeadline&&FormReply.Pending(error)){retryRecovery=now+250;return;}
        recoveryState=recoveryGear=null;
        ReleaseLiveForm();
        Message="Could not restore the previous Aetherform appearance. Reapply the previous design.";
    }
    private void RollbackForm()
    {
        if(appliedFormState==null){ReleaseLiveForm();return;}
        recoveryState=appliedFormState;recoveryGear=appliedFormPlan?["GearSettings"] as JObject??new();
        long now=Environment.TickCount64;recoveryDeadline=now+60000;
        RestoreForm(now);
    }

    internal bool ApplyDesignToCharacter(Guid id,out string result,bool manual=false,bool equipmentOnly=false,Guid selectedAppearance=default)
    {
        result="Your character is unavailable.";
        if(objects.LocalPlayer is not {} player || !HasCharacter)return false;
        try
        {
            var plan=id==Guid.Empty ? new JObject{["Equipment"]=new JObject(),["Customize"]=new JObject()} : Plans[id.ToString()] as JObject;
            if(plan?["Equipment"] is not JObject || plan["Customize"] is not JObject)
            {
                result="Could not read the wardrobe design.";
                return false;
            }
            bool chooseAppearance=selectedAppearance!=Guid.Empty;
            bool disableAutomation=false;
            if(chooseAppearance)
            {
                if(!library.ContainsKey(selectedAppearance)||!IsAppearance(selectedAppearance))
                {result="The requested appearance is unavailable.";return false;}
                disableAutomation=WardrobeAppearance.AssignedAppearance(plan,AppearanceCharacter,AssignmentMode,
                    locations.Current(client.TerritoryType,client.MapId),locations.JobChain(player.ClassJob.RowId),IsAppearance);
                plan=(JObject)plan.DeepClone();
                plan["BaseDesign"]=selectedAppearance.ToString();
            }
            var equipped=ReadEquipped(out var snapshot);
            if(equipped==null){result="Waiting for equipped gear.";return false;}
            var emptySlots=WardrobeApplication.EquippedSlots.Where((slot,i)=>slot!="" && !equipped[i].Value<bool>("Worn")).ToHashSet(StringComparer.Ordinal);
            var (read,state)=plugin.GetIpcSubscriber<int,uint,(int,JObject?)>("Glamourer.GetState").InvokeFunc(player.ObjectIndex,0);
            if(read!=0 || state?["Customize"] is not JObject currentLook || state["Equipment"] is not JObject currentGear)
            {
                result="Could not read your current Glamourer appearance.";
                return false;
            }
            if(currentLook.Value<uint>("ModelId")!=0)
            {
                result="Character application requires a humanoid appearance.";
                return false;
            }
            var job=data.GetExcelSheet<ClassJob>(Dalamud.Game.ClientLanguage.English).GetRow(player.ClassJob.RowId).Abbreviation.ExtractText();
            JObject? baseLook=null;
            if(!equipmentOnly && !ReadBase(plan,out baseLook,out result))return false;
            var composed=EditablePlan(plan);
            var (key,main)=WardrobeWeapons.Hands(composed).FirstOrDefault(h=>Jobs(Resolve(h.Slot.Value<ulong>("ItemId")).Jobs).Contains(job));
            if(main==null)(key,main)=WardrobeWeapons.Hands(composed).FirstOrDefault(h=>h.Slot.Value<bool>("Revert"));
            var gear=(JObject)composed["Equipment"]!;
            gear.Remove("OffHand");
            if(main?.Value<bool>("Revert")==true)gear["OffHand"]=new JObject{["Revert"]=true};
            else if(main!=null && PairedOff(composed,key,main) is {} off)gear["OffHand"]=off;
            var previous=CharacterSettings["AppliedFields"] as JObject??new JObject();
            if(equipmentOnly)composed["Customize"]=new JObject();
            else
            {
                var look=WardrobeBase.Compose(baseLook,(JObject)plan["Customize"]!);
                composed["Customize"]=WardrobeBase.WithLipColor(look,plan["LipColorOverride"] as JObject,
                    currentLook["Race"]?.Value<byte>("Value")??0,previous);
            }
            var fields=equipmentOnly?Array.Empty<string>():WardrobeBase.Appearance.Select(f=>f.Key).ToArray();
            var skipped=new List<string>();
            var payload=WardrobeApplication.BuildPlan(currentGear,currentLook,composed,Gear.Concat(Accessories),
                fields,main,CanApplyItem,skipped,out bool applyLook,emptySlots);
            if(!WardrobeApplication.PlanRestoration(previous,payload,currentGear,currentLook,manual,i=>equipped[i],fields,out var next,out var restoreLook,baseLook,emptySlots,skipped.ToHashSet(StringComparer.Ordinal)))
            {result="Waiting for equipped gear.";return false;}
            applyLook|=restoreLook;
            // Include Customization: Glamourer's RemoveCustomize also clears equipment display flags.
            // BuildPlan clears Apply on every appearance field the design does not explicitly change.
            JObject? requested=null;
            if(!equipmentOnly)
            {
                requested=EffectiveForm(plan);
                form??=new(plugin);
                if(!form.Apply("Aetherloom.Live",0,requested,plan["GearSettings"] as JObject??new(),out result))return false;
            }
            int response=GlamourerCommit.Run(
                ()=>plugin.GetIpcSubscriber<object,int,uint,ulong,int>("Glamourer.ApplyState")
                    .InvokeFunc(payload,player.ObjectIndex,0,7UL),
                equipmentOnly?null:RollbackForm);
            if(response!=0)
            {
                result=$"Glamourer could not apply the design (code {response}).";
                return false;
            }
            if(requested!=null)RememberForm(plan,requested);
            if(chooseAppearance)
            {
                AppearanceCharacter["SelectedAppearance"]=selectedAppearance.ToString();
                if(disableAutomation)saved["AssignmentMode"]=false;
                ModeRevision++;projection=null;nextFormRefresh=0;
            }
            if(applyLook)
            {
                try
                {
                    var (code,applied)=plugin.GetIpcSubscriber<int,uint,(int,JObject?)>("Glamourer.GetState").InvokeFunc(player.ObjectIndex,0);
                    if(code==0 && applied?["Customize"] is JObject actual)
                        WardrobeBase.RecordApplied(previous,next,currentLook,actual,baseLook,(JObject)payload["Customize"]!);
                }
                catch(Dalamud.Plugin.Ipc.Exceptions.IpcError) { /* Keep the requested values if readback is unavailable. */ }
            }
            bool changed=!JToken.DeepEquals(previous,next);
            if(changed){CharacterSettings["AppliedFields"]=next;projection=null;}
            if(!equipmentOnly)
            {
                var active=id==Guid.Empty?null:id.ToString();
                if(CharacterSettings.Value<string>("ActiveDesign")!=active)
                {if(active==null)CharacterSettings.Remove("ActiveDesign");else CharacterSettings["ActiveDesign"]=active;changed=true;}
            }
            if(changed||chooseAppearance)Write();
            followedEquipment=snapshot;pendingEquipment=null;
            InvalidateLivePreview();
            result=skipped.Count==0?"Design applied.":"Skipped for ownership: "+string.Join(", ",skipped.Select(key=>Labels.GetValueOrDefault(key,key)))+".";
            return true;
        }
        catch(Dalamud.Plugin.Ipc.Exceptions.IpcError)
        {
            result="Glamourer is unavailable.";
            return false;
        }
    }

    private bool CanApplyItem(ulong id)
    {
        if(WardrobeWeapons.IsEmptyItem(id))return true;
        return id<=uint.MaxValue && ownership.Availability((uint)id) is not ("Missing" or "Unconfirmed");
    }
}
