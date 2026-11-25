using System.Reflection;
using Xunit;

namespace BRIK.Tests
{
    public class SmokeTests
    {
        [Fact]
        public void LayerAssemblies_CanBeLoaded()
        {
            Assembly domain = typeof(BRIK.Domain.AssemblyMarker).Assembly;
            Assembly application = typeof(BRIK.Application.AssemblyMarker).Assembly;
            Assembly infrastructure = typeof(BRIK.Infrastructure.AssemblyMarker).Assembly;

            Assert.Equal("BRIK.Domain", domain.GetName().Name);
            Assert.Equal("BRIK.Application", application.GetName().Name);
            Assert.Equal("BRIK.Infrastructure", infrastructure.GetName().Name);
        }
    }
}
