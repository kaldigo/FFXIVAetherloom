namespace Aetherloom;

internal record WardrobeItem(uint Id,string Name,uint Icon,int Channels,string Jobs="",int Level=0,int ItemLevel=0,string Sources="",bool Wearable=true,string SourceDetail="",string Roles="");
internal sealed record WardrobeSetting(string Key,string Label,string Group,string Kind,string Value,string[] Choices,bool Enabled=true,int Race=0,bool Applied=true,Dictionary<string,string>? ChoiceLabels=null,string? Section=null);
internal sealed record WardrobeOverlayDefinition(string Id,string Name,string[] Colors,string[] Channels,string[] Defaults,bool SupportsCustom,string Author="",string Website="");
internal sealed record WardrobeOverlayRow(string Id,bool Enabled,string Color,string[] CustomColors);
internal static class WardrobeOverlayKeys
{
    internal const string Order="appearance:overlay-order";
    internal const string Prefix="appearance:overlay:";
    internal static bool IsKey(string key)=>key==Order||key.StartsWith(Prefix,StringComparison.Ordinal);
    internal static string Key(string id,string field)=>Prefix+id+":"+field;
}
