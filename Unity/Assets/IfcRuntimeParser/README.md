# IFC Runtime Parser (IFC4)

This folder contains a lightweight IFC4 runtime parser meant to run inside Unity without external, paid libraries.
It focuses on:

- Parsing STEP/IFC4 entity records into an in-memory graph.
- Extracting property sets (IFCRelDefinesByProperties -> IFCPropertySet -> IFCPropertySingleValue).
- Building basic mesh geometry from `IFCFACETEDBREP` and `IFCTRIANGULATEDFACESET`.

> **Note:** IFC geometry is very broad. The current implementation supports only a small subset and is intended as a starting
> point for runtime AR/VR visualization. Extend the geometry builder for additional IFC representations as needed.

## Usage

1. Create an empty GameObject in your scene.
2. Add `IfcRuntimeImporter`.
3. Assign a `.ifc` file (as a `TextAsset`) and a default `Material`.
4. Use the context menu (`Load IFC`) or call `Load()` at runtime.

## Performance Tips

- For VR targets, reduce polygon counts by filtering IFC entities before mesh generation.
- Cache parsed IFC files when iterating frequently.
- Use static batching or GPU instancing for repetitive elements.

## Files

- `IfcParser` + `IfcTokenizer`: IFC STEP parser.
- `IfcGeometryBuilder`: converts supported IFC geometry into Unity meshes.
- `IfcMetadataExtractor`: extracts property/metadata values.
- `IfcRuntimeImporter`: Unity component to load IFC data at runtime.
