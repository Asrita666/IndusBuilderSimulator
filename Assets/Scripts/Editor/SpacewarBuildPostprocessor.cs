using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace IndusBuilder.Editor
{
    public class SpacewarBuildPostprocessor : IPostprocessBuildWithReport
    {
        public int callbackOrder => 100;
        public void OnPostprocessBuild(BuildReport report)
        {
            if (report == null) return;
            string outDir = Path.GetDirectoryName(report.summary.outputPath);
            if (string.IsNullOrEmpty(outDir) || !Directory.Exists(outDir)) return;
            File.WriteAllText(Path.Combine(outDir, "steam_appid.txt"), "480");
        }
    }
}
