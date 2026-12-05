namespace Aetherloom;

internal record WardrobeItem(uint Id,string Name,uint Icon,int Channels,string Jobs="",int Level=0,int ItemLevel=0,string Sources="",bool Wearable=true,string SourceDetail="",string Roles="");
internal sealed record WardrobeSetting(string Key,string Label,string Group,string Kind,string Value,string[] Choices,bool Enabled=true,int Race=0,bool Applied=true);
