using System;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Torpedia;
using Torpedia.Ui;
using TorpediaML;
using Brutal.ImGuiApi;
using Brutal.Numerics;

namespace DeeperDepthSounder;

public class DeeperDepthUnitDef : PoweredDeviceDef
{
    public override Thing ToInstance() => new DeeperDepthUnit(this);
}

public class DeeperDepthUnit : PoweredDevice
{
    public DeeperDepthUnit(PoweredDeviceDef def) : base(def) { }
}

public class DeeperDepthTransducerDef : PoweredDeviceDef
{
    public override Thing ToInstance() => new DeeperDepthTransducer(this);
}

public class DeeperDepthTransducer : PoweredDevice
{
    public DeeperDepthTransducer(PoweredDeviceDef def) : base(def) { }
}

public class DeeperDepthSounderMod : ITorpediaMod
{
    internal static readonly int[] Ranges = { 100, 200, 500, 1000 };
    internal static int RangeIndex = 0;
    internal static float CurrentSeabedClearance = 0f;
    internal static bool HasConsole = false;
    internal static bool HasPoweredConsole = false;
    internal static bool HasTransducer = false;
    internal static SubToSeabedWindow? GaugeWindow;
    private static int _lastDrawnFrame = -1;
    private static int _scanCounter = 0;

    public void OnLoad(ModContext context)
    {
        context.RegisterDefTag("DeeperDepthUnit", typeof(DeeperDepthUnitDef));
        context.RegisterDefTag("DeeperDepthTransducer", typeof(DeeperDepthTransducerDef));
        context.Harmony.PatchAll(Assembly.GetExecutingAssembly());
    }

    internal static void DrawGaugeWindowThisFrame()
    {
        int frame = ImGui.GetFrameCount();
        if (_lastDrawnFrame == frame) return;
        _lastDrawnFrame = frame;

        var sub = GameManager.PlayerSubmarine;
        if (sub == null || !GameManager.IsInPlay) return;

        var unit = sub.Devices.OfType<DeeperDepthUnit>().FirstOrDefault(u => !u.IsDestroying);
        HasConsole = (object?)unit != null;
        if (!HasConsole) return;

        var transducer = sub.Devices.OfType<DeeperDepthTransducer>().FirstOrDefault(t => !t.IsDestroying);
        HasPoweredConsole = unit!.IsOnAndPowered;
        HasTransducer = (object?)transducer != null;

        if (HasPoweredConsole && (object?)transducer != null && (++_scanCounter % 5 == 0))
        {
            MeasureSeabedClearance(transducer);
        }

        GaugeWindow ??= new SubToSeabedWindow();
        GaugeWindow.Present(unit);
        GaugeWindow.DrawStandalone();
    }

    private static void MeasureSeabedClearance(DeeperDepthTransducer transducer)
    {
        var terrain = TerrainManager.Instance ?? GameManager.Instance?.TerrainManager;
        if (terrain == null) return;

        float2 pos = transducer.WorldPosition;
        int gx = (int)MathF.Round(pos.X);
        int gy = (int)MathF.Floor(pos.Y);

        var sonarTerrain = SonarTerrain.Of(terrain);
        if (sonarTerrain.Exists)
        {
            for (int step = 2; step <= 1000; step++)
            {
                if (sonarTerrain.IsSolid(gx, gy - step))
                {
                    CurrentSeabedClearance = step;
                    return;
                }
            }
        }

        for (int step = 2; step <= 1000; step++)
        {
            var voxel = terrain.GetVoxelAtWorldPosition(new float2(pos.X, pos.Y - step));
            if (voxel.IsOutOfBounds || voxel.Type != VoxelType.Empty)
            {
                CurrentSeabedClearance = step;
                return;
            }
        }

        CurrentSeabedClearance = 1000f;
    }
}

public sealed class SubToSeabedWindow : HudWindow
{
    private Thing? _subject;
    private bool _placedInitially;

    public SubToSeabedWindow()
        : base("DeeperSubToSeabed", "SUB TO SEABED", new float2(152f, 170f), false, HudDock.Right, true, 30, true)
    {
    }

    public override bool IsShown => (object?)_subject != null && Open;

    public void Present(Thing? subject)
    {
        _subject = subject;
        if ((object?)subject != null)
            Open = true;
    }

    public void DrawStandalone()
    {
        if (!IsShown) return;

        float scale = UiMetrics.UiScale;
        if (scale <= 0.1f) scale = 1f;
        float2 size = new float2(152f * scale, 170f * scale);

        if (!_placedInitially)
        {
            _placedInitially = true;
            var io = ImGui.GetIO();
            ImGui.SetNextWindowPos(new float2(io.DisplaySize.X - size.X - 350f * scale, 235f * scale), ImGuiCond.FirstUseEver);
        }
        ImGui.SetNextWindowSize(size, ImGuiCond.Always);

        ImGui.PushStyleColor(ImGuiCol.WindowBg, 0xD8322E2A);
        ImGui.PushStyleColor(ImGuiCol.TitleBg, 0xE6282420);
        ImGui.PushStyleColor(ImGuiCol.TitleBgActive, 0xE6282420);
        ImGui.PushStyleColor(ImGuiCol.Border, 0x99504A44);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowRounding, 3f * scale);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 1f);

        ImGuiWindowFlags flags = ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoCollapse | ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse;
        if (ImGui.Begin(":: SUB TO SEABED###DeeperSubToSeabedWin", flags))
        {
            ImGui.PushFont(ImGui.GetFont(), ImGui.GetFontSize() * 0.86f);
            HudFrame dummy = default;
            DrawBody(in dummy);
            ImGui.PopFont();
        }
        ImGui.End();

        ImGui.PopStyleVar(2);
        ImGui.PopStyleColor(4);
    }

    protected override void DrawBody(in HudFrame frame)
    {
        float scale = UiMetrics.UiScale;
        if (scale <= 0.1f) scale = 1f;

        var winPos = ImGui.GetWindowPos();
        var winSize = ImGui.GetWindowSize();

        float diameter = GaugeDial.ClassicDiameter * scale;
        float dialScale = diameter / GaugeDial.Canvas;
        float2 centre = new float2(winPos.X + winSize.X * 0.5f, winPos.Y + 23f * scale + diameter * 0.5f);

        int maxRange = DeeperDepthSounderMod.Ranges[DeeperDepthSounderMod.RangeIndex];
        bool active = DeeperDepthSounderMod.HasPoweredConsole && DeeperDepthSounderMod.HasTransducer;
        float clearance = active ? DeeperDepthSounderMod.CurrentSeabedClearance : 0f;
        float clamped = Math.Clamp(clearance, 0f, maxRange);

        float ratio = clamped / maxRange;
        float angleRad = (-90f + ratio * 360f) * (MathF.PI / 180f);

        var draw = ImGui.GetWindowDrawList();
        var greenPaint = DialPaint.Of(DialPaintKind.Green);
        var orangePaint = DialPaint.Of(DialPaintKind.Orange);
        var basePaint = active ? greenPaint : orangePaint;

        var dial = new GaugeDial(draw, centre, dialScale);
        dial.Case(in basePaint);
        dial.Face(in basePaint);

        for (int i = 0; i < 10; i++)
        {
            float a = (-90f + i * 36f) * (MathF.PI / 180f);
            float aMid = (-90f + (i + 0.5f) * 36f) * (MathF.PI / 180f);

            bool isOrangeMajor = (i <= 1);
            bool isOrangeMinor = (i == 0);

            var majorPaint = isOrangeMajor ? orangePaint : basePaint;
            var minorPaint = isOrangeMinor ? orangePaint : basePaint;

            dial.Mark(in majorPaint, a, true);
            dial.Mark(in minorPaint, aMid, false);

            int labelVal = (maxRange * i) / 10;
            dial.Numeral(in majorPaint, a, 182f, labelVal.ToString());
        }

        float2 btnSize = new float2(44f * scale, 14f * scale);
        float2 btnPos = new float2(centre.X - btnSize.X * 0.5f, centre.Y - diameter * 0.17f);
        ImGui.SetCursorScreenPos(btnPos);
        bool clicked = ImGui.InvisibleButton("##subToSeabedRangeBtn", btnSize);
        bool hovered = ImGui.IsItemHovered();
        if (clicked)
        {
            DeeperDepthSounderMod.RangeIndex = (DeeperDepthSounderMod.RangeIndex + 1) % DeeperDepthSounderMod.Ranges.Length;
        }
        draw.AddRectFilled(btnPos, btnPos + btnSize, hovered ? 0xEE4A433D : 0xDD24201C, 2f * scale);
        draw.AddRect(btnPos, btnPos + btnSize, hovered ? 0xFF9BE870 : 0x9970675E, 2f * scale);
        string rangeLabel = $"{maxRange} m";
        var rSize = ImGui.CalcTextSize(rangeLabel);
        draw.AddText(new float2(centre.X - rSize.X * 0.5f, btnPos.Y + (btnSize.Y - rSize.Y) * 0.5f), 0xFFE6F4DC, rangeLabel);

        float2 digiSize = new float2(34f * scale, 14f * scale);
        float2 digiPos = new float2(centre.X - digiSize.X * 0.5f, centre.Y + diameter * 0.055f);
        draw.AddRectFilled(digiPos, digiPos + digiSize, 0xFF151311, 2f * scale);
        draw.AddRect(digiPos, digiPos + digiSize, 0xAA655E57, 2f * scale);

        int shownDigits = Math.Clamp((int)MathF.Round(clearance), 0, 999);
        string readout = !DeeperDepthSounderMod.HasTransducer
            ? "ERR"
            : (!DeeperDepthSounderMod.HasPoweredConsole ? "OFF" : $"{shownDigits:D3}");
        var dSize = ImGui.CalcTextSize(readout);
        draw.AddText(new float2(centre.X - dSize.X * 0.5f, digiPos.Y + (digiSize.Y - dSize.Y) * 0.5f), active ? 0xFFFFFFFF : 0xFFFF9040, readout);

        uint redNeedle = 0xFF2626E8;
        uint redGlow = 0x551414AA;
        dial.Hand(in basePaint, angleRad, DialHand.Pointer, redNeedle, redGlow);

        float dotRadiusFromCentre = diameter * 0.435f;
        float2 dotPos = new float2(
            centre.X + MathF.Cos(angleRad) * dotRadiusFromCentre,
            centre.Y + MathF.Sin(angleRad) * dotRadiusFromCentre
        );
        draw.AddCircleFilled(dotPos, 3.0f * scale, redNeedle, 16);
        draw.AddCircle(dotPos, 3.0f * scale, 0xCC121238, 16, 1.0f);

        dial.Hub(in basePaint);
        dial.Glass(in basePaint);

        string footer = "DEPTH";
        var fSize = ImGui.CalcTextSize(footer);
        draw.AddText(new float2(centre.X - fSize.X * 0.5f, centre.Y + diameter * 0.52f), 0xFFD0D8E0, footer);
    }
}

[HarmonyPatch(typeof(HudWindow), nameof(HudWindow.DrawContent))]
internal static class DrawSubToSeabedWindowPatch
{
    static void Postfix()
    {
        DeeperDepthSounderMod.DrawGaugeWindowThisFrame();
    }
}