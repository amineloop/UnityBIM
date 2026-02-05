using System;
using System.Collections.Generic;
using UnityEngine;

namespace IfcRuntimeParser
{
    public sealed class IfcGeometryBuilder
    {
        private readonly IfcFile _file;

        public IfcGeometryBuilder(IfcFile file)
        {
            _file = file;
        }

        public bool TryBuildMesh(int representationId, out Mesh mesh)
        {
            mesh = null;
            if (!_file.TryGetEntity(representationId, out var entity))
            {
                return false;
            }

            if (string.Equals(entity.Type, "IFCFACETEDBREP", StringComparison.OrdinalIgnoreCase))
            {
                return TryBuildFacetedBrep(entity, out mesh);
            }

            if (string.Equals(entity.Type, "IFCTRIANGULATEDFACESET", StringComparison.OrdinalIgnoreCase))
            {
                return TryBuildTriangulatedFaceSet(entity, out mesh);
            }

            return false;
        }

        private bool TryBuildFacetedBrep(IfcEntity brepEntity, out Mesh mesh)
        {
            mesh = null;
            if (brepEntity.Arguments.Count < 1)
            {
                return false;
            }

            if (!(brepEntity.Arguments[0] is IfcEntityRef shellRef))
            {
                return false;
            }

            if (!_file.TryGetEntity(shellRef.Id, out var shellEntity))
            {
                return false;
            }

            var triangles = new List<int>();
            var vertices = new List<Vector3>();

            if (!string.Equals(shellEntity.Type, "IFCCLOSEDSHELL", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            if (shellEntity.Arguments.Count < 1 || !(shellEntity.Arguments[0] is IfcList facesList))
            {
                return false;
            }

            foreach (var faceValue in facesList.Items)
            {
                if (!(faceValue is IfcEntityRef faceRef) || !_file.TryGetEntity(faceRef.Id, out var faceEntity))
                {
                    continue;
                }

                if (!string.Equals(faceEntity.Type, "IFCFACE", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (faceEntity.Arguments.Count < 1 || !(faceEntity.Arguments[0] is IfcList boundsList))
                {
                    continue;
                }

                foreach (var boundValue in boundsList.Items)
                {
                    if (!(boundValue is IfcEntityRef boundRef) || !_file.TryGetEntity(boundRef.Id, out var boundEntity))
                    {
                        continue;
                    }

                    if (!string.Equals(boundEntity.Type, "IFCFACEOUTERBOUND", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    if (boundEntity.Arguments.Count < 1 || !(boundEntity.Arguments[0] is IfcEntityRef loopRef))
                    {
                        continue;
                    }

                    if (!_file.TryGetEntity(loopRef.Id, out var loopEntity) || !string.Equals(loopEntity.Type, "IFCPOLYLOOP", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    if (loopEntity.Arguments.Count < 1 || !(loopEntity.Arguments[0] is IfcList pointList))
                    {
                        continue;
                    }

                    var faceIndices = new List<int>();
                    foreach (var pointValue in pointList.Items)
                    {
                        if (!(pointValue is IfcEntityRef pointRef))
                        {
                            continue;
                        }

                        if (!TryGetCartesianPoint(pointRef.Id, out var point))
                        {
                            continue;
                        }

                        faceIndices.Add(vertices.Count);
                        vertices.Add(point);
                    }

                    TriangulateFace(faceIndices, triangles);
                }
            }

            if (vertices.Count == 0 || triangles.Count == 0)
            {
                return false;
            }

            mesh = new Mesh
            {
                vertices = vertices.ToArray(),
                triangles = triangles.ToArray()
            };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return true;
        }

        private bool TryBuildTriangulatedFaceSet(IfcEntity faceSetEntity, out Mesh mesh)
        {
            mesh = null;
            if (faceSetEntity.Arguments.Count < 2)
            {
                return false;
            }

            if (!(faceSetEntity.Arguments[0] is IfcList coordList))
            {
                return false;
            }

            var vertices = new List<Vector3>();
            foreach (var coordValue in coordList.Items)
            {
                if (!(coordValue is IfcList coordTuple) || coordTuple.Items.Count < 3)
                {
                    continue;
                }

                if (!(coordTuple.Items[0] is IfcNumber x) || !(coordTuple.Items[1] is IfcNumber y) || !(coordTuple.Items[2] is IfcNumber z))
                {
                    continue;
                }

                vertices.Add(new Vector3((float)x.Value, (float)y.Value, (float)z.Value));
            }

            var triangles = new List<int>();
            if (faceSetEntity.Arguments[1] is IfcList faces)
            {
                foreach (var faceValue in faces.Items)
                {
                    if (!(faceValue is IfcList faceIndices))
                    {
                        continue;
                    }

                    if (faceIndices.Items.Count < 3)
                    {
                        continue;
                    }

                    int[] indices = new int[faceIndices.Items.Count];
                    for (int i = 0; i < faceIndices.Items.Count; i++)
                    {
                        if (faceIndices.Items[i] is IfcNumber indexValue)
                        {
                            indices[i] = (int)indexValue.Value - 1;
                        }
                    }

                    for (int i = 1; i < indices.Length - 1; i++)
                    {
                        triangles.Add(indices[0]);
                        triangles.Add(indices[i]);
                        triangles.Add(indices[i + 1]);
                    }
                }
            }

            if (vertices.Count == 0 || triangles.Count == 0)
            {
                return false;
            }

            mesh = new Mesh
            {
                vertices = vertices.ToArray(),
                triangles = triangles.ToArray()
            };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return true;
        }

        private bool TryGetCartesianPoint(int id, out Vector3 point)
        {
            point = Vector3.zero;
            if (!_file.TryGetEntity(id, out var entity))
            {
                return false;
            }

            if (!string.Equals(entity.Type, "IFCCARTESIANPOINT", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            if (entity.Arguments.Count < 1 || !(entity.Arguments[0] is IfcList coords))
            {
                return false;
            }

            if (coords.Items.Count < 3)
            {
                return false;
            }

            if (coords.Items[0] is IfcNumber x && coords.Items[1] is IfcNumber y && coords.Items[2] is IfcNumber z)
            {
                point = new Vector3((float)x.Value, (float)y.Value, (float)z.Value);
                return true;
            }

            return false;
        }

        private void TriangulateFace(List<int> faceIndices, List<int> triangles)
        {
            if (faceIndices.Count < 3)
            {
                return;
            }

            for (int i = 1; i < faceIndices.Count - 1; i++)
            {
                triangles.Add(faceIndices[0]);
                triangles.Add(faceIndices[i]);
                triangles.Add(faceIndices[i + 1]);
            }
        }
    }
}
