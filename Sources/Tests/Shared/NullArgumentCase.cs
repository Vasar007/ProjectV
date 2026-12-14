using System;

namespace ProjectV.Tests
{
    internal readonly record struct NullArgumentCase(Action Act, string ParameterName);
}
