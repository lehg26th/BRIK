using System;
using System.Collections.Generic;
using BRIK.Domain.Enums;

namespace BRIK.Infrastructure.Judging.Profiles
{
    /// <summary>Factory: picks the <see cref="ILanguageProfile"/> registered for a language.</summary>
    internal sealed class LanguageProfileFactory
    {
        private readonly Dictionary<Language, ILanguageProfile> _profiles = new Dictionary<Language, ILanguageProfile>();

        public LanguageProfileFactory(IEnumerable<ILanguageProfile> profiles)
        {
            if (profiles == null) throw new ArgumentNullException("profiles");

            foreach (var profile in profiles)
            {
                if (profile == null) throw new ArgumentException("Profile list contains null.", "profiles");
                if (_profiles.ContainsKey(profile.Language))
                    throw new ArgumentException("Duplicate profile for " + profile.Language + ".", "profiles");

                _profiles.Add(profile.Language, profile);
            }
        }

        /// <exception cref="NotSupportedException">No toolchain for the language (C++ arrives in T35).</exception>
        public ILanguageProfile Get(Language language)
        {
            ILanguageProfile profile;
            if (_profiles.TryGetValue(language, out profile)) return profile;

            if (language == Language.Cpp)
                throw new NotSupportedException("C++ judging is not supported yet (planned: MinGW-w64 toolchain, T35).");

            throw new NotSupportedException("No judge toolchain is configured for language '" + language + "'.");
        }
    }
}
