using System.IO;
using System.Linq;

namespace HoI2Editor.Utilities
{
    /// <summary>
    ///     パス操作のヘルパークラス
    /// </summary>
    public static class PathHelper
    {
        /// <summary>
        ///     パスの区切り文字
        /// </summary>
        private static readonly char[] PathSeparator = { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar };

        /// <summary>
        ///     相対パス名を取得する
        /// </summary>
        /// <param name="pathName">対象パス名</param>
        /// <param name="baseDirName">基準ディレクトリ名</param>
        /// <returns>相対パス名</returns>
        public static string GetRelativePathName(string pathName, string baseDirName)
        {
            if (string.IsNullOrEmpty(pathName) || string.IsNullOrEmpty(baseDirName))
            {
                return "";
            }

            string[] targets = pathName.Split(PathSeparator);
            string[] bases = baseDirName.Split(PathSeparator);
            if ((bases.Length == 0) || (targets.Length < bases.Length))
            {
                return "";
            }
            if (bases.Where((t, i) => !targets[i].Equals(t)).Any())
            {
                return "";
            }

            string relative = Path.GetRelativePath(baseDirName, pathName);
            return relative.Replace('\\', '/');
        }
    }
}