using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace TheGamerUrso.Tests
{
    /// <summary>
    /// Guards the player build: runtime scripts must not reference editor-only code
    /// (UnityEditor, NUnit, any *.Editor namespace) outside #if UNITY_EDITOR, or Android/PC
    /// builds fail to compile while the Editor compiles fine, so it is easy to miss.
    /// Scripts inside any "Editor" folder are skipped.
    /// </summary>
    public class RuntimeScriptsEditorUsageTests
    {
        private static readonly string[] RuntimeRoots = { "Assets/Blaster2", "Assets/Resources" };

        // UnityEditor anywhere, NUnit anywhere, or a using of a namespace ending in .Editor
        // (e.g. Unity.ProjectAuditor.Editor).
        private static readonly Regex EditorReference = new Regex(
            @"\bUnityEditor\b|\bNUnit\b|^\s*using\s+(static\s+)?[\w.]+\.Editor(\.[\w.]+)?\s*;");
        private static readonly Regex IfDirective = new Regex(@"^\s*#\s*if\b(.*)$");
        private static readonly Regex ElifDirective = new Regex(@"^\s*#\s*elif\b(.*)$");
        private static readonly Regex ElseDirective = new Regex(@"^\s*#\s*else\b");
        private static readonly Regex EndifDirective = new Regex(@"^\s*#\s*endif\b");

        //====================================================================================================
        [Test]
        public void RuntimeScripts_DoNotReferenceUnityEditorOutsideEditorGuard()
        {
            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            var offenders = new List<string>();

            foreach (string root in RuntimeRoots)
            {
                string fullRoot = Path.Combine(projectRoot, root);
                if (!Directory.Exists(fullRoot)) continue;

                foreach (string file in Directory.GetFiles(fullRoot, "*.cs", SearchOption.AllDirectories))
                {
                    string relative = file.Substring(projectRoot.Length + 1).Replace('\\', '/');
                    if (IsInEditorFolder(relative)) continue;

                    offenders.AddRange(FindUnguardedEditorReferences(relative, File.ReadAllLines(file)));
                }
            }

            Assert.IsEmpty(offenders,
                "Runtime scripts reference editor-only code outside #if UNITY_EDITOR. " +
                "Remove the using, or wrap it in #if UNITY_EDITOR / #endif:\n" + string.Join("\n", offenders));
        }
        //====================================================================================================
        [Test]
        public void Scanner_FlagsUnguardedUsing_AndIgnoresGuardedOne()
        {
            string[] lines =
            {
                "using UnityEditor.MPE;",
                "#if UNITY_EDITOR",
                "using UnityEditor;",
                "using Unity.ProjectAuditor.Editor;",
                "#endif",
                "// UnityEditor in a comment is fine",
                "using NUnit.Framework.Interfaces;",
                "using Unity.ProjectAuditor.Editor;",
                "using Unity.Cinemachine;",
                "public class EditorCamera { }",
            };

            List<string> result = FindUnguardedEditorReferences("Test.cs", lines);

            Assert.AreEqual(3, result.Count);
            StringAssert.StartsWith("Test.cs:1", result[0]);
            StringAssert.StartsWith("Test.cs:7", result[1]);
            StringAssert.StartsWith("Test.cs:8", result[2]);
        }
        //====================================================================================================
        private static bool IsInEditorFolder(string relativePath)
        {
            return relativePath.Contains("/Editor/");
        }
        //====================================================================================================
        /// <summary>
        /// Returns "path:line: text" for every editor-only reference not inside an #if block
        /// whose condition mentions UNITY_EDITOR. Simple line scanner: ignores // comments,
        /// treats the #else branch of an #if UNITY_EDITOR as unguarded.
        /// </summary>
        private static List<string> FindUnguardedEditorReferences(string path, IList<string> lines)
        {
            var result = new List<string>();
            // One entry per open #if: true when the current branch is editor-only.
            var guardStack = new Stack<bool>();

            for (int i = 0; i < lines.Count; i++)
            {
                string line = lines[i];
                Match match;

                if ((match = IfDirective.Match(line)).Success)
                {
                    guardStack.Push(IsEditorOnlyCondition(match.Groups[1].Value));
                    continue;
                }
                if ((match = ElifDirective.Match(line)).Success)
                {
                    if (guardStack.Count > 0) guardStack.Pop();
                    guardStack.Push(IsEditorOnlyCondition(match.Groups[1].Value));
                    continue;
                }
                if (ElseDirective.IsMatch(line))
                {
                    if (guardStack.Count > 0) guardStack.Pop();
                    guardStack.Push(false);
                    continue;
                }
                if (EndifDirective.IsMatch(line))
                {
                    if (guardStack.Count > 0) guardStack.Pop();
                    continue;
                }

                if (guardStack.Contains(true)) continue;

                int comment = line.IndexOf("//", System.StringComparison.Ordinal);
                string code = comment >= 0 ? line.Substring(0, comment) : line;
                if (EditorReference.IsMatch(code))
                {
                    result.Add($"{path}:{i + 1}: {line.Trim()}");
                }
            }

            return result;
        }
        //====================================================================================================
        private static bool IsEditorOnlyCondition(string condition)
        {
            string trimmed = condition.Trim();
            return trimmed.Contains("UNITY_EDITOR") && !trimmed.Contains("!UNITY_EDITOR") && !trimmed.Contains("||");
        }
        //====================================================================================================
    }
}
