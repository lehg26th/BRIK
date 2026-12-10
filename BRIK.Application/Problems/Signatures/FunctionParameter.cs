namespace BRIK.Application.Problems.Signatures
{
    /// <summary>One parameter of a function signature. Immutable; only created by <see cref="FunctionSignatureParser"/>.</summary>
    public sealed class FunctionParameter
    {
        internal FunctionParameter(string name, SignatureType type)
        {
            Name = name;
            Type = type;
        }

        /// <summary>Safe identifier for C#, Python 3 and C++ (see <see cref="FunctionSignatureParser"/>).</summary>
        public string Name { get; }

        public SignatureType Type { get; }

        public override string ToString()
        {
            return SignatureTypeNames.ToName(Type) + " " + Name;
        }
    }
}
