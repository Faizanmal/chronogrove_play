using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Chronogrove.Editor
{
    /// <summary>
    /// Official Devvit two-build Unity WebGL pipeline:
    ///   - Includes ONLY Assets/Chronogrove/Scenes/ChronogroveWorld.unity (excludes ArtGallery & SampleScene)
    ///   - Build 1 (Gzip): Chronogrove.data.unityweb, Chronogrove.wasm.unityweb, Chronogrove.loader.js
    ///   - Build 2 (Uncompressed): Chronogrove.framework.js (required by Devvit Web loader)
    ///   - Preserves existing public/Build/SampleGame.* rollback artifacts untouched!
    /// </summary>
    public static class ChronogroveBuildPipeline
    {
        private const string WORLD_SCENE = "Assets/Chronogrove/Scenes/ChronogroveWorld.unity";

        [MenuItem("Chronogrove/Build/Export Devvit WebGL Release (Preserve SampleGame)", priority = 100)]
        public static void ExportDevvitWebGL()
        {
            string repoRoot = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "..", ".."));
            string gzipOut = Path.Combine(repoRoot, "unity", "Gzip", "Chronogrove");
            string uncompOut = Path.Combine(repoRoot, "unity", "Temp", "ChronogroveUncompressed");
            string publicBuild = Path.Combine(repoRoot, "public", "Build");

            Directory.CreateDirectory(gzipOut);
            Directory.CreateDirectory(uncompOut);
            Directory.CreateDirectory(publicBuild);

            PlayerSettings.WebGL.threadsSupport = false; // SharedArrayBuffer forbidden in Devvit!
            PlayerSettings.WebGL.decompressionFallback = true; // Required: Devvit CDN serves .unityweb without Content-Encoding: gzip!

            string[] scenes = { WORLD_SCENE };

            // Build 1: Gzipped .data.unityweb + .wasm.unityweb + .loader.js
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            BuildReport r1 = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = gzipOut,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            });
            if (r1.summary.result != BuildResult.Succeeded)
            {
                throw new InvalidOperationException($"Gzip WebGL build failed: {r1.summary.result}");
            }

            // Build 2: Uncompressed .framework.js
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
            BuildReport r2 = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = uncompOut,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            });
            if (r2.summary.result != BuildResult.Succeeded)
            {
                throw new InvalidOperationException($"Uncompressed WebGL build failed: {r2.summary.result}");
            }

            // With decompressionFallback = true, Unity 6 outputs .data.unityweb, .wasm.unityweb, and decompression-enabled .loader.js!
            CopyIfExists(Path.Combine(gzipOut, "Build", "Chronogrove.data.unityweb"), Path.Combine(publicBuild, "Chronogrove.data.unityweb"));
            CopyIfExists(Path.Combine(gzipOut, "Build", "Chronogrove.wasm.unityweb"), Path.Combine(publicBuild, "Chronogrove.wasm.unityweb"));
            CopyIfExists(Path.Combine(gzipOut, "Build", "Chronogrove.loader.js"), Path.Combine(publicBuild, "Chronogrove.loader.js"));
            CopyIfExists(Path.Combine(uncompOut, "Build", "ChronogroveUncompressed.framework.js"), Path.Combine(publicBuild, "Chronogrove.framework.js"));

            PatchLoaderForDevvitCsp(Path.Combine(publicBuild, "Chronogrove.loader.js"));

            Debug.Log($"[Chronogrove Build] Devvit WebGL export succeeded into {publicBuild} (SampleGame.* preserved).");
        }

        private static void PatchLoaderForDevvitCsp(string loaderPath)
        {
            if (!File.Exists(loaderPath)) return;
            string s = File.ReadAllText(loaderPath);

            const string workerTarget = "(r=P[n]).worker||(o=URL.createObjectURL(new Blob([\"this.require = \",r.require.toString(),\"; this.decompress = \",r.decompress.toString(),\"; this.onmessage = \",function(e){e={id:e.data.id,decompressed:this.decompress(e.data.compressed)};postMessage(e,e.decompressed?[e.decompressed.buffer]:[])}.toString(),\"; postMessage({ ready: true });\"],{type:\"application/javascript\"})),r.worker=new Worker(o),r.worker.onmessage=function(e){e.data.ready?URL.revokeObjectURL(o):(this.callbacks[e.data.id](e.data.decompressed),delete this.callbacks[e.data.id])},r.worker.callbacks={},r.worker.nextCallbackId=0),a=r.worker.nextCallbackId++,r.worker.callbacks[a]=e,void r.worker.postMessage({id:a,compressed:i},[i.buffer])";
            const string workerReplacement = "(r=P[n]),void setTimeout(function(){try{e(r.decompress(i))}catch(err){t(err)}},0)";

            const string fwTarget1 = "T(b.frameworkUrl).then(function(e){var s=URL.createObjectURL(new Blob([e],{type:\"application/javascript\"}));return new Promise(function(a,e){var i=document.createElement(\"script\");i.src=s,";
            const string fwReplacement1 = "new Promise(function(a,e){var s=null,i=document.createElement(\"script\");i.src=b.frameworkUrl,";

            const string fwTarget2 = "URL.revokeObjectURL(s),a(o)},i.onerror=function(e){l(\"Unable to load file \"+b.frameworkUrl+\"! Check that the file exists on the remote server. (also check browser Console and Devtools Network tab to debug)\",\"error\")},document.body.appendChild(i),b.deinitializers.push(function(){document.body.removeChild(i)})})}),T(b.codeUrl)";
            const string fwReplacement2 = "s&&URL.revokeObjectURL(s),a(o)},i.onerror=function(e){l(\"Unable to load file \"+b.frameworkUrl+\"! Check that the file exists on the remote server. (also check browser Console and Devtools Network tab to debug)\",\"error\")},document.body.appendChild(i),b.deinitializers.push(function(){document.body.removeChild(i)})}),T(b.codeUrl)";

            s = s.Replace(workerTarget, workerReplacement)
                 .Replace(fwTarget1, fwReplacement1)
                 .Replace(fwTarget2, fwReplacement2);
            File.WriteAllText(loaderPath, s);
        }

        private static void CopyIfExists(string src, string dst)
        {
            if (File.Exists(src)) File.Copy(src, dst, overwrite: true);
        }
    }
}
