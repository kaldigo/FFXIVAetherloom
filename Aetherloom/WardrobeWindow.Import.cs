using System.IO;
using System.Net.Http;
using Dalamud.Game;
using Lumina.Excel.Sheets;
using Newtonsoft.Json.Linq;

namespace Aetherloom;

internal sealed partial class WardrobeWindow
{
    private readonly HttpClient importHttp = new() { Timeout = TimeSpan.FromSeconds(20), MaxResponseContentBufferSize = 2_000_000 };
    private Task<WardrobeImport>? loading;
    private CancellationTokenSource? importStop;
    private readonly object sheetAccess=new();
    private string destination="";
    private bool fromLibrary;
    public bool ImportBusy=>loading!=null;
    public string ImportStatus { get; private set; } = "";

    public void StartImport(bool fromPlates, string url, string parent)
    {
        if (ImportBusy) return;
        try
        {
            if(!LocalReady){ImportStatus="Waiting for the wardrobe migration.";return;}
            if(AppearanceMode)throw new InvalidOperationException("Switch to outfits to import gear.");
            fromLibrary=fromPlates;
            destination=fromPlates?WardrobeLibrary.PathFor("","Glamaholic"):parent;
            importStop=new();
            var token=importStop.Token;
            if (fromPlates)
            {
                var path = Path.Combine(plugin.ConfigFile.DirectoryName!,"Glamaholic.json");
                if (!File.Exists(path)) throw new FileNotFoundException("No saved Glamaholic library was found in this Dalamud profile.");
                loading = Task.Run(async ()=>WardrobeImport.Glamaholic(await File.ReadAllTextAsync(path,token).ConfigureAwait(false),token),token);
            }
            else
                loading = LoadCollection(WardrobeImport.CollectionId(url),token);
            ImportStatus = fromPlates ? "Reading Glamaholic library…" : "Loading Eorzea Collection outfit…";
        }
        catch (Exception ex) { CancelImport();ImportStatus = "Import failed."; Message=ex.Message; }
    }

    private async Task<WardrobeImport> LoadCollection(uint id,CancellationToken token)
    {
        var items=data.GetExcelSheet<Item>(ClientLanguage.English);
        var dyes=data.GetExcelSheet<Stain>(ClientLanguage.English);
        using var request = new HttpRequestMessage(HttpMethod.Get,$"https://ffxiv.eorzeacollection.com/api/glamour/{id}");
        request.Headers.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/126.0.0.0 Safari/537.36");
        using var response = await importHttp.SendAsync(request,token).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        var json = await response.Content.ReadAsStringAsync(token).ConfigureAwait(false);
        lock(sheetAccess)
        {
            token.ThrowIfCancellationRequested();
            return WardrobeImportData.Resolve(id,json,items,dyes,token);
        }
    }

    private void AdvanceImport()
    {
        if(loading is not {IsCompleted:true} finished)return;
        loading=null;
        importStop?.Dispose();importStop=null;
        try
        {
            var batch=finished.GetAwaiter().GetResult();
            if(!LocalReady)throw new InvalidDataException("The wardrobe is unavailable.");
            var candidate=(JObject)Document().DeepClone();
            var result=ImportBatch.Merge(candidate,batch,destination,fromLibrary);
            if(result.Changed)Commit(candidate);
            if(!AppearanceMode&&result.First!=Guid.Empty)Select(result.First);
            ImportStatus=$"Imported {result.Created} design(s). {batch.Plates.Count-result.Created} already imported.";
            if(batch.Warnings.Count>0)ImportStatus+=" Unmatched: "+string.Join(", ",batch.Warnings)+".";
        }
        catch(Exception ex){ImportStatus="Import failed.";Message=ex.Message;}
    }

    public void CancelImport()
    {
        var task=loading;loading=null;
        var stop=importStop;importStop=null;
        stop?.Cancel();
        if(task==null){stop?.Dispose();return;}
        _=task.ContinueWith(t=>{_=t.Exception;stop?.Dispose();},TaskScheduler.Default);
        ImportStatus="Import cancelled.";
    }
    public void DisposeImports()
    {
        CancelImport();
        lock(sheetAccess)importHttp.Dispose();
    }
}
