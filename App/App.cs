using Autodesk.Revit.UI;
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Autodesk.Revit.DB.Architecture;
using FloorToDirectShapeToposolid;   // Command namespace
using RevitTopSurfacePoint;          // ImageUtils namespace

namespace RevitTopSurfacePoint.App
{
    public class App : IExternalApplication
    {
        private const string TAB_NAME = "BIM Digital Design";
        private const string PANEL_NAME = "ENVMT";

        // Button 1
        private const string BUTTON_NAME_1 = "Floor2Topo";
        private const string BUTTON_INTERNAL_NAME_1 = "Floor2Topo_BTN";

        // Button 2
        private const string BUTTON_NAME_2 = "Floor2CSV";
        private const string BUTTON_INTERNAL_NAME_2 = "Floor2CSV_BTN";

        public Result OnStartup(UIControlledApplication application)
        {
            try
            {
                // Create Ribbon Tab (safe)
                try { application.CreateRibbonTab(TAB_NAME); } catch { }

                // Get or Create Panel
                RibbonPanel panel = application
                    .GetRibbonPanels(TAB_NAME)
                    .FirstOrDefault(p => p.Name == PANEL_NAME)
                    ?? application.CreateRibbonPanel(TAB_NAME, PANEL_NAME);

                string assemblyPath = Assembly.GetExecutingAssembly().Location;
                string assemblyFolder = Path.GetDirectoryName(assemblyPath);
                string helpFile = Path.Combine(assemblyFolder, "Resources", "Floor2TopoHelp.htm");

                // ── Button 1 : Floor2Topo ────────────────────────────────
                if (!panel.GetItems().Any(i => i.Name == BUTTON_INTERNAL_NAME_1))
                {
                    PushButtonData bd1 = new PushButtonData(
                        BUTTON_INTERNAL_NAME_1,
                        BUTTON_NAME_1,
                        assemblyPath,
                        typeof(F2T).FullName);

                    PushButton btn1 = panel.AddItem(bd1) as PushButton;

                    btn1.LargeImage = ImageUtils.GetEmbeddedImage(
                        "RevitTopSurfacePoint.Resources.F2T1.png");
                    btn1.Image = ImageUtils.GetEmbeddedImage(
                        "RevitTopSurfacePoint.Resources.F2T.png");

                    btn1.ToolTip =
                        "Convert Floor to Toposolid.\n" +
                        "Isolate the Floor before running the command.";

                    btn1.LongDescription =
                        "Creates a Toposolid from the geometry of a selected Floor element.\n\n" +
                        "The command reads the boundary and shape of the Floor and generates " +
                        "a corresponding Toposolid that matches its outline and surface form.\n\n" +
                        "Important:\n" +
                        "Before running the command, isolate the Floor element or ensure that only " +
                        "the Floor you intend to convert is visible in the active view.";

                    btn1.SetContextualHelp(new ContextualHelp(
                        ContextualHelpType.Url, helpFile));
                }

                // ── Button 2 : Floor2CSV ─────────────────────────────────
                if (!panel.GetItems().Any(i => i.Name == BUTTON_INTERNAL_NAME_2))
                {
                    PushButtonData bd2 = new PushButtonData(
                        BUTTON_INTERNAL_NAME_2,
                        BUTTON_NAME_2,
                        assemblyPath,
                        typeof(ExportFloorVerticesToCSV).FullName);   // ← your CSV command class

                    PushButton btn2 = panel.AddItem(bd2) as PushButton;

                    btn2.LargeImage = ImageUtils.GetEmbeddedImage(
                        "RevitTopSurfacePoint.Resources.Topo2CSV.png");
                    btn2.Image = ImageUtils.GetEmbeddedImage(
                        "RevitTopSurfacePoint.Resources.Topo2CSV.png");

                    btn2.ToolTip =
                        "Export Floor data to CSV.\n" +
                        "Isolate the Floor before running the command.";

                    btn2.LongDescription =
                        "Exports geometry and parameter data from selected Floor elements " +
                        "into a CSV file for further analysis or documentation.";

                    btn2.SetContextualHelp(new ContextualHelp(
                        ContextualHelpType.Url, helpFile));
                }

                return Result.Succeeded;
            }
            catch (Exception ex)
            {
                TaskDialog.Show("BIM Digital Design Error", ex.ToString());
                return Result.Failed;
            }
        }

        public Result OnShutdown(UIControlledApplication application)
        {
            return Result.Succeeded;
        }
    }
}