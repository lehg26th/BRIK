using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Abstractions;
using BRIK.Application.Common;
using BRIK.Application.Problems.Signatures;
using BRIK.Application.Problems.Templates;
using BRIK.Domain.Enums;

namespace BRIK.Application.Problems
{
    /// <summary>
    /// Composes the public problem detail (<see cref="IProblemQueries"/>) with starter code generated from the
    /// BR-24 signature (<see cref="ICodeTemplateGenerator"/>). Kept apart from <see cref="ProblemQueries"/> so the
    /// list/detail read model does not depend on template generation (SRP).
    /// </summary>
    /// <remarks>
    /// The signature stored in the database is parsed again on every request (not trusted): a broken signature
    /// yields an empty <see cref="ProblemWorkspaceDto.StarterCodes"/> instead of an error, so the statement still shows.
    /// </remarks>
    public sealed class ProblemWorkspaceQueries : IProblemWorkspaceQueries
    {
        /// <summary>Languages offered by the editor (BR-05).</summary>
        private static readonly Language[] SupportedLanguages =
            new[] { Language.CSharp, Language.Python, Language.Cpp };

        private readonly IProblemQueries _problems;
        private readonly FunctionSignatureParser _signatureParser;
        private readonly ICodeTemplateGenerator _templates;
        private readonly ICurrentUser _currentUser;

        public ProblemWorkspaceQueries(
            IProblemQueries problems,
            FunctionSignatureParser signatureParser,
            ICodeTemplateGenerator templates,
            ICurrentUser currentUser)
        {
            if (problems == null) throw new ArgumentNullException("problems");
            if (signatureParser == null) throw new ArgumentNullException("signatureParser");
            if (templates == null) throw new ArgumentNullException("templates");
            if (currentUser == null) throw new ArgumentNullException("currentUser");

            _problems = problems;
            _signatureParser = signatureParser;
            _templates = templates;
            _currentUser = currentUser;
        }

        public async Task<Result<ProblemWorkspaceDto>> GetBySlugAsync(string slug, CancellationToken cancellationToken)
        {
            var detailResult = await _problems.GetBySlugAsync(slug, cancellationToken);
            if (detailResult.IsFailure)
                return Result<ProblemWorkspaceDto>.Failure(detailResult.Error);

            var detail = detailResult.Value;
            var starterCodes = GenerateStarterCodes(detail.FunctionSignature);
            var isAuthenticated = _currentUser.IsAuthenticated;
            var canSubmit = isAuthenticated && detail.Status == ProblemStatus.Published;

            return Result<ProblemWorkspaceDto>.Success(
                new ProblemWorkspaceDto(detail, starterCodes, isAuthenticated, canSubmit));
        }

        private IDictionary<Language, string> GenerateStarterCodes(string signatureJson)
        {
            var codes = new Dictionary<Language, string>();

            var parsed = _signatureParser.Parse(signatureJson);
            if (parsed.IsFailure)
                return codes;

            foreach (var language in SupportedLanguages)
            {
                var generated = _templates.Generate(parsed.Value, language);
                if (generated.IsSuccess)
                    codes[language] = generated.Value;
            }

            return codes;
        }
    }
}
