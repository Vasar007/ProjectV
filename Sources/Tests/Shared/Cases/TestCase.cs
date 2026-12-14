using System;
using System.Text.Json;
using Xunit.Abstractions;

namespace ProjectV.Tests.Cases
{
    // xUnit v2 needs a serializable argument to discover and rerun each row separately.
    public sealed class TestCase<T> : IXunitSerializable
        where T : notnull
    {
        public T Value { get; private set; }

        public TestCase(T value)
        {
            Value = value;
        }

        // xUnit creates an empty case before calling Deserialize.
        public TestCase()
        {
            Value = default!;
        }

        public void Serialize(IXunitSerializationInfo info)
        {
            info.AddValue(nameof(Value), JsonSerializer.Serialize(Value));
        }

        public void Deserialize(IXunitSerializationInfo info)
        {
            string json = info.GetValue<string>(nameof(Value));
            Value = JsonSerializer.Deserialize<T>(json) ?? throw new InvalidOperationException("Missing test case.");
        }

        public override string ToString()
        {
            return Value.ToString() ?? typeof(T).Name;
        }
    }
}
