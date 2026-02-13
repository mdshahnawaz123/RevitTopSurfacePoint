using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

[Transaction(TransactionMode.Manual)]
public class ExportFloorVerticesToCSV : IExternalCommand
{
    public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
    {
        UIDocument uidoc = commandData.Application.ActiveUIDocument;
        Document doc = uidoc.Document;

        try
        {
            var floors = new FilteredElementCollector(doc, doc.ActiveView.Id)
                .OfClass(typeof(Floor))
                .WhereElementIsNotElementType()
                .Cast<Floor>()
                .ToList();

            if (!floors.Any())
            {
                TaskDialog.Show("Info", "No floors found in active view.");
                return Result.Succeeded;
            }

            Options opt = new Options
            {
                DetailLevel = ViewDetailLevel.Fine
            };

            HashSet<string> uniqueKeys = new HashSet<string>();
            List<(double X, double Y, double Z)> allVertices = new List<(double, double, double)>();

            foreach (Floor floor in floors)
            {
                GeometryElement geo = floor.get_Geometry(opt);

                foreach (GeometryObject obj in geo)
                {
                    Solid solid = obj as Solid;
                    if (solid == null || solid.Faces.Size == 0)
                        continue;

                    foreach (Face face in solid.Faces)
                    {
                        // Accept any upward-facing face
                        if (face.ComputeNormal(new UV(0.5, 0.5)).Z > 0)
                        {
                            Mesh mesh = face.Triangulate();

                            IList<XYZ> verts = mesh.Vertices;

                            for (int i = 0; i < verts.Count; i++)
                            {
                                XYZ v = verts[i];

                                // Convert from internal units (feet) to meters
                                double x = UnitUtils.ConvertFromInternalUnits(v.X, UnitTypeId.Meters);
                                double y = UnitUtils.ConvertFromInternalUnits(v.Y, UnitTypeId.Meters);
                                double z = UnitUtils.ConvertFromInternalUnits(v.Z, UnitTypeId.Meters);

                                string key = $"{Math.Round(x, 4)}_{Math.Round(y, 4)}_{Math.Round(z, 4)}";

                                if (!uniqueKeys.Contains(key))
                                {
                                    uniqueKeys.Add(key);
                                    allVertices.Add((x, y, z));
                                }
                            }
                        }
                    }
                }
            }

            if (!allVertices.Any())
            {
                TaskDialog.Show("Info", "No vertices found.");
                return Result.Succeeded;
            }

            // Create CSV (Civil 3D friendly PNEZD format)
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("PointNumber,Easting,Northing,Elevation");

            int pointNumber = 1;

            foreach (var pt in allVertices)
            {
                sb.AppendLine($"{pointNumber},{pt.X},{pt.Y},{pt.Z}");
                pointNumber++;
            }

            string filePath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
                "Revit_Surface_Points_For_Civil3D.csv");

            File.WriteAllText(filePath, sb.ToString());

            TaskDialog.Show("Success",
                $"Exported {allVertices.Count} unique points.\nSaved to Desktop as CSV.");

            return Result.Succeeded;
        }
        catch (Exception ex)
        {
            message = ex.ToString();
            return Result.Failed;
        }
    }
}
