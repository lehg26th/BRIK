using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace BRIK.Application.Problems.Signatures
{
    /// <summary>
    /// Parsed function signature, shared by the code template generator and the judge
    /// driver generator. Immutable; the only way to get one is <see cref="FunctionSignatureParser.Parse"/>,
    /// so every instance is valid (safe names, supported types, 1..10 distinct parameters).
    /// </summary>
    public sealed class FunctionSignature
    {
        internal FunctionSignature(string name, IList<FunctionParameter> parameters, SignatureType returnType)
        {
            if (parameters == null) throw new ArgumentNullException("parameters");

            Name = name;
            Parameters = new ReadOnlyCollection<FunctionParameter>(parameters.ToList());
            ReturnType = returnType;
        }

        public string Name { get; }

        /// <summary>In declaration order, which is also the line order of a test case input.</summary>
        public IReadOnlyList<FunctionParameter> Parameters { get; }

        public SignatureType ReturnType { get; }

        /// <summary>Human-readable form, e.g. <c>twoSum(int[] nums, int target) -&gt; int[]</c>.</summary>
        public override string ToString()
        {
            return Name + "(" + string.Join(", ", Parameters.Select(p => p.ToString())) + ") -> " + SignatureTypeNames.ToName(ReturnType);
        }
    }
}
