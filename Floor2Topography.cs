using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using System;
using System.Collections.Generic;
using System.Linq;

namespace FloorToDirectShapeToposolid
{
    [Transaction(TransactionMode.Manual)]
    public class F2T : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData,
                              ref string message,
                              ElementSet elements)
        {
            UIDocument uidoc = commandData.Application.ActiveUIDocument;
            Document doc = uidoc.Document;
            View view = doc.ActiveView;

            try
            {
                var floors = new FilteredElementCollector(doc, view.Id)
                    .OfClass(typeof(Floor))
                    .Cast<Floor>()
                    .ToList();

                var slabEdges = new FilteredElementCollector(doc, view.Id)
                    .OfCategory(BuiltInCategory.OST_EdgeSlab)
                    .WhereElementIsNotElementType()
                    .ToElements();

                if (!floors.Any() && !slabEdges.Any())
                {
                    TaskDialog.Show("Info", "No floors or slab edges found.");
                    return Result.Succeeded;
                }

                int created = 0;

                using (Transaction t = new Transaction(doc, "Create Top Surfaces"))
                {
                    t.Start();

                    // ---------------- FLOOR TOP FACES ----------------
                    foreach (Floor floor in floors)
                    {
                        IList<Reference> topRefs =
                            HostObjectUtils.GetTopFaces(floor);

                        if (topRefs == null || topRefs.Count == 0)
                            continue;

                        CreateSurfaceFromReferences(doc, floor, topRefs);
                        created++;
                    }

                    // ---------------- SLAB EDGE TOP FACES ----------------
                    foreach (Element edge in slabEdges)
                    {
                        Options opt = new Options
                        {
                            DetailLevel = ViewDetailLevel.Fine
                        };

                        GeometryElement geom = edge.get_Geometry(opt);

                        List<Face> topFaces = new List<Face>();

                        foreach (GeometryObject obj in geom)
                        {
                            Solid solid = obj as Solid;
                            if (solid == null || solid.Volume == 0)
                                continue;

                            foreach (Face face in solid.Faces)
                            {
                                XYZ normal =
                                    face.ComputeNormal(new UV(0.5, 0.5));

                                if (normal.Z > 0.01)
                                {
                                    topFaces.Add(face);
                                }
                            }
                        }

                        if (!topFaces.Any())
                            continue;

                        CreateSurfaceFromFaces(doc, edge, topFaces);
                        created++;
                    }

                    t.Commit();
                }

                TaskDialog.Show("Success",
                    $"{created} surfaces created.");

                return Result.Succeeded;
            }
            catch (Exception ex)
            {
                message = ex.ToString();
                return Result.Failed;
            }
        }

        // Helper for Floors
        private void CreateSurfaceFromReferences(
            Document doc,
            Element element,
            IList<Reference> refs)
        {
            TessellatedShapeBuilder builder =
                new TessellatedShapeBuilder();

            builder.OpenConnectedFaceSet(false);

            foreach (Reference r in refs)
            {
                Face face =
                    element.GetGeometryObjectFromReference(r) as Face;

                if (face == null)
                    continue;

                AddFaceMesh(builder, face);
            }

            FinalizeDirectShape(doc, element, builder);
        }

        // Helper for SlabEdges
        private void CreateSurfaceFromFaces(
            Document doc,
            Element element,
            IList<Face> faces)
        {
            TessellatedShapeBuilder builder =
                new TessellatedShapeBuilder();

            builder.OpenConnectedFaceSet(false);

            foreach (Face face in faces)
            {
                AddFaceMesh(builder, face);
            }

            FinalizeDirectShape(doc, element, builder);
        }

        private void AddFaceMesh(
            TessellatedShapeBuilder builder,
            Face face)
        {
            Mesh mesh = face.Triangulate();
            if (mesh == null) return;

            for (int i = 0; i < mesh.NumTriangles; i++)
            {
                MeshTriangle tri = mesh.get_Triangle(i);

                builder.AddFace(
                    new TessellatedFace(
                        new List<XYZ>
                        {
                            tri.get_Vertex(0),
                            tri.get_Vertex(1),
                            tri.get_Vertex(2)
                        },
                        ElementId.InvalidElementId));
            }
        }

        private void FinalizeDirectShape(
            Document doc,
            Element source,
            TessellatedShapeBuilder builder)
        {
            builder.CloseConnectedFaceSet();
            builder.Target =
                TessellatedShapeBuilderTarget.AnyGeometry;
            builder.Fallback =
                TessellatedShapeBuilderFallback.Mesh;

            builder.Build();

            var result =
                builder.GetBuildResult()
                       .GetGeometricalObjects();

            if (result == null || result.Count == 0)
                return;

            DirectShape ds =
                DirectShape.CreateElement(
                    doc,
                    new ElementId(
                        BuiltInCategory.OST_Toposolid));

            ds.ApplicationId = "FloorTopSurface";
            ds.ApplicationDataId = source.Id.ToString();
            ds.SetShape(result);
        }
    }
}
