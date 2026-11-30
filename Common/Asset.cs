using System.Globalization;
using System.IO;
using System.Web;
using System.Web.Hosting;

namespace BRIK.Common
{
    /// <summary>
    /// Builds URLs for static files with a "?v=" cache-busting suffix taken from the file's
    /// last write time, so browsers pick up new CSS/JS right after a change.
    /// </summary>
    public static class Asset
    {
        public static string Url(string virtualPath)
        {
            string url = VirtualPathUtility.ToAbsolute(virtualPath);
            string physicalPath = HostingEnvironment.MapPath(virtualPath);
            if (physicalPath == null || !File.Exists(physicalPath))
            {
                return url;
            }

            long version = File.GetLastWriteTimeUtc(physicalPath).Ticks;
            return url + "?v=" + version.ToString(CultureInfo.InvariantCulture);
        }
    }
}
