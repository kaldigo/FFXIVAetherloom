namespace Aetherloom;

internal sealed record WardrobeRestrictions(bool Store=false,bool Events=false,bool PvP=true,bool Other=true)
{
    internal bool Requires(string source)=>source switch {"Store"=>Store,"Events"=>Events,"PvP"=>PvP,"Other"=>Other,_=>true};
    internal bool Exempts(int sources)
    {
        int restricted=(Store?1:0)|(Events?2:0)|(PvP?4:0)|(Other?8:0)|16;
        return sources!=0 && (sources&~15)==0 && (sources&restricted)==0;
    }
    internal WardrobeRestrictions With(string source,bool required)=>source switch
    {
        "Store"=>this with{Store=required},"Events"=>this with{Events=required},
        "PvP"=>this with{PvP=required},"Other"=>this with{Other=required},_=>this,
    };
}
