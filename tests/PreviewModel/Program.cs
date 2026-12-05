using Aetherloom;
using FFXIVClientStructs.FFXIV.Client.UI.Misc;
using System.Runtime.InteropServices;
unsafe
{
 CharaViewModelData model=default;model.CustomizeData.Data.Fill(7);model.EquipmentModelIds.Clear();
 byte[] customize=new byte[28],armor=new byte[82];Array.Fill(customize,(byte)99);Array.Fill(armor,(byte)99);
 uint modelId=0;
 fixed(byte* c=customize,a=armor)
 {
  if(PreviewModelBuffers.Apply(false,ref model,(nint)(&modelId),(nint)(c+1),(nint)(a+1)))throw new Exception("Live/unowned model was modified");
  if(customize.Any(b=>b!=99)||armor.Any(b=>b!=99))throw new Exception("Unowned buffers were changed");
  if(!PreviewModelBuffers.Apply(true,ref model,(nint)(&modelId),(nint)(c+1),(nint)(a+1)))throw new Exception("Owned player preview was not projected");
  if(customize[0]!=99||customize[^1]!=99||armor[0]!=99||armor[^1]!=99)throw new Exception("Preview wrote beyond creation buffers");
  if(customize[1..^1].Any(b=>b!=7)||armor[1..^1].Any(b=>b!=0))throw new Exception("Live clothes/appearance survived the preview projection");
  model.EquipmentModelIds[1].Id=123;PreviewModelBuffers.Apply(true,ref model,(nint)(&modelId),(nint)(c+1),(nint)(a+1));
  if(!armor[1..^1].SequenceEqual(MemoryMarshal.AsBytes(model.EquipmentModelIds).ToArray()))throw new Exception("Design clothing was not preserved");
  modelId=1;Array.Fill(armor,(byte)99);
  if(PreviewModelBuffers.Apply(true,ref model,(nint)(&modelId),(nint)(c+1),(nint)(a+1))||armor.Any(b=>b!=99))throw new Exception("Nonhuman model was modified");
  if(PreviewModelBuffers.Apply(true,ref model,0,(nint)(c+1),(nint)(a+1)))throw new Exception("Null model data was accepted");
 }
 Console.WriteLine("Owned preview model isolation, empty armor, design armor and native buffer bounds checks passed.");
}
