using System.Collections.Generic;

namespace IfcRuntimeParser
{
    public sealed class IfcEntity
    {
        public IfcEntity(int id, string type, List<IfcValue> arguments)
        {
            Id = id;
            Type = type;
            Arguments = arguments;
        }

        public int Id { get; }
        public string Type { get; }
        public List<IfcValue> Arguments { get; }
    }

    public sealed class IfcFile
    {
        private readonly Dictionary<int, IfcEntity> _entities = new Dictionary<int, IfcEntity>();

        public IReadOnlyDictionary<int, IfcEntity> Entities => _entities;

        public void AddEntity(IfcEntity entity)
        {
            if (entity == null)
            {
                return;
            }

            _entities[entity.Id] = entity;
        }

        public bool TryGetEntity(int id, out IfcEntity entity)
        {
            return _entities.TryGetValue(id, out entity);
        }
    }
}
