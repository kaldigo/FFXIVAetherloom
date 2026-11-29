using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Component.GUI;

namespace Aetherloom;

internal sealed class WardrobePlateShortcut(IGameGui gui,Action open)
{
    private const ImGuiWindowFlags Flags=ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoBackground
        | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.NoFocusOnAppearing
        | ImGuiWindowFlags.NoNav | ImGuiWindowFlags.NoDocking | ImGuiWindowFlags.AlwaysAutoResize;

    internal unsafe void Draw()
    {
        var addon=gui.GetAddonByName("MiragePrismMiragePlate");
        if(addon.IsNull || !addon.IsVisible || !((AtkUnitBase*)addon.Address)->IsReady)return;
        var viewport=ImGuiHelpers.MainViewport;
        var size=ImGui.CalcTextSize("Aetherloom")+2*ImGui.GetStyle().FramePadding;
        var origin=viewport.Pos+new Vector2(addon.X,addon.Y);
        // Keep the left side available for Glamaholic and leave the native close button clear.
        var position=origin+new Vector2(addon.ScaledWidth-size.X-56*addon.Scale,-size.Y-2);
        position=Vector2.Clamp(position,viewport.WorkPos,Vector2.Max(viewport.WorkPos,viewport.WorkPos+viewport.WorkSize-size));
        ImGui.SetNextWindowPos(position,ImGuiCond.Always);
        ImGui.SetNextWindowViewport(viewport.ID);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding,Vector2.Zero);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize,0);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowMinSize,Vector2.Zero);
        try
        {
            bool visible=ImGui.Begin("##aetherloom-plate-shortcut",Flags);
            try
            {
                if(visible)
                {
                    if(ImGui.Button("Aetherloom"))open();
                    if(ImGui.IsItemHovered())ImGui.SetTooltip("Open Aetherloom");
                }
            }
            finally {ImGui.End();}
        }
        finally {ImGui.PopStyleVar(3);}
    }
}
