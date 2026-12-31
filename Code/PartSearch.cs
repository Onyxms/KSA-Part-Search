using System.Reflection;
using System.Reflection.Emit;
using Brutal.GlfwApi;
using Brutal.ImGuiApi;
using Brutal.Numerics;
using HarmonyLib;
using KSA;
using RenderCore.Input;
using StarMap.API;
using QoLity;

namespace PartSearch;

// A search box above the parts in the vehicle editor. While something is typed in it, parts of every category are
// shown, as long as all the words are somewhere in their name, id or tags.
[StarMapMod]
public partial class Mod
{
    private const string ModName = "PartSearch";

    private static string _text = "";
    private static string[] _words = Array.Empty<string>();
    private static bool _focus;
    private static VehicleEditor? _editor;
    private static int _found, _foundLastFrame = 1;
    private static readonly Dictionary<PartTemplate, string> _searchable = new();

    [StarMapAllModsLoaded]
    public void OnFullyLoaded()
    {
        try
        {
            var harmony = new Harmony("partsearch.patches");
            var window = AccessTools.Inner(typeof(VehicleEditor), "PartWindow") ?? throw new MissingMemberException("PartWindow");
            harmony.Patch(AccessTools.Method(window, "OnDrawUi"), transpiler: new HarmonyMethod(typeof(Mod), nameof(AddSearch)));
            harmony.Patch(AccessTools.Method(typeof(Program), "DispatchKeyEvent"), prefix: new HarmonyMethod(typeof(Mod), nameof(BeforeKey)));
            QoLityMenu.Add(5, PageName, DrawPage);
            Log("ready");
        }
        catch (Exception e) { Log($"could not start, the game may have changed: {e.Message}"); }
    }

    // Three small changes to how the game draws the list: our box at the top, and our say in which parts are left out
    private static IEnumerable<CodeInstruction> AddSearch(IEnumerable<CodeInstruction> instructions)
    {
        var code = instructions.ToList();
        var top = code.FindIndex(c => c.operand is MethodInfo { Name: "get_MainViewport" });
        var hide = code.FindIndex(c => c.opcode == OpCodes.Ldfld && c.operand is FieldInfo { Name: "IsSubPart" });
        var category = code.FindIndex(c => c.operand is MethodInfo { Name: "HasEditorTag" });
        if (top < 0 || hide < top || category < hide)
        {
            Log("the parts list has changed, the search box is not shown");
            return code;
        }
        Replace(code[hide], nameof(IsLeftOut));
        Replace(code[category], nameof(IsInCategory));
        var draw = new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(Mod), nameof(DrawBox)));
        draw.labels.AddRange(code[top].labels);
        code[top].labels.Clear();
        code.Insert(top, draw);
        return code;
    }

    private static void Replace(CodeInstruction instruction, string method)
    {
        instruction.opcode = OpCodes.Call;
        instruction.operand = AccessTools.Method(typeof(Mod), method);
    }

    private static bool IsLeftOut(PartTemplate part)
    {
        if (part.IsSubPart) return true;
        if (_words.Length == 0) return false;
        if (part.IsHiddenVariant || part.IsHidden || part.Test) return true;
        var text = Searchable(part);
        foreach (var word in _words) if (!text.Contains(word, StringComparison.OrdinalIgnoreCase)) return true;
        _found++;
        return false;
    }

    private static bool IsInCategory(PartTemplate part, EditorTag tag) => _words.Length > 0 || part.HasEditorTag(tag);

    // Its name, id and tags, and those of its variants: they share one button
    private static string Searchable(PartTemplate part)
    {
        if (_searchable.TryGetValue(part, out var text)) return text;
        text = Describe(part);
        if (part.HasVariants) foreach (var variant in part.Variants) text += " " + Describe(variant);
        return _searchable[part] = text;
    }

    private static string Describe(PartTemplate part) =>
        $"{part.DisplayName} {part.Id} {string.Join(' ', part.EditorTags.Select(t => t.Tag))}";

    private static void DrawBox()
    {
        if (_editor != Program.Editor)
        {
            _editor = Program.Editor;
            Set("");
        }
        _foundLastFrame = _found;
        _found = 0;

        ConsoleStyle.PushWidgetStyle();
        var clear = ImGui.GetFrameHeight();
        ImGui.SetNextItemWidth(ImGui.GetContentRegionAvail().X - clear - ImGui.GetStyle().ItemSpacing.X);
        if (_focus) ImGui.SetKeyboardFocusHere();
        _focus = false;
        var input = new ImInputString(64, _text);
        if (ImGui.InputText("##PartSearch"u8, input)) Set(input.ToString());
        if (_text == "" && !ImGui.IsItemActive())
        {
            var at = ImGui.GetItemRectMin() + ImGui.GetStyle().FramePadding;
            ImGui.GetWindowDrawList().AddText(at, ConsoleStyle.ApplyAlpha(ConsoleStyle.TextMutedU32), "Search (Ctrl+F)"u8);
        }
        ImGui.SameLine();
        ImGui.BeginDisabled(_text == "");
        if (ImGui.Button("X##PartSearchClear"u8, new float2(clear, clear))) Set("");
        ImGui.EndDisabled();
        if (_words.Length > 0 && _foundLastFrame == 0) ImGui.TextDisabled("No parts found"u8);
        ConsoleStyle.PopWidgetStyle();
    }

    private static void Set(string text)
    {
        _text = text;
        _words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        _foundLastFrame = _found = 1;   // until the list has been drawn once
    }

    private static bool BeforeKey(ref GlfwKeyEvent keyEvent, ref bool __result)
    {
        var mods = keyEvent.Mods & (GlfwModifier.Shift | GlfwModifier.Control | GlfwModifier.Alt);
        if (keyEvent.Key != GlfwKey.F || mods != GlfwModifier.Control || Program.Editor is not { } editor) return true;
        if (keyEvent.Action == GlfwKeyAction.Press)
        {
            editor.ControlHeld = false;   // the editor does not hear Ctrl being let go while typing
            _focus = true;
        }
        __result = true;
        return false;
    }

    private static void Log(string text) => Console.WriteLine($"[{ModName}] {text}");
}
