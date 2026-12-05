using Lumina;
using Lumina.Excel;
using Aetherloom;
using var game=new GameData(args.Single());
var window=new WardrobeWindow(new TestData(game));
int variants=0,fields=0,missing=0;
for(byte clan=1;clan<=16;clan++)for(byte gender=0;gender<=1;gender++)
{
 window.Values["Clan"]=clan;window.Values["Gender"]=gender;
 foreach(byte face in new byte[]{0,1,4,255})
 {
  window.Values["Face"]=face;var options=window.CharacterFields.ToArray();
  if(options.Length==0)throw new Exception($"No controls for {clan}/{gender}/{face}");
  foreach(var option in options){fields++;if(window.GetStyles(clan,gender,option.Key).Length==0)missing++;}
  variants++;
 }
}
foreach(var invalid in new (byte Clan,byte Gender)[]{(0,0),(17,0),(1,2)})
{
 window.Values["Clan"]=invalid.Clan;window.Values["Gender"]=invalid.Gender;
 if(window.CharacterFields.Any()||window.GetStyles(invalid.Clan,invalid.Gender,"Face").Length>0)throw new Exception("Invalid appearance produced options");
}
Console.WriteLine($"Actual game-data appearance checks passed: {variants} race/gender/face variants, {fields} fields, {missing} safely absent style menus.");
namespace Aetherloom
{
 internal sealed class TestData(GameData game){public ExcelSheet<T> GetExcelSheet<T>() where T:struct,IExcelRow<T> =>game.Excel.GetSheet<T>();}
 internal sealed partial class WardrobeWindow(TestData data)
 {
  internal readonly Dictionary<string,byte> Values=[];
  private byte Style(string key)=>Values.GetValueOrDefault(key);
  internal WardrobeStyle[] GetStyles(byte clan,byte gender,string key)=>CharacterStyles(clan,gender,key);
 }
 internal record WardrobeStyle(byte Id,string Name,uint Icon);
 internal enum CharacterControl { Choice,Dots,Icons,Color,Percentage,Checkmark,Feature }
 internal record WardrobeCharacterField(string Key,string Name,byte Value,CharacterControl Control=CharacterControl.Choice,byte Mask=255,uint Icon=0,int Maximum=100);
}

