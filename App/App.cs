using Autodesk.Revit.UI;
using System;
using System.Linq;
using System.Reflection;
using FloorToDirectShapeToposolid;   // Command namespace
using RevitTopSurfacePoint;          // ImageUtils namespace

namespace RevitTopSurfacePoint.App
{
    public class App : IExternalApplication
    {
        private const string TAB_NAME = "BIM Digital Design";
        private const string PANEL_NAME = "ENVMT";
        private const string BUTTON_NAME = "Floor2Topo";
        private const string BUTTON_INTERNAL_NAME = "Floor2Topo_BTN";

        public Result OnStartup(UIControlledApplication application)
        {
            try
            {
                // Create Ribbon Tab (safe)
                try
                {
                    application.CreateRibbonTab(TAB_NAME);
                }
                catch { }

                // Get or Create Panel
                RibbonPanel panel = application
                    .GetRibbonPanels(TAB_NAME)
                    .FirstOrDefault(p => p.Name == PANEL_NAME);

                if (panel == null)
                {
                    panel = application.CreateRibbonPanel(TAB_NAME, PANEL_NAME);
                }

                // Prevent duplicate button
                if (panel.GetItems().Any(i => i.Name == BUTTON_INTERNAL_NAME))
                    return Result.Succeeded;

                // Create Button
                PushButtonData buttonData = new PushButtonData(
                    BUTTON_INTERNAL_NAME,
                    BUTTON_NAME,
                    Assembly.GetExecutingAssembly().Location,
                    typeof(F2T).FullName   // Safe reference
                );

                PushButton button = panel.AddItem(buttonData) as PushButton;

                // Add Images (Embedded Resource)
                button.LargeImage = ImageUtils.GetEmbeddedImage(
                    "RevitTopSurfacePoint.Resources.F2T1.png");

                button.Image = ImageUtils.GetEmbeddedImage(
                    "RevitTopSurfacePoint.Resources.F2T.png");

                // Tooltip
                button.ToolTip =
                    "Convert Floor to Toposolid.\n" +
                    "Isolate the Floor before running the command.";

                button.LongDescription =
                    "Creates a Toposolid from the geometry of a selected Floor element.\n\n" +
                    "The command reads the boundary and shape of the Floor and generates " +
                    "a corresponding Toposolid that matches its outline and surface form.\n\n" +
                    "Important:\n" +
                    "Before running the command, isolate the Floor element or ensure that only " +
                    "the Floor you intend to convert is visible in the active view.";

                return Result.Succeeded;
            }
            catch (Exception ex)
            {
                TaskDialog.Show("Floor2Topo Error", ex.ToString());
                return Result.Failed;
            }
        }

        public Result OnShutdown(UIControlledApplication application)
        {
            return Result.Succeeded;
        }
    }
}
