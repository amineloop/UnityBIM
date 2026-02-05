using System.Collections.Generic;
using UnityEngine;

namespace IfcRuntimeParser
{
    public sealed class IfcRuntimeImporter : MonoBehaviour
    {
        [Header("Input")]
        [SerializeField] private TextAsset ifcFile;
        [SerializeField] private Material defaultMaterial;

        [Header("Options")]
        [SerializeField] private bool generateMeshes = true;
        [SerializeField] private bool extractMetadata = true;
        [SerializeField] private float scale = 0.001f;

        private readonly List<GameObject> _generatedObjects = new List<GameObject>();

        public IReadOnlyList<GameObject> GeneratedObjects => _generatedObjects;

        public void Load()
        {
            if (ifcFile == null)
            {
                Debug.LogWarning("IfcRuntimeImporter: No IFC file assigned.");
                return;
            }

            var parser = new IfcParser(ifcFile.text);
            var file = parser.Parse();

            if (extractMetadata)
            {
                var metadataExtractor = new IfcMetadataExtractor(file);
                var metadataList = metadataExtractor.ExtractMetadata();
                Debug.Log($"IfcRuntimeImporter: Extracted metadata for {metadataList.Count} entities.");
            }

            if (generateMeshes)
            {
                BuildGeometry(file);
            }
        }

        [ContextMenu("Load IFC")]
        private void LoadFromContext()
        {
            Load();
        }

        private void BuildGeometry(IfcFile file)
        {
            var geometryBuilder = new IfcGeometryBuilder(file);
            foreach (var pair in file.Entities)
            {
                var entity = pair.Value;
                if (!string.Equals(entity.Type, "IFCSHAPEREPRESENTATION", System.StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (entity.Arguments.Count < 4)
                {
                    continue;
                }

                if (!(entity.Arguments[3] is IfcList itemsList))
                {
                    continue;
                }

                foreach (var itemValue in itemsList.Items)
                {
                    if (!(itemValue is IfcEntityRef itemRef))
                    {
                        continue;
                    }

                    if (geometryBuilder.TryBuildMesh(itemRef.Id, out var mesh))
                    {
                        var go = new GameObject($"IFC_{itemRef.Id}");
                        go.transform.SetParent(transform, false);
                        go.transform.localScale = Vector3.one * scale;
                        var meshFilter = go.AddComponent<MeshFilter>();
                        meshFilter.sharedMesh = mesh;
                        var meshRenderer = go.AddComponent<MeshRenderer>();
                        meshRenderer.sharedMaterial = defaultMaterial;
                        _generatedObjects.Add(go);
                    }
                }
            }
        }
    }
}
