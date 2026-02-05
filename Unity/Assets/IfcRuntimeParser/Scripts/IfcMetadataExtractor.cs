using System;
using System.Collections.Generic;

namespace IfcRuntimeParser
{
    public sealed class IfcMetadata
    {
        public IfcMetadata(int id, string type)
        {
            Id = id;
            Type = type;
        }

        public int Id { get; }
        public string Type { get; }
        public Dictionary<string, string> Properties { get; } = new Dictionary<string, string>();
    }

    public sealed class IfcMetadataExtractor
    {
        private readonly IfcFile _file;

        public IfcMetadataExtractor(IfcFile file)
        {
            _file = file;
        }

        public List<IfcMetadata> ExtractMetadata()
        {
            var results = new List<IfcMetadata>();
            foreach (var pair in _file.Entities)
            {
                var entity = pair.Value;
                if (entity.Type.StartsWith("IFC", StringComparison.OrdinalIgnoreCase))
                {
                    var metadata = new IfcMetadata(entity.Id, entity.Type);
                    ExtractPropertySets(entity, metadata);
                    results.Add(metadata);
                }
            }

            return results;
        }

        private void ExtractPropertySets(IfcEntity entity, IfcMetadata metadata)
        {
            foreach (var arg in entity.Arguments)
            {
                if (arg is IfcEntityRef entityRef && _file.TryGetEntity(entityRef.Id, out var refEntity))
                {
                    if (string.Equals(refEntity.Type, "IFCRELDEFINESBYPROPERTIES", StringComparison.OrdinalIgnoreCase))
                    {
                        ExtractRelDefinesProperties(refEntity, metadata);
                    }
                }
            }
        }

        private void ExtractRelDefinesProperties(IfcEntity relDefines, IfcMetadata metadata)
        {
            if (relDefines.Arguments.Count < 5)
            {
                return;
            }

            if (!(relDefines.Arguments[4] is IfcEntityRef propertySetRef))
            {
                return;
            }

            if (!_file.TryGetEntity(propertySetRef.Id, out var propSetEntity))
            {
                return;
            }

            if (!string.Equals(propSetEntity.Type, "IFCPROPERTYSET", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            if (propSetEntity.Arguments.Count < 4)
            {
                return;
            }

            if (!(propSetEntity.Arguments[3] is IfcList propList))
            {
                return;
            }

            foreach (var propValue in propList.Items)
            {
                if (!(propValue is IfcEntityRef propRef))
                {
                    continue;
                }

                if (!_file.TryGetEntity(propRef.Id, out var propEntity))
                {
                    continue;
                }

                if (!string.Equals(propEntity.Type, "IFCPROPERTYSINGLEVALUE", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (propEntity.Arguments.Count < 3)
                {
                    continue;
                }

                string name = ReadStringValue(propEntity.Arguments[0]);
                string value = ReadNominalValue(propEntity.Arguments[2]);
                if (!string.IsNullOrEmpty(name))
                {
                    metadata.Properties[name] = value;
                }
            }
        }

        private string ReadStringValue(IfcValue value)
        {
            if (value is IfcString text)
            {
                return text.Value;
            }

            return string.Empty;
        }

        private string ReadNominalValue(IfcValue value)
        {
            if (value is IfcEntityRef refValue && _file.TryGetEntity(refValue.Id, out var entity))
            {
                if (entity.Arguments.Count > 0)
                {
                    return ReadNominalValue(entity.Arguments[0]);
                }
            }

            if (value is IfcString text)
            {
                return text.Value;
            }

            if (value is IfcNumber number)
            {
                return number.Value.ToString(System.Globalization.CultureInfo.InvariantCulture);
            }

            if (value is IfcBoolean boolean)
            {
                return boolean.Value ? "TRUE" : "FALSE";
            }

            if (value is IfcEnum enumValue)
            {
                return enumValue.Value;
            }

            return string.Empty;
        }
    }
}
