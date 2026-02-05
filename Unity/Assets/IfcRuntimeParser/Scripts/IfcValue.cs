using System;
using System.Collections.Generic;

namespace IfcRuntimeParser
{
    public abstract class IfcValue
    {
    }

    public sealed class IfcNull : IfcValue
    {
        public static readonly IfcNull Instance = new IfcNull();
        private IfcNull() { }
    }

    public sealed class IfcString : IfcValue
    {
        public IfcString(string value)
        {
            Value = value;
        }

        public string Value { get; }
    }

    public sealed class IfcNumber : IfcValue
    {
        public IfcNumber(double value)
        {
            Value = value;
        }

        public double Value { get; }
    }

    public sealed class IfcBoolean : IfcValue
    {
        public IfcBoolean(bool value)
        {
            Value = value;
        }

        public bool Value { get; }
    }

    public sealed class IfcEnum : IfcValue
    {
        public IfcEnum(string value)
        {
            Value = value;
        }

        public string Value { get; }
    }

    public sealed class IfcEntityRef : IfcValue
    {
        public IfcEntityRef(int id)
        {
            Id = id;
        }

        public int Id { get; }
    }

    public sealed class IfcList : IfcValue
    {
        public IfcList(List<IfcValue> items)
        {
            Items = items;
        }

        public List<IfcValue> Items { get; }
    }
}
