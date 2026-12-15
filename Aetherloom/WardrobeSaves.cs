using Newtonsoft.Json.Linq;

namespace Aetherloom;

// Only detached snapshots cross the thread boundary. Library transactions
// and shutdown join the previous writer before publishing anything newer.
internal sealed class WardrobeSaves
{
    private Task? writing;
    private bool dirty;
    private long due,limit;

    internal void Changed(long now)
    {
        if(!dirty)limit=now+1500;
        dirty=true;
        due=Math.Min(now+300,limit);
    }
    internal void Tick(long now,Func<JObject> snapshot,Action<JObject> publish)
    {
        if(writing is {IsCompleted:false})return;
        if(writing!=null)
        {
            var done=writing;writing=null;
            try{done.GetAwaiter().GetResult();}
            catch{dirty=true;limit=due=now+3000;throw;}
        }
        if(!dirty||now<due)return;
        var copy=(JObject)snapshot().DeepClone();
        writing=Task.Run(()=>publish(copy));
        dirty=false;
    }
    internal void Flush(Func<JObject> latest,Action<JObject> publish)
    {
        if(writing!=null)
        {
            var pending=writing;writing=null;
            try{pending.GetAwaiter().GetResult();}
            catch{dirty=true;} // Retry using the newest complete document.
        }
        if(!dirty)return;
        publish(latest());
        dirty=false;
    }
}
